using System.ComponentModel.DataAnnotations;

namespace RazorSchool.Web.Models;

public sealed class ContactMessage
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public required string Email { get; set; }

    public ContactTopic Topic { get; set; }

    public required string Subject { get; set; }

    public required string Body { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}

public enum ContactTopic
{
    [Display(Name = "General question")]
    General = 1,

    [Display(Name = "About a course")]
    Course = 2,

    [Display(Name = "Technical problem")]
    Technical = 3,
}
