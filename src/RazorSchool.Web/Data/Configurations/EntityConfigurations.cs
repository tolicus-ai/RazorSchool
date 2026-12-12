using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RazorSchool.Web.Models;

namespace RazorSchool.Web.Data.Configurations;

// Fluent configuration keeps the entity classes free of persistence details.
// Each class configures exactly one entity.

internal sealed class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> course)
    {
        course.Property(c => c.Title).HasMaxLength(Limits.CourseTitle);
        course.Property(c => c.Summary).HasMaxLength(Limits.CourseSummary);
        course.Property(c => c.Description).HasMaxLength(Limits.CourseDescription);

        // Store the enum as readable text instead of a number.
        course.Property(c => c.Level).HasConversion<string>().HasMaxLength(20);

        course.HasIndex(c => c.Title).IsUnique();
        course.HasIndex(c => c.IsPublished);
    }
}

internal sealed class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> enrollment)
    {
        // A user can join a course only once: the database enforces it.
        enrollment.HasIndex(e => new { e.CourseId, e.UserId }).IsUnique();

        enrollment.HasOne(e => e.Course)
            .WithMany(c => c.Enrollments)
            .HasForeignKey(e => e.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        enrollment.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class StoredFileConfiguration : IEntityTypeConfiguration<StoredFile>
{
    public void Configure(EntityTypeBuilder<StoredFile> file)
    {
        file.Property(f => f.OriginalName).HasMaxLength(Limits.FileName);
        file.Property(f => f.StoredName).HasMaxLength(Limits.FileName);
        file.Property(f => f.ContentType).HasMaxLength(100);
        file.Property(f => f.Description).HasMaxLength(Limits.FileDescription);

        file.HasIndex(f => f.StoredName).IsUnique();

        file.HasOne(f => f.Owner)
            .WithMany()
            .HasForeignKey(f => f.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ContactMessageConfiguration : IEntityTypeConfiguration<ContactMessage>
{
    public void Configure(EntityTypeBuilder<ContactMessage> message)
    {
        message.Property(m => m.Name).HasMaxLength(Limits.PersonName);
        message.Property(m => m.Email).HasMaxLength(Limits.Email);
        message.Property(m => m.Subject).HasMaxLength(Limits.Subject);
        message.Property(m => m.Body).HasMaxLength(Limits.MessageBody);
        message.Property(m => m.Topic).HasConversion<string>().HasMaxLength(20);
        message.HasIndex(m => m.CreatedAtUtc);
    }
}

internal sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> user)
    {
        user.Property(u => u.DisplayName).HasMaxLength(Limits.PersonName);
    }
}
