using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using RazorSchool.Web.Data;

namespace RazorSchool.Web.Diagnostics;

public sealed record CourseReport(int Courses, int TotalHours, string TraceId);

/// <summary>
/// A small "business operation" made of several steps, each wrapped in its own span,
/// so the Diagnostics page has an interesting trace tree to display:
/// <code>
/// POST /Services/Diagnostics          (ASP.NET Core instrumentation)
///   └─ Report.Generate                (this class)
///        ├─ Report.LoadCourses        (EF Core query)
///        ├─ Report.Calculate          (with an event)
///        └─ Report.Render             (simulated slow step, can fail)
/// </code>
/// </summary>
public sealed partial class ReportGenerator(
    AppDbContext db,
    TimeProvider clock,
    ILogger<ReportGenerator> logger)
{
    public async Task<CourseReport> GenerateAsync(bool simulateFailure, CancellationToken cancellationToken = default)
    {
        using var activity = Telemetry.ActivitySource.StartActivity("Report.Generate");
        activity?.SetTag("report.simulate_failure", simulateFailure);
        var traceId = Activity.Current?.TraceId.ToHexString() ?? "(no trace)";

        LogStarting();

        List<int> hours;
        using (var load = Telemetry.ActivitySource.StartActivity("Report.LoadCourses"))
        {
            hours = await db.Courses.Where(c => c.IsPublished).Select(c => c.DurationHours).ToListAsync(cancellationToken);
            load?.SetTag("report.rows", hours.Count);
        }

        int totalHours;
        using (var calculate = Telemetry.ActivitySource.StartActivity("Report.Calculate"))
        {
            totalHours = hours.Sum();
            calculate?.AddEvent(new ActivityEvent("totals-calculated"));
            calculate?.SetTag("report.total_hours", totalHours);
        }

        using (var render = Telemetry.ActivitySource.StartActivity("Report.Render"))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(25), clock, cancellationToken);

            if (simulateFailure)
            {
                var error = new InvalidOperationException("The report template is missing (simulated failure).");
                render?.SetStatus(ActivityStatusCode.Error, error.Message);
                render?.AddException(error);
                activity?.SetStatus(ActivityStatusCode.Error, "Rendering failed");
                LogFailed(error);
                return new CourseReport(hours.Count, totalHours, traceId);
            }
        }

        activity?.SetStatus(ActivityStatusCode.Ok);
        LogFinished(hours.Count, totalHours);
        return new CourseReport(hours.Count, totalHours, traceId);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Generating the course report")]
    private partial void LogStarting();

    [LoggerMessage(Level = LogLevel.Information, Message = "Report finished: {Courses} courses, {Hours} hours in total")]
    private partial void LogFinished(int courses, int hours);

    [LoggerMessage(Level = LogLevel.Error, Message = "Report generation failed")]
    private partial void LogFailed(Exception exception);
}
