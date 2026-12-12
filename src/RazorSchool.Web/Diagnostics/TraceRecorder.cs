using System.Diagnostics;
using OpenTelemetry;

namespace RazorSchool.Web.Diagnostics;

/// <summary>A finished span, copied out of the <see cref="Activity"/> so it can be shown on a page.</summary>
public sealed record RecordedSpan(
    string TraceId,
    string SpanId,
    string? ParentSpanId,
    string Name,
    string Source,
    ActivityKind Kind,
    DateTime StartUtc,
    TimeSpan Duration,
    ActivityStatusCode Status,
    IReadOnlyList<KeyValuePair<string, string?>> Tags,
    IReadOnlyList<string> Events)
{
    public static RecordedSpan From(Activity activity) => new(
        activity.TraceId.ToHexString(),
        activity.SpanId.ToHexString(),
        activity.ParentSpanId == default ? null : activity.ParentSpanId.ToHexString(),
        activity.DisplayName,
        activity.Source.Name,
        activity.Kind,
        activity.StartTimeUtc,
        activity.Duration,
        activity.Status,
        activity.TagObjects.Select(t => new KeyValuePair<string, string?>(t.Key, t.Value?.ToString())).ToList(),
        activity.Events.Select(e => e.Name).ToList());
}

/// <summary>
/// Keeps the most recent spans in memory (a ring buffer) for the Diagnostics lesson.
/// A real application exports spans to a tracing backend instead (OTLP, see Program.cs).
/// Registered as a singleton: one shared buffer for the whole app.
/// </summary>
public sealed class TraceRecorder
{
    public const int Capacity = 300;

    private readonly Queue<RecordedSpan> _spans = new();
    private readonly Lock _gate = new();

    public void Record(RecordedSpan span)
    {
        lock (_gate)
        {
            _spans.Enqueue(span);
            while (_spans.Count > Capacity)
            {
                _spans.Dequeue();
            }
        }
    }

    /// <summary>Newest first; optionally only the spans of one trace.</summary>
    public IReadOnlyList<RecordedSpan> GetRecent(int max, string? traceId = null)
    {
        lock (_gate)
        {
            return _spans
                .Reverse()
                .Where(s => traceId is null || s.TraceId == traceId)
                .Take(max)
                .ToList();
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _spans.Clear();
        }
    }
}

/// <summary>
/// An OpenTelemetry processor sees every span when it ends. Exporters are processors too;
/// this one simply copies spans into the <see cref="TraceRecorder"/>.
/// Added with <c>tracing.AddProcessor&lt;RecordingProcessor&gt;()</c>, so DI builds it.
/// </summary>
public sealed class RecordingProcessor(TraceRecorder recorder) : BaseProcessor<Activity>
{
    public override void OnEnd(Activity data) => recorder.Record(RecordedSpan.From(data));
}
