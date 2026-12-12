using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using RazorSchool.Web.Data;
using RazorSchool.Web.Models;

namespace RazorSchool.Web.Services.Contact;

/// <summary>
/// The contact form model. Attributes give simple per-field rules (and client-side validation);
/// <see cref="IValidatableObject"/> handles rules that involve several fields.
/// </summary>
public sealed class ContactInput : IValidatableObject
{
    public const int MinimumTechnicalMessageLength = 30;

    [Required(ErrorMessage = "Please tell us your name.")]
    [StringLength(Limits.PersonName)]
    [Display(Name = "Your name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(Limits.Email)]
    [Display(Name = "E-mail address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please choose a topic.")]
    public ContactTopic? Topic { get; set; }

    [Required]
    [StringLength(Limits.Subject, MinimumLength = 3)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    [StringLength(Limits.MessageBody, MinimumLength = 10)]
    [DataType(DataType.MultilineText)]
    public string Message { get; set; } = string.Empty;

    /// <summary>Runs on the server only, after the attribute rules passed.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Topic == ContactTopic.Technical && Message.Trim().Length < MinimumTechnicalMessageLength)
        {
            yield return new ValidationResult(
                $"For technical problems please describe what happened in at least {MinimumTechnicalMessageLength} characters.",
                [nameof(Message)]);
        }
    }
}

public interface IContactService
{
    Task<int> SubmitAsync(ContactInput input, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ContactMessage>> ListRecentAsync(int max, CancellationToken cancellationToken = default);
}

public sealed partial class ContactService(
    AppDbContext db,
    TimeProvider clock,
    ILogger<ContactService> logger) : IContactService
{
    public async Task<int> SubmitAsync(ContactInput input, CancellationToken cancellationToken = default)
    {
        var message = new ContactMessage
        {
            Name = input.Name.Trim(),
            Email = input.Email.Trim(),
            Topic = input.Topic ?? ContactTopic.General,
            Subject = input.Subject.Trim(),
            Body = input.Message.Trim(),
            CreatedAtUtc = clock.GetUtcNow().UtcDateTime,
        };

        db.ContactMessages.Add(message);
        await db.SaveChangesAsync(cancellationToken);

        // Structured logging: Topic and MessageId become searchable properties, not just text.
        LogReceived(message.Id, message.Topic);
        return message.Id;
    }

    public async Task<IReadOnlyList<ContactMessage>> ListRecentAsync(int max, CancellationToken cancellationToken = default) =>
        await db.ContactMessages
            .AsNoTracking()
            .OrderByDescending(m => m.CreatedAtUtc)
            .Take(max)
            .ToListAsync(cancellationToken);

    [LoggerMessage(Level = LogLevel.Information, Message = "Contact message {MessageId} received about {Topic}")]
    private partial void LogReceived(int messageId, ContactTopic topic);
}
