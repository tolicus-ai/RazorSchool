using System.Diagnostics;

namespace RazorSchool.Web.Diagnostics;

/// <summary>
/// .NET tracing is built on <see cref="Activity"/> (a span) and <see cref="ActivitySource"/>
/// (a named producer of spans). OpenTelemetry listens to the sources we register by name
/// in Program.cs (<c>tracing.AddSource(Telemetry.ServiceName)</c>).
/// The guidance is one static ActivitySource per library: creating spans is then allocation-free
/// when nobody is listening, because StartActivity returns null.
/// </summary>
public static class Telemetry
{
    public const string ServiceName = "RazorSchool";

    public static readonly ActivitySource ActivitySource = new(ServiceName);
}
