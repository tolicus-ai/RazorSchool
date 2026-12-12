using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using RazorSchool.Tests.Infrastructure;
using RazorSchool.Web.Diagnostics;

namespace RazorSchool.Tests.Unit;

public sealed class DiagnosticsTests
{
    private static RecordedSpan Span(string trace, string id, string? parent, string name, int startMs, int durationMs = 10,
        ActivityStatusCode status = ActivityStatusCode.Unset) =>
        new(trace, id, parent, name, "test", ActivityKind.Internal, new DateTime(2026, 1, 1).AddMilliseconds(startMs),
            TimeSpan.FromMilliseconds(durationMs), status, [], []);

    [Fact]
    public void TraceRecorder_keeps_the_newest_spans_up_to_its_capacity()
    {
        var recorder = new TraceRecorder();
        for (var i = 0; i < TraceRecorder.Capacity + 5; i++)
        {
            recorder.Record(Span("t", $"s{i}", null, $"span {i}", i));
        }

        var recent = recorder.GetRecent(int.MaxValue);

        Assert.Equal(TraceRecorder.Capacity, recent.Count);
        Assert.Equal($"span {TraceRecorder.Capacity + 4}", recent[0].Name); // newest first
        Assert.DoesNotContain(recent, s => s.Name == "span 0"); // the oldest were evicted
    }

    [Fact]
    public void TraceRecorder_filters_by_trace_and_clears()
    {
        var recorder = new TraceRecorder();
        recorder.Record(Span("a", "1", null, "one", 0));
        recorder.Record(Span("b", "2", null, "two", 1));

        Assert.Equal("two", Assert.Single(recorder.GetRecent(10, "b")).Name);

        recorder.Clear();
        Assert.Empty(recorder.GetRecent(10));
    }

    [Fact]
    public void SpanTree_orders_parents_before_children_with_depth()
    {
        var spans = new[]
        {
            Span("t", "c2", "root", "child 2", 30),
            Span("t", "gc", "c1", "grandchild", 15),
            Span("t", "root", "remote-parent", "root", 0, 100), // parent not recorded -> treated as a root
            Span("t", "c1", "root", "child 1", 10),
        };

        var tree = SpanTree.Build(spans);

        Assert.Equal(["root", "child 1", "grandchild", "child 2"], tree.Select(n => n.Span.Name));
        Assert.Equal([0, 1, 2, 1], tree.Select(n => n.Depth));
    }

    [Fact]
    public void SpanTree_summarizes_traces_newest_first()
    {
        var spans = new[]
        {
            Span("old", "1", null, "GET /", 0, 50),
            Span("new", "2", null, "POST /report", 100, 40),
            Span("new", "3", "2", "Report.Render", 110, 60, ActivityStatusCode.Error),
        };

        var summaries = SpanTree.Summarize(spans, 10);

        Assert.Equal(["new", "old"], summaries.Select(s => s.TraceId));
        Assert.Equal(2, summaries[0].SpanCount);
        Assert.True(summaries[0].HasError);
        Assert.Equal(TimeSpan.FromMilliseconds(70), summaries[0].Duration); // from root start to the last span end
        Assert.False(summaries[1].HasError);
    }

    [Fact]
    public void InMemoryLogger_records_formatted_messages_with_the_trace_id()
    {
        var store = new InMemoryLogStore(new FixedTimeProvider());
        using var provider = new InMemoryLoggerProvider(store);
        var logger = provider.CreateLogger("RazorSchool.Test");

        using var activity = new Activity("test").Start();
        logger.LogWarning("Course {CourseId} is {State}", 7, "full");

        var entry = Assert.Single(store.GetRecent(10));
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Equal("RazorSchool.Test", entry.Category);
        Assert.Equal("Course 7 is full", entry.Message);
        Assert.Equal(activity.TraceId.ToHexString(), entry.TraceId);
    }

    [Fact]
    public async Task ReportGenerator_creates_nested_spans_and_marks_failures()
    {
        var finished = new List<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == Telemetry.ServiceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity => { lock (finished) { finished.Add(activity); } },
        };
        ActivitySource.AddActivityListener(listener);

        await using var database = await SqliteTestDatabase.CreateAsync();
        await database.AddCourseAsync("A", hours: 3);
        await database.AddCourseAsync("B", hours: 4);
        await using var db = database.CreateContext();
        var generator = new ReportGenerator(db, TimeProvider.System, NullLogger<ReportGenerator>.Instance);

        var report = await generator.GenerateAsync(simulateFailure: true);

        Assert.Equal(2, report.Courses);
        Assert.Equal(7, report.TotalHours);

        List<Activity> spans;
        lock (finished)
        {
            spans = finished.Where(a => a.TraceId.ToHexString() == report.TraceId).ToList();
        }

        var root = Assert.Single(spans, s => s.DisplayName == "Report.Generate");
        var render = Assert.Single(spans, s => s.DisplayName == "Report.Render");
        Assert.Equal(root.SpanId, render.ParentSpanId);
        Assert.Equal(ActivityStatusCode.Error, render.Status);
        Assert.Contains(spans, s => s.DisplayName == "Report.LoadCourses");
        Assert.Contains(spans, s => s.DisplayName == "Report.Calculate" && s.Events.Any(e => e.Name == "totals-calculated"));
    }
}
