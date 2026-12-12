using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace RazorSchool.Web.Lessons;

public interface ISourceCodeProvider
{
    IReadOnlyCollection<string> Paths { get; }

    bool TryGetSource(string path, [NotNullWhen(true)] out string? source);
}

/// <summary>
/// Reads the project's own source files, which the .csproj embeds into the assembly
/// (see the EmbeddedResource item with LogicalName="source/...").
/// Only embedded files can be returned, so a path like "../../secrets.json" simply finds nothing.
/// </summary>
public sealed class EmbeddedSourceCodeProvider : ISourceCodeProvider
{
    private const string Prefix = "source/";

    private readonly Assembly _assembly;
    private readonly Dictionary<string, string> _resourceNames;
    private readonly ConcurrentDictionary<string, string> _cache = new(StringComparer.OrdinalIgnoreCase);

    public EmbeddedSourceCodeProvider()
        : this(typeof(EmbeddedSourceCodeProvider).Assembly)
    {
    }

    public EmbeddedSourceCodeProvider(Assembly assembly)
    {
        _assembly = assembly;
        _resourceNames = assembly
            .GetManifestResourceNames()
            .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal))
            .ToDictionary(name => Normalize(name[Prefix.Length..]), name => name, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyCollection<string> Paths => _resourceNames.Keys;

    public bool TryGetSource(string path, [NotNullWhen(true)] out string? source)
    {
        var key = Normalize(path);
        if (!_resourceNames.TryGetValue(key, out var resourceName))
        {
            source = null;
            return false;
        }

        source = _cache.GetOrAdd(key, _ =>
        {
            using var stream = _assembly.GetManifestResourceStream(resourceName)!;
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        });
        return true;
    }

    private static string Normalize(string path) => path.Replace('\\', '/').TrimStart('/');
}
