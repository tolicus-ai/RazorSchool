using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Logging.Abstractions;
using RazorSchool.Tests.Infrastructure;
using RazorSchool.Web.Models;
using RazorSchool.Web.Services.Contact;
using RazorSchool.Web.Services.Enrollments;
using RazorSchool.Web.Services.Stats;

namespace RazorSchool.Tests.Unit;

public sealed class EnrollmentServiceTests : IAsyncLifetime
{
    private SqliteTestDatabase _database = null!;
    private Course _published = null!;
    private Course _draft = null!;

    public async ValueTask InitializeAsync()
    {
        _database = await SqliteTestDatabase.CreateAsync();
        await _database.AddUserAsync("student");
        _published = await _database.AddCourseAsync("Published");
        _draft = await _database.AddCourseAsync("Draft", published: false);
    }

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    private EnrollmentService CreateService(Web.Data.AppDbContext db) =>
        new(db, new FixedTimeProvider(), NullLogger<EnrollmentService>.Instance);

    [Fact]
    public async Task Enroll_then_enroll_again_reports_already_enrolled()
    {
        await using var db = _database.CreateContext();
        var service = CreateService(db);

        Assert.Equal(EnrollmentResult.Enrolled, await service.EnrollAsync(_published.Id, "student"));
        Assert.Equal(EnrollmentResult.AlreadyEnrolled, await service.EnrollAsync(_published.Id, "student"));
        Assert.True(await service.IsEnrolledAsync(_published.Id, "student"));
    }

    [Fact]
    public async Task Cannot_enroll_in_a_draft_or_missing_course()
    {
        await using var db = _database.CreateContext();
        var service = CreateService(db);

        Assert.Equal(EnrollmentResult.CourseNotFound, await service.EnrollAsync(_draft.Id, "student"));
        Assert.Equal(EnrollmentResult.CourseNotFound, await service.EnrollAsync(12345, "student"));
    }

    [Fact]
    public async Task List_and_unenroll()
    {
        await using var db = _database.CreateContext();
        var service = CreateService(db);
        await service.EnrollAsync(_published.Id, "student");

        var mine = await service.ListForUserAsync("student");
        var removed = await service.UnenrollAsync(_published.Id, "student");
        var afterwards = await service.ListForUserAsync("student");

        Assert.Equal("Published", Assert.Single(mine).Title);
        Assert.True(removed);
        Assert.Empty(afterwards);
    }

    [Fact]
    public async Task Site_stats_count_published_courses_users_and_enrollments()
    {
        await using var db = _database.CreateContext();
        await CreateService(db).EnrollAsync(_published.Id, "student");

        var stats = await new SiteStatsService(db, new FixedTimeProvider()).GetAsync();

        Assert.Equal(1, stats.PublishedCourses);
        Assert.Equal(1, stats.Members);
        Assert.Equal(1, stats.Enrollments);
        Assert.Equal(0, stats.Files);
    }
}

public sealed class ContactTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static ContactInput ValidInput() => new()
    {
        Name = "Ada Lovelace",
        Email = "ada@example.com",
        Topic = ContactTopic.General,
        Subject = "Hello there",
        Message = "Just saying hi to the school.",
    };

    [Fact]
    public void A_complete_message_is_valid() => Assert.Empty(Validate(ValidInput()));

    [Fact]
    public void Required_fields_are_reported()
    {
        var errors = Validate(new ContactInput());

        var fields = errors.SelectMany(e => e.MemberNames).ToHashSet();
        Assert.Superset(new HashSet<string> { "Name", "Email", "Topic", "Subject", "Message" }, fields);
        Assert.Contains(errors, e => e.ErrorMessage == "Please tell us your name.");
    }

    [Fact]
    public void Email_must_look_like_an_email()
    {
        var input = ValidInput();
        input.Email = "not-an-email";

        Assert.Contains(Validate(input), e => e.MemberNames.Contains("Email"));
    }

    [Fact]
    public void Technical_questions_need_a_longer_message()
    {
        var input = ValidInput();
        input.Topic = ContactTopic.Technical;
        input.Message = "It is broken.";

        var error = Assert.Single(Validate(input));
        Assert.Equal(["Message"], error.MemberNames);
        Assert.Contains("at least 30 characters", error.ErrorMessage);
    }

    [Fact]
    public async Task Submit_stores_a_trimmed_message()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        await using var db = database.CreateContext();
        var service = new ContactService(db, new FixedTimeProvider(), NullLogger<ContactService>.Instance);
        var input = ValidInput();
        input.Name = "  Ada  ";

        await service.SubmitAsync(input);
        var stored = Assert.Single(await service.ListRecentAsync(10));

        Assert.Equal("Ada", stored.Name);
        Assert.Equal(ContactTopic.General, stored.Topic);
        Assert.Equal(FixedTimeProvider.DefaultNow.UtcDateTime, stored.CreatedAtUtc);
    }
}
