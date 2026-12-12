using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RazorSchool.Web.Data;

namespace RazorSchool.Web.Pages.Basics;

/// <summary>
/// Shows a few facts about the running application. Everything comes in through the constructor:
/// the page model asks for what it needs and the DI container provides it.
/// </summary>
public sealed class StartupModel(IWebHostEnvironment environment, IConfiguration configuration, AppDbContext db) : PageModel
{
    public string EnvironmentName { get; private set; } = string.Empty;

    public string ApplicationName { get; private set; } = string.Empty;

    public string DatabaseFile { get; private set; } = string.Empty;

    public IReadOnlyList<string> AppliedMigrations { get; private set; } = [];

    public IReadOnlyList<string> ConfigurationSources { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        EnvironmentName = environment.EnvironmentName;
        ApplicationName = environment.ApplicationName;

        // Only the file name: never print full connection strings, they can contain passwords.
        DatabaseFile = Path.GetFileName(new SqliteConnectionStringBuilder(db.Database.GetConnectionString()).DataSource);
        AppliedMigrations = (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).ToList();

        ConfigurationSources = configuration is IConfigurationRoot root
            ? root.Providers.Select(DescribeProvider).ToList()
            : [];
    }

    private static string DescribeProvider(IConfigurationProvider provider) => provider switch
    {
        Microsoft.Extensions.Configuration.Json.JsonConfigurationProvider json => $"JSON file: {json.Source.Path}",
        _ => provider.GetType().Name.Replace("ConfigurationProvider", string.Empty, StringComparison.Ordinal),
    };
}
