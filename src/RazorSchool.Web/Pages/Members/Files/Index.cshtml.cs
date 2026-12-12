using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using RazorSchool.Web.Data;
using RazorSchool.Web.Infrastructure;
using RazorSchool.Web.Models;
using RazorSchool.Web.Security;
using RazorSchool.Web.Services.Files;

namespace RazorSchool.Web.Pages.Members.Files;

public sealed class UploadInput
{
    /// <summary>IFormFile gives access to one uploaded file: name, length, content type and a stream.</summary>
    [Required(ErrorMessage = "Choose a file to upload.")]
    public IFormFile? File { get; set; }

    [StringLength(Limits.FileDescription)]
    public string? Description { get; set; }
}

/// <summary>
/// Request limits are set slightly above the app's own limit (2 MB by default), so a 3 MB file
/// reaches our validation and gets a friendly message instead of a bare "400 Bad Request".
/// </summary>
[RequestSizeLimit(RequestLimitBytes)]
[RequestFormLimits(MultipartBodyLengthLimit = RequestLimitBytes)]
public sealed class IndexModel(
    IFileService files,
    IAuthorizationService authorization,
    IOptions<FileUploadOptions> options) : PageModel
{
    private const long RequestLimitBytes = 5 * 1024 * 1024;

    [BindProperty]
    public UploadInput Upload { get; set; } = new();

    /// <summary>Admins may list everybody's files with ?all=true.</summary>
    [BindProperty(SupportsGet = true)]
    public bool All { get; set; }

    public IReadOnlyList<StoredFile> Files { get; private set; } = [];

    public FileUploadOptions Options => options.Value;

    public string AcceptAttribute => string.Join(",", Options.AllowedExtensions);

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostUploadAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || Upload.File is null)
        {
            await LoadAsync(cancellationToken);
            return Page();
        }

        await using var stream = Upload.File.OpenReadStream();
        var result = await files.UploadAsync(
            new FileUploadRequest(User.GetRequiredUserId(), Upload.File.FileName, Upload.File.Length, stream, Upload.Description),
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError($"{nameof(Upload)}.{nameof(UploadInput.File)}", result.Error!);
            await LoadAsync(cancellationToken);
            return Page();
        }

        TempData.SetStatus($"Uploaded '{result.File!.OriginalName}'.");
        return RedirectToPage();
    }

    /// <summary>Sends the file as an attachment, after checking that the user may have it.</summary>
    public async Task<IActionResult> OnGetDownloadAsync(int id, CancellationToken cancellationToken) =>
        await ServeAsync(id, asAttachment: true, cancellationToken);

    /// <summary>Shows an image inline (used for the thumbnails).</summary>
    public async Task<IActionResult> OnGetPreviewAsync(int id, CancellationToken cancellationToken) =>
        await ServeAsync(id, asAttachment: false, cancellationToken);

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
    {
        var file = await files.FindAsync(id, cancellationToken);
        if (file is null)
        {
            return NotFound();
        }

        if (!(await authorization.AuthorizeAsync(User, file, Policies.FileOwner)).Succeeded)
        {
            return Forbid();
        }

        await files.DeleteAsync(file, cancellationToken);
        TempData.SetStatus($"Deleted '{file.OriginalName}'.", StatusKind.Warning);
        return RedirectToPage(new { All });
    }

    public static bool IsImage(StoredFile file) => file.ContentType.StartsWith("image/", StringComparison.Ordinal);

    private async Task<IActionResult> ServeAsync(int id, bool asAttachment, CancellationToken cancellationToken)
    {
        var file = await files.FindAsync(id, cancellationToken);
        if (file is null)
        {
            return NotFound();
        }

        // Resource-based authorization: the folder convention got us this far (signed in),
        // the FileOwner policy decides about THIS file.
        if (!(await authorization.AuthorizeAsync(User, file, Policies.FileOwner)).Succeeded)
        {
            return Forbid();
        }

        if (!asAttachment && !IsImage(file))
        {
            return BadRequest();
        }

        // Stop browsers from guessing ("sniffing") a different content type, e.g. HTML hidden in a .txt file.
        Response.Headers.XContentTypeOptions = "nosniff";

        var stream = files.OpenRead(file);
        return asAttachment
            ? File(stream, file.ContentType, file.OriginalName) // Content-Disposition: attachment; filename=...
            : File(stream, file.ContentType);
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var showAll = All && User.IsInRole(Roles.Admin);
        Files = await files.ListAsync(showAll ? null : User.GetRequiredUserId(), cancellationToken);
    }
}
