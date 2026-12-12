namespace RazorSchool.Web.Diagnostics;

public sealed record SpanNode(RecordedSpan Span, int Depth);

public sealed record TraceSummary(string TraceId, string RootName, int SpanCount, TimeSpan Duration, DateTime StartUtc, bool HasError);

/// <summary>Turns a flat list of spans into display-friendly shapes for the Diagnostics page.</summary>
public static class SpanTree
{
    /// <summary>Orders the spans of one trace parent-first, depth-first, with their nesting depth.</summary>
    public static IReadOnlyList<SpanNode> Build(IEnumerable<RecordedSpan> spans)
    {
        var all = spans.ToList();
        var ids = all.Select(s => s.SpanId).ToHashSet();
        var children = all
            .Where(s => s.ParentSpanId is not null && ids.Contains(s.ParentSpanId))
            .ToLookup(s => s.ParentSpanId!);

        // Roots: spans whose parent is not in the list (the parent may be in another process, or already evicted).
        var roots = all
            .Where(s => s.ParentSpanId is null || !ids.Contains(s.ParentSpanId))
            .OrderBy(s => s.StartUtc);

        var result = new List<SpanNode>(all.Count);
        foreach (var root in roots)
        {
            Visit(root, 0);
        }

        return result;

        void Visit(RecordedSpan span, int depth)
        {
            result.Add(new SpanNode(span, depth));
            foreach (var child in children[span.SpanId].OrderBy(c => c.StartUtc))
            {
                Visit(child, depth + 1);
            }
        }
    }

    /// <summary>One line per trace, newest first.</summary>
    public static IReadOnlyList<TraceSummary> Summarize(IEnumerable<RecordedSpan> spans, int max) =>
        spans
            .GroupBy(s => s.TraceId)
            .Select(trace =>
            {
                var root = trace.OrderBy(s => s.StartUtc).First();
                var end = trace.Max(s => s.StartUtc + s.Duration);
                return new TraceSummary(
                    trace.Key,
                    root.Name,
                    trace.Count(),
                    end - root.StartUtc,
                    root.StartUtc,
                    trace.Any(s => s.Status == System.Diagnostics.ActivityStatusCode.Error));
            })
            .OrderByDescending(t => t.StartUtc)
            .Take(max)
            .ToList();
}
