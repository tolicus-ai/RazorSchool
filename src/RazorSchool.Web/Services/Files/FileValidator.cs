using System.Globalization;

namespace RazorSchool.Web.Services.Files;

/// <summary>
/// Pure validation rules for uploads. No I/O, no framework types: trivial to unit test.
/// The rules follow the ASP.NET Core security guidance:
/// size limit, extension allow-list and a check of the file's real content ("magic numbers").
/// </summary>
public static class FileValidator
{
    /// <summary>How many bytes of the file we read to recognise its type.</summary>
    public const int HeaderLength = 512;

    private static readonly Dictionary<string, byte[][]> Signatures = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = [[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]],
        [".jpg"] = [[0xFF, 0xD8, 0xFF]],
        [".jpeg"] = [[0xFF, 0xD8, 0xFF]],
        [".gif"] = ["GIF87a"u8.ToArray(), "GIF89a"u8.ToArray()],
        [".pdf"] = ["%PDF-"u8.ToArray()],
    };

    /// <summary>Checks name, size and extension. Returns an error message, or null when valid.</summary>
    public static string? ValidateMetadata(string fileName, long length, FileUploadOptions options)
    {
        if (length <= 0)
        {
            return "The file is empty.";
        }

        if (length > options.MaxFileSizeBytes)
        {
            return $"The file is too large. The limit is {FormatSize(options.MaxFileSizeBytes)}.";
        }

        var extension = Path.GetExtension(fileName);
        if (string.IsNullOrEmpty(extension) ||
            !options.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            return $"Files of this type are not allowed. Allowed types: {string.Join(", ", options.AllowedExtensions)}.";
        }

        return null;
    }

    /// <summary>
    /// The extension is chosen by the user and proves nothing. The first bytes of a file
    /// tell us what it really is: a PNG always starts with 89 50 4E 47 ...
    /// </summary>
    public static bool ContentMatchesExtension(string extension, ReadOnlySpan<byte> header)
    {
        if (Signatures.TryGetValue(extension, out var signatures))
        {
            foreach (var signature in signatures)
            {
                if (header.StartsWith(signature))
                {
                    return true;
                }
            }

            return false;
        }

        // Plain text has no signature. Reject binary content pretending to be text.
        return !header.Contains((byte)0);
    }

    /// <summary>Removes any directory part a browser may send and trims the length.</summary>
    public static string SanitizeFileName(string fileName)
    {
        var name = Path.GetFileName(fileName.Replace('\\', '/')).Trim();
        if (name.Length == 0)
        {
            name = "file";
        }

        return name.Length <= 200 ? name : name[^200..];
    }

    public static string FormatSize(long bytes) => bytes switch
    {
        >= 1024 * 1024 => (bytes / 1024d / 1024d).ToString("0.#", CultureInfo.InvariantCulture) + " MB",
        >= 1024 => (bytes / 1024d).ToString("0.#", CultureInfo.InvariantCulture) + " KB",
        _ => bytes.ToString(CultureInfo.InvariantCulture) + " bytes",
    };
}
