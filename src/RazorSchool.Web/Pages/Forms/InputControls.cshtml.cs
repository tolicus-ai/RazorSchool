using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using RazorSchool.Web.Models;
using RazorSchool.Web.Services;
using RazorSchool.Web.Services.Courses;

namespace RazorSchool.Web.Pages.Forms;

/// <summary>A form with one of every common input type, to see how each one binds to C#.</summary>
public sealed class StudyPlanInput
{
    [Required]
    [StringLength(60)]
    [Display(Name = "Plan name")]
    public string PlanName { get; set; } = string.Empty;

    [Range(16, 99)]
    public int Age { get; set; } = 18;

    [Required]
    [Display(Name = "Start date")]
    public DateOnly? StartDate { get; set; }

    [Required(ErrorMessage = "Pick your level.")]
    public CourseLevel? Level { get; set; }

    [Display(Name = "First course")]
    public int? FirstCourseId { get; set; }

    /// <summary>Several check boxes with the same name bind to one list.</summary>
    [Display(Name = "Topics")]
    public List<string> Topics { get; set; } = [];

    [Range(1, 40)]
    [Display(Name = "Hours per week")]
    public int HoursPerWeek { get; set; } = 5;

    [Display(Name = "Send me the weekly newsletter")]
    public bool Newsletter { get; set; }

    [StringLength(500)]
    [DataType(DataType.MultilineText)]
    public string? Notes { get; set; }
}

public sealed class InputControlsModel(ICourseService courses) : PageModel
{
    public static readonly IReadOnlyList<string> AvailableTopics = ["Razor", "EF Core", "Security", "Testing", "JavaScript"];

    [BindProperty]
    public StudyPlanInput Input { get; set; } = new();

    public SelectList CourseOptions { get; private set; } = new(Array.Empty<object>());

    /// <summary>Exactly what the browser sent: name/value pairs, before model binding.</summary>
    public IReadOnlyList<KeyValuePair<string, string>> RawForm { get; private set; } = [];

    public bool Submitted { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        await LoadCourseOptionsAsync(cancellationToken);

    public async Task OnPostAsync(CancellationToken cancellationToken)
    {
        await LoadCourseOptionsAsync(cancellationToken);

        RawForm = Request.Form
            .Where(field => field.Key != "__RequestVerificationToken")
            .Select(field => new KeyValuePair<string, string>(field.Key, field.Value.ToString()))
            .ToList();

        // Nothing is saved, so there is no need for Post/Redirect/Get: we simply show the result.
        Submitted = ModelState.IsValid;
    }

    public string CourseTitle(int? id) =>
        CourseOptions.FirstOrDefault(option => option.Value == id?.ToString())?.Text ?? "(none)";

    private async Task LoadCourseOptionsAsync(CancellationToken cancellationToken)
    {
        var published = await courses.SearchAsync(new CourseQuery { PageSize = Paging.MaxPageSize }, cancellationToken);

        // SelectList(items, valueField, textField, selectedValue) feeds <select asp-items="...">.
        CourseOptions = new SelectList(published.Items, nameof(CourseListItem.Id), nameof(CourseListItem.Title), Input.FirstCourseId);
    }
}
