using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RazorSchool.Web.Diagnostics;
using RazorSchool.Web.Infrastructure;

namespace RazorSchool.Web.Pages.Services;

public sealed class DiagnosticsModel(
    TraceRecorder traces,
    InMemoryLogStore logs,
    ReportGenerator reports,
    ILogger<DiagnosticsModel> logger) : PageModel
{
    public static readonly IReadOnlyList<LogLevel> SelectableLevels =
        [LogLevel.Debug, LogLevel.Information, LogLevel.Warning, LogLevel.Error];

    /// <summary>Show the spans of this trace (from the query string ?traceId=...).</summary>
    [BindProperty(SupportsGet = true)]
    public string? TraceId { get; set; }

    [BindProperty]
    public string LogMessage { get; set; } = "Hello from the Diagnostics page";

    [BindProperty]
    public LogLevel LogLevel { get; set; } = LogLevel.Information;

    public string CurrentTraceId { get; private set; } = string.Empty;

    public string CurrentSpanId { get; private set; } = string.Empty;

    public IReadOnlyList<TraceSummary> RecentTraces { get; private set; } = [];

    public IReadOnlyList<SpanNode> SelectedTrace { get; private set; } = [];

    public IReadOnlyList<LogEntry> RecentLogs { get; private set; } = [];

    public void OnGet()
    {
        // Activity.Current is the span ASP.NET Core started for this request.
        CurrentTraceId = Activity.Current?.TraceId.ToHexString() ?? "(none)";
        CurrentSpanId = Activity.Current?.SpanId.ToHexString() ?? "(none)";

        RecentTraces = SpanTree.Summarize(traces.GetRecent(TraceRecorder.Capacity), max: 12);
        RecentLogs = logs.GetRecent(25);

        if (!string.IsNullOrWhiteSpace(TraceId))
        {
            SelectedTrace = SpanTree.Build(traces.GetRecent(TraceRecorder.Capacity, TraceId));
        }
    }

    public async Task<IActionResult> OnPostReportAsync(bool fail, CancellationToken cancellationToken)
    {
        var report = await reports.GenerateAsync(fail, cancellationToken);

        TempData.SetStatus(
            fail
                ? "The report failed (on purpose). Its trace is selected below: look for the red span."
                : $"Report generated: {report.Courses} courses, {report.TotalHours} hours. Its trace is selected below.",
            fail ? StatusKind.Warning : StatusKind.Success);

        // Redirect to the GET page showing the trace of THIS post request.
        return RedirectToPage(new { traceId = report.TraceId });
    }

    public IActionResult OnPostLog()
    {
        var level = SelectableLevels.Contains(LogLevel) ? LogLevel : LogLevel.Information;

        // A message template, not string interpolation: {Text} is captured as a named property,
        // so log stores can search for it. LoggerMessage source generation would be even faster.
        logger.Log(level, "Diagnostics page says: {Text}", LogMessage);

        TempData.SetStatus($"Wrote a {level} log entry.", StatusKind.Info);
        return RedirectToPage();
    }

    public IActionResult OnPostClear()
    {
        traces.Clear();
        logs.Clear();
        TempData.SetStatus("Cleared the recorded spans and log entries.", StatusKind.Info);
        return RedirectToPage();
    }

    public static string LevelCss(LogLevel level) => level switch
    {
        LogLevel.Critical or LogLevel.Error => "text-bg-danger",
        LogLevel.Warning => "text-bg-warning",
        LogLevel.Information => "text-bg-info",
        _ => "text-bg-secondary",
    };

    public static string ShortCategory(string category) =>
        category.Length <= 40 ? category : "..." + category[^37..];
}
