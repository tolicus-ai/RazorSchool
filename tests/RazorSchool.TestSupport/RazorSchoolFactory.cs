using System.Globalization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using RazorSchool.Web.Data;

namespace RazorSchool.TestSupport;

/// <summary>
/// Starts the real application (Program.cs) for tests, with its own throw-away SQLite file
/// and upload folder in the temp directory, and with known test accounts.
/// Every instance is fully isolated from the others and from the developer database.
/// </summary>
public class RazorSchoolFactory : WebApplicationFactory<Program>
{
    public const string EnvironmentName = "Testing";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "razorschool-tests", Guid.NewGuid().ToString("N"));

    public string UploadsPath => Path.Combine(_root, "uploads");

    public string DatabasePath => Path.Combine(_root, "razorschool.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Directory.CreateDirectory(_root);

        // UseSetting values are passed to Program.cs like command-line arguments,
        // so they override appsettings.json and are visible while services are registered.
        builder.UseEnvironment(EnvironmentName);

        builder.UseSetting("ConnectionStrings:Default", $"Data Source={DatabasePath};Pooling=False");
        builder.UseSetting("FileUploads:StoragePath", UploadsPath);
        builder.UseSetting("Seed:SampleCourses", "true");
        builder.UseSetting("Seed:ShowDemoAccounts", "false");
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        builder.UseSetting("Logging:LogLevel:Microsoft.AspNetCore.HttpsPolicy", "Error"); // no https port in tests
        builder.UseSetting("Logging:LogLevel:Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware", "None"); // thrown on purpose

        for (var i = 0; i < TestAccounts.All.Count; i++)
        {
            var account = TestAccounts.All[i];
            var prefix = $"Seed:Accounts:{i.ToString(CultureInfo.InvariantCulture)}";
            builder.UseSetting($"{prefix}:Email", account.Email);
            builder.UseSetting($"{prefix}:Password", account.Password);
            builder.UseSetting($"{prefix}:DisplayName", account.DisplayName);
            builder.UseSetting($"{prefix}:Role", account.Role);
        }

        // Runs after Program.cs registered its services, so it can replace them.
        // In-memory data protection keys keep parallel test hosts from sharing the user's key ring.
        builder.ConfigureTestServices(services =>
            services.AddDataProtection().UseEphemeralDataProtectionProvider());
    }

    /// <summary>Runs code against the application's database, in its own DI scope.</summary>
    public async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await action(db);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        GC.SuppressFinalize(this);

        SqliteConnection.ClearAllPools();
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // A file may still be locked on Windows; the temp folder is cleaned up eventually anyway.
        }
    }
}
