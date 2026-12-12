using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using RazorSchool.Web.Data;
using RazorSchool.Web.Diagnostics;
using RazorSchool.Web.Lessons;
using RazorSchool.Web.Models;
using RazorSchool.Web.Security;
using RazorSchool.Web.Services.Contact;
using RazorSchool.Web.Services.Courses;
using RazorSchool.Web.Services.Enrollments;
using RazorSchool.Web.Services.Files;
using RazorSchool.Web.Services.Greetings;
using RazorSchool.Web.Services.Lifetimes;
using RazorSchool.Web.Services.Stats;

namespace RazorSchool.Web.Infrastructure;

/// <summary>
/// The composition root, split into small, named steps so Program.cs reads like a table of contents.
/// Each method registers one concern in the dependency injection container.
/// </summary>
public static class ServiceRegistration
{
    /// <summary>Razor Pages plus the authorization conventions that protect whole folders.</summary>
    public static IServiceCollection AddRazorSchoolPages(this IServiceCollection services)
    {
        services.AddRazorPages(options =>
        {
            // Every page under /Pages/Members requires a signed-in user ...
            options.Conventions.AuthorizeFolder("/Members", Policies.Members);
            // ... and every page under /Pages/Admin requires the Admin role.
            options.Conventions.AuthorizeFolder("/Admin", Policies.AdminOnly);
        });

        return services;
    }

    /// <summary>EF Core with SQLite. The DbContext is registered as a scoped service.</summary>
    public static WebApplicationBuilder AddRazorSchoolData(this WebApplicationBuilder builder)
    {
        var connectionString = ResolveSqlitePath(
            builder.Configuration.GetConnectionString("Default") ?? "Data Source=App_Data/razorschool.db",
            builder.Environment.ContentRootPath);

        builder.Services.AddDbContext<AppDbContext>(options =>
        {
            options.UseSqlite(connectionString);
            if (builder.Environment.IsDevelopment())
            {
                options.EnableSensitiveDataLogging();
            }
        });

        builder.Services.AddScoped<DbInitializer>();
        builder.Services.Configure<SeedOptions>(builder.Configuration.GetSection(SeedOptions.SectionName));

        return builder;
    }

    /// <summary>ASP.NET Core Identity (users, roles, cookies) and the authorization policies.</summary>
    public static IServiceCollection AddRazorSchoolSecurity(this IServiceCollection services)
    {
        services
            .AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders()
            // Replace Identity's default claims factory with ours (adds display name claims).
            .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "RazorSchool.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.LoginPath = "/Account/Login";
            options.LogoutPath = "/Account/Logout";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;
        });

        services.AddAuthorizationBuilder()
            .AddPolicy(Policies.Members, policy => policy.RequireAuthenticatedUser())
            .AddPolicy(Policies.AdminOnly, policy => policy.RequireRole(Roles.Admin))
            .AddPolicy(Policies.FileOwner, policy => policy.AddRequirements(new FileOwnerRequirement()));

        services.AddSingleton<IAuthorizationHandler, FileOwnerAuthorizationHandler>();

        return services;
    }

    /// <summary>The application's own services, each with a deliberately chosen lifetime.</summary>
    public static IServiceCollection AddRazorSchoolServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Scoped: they use the scoped DbContext, so they live for one request too.
        services.AddScoped<ICourseService, CourseService>();
        services.AddScoped<IEnrollmentService, EnrollmentService>();
        services.AddScoped<IContactService, ContactService>();
        services.AddScoped<IFileService, FileService>();
        services.AddScoped<ISiteStatsService, SiteStatsService>();
        services.AddScoped<ReportGenerator>();

        // Options pattern: a typed view of a configuration section.
        services.AddOptions<FileUploadOptions>()
            .Bind(configuration.GetSection(FileUploadOptions.SectionName))
            .Validate(o => o.MaxFileSizeBytes > 0, "FileUploads:MaxFileSizeBytes must be positive.")
            .Validate(o => o.AllowedExtensions.Length > 0, "FileUploads:AllowedExtensions must list at least one extension.")
            .ValidateOnStart();

        // Singletons: stateless or thread-safe, shared by everyone.
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ISourceCodeProvider, EmbeddedSourceCodeProvider>();

        // The lifetime demo (Dependency injection lesson).
        services.AddTransient<ITransientOperation, Operation>();
        services.AddScoped<IScopedOperation, Operation>();
        services.AddSingleton<ISingletonOperation, Operation>();
        services.AddScoped<OperationReporter>();

        // Keyed services: two implementations of one interface.
        services.AddKeyedSingleton<IGreeter, FormalGreeter>(GreeterKeys.Formal);
        services.AddKeyedSingleton<IGreeter, CasualGreeter>(GreeterKeys.Casual);

        return services;
    }

    /// <summary>
    /// Logging and tracing. OpenTelemetry collects spans from ASP.NET Core and from our own
    /// ActivitySource; an in-memory processor and logger feed the Diagnostics page.
    /// Set OTEL_EXPORTER_OTLP_ENDPOINT (e.g. http://localhost:4317) to also export everything
    /// to an OpenTelemetry backend such as the .NET Aspire dashboard or Jaeger.
    /// </summary>
    public static WebApplicationBuilder AddRazorSchoolTelemetry(this WebApplicationBuilder builder)
    {
        builder.Services.AddSingleton<TraceRecorder>();
        builder.Services.AddSingleton<InMemoryLogStore>();
        builder.Logging.Services.AddSingleton<ILoggerProvider, InMemoryLoggerProvider>();

        var openTelemetry = builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(Telemetry.ServiceName))
            .WithTracing(tracing =>
            {
                tracing
                    .AddSource(Telemetry.ServiceName)
                    .AddAspNetCoreInstrumentation(options =>
                        options.Filter = context => !IsStaticAsset(context.Request.Path))
                    .AddProcessor<RecordingProcessor>();

                if (builder.Configuration.GetValue<bool>("Telemetry:ConsoleExporter"))
                {
                    tracing.AddConsoleExporter();
                }
            })
            .WithMetrics(metrics => metrics.AddAspNetCoreInstrumentation())
            .WithLogging();

        builder.Services.Configure<OpenTelemetryLoggerOptions>(options =>
        {
            options.IncludeFormattedMessage = true;
            options.IncludeScopes = true;
        });

        if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            openTelemetry.UseOtlpExporter();
        }

        return builder;
    }

    private static bool IsStaticAsset(PathString path) =>
        path.StartsWithSegments("/lib") ||
        path.StartsWithSegments("/css") ||
        path.StartsWithSegments("/js") ||
        Path.HasExtension(path.Value);

    /// <summary>Makes a relative SQLite file path relative to the content root, not the working directory.</summary>
    private static string ResolveSqlitePath(string connectionString, string contentRoot)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString);
        if (builder.DataSource is not (":memory:" or "") && !Path.IsPathRooted(builder.DataSource))
        {
            builder.DataSource = Path.Combine(contentRoot, builder.DataSource);
        }

        if (Path.GetDirectoryName(builder.DataSource) is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
        }

        return builder.ToString();
    }
}
