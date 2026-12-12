using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using RazorSchool.Tests.Infrastructure;
using RazorSchool.Web.Services.Files;

namespace RazorSchool.Tests.Unit;

public static class SampleFiles
{
    public static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];

    public static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.7\n% fake pdf for tests\n");

    public static readonly byte[] Text = Encoding.UTF8.GetBytes("Hello, RazorSchool!\nLine two.");

    /// <summary>The same allow-list as appsettings.json.</summary>
    public static readonly string[] AllowedExtensions = [".png", ".jpg", ".jpeg", ".gif", ".pdf", ".txt"];
}

public sealed class FileValidatorTests
{
    private static readonly FileUploadOptions Options = new() { MaxFileSizeBytes = 1000, AllowedExtensions = SampleFiles.AllowedExtensions };

    [Theory]
    [InlineData("photo.png", 10, null)]
    [InlineData("PHOTO.PNG", 10, null)] // extensions are case-insensitive
    [InlineData("empty.txt", 0, "The file is empty.")]
    [InlineData("big.png", 1001, "The file is too large. The limit is 1000 bytes.")]
    [InlineData("virus.exe", 10, "Files of this type are not allowed.")]
    [InlineData("no-extension", 10, "Files of this type are not allowed.")]
    public void ValidateMetadata(string name, long length, string? expectedErrorStart)
    {
        var error = FileValidator.ValidateMetadata(name, length, Options);

        if (expectedErrorStart is null)
        {
            Assert.Null(error);
        }
        else
        {
            Assert.NotNull(error);
            Assert.StartsWith(expectedErrorStart, error);
        }
    }

    [Fact]
    public void Real_signatures_match_their_extension()
    {
        Assert.True(FileValidator.ContentMatchesExtension(".png", SampleFiles.Png));
        Assert.True(FileValidator.ContentMatchesExtension(".pdf", SampleFiles.Pdf));
        Assert.True(FileValidator.ContentMatchesExtension(".gif", "GIF89a...."u8));
        Assert.True(FileValidator.ContentMatchesExtension(".jpeg", [0xFF, 0xD8, 0xFF, 0xE0]));
        Assert.True(FileValidator.ContentMatchesExtension(".txt", SampleFiles.Text));
    }

    [Fact]
    public void Disguised_files_are_detected()
    {
        Assert.False(FileValidator.ContentMatchesExtension(".png", SampleFiles.Text)); // text renamed to .png
        Assert.False(FileValidator.ContentMatchesExtension(".pdf", SampleFiles.Png));
        Assert.False(FileValidator.ContentMatchesExtension(".txt", SampleFiles.Png)); // binary (contains 0x00) as .txt
    }

    [Theory]
    [InlineData("report.pdf", "report.pdf")]
    [InlineData(@"C:\Users\ada\Desktop\report.pdf", "report.pdf")] // old browsers send full paths
    [InlineData("../../etc/passwd.txt", "passwd.txt")] // path traversal attempt
    [InlineData("   ", "file")]
    public void SanitizeFileName_keeps_only_the_name(string input, string expected) =>
        Assert.Equal(expected, FileValidator.SanitizeFileName(input));

    [Fact]
    public void Binding_from_configuration_does_not_duplicate_the_allow_list()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["FileUploads:AllowedExtensions:0"] = ".png",
                ["FileUploads:AllowedExtensions:1"] = ".txt",
            })
            .Build();

        var options = new FileUploadOptions();
        configuration.GetSection(FileUploadOptions.SectionName).Bind(options);

        Assert.Equal([".png", ".txt"], options.AllowedExtensions);
    }

    [Theory]
    [InlineData(500, "500 bytes")]
    [InlineData(2048, "2 KB")]
    [InlineData(2 * 1024 * 1024, "2 MB")]
    public void FormatSize(long bytes, string expected) => Assert.Equal(expected, FileValidator.FormatSize(bytes));
}

public sealed class FileServiceTests : IAsyncLifetime
{
    private readonly TempDirectory _folder = new();
    private SqliteTestDatabase _database = null!;

    public async ValueTask InitializeAsync()
    {
        _database = await SqliteTestDatabase.CreateAsync();
        await _database.AddUserAsync("owner");
    }

    public async ValueTask DisposeAsync()
    {
        await _database.DisposeAsync();
        _folder.Dispose();
    }

    private FileService CreateService(Web.Data.AppDbContext db, long maxBytes = 1024 * 1024) => new(
        db,
        Options.Create(new FileUploadOptions { StoragePath = Path.Combine(_folder.Path, "uploads"), MaxFileSizeBytes = maxBytes, AllowedExtensions = SampleFiles.AllowedExtensions }),
        new TestWebHostEnvironment(_folder.Path),
        new FixedTimeProvider(),
        NullLogger<FileService>.Instance);

    private static FileUploadRequest Request(string name, byte[] content, string? description = null) =>
        new("owner", name, content.Length, new MemoryStream(content), description);

    [Fact]
    public async Task Upload_stores_the_bytes_under_a_generated_name()
    {
        await using var db = _database.CreateContext();
        var service = CreateService(db);

        var result = await service.UploadAsync(Request("../photo.PNG", SampleFiles.Png, "  my photo "));

        Assert.True(result.Succeeded);
        var file = result.File!;
        Assert.Equal("photo.PNG", file.OriginalName);
        Assert.Equal("image/png", file.ContentType);
        Assert.Equal("my photo", file.Description);
        Assert.Equal(SampleFiles.Png.Length, file.SizeBytes);
        Assert.Matches("^[0-9a-f]{32}\\.png$", file.StoredName);

        await using var stream = service.OpenRead(file);
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        Assert.Equal(SampleFiles.Png, copy.ToArray());
    }

    [Fact]
    public async Task Upload_rejects_wrong_type_wrong_content_and_too_large_files()
    {
        await using var db = _database.CreateContext();
        var service = CreateService(db, maxBytes: 20);

        var exe = await service.UploadAsync(Request("setup.exe", SampleFiles.Text[..10]));
        var disguised = await service.UploadAsync(Request("image.png", SampleFiles.Text[..10]));
        var large = await service.UploadAsync(Request("long.txt", SampleFiles.Text));

        Assert.Contains("not allowed", exe.Error);
        Assert.Equal("The file content does not match its extension.", disguised.Error);
        Assert.Contains("too large", large.Error);
        Assert.False(await db.StoredFiles.AnyAsync());
        Assert.False(Directory.Exists(Path.Combine(_folder.Path, "uploads")) &&
                     Directory.EnumerateFiles(Path.Combine(_folder.Path, "uploads")).Any());
    }

    [Fact]
    public async Task List_find_and_delete()
    {
        await using var db = _database.CreateContext();
        var service = CreateService(db);
        var uploaded = (await service.UploadAsync(Request("notes.txt", SampleFiles.Text))).File!;

        Assert.Single(await service.ListAsync("owner"));
        Assert.Empty(await service.ListAsync("somebody-else"));
        Assert.Single(await service.ListAsync(ownerId: null));

        var found = await service.FindAsync(uploaded.Id);
        Assert.NotNull(found);
        await service.DeleteAsync(found);

        Assert.Null(await service.FindAsync(uploaded.Id));
        Assert.Empty(Directory.EnumerateFiles(Path.Combine(_folder.Path, "uploads")));
    }
}
