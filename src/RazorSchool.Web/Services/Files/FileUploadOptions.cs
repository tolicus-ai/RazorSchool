namespace RazorSchool.Web.Services.Files;

/// <summary>
/// Bound from the "FileUploads" section of appsettings.json via the options pattern:
/// <c>services.AddOptions&lt;FileUploadOptions&gt;().Bind(configuration.GetSection(...))</c>.
/// Consumers ask for <c>IOptions&lt;FileUploadOptions&gt;</c>.
/// </summary>
public sealed class FileUploadOptions
{
    public const string SectionName = "FileUploads";

    /// <summary>Folder for the uploaded bytes. Relative paths are resolved against the content root.</summary>
    public string StoragePath { get; set; } = "App_Data/uploads";

    public long MaxFileSizeBytes { get; set; } = 2 * 1024 * 1024;

    /// <summary>
    /// The allow-list comes from configuration only. Gotcha: the configuration binder <em>appends</em>
    /// array items to whatever the property already holds, so a default list here would be
    /// duplicated instead of replaced. Startup validation rejects an empty list.
    /// </summary>
    public string[] AllowedExtensions { get; set; } = [];
}
