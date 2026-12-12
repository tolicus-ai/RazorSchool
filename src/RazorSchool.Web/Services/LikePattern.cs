namespace RazorSchool.Web.Services;

/// <summary>
/// Builds SQL LIKE patterns safely. Without escaping, a user searching for "100%"
/// would match everything that starts with "100", because % is a wildcard.
/// </summary>
public static class LikePattern
{
    public const string EscapeCharacter = "\\";

    public static string Contains(string term) => $"%{Escape(term)}%";

    public static string Escape(string term) => term
        .Replace(EscapeCharacter, EscapeCharacter + EscapeCharacter, StringComparison.Ordinal)
        .Replace("%", EscapeCharacter + "%", StringComparison.Ordinal)
        .Replace("_", EscapeCharacter + "_", StringComparison.Ordinal);
}
