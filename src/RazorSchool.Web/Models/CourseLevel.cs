using System.ComponentModel.DataAnnotations;

namespace RazorSchool.Web.Models;

/// <summary>
/// The <see cref="DisplayAttribute"/> names are picked up by
/// <c>Html.GetEnumSelectList&lt;CourseLevel&gt;()</c> when building drop-down lists.
/// </summary>
public enum CourseLevel
{
    [Display(Name = "Beginner")]
    Beginner = 1,

    [Display(Name = "Intermediate")]
    Intermediate = 2,

    [Display(Name = "Advanced")]
    Advanced = 3,
}
