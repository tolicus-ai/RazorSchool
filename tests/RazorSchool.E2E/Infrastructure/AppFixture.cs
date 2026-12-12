using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using RazorSchool.TestSupport;

namespace RazorSchool.E2E.Infrastructure;

/// <summary>
/// Shared by all browser tests: the application running on a real Kestrel port, plus one Chromium instance.
/// Starting both once per test run keeps the suite fast; every test still gets its own browser context
/// (its own cookies), see <see cref="BrowserTest"/>.
/// </summary>
public sealed class AppFixture : IAsyncLifetime
{
    private RazorSchoolFactory? _factory;
    private IPlaywright? _playwright;

    public IBrowser Browser { get; private set; } = null!;

    public string BaseUrl { get; private set; } = string.Empty;

    public RazorSchoolFactory Factory => _factory ?? throw new InvalidOperationException("Not started.");

    public async ValueTask InitializeAsync()
    {
        // .NET 10: WebApplicationFactory can host the app on Kestrel instead of the in-memory TestServer,
        // so a real browser can connect. Port 0 means "any free port".
        _factory = new RazorSchoolFactory();
        _factory.UseKestrel(0);
        _factory.StartServer();

        var addresses = _factory.Services.GetRequiredService<IServer>().Features.GetRequiredFeature<IServerAddressesFeature>();
        BaseUrl = addresses.Addresses.First().Replace("[::]", "localhost", StringComparison.Ordinal);

        // Downloads Chromium the first time; does nothing when it is already installed.
        var exitCode = Microsoft.Playwright.Program.Main(["install", "chromium"]);
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"Installing the Playwright browser failed with exit code {exitCode}.");
        }

        _playwright = await Playwright.CreateAsync();
        Browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            // Set HEADED=1 to watch the tests, SLOWMO=500 to slow them down.
            Headless = Environment.GetEnvironmentVariable("HEADED") != "1",
            SlowMo = float.TryParse(Environment.GetEnvironmentVariable("SLOWMO"), out var slowMo) ? slowMo : null,
        });
    }

    public async ValueTask DisposeAsync()
    {
        if (Browser is not null)
        {
            await Browser.DisposeAsync();
        }

        _playwright?.Dispose();

        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }
    }
}

[CollectionDefinition(Name)]
public sealed class AppCollection : ICollectionFixture<AppFixture>
{
    public const string Name = "Running app";
}
