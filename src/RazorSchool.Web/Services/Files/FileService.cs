using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RazorSchool.Web.Data;
using RazorSchool.Web.Diagnostics;
using RazorSchool.Web.Models;

namespace RazorSchool.Web.Services.Files;

/// <summary>What the page hands to the service: no IFormFile, so the service has no MVC dependency.</summary>
public sealed record FileUploadRequest(string OwnerId, string FileName, long Length, Stream Content, string? Description);

public sealed record FileUploadResult(StoredFile? File, string? Error)
{
    public bool Succeeded => File is not null;

    public static FileUploadResult Failed(string error) => new(null, error);
}

public interface IFileService
{
    Task<FileUploadResult> UploadAsync(FileUploadRequest request, CancellationToken cancellationToken = default);

    /// <summary>Files of one owner, or of everyone when <paramref name="ownerId"/> is null.</summary>
    Task<IReadOnlyList<StoredFile>> ListAsync(string? ownerId, CancellationToken cancellationToken = default);

    Task<StoredFile?> FindAsync(int id, CancellationToken cancellationToken = default);

    Stream OpenRead(StoredFile file);

    Task DeleteAsync(StoredFile file, CancellationToken cancellationToken = default);
}

public sealed partial class FileService : IFileService
{
    private static readonly FileExtensionContentTypeProvider ContentTypes = new();

    private readonly AppDbContext _db;
    private readonly TimeProvider _clock;
    private readonly ILogger<FileService> _logger;
    private readonly FileUploadOptions _options;
    private readonly string _storageRoot;

    public FileService(
        AppDbContext db,
        IOptions<FileUploadOptions> options,
        IWebHostEnvironment environment,
        TimeProvider clock,
        ILogger<FileService> logger)
    {
        _db = db;
        _clock = clock;
        _logger = logger;
        _options = options.Value;

        // Uploads are stored OUTSIDE wwwroot, so nobody can request them directly by URL.
        // Every download goes through a page handler that checks authorization first.
        _storageRoot = Path.GetFullPath(_options.StoragePath, environment.ContentRootPath);
    }

    public async Task<FileUploadResult> UploadAsync(FileUploadRequest request, CancellationToken cancellationToken = default)
    {
        using var activity = Telemetry.ActivitySource.StartActivity("Files.Upload");
        activity?.SetTag("file.size", request.Length);

        var originalName = FileValidator.SanitizeFileName(request.FileName);
        var error = FileValidator.ValidateMetadata(originalName, request.Length, _options);
        if (error is not null)
        {
            LogRejected(originalName, error);
            return FileUploadResult.Failed(error);
        }

        var extension = Path.GetExtension(originalName).ToLowerInvariant();

        // Read just the first bytes to check the real file type before writing anything to disk.
        var header = new byte[FileValidator.HeaderLength];
        var headerLength = await request.Content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        if (!FileValidator.ContentMatchesExtension(extension, header.AsSpan(0, headerLength)))
        {
            const string mismatch = "The file content does not match its extension.";
            LogRejected(originalName, mismatch);
            return FileUploadResult.Failed(mismatch);
        }

        // Never use the user's file name on disk: generate our own.
        var storedName = $"{Guid.NewGuid():N}{extension}";
        Directory.CreateDirectory(_storageRoot);
        var path = Path.Combine(_storageRoot, storedName);

        await using (var target = File.Create(path))
        {
            await target.WriteAsync(header.AsMemory(0, headerLength), cancellationToken);
            await request.Content.CopyToAsync(target, cancellationToken);
        }

        var file = new StoredFile
        {
            OwnerId = request.OwnerId,
            OriginalName = originalName,
            StoredName = storedName,
            ContentType = ContentTypes.TryGetContentType(originalName, out var type) ? type : "application/octet-stream",
            SizeBytes = new FileInfo(path).Length,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            UploadedAtUtc = _clock.GetUtcNow().UtcDateTime,
        };

        _db.StoredFiles.Add(file);
        await _db.SaveChangesAsync(cancellationToken);

        LogStored(file.Id, originalName, file.SizeBytes);
        return new FileUploadResult(file, null);
    }

    public async Task<IReadOnlyList<StoredFile>> ListAsync(string? ownerId, CancellationToken cancellationToken = default)
    {
        var files = _db.StoredFiles.AsNoTracking().Include(f => f.Owner).AsQueryable();
        if (ownerId is not null)
        {
            files = files.Where(f => f.OwnerId == ownerId);
        }

        return await files.OrderByDescending(f => f.UploadedAtUtc).ThenByDescending(f => f.Id).ToListAsync(cancellationToken);
    }

    public Task<StoredFile?> FindAsync(int id, CancellationToken cancellationToken = default) =>
        _db.StoredFiles.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id, cancellationToken);

    public Stream OpenRead(StoredFile file) => File.OpenRead(PathFor(file));

    public async Task DeleteAsync(StoredFile file, CancellationToken cancellationToken = default)
    {
        await _db.StoredFiles.Where(f => f.Id == file.Id).ExecuteDeleteAsync(cancellationToken);

        var path = PathFor(file);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        LogDeleted(file.Id);
    }

    private string PathFor(StoredFile file) => Path.Combine(_storageRoot, Path.GetFileName(file.StoredName));

    [LoggerMessage(Level = LogLevel.Warning, Message = "Upload of '{FileName}' rejected: {Reason}")]
    private partial void LogRejected(string fileName, string reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "Stored file {FileId} '{FileName}' ({Size} bytes)")]
    private partial void LogStored(int fileId, string fileName, long size);

    [LoggerMessage(Level = LogLevel.Information, Message = "Deleted file {FileId}")]
    private partial void LogDeleted(int fileId);
}
