using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RazorSchool.Web.Models;

namespace RazorSchool.Web.Data;

/// <summary>
/// The EF Core unit of work. It derives from <see cref="IdentityDbContext{TUser}"/>
/// so the Identity tables (AspNetUsers, AspNetRoles, ...) live in the same SQLite file.
/// Registered as a <b>scoped</b> service: one instance per HTTP request.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Course> Courses => Set<Course>();

    public DbSet<Enrollment> Enrollments => Set<Enrollment>();

    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();

    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity configures its own tables first.
        base.OnModelCreating(builder);

        // Then every IEntityTypeConfiguration<T> in this assembly (see Data/Configurations).
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
