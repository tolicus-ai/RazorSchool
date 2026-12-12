using RazorSchool.TestSupport;

namespace RazorSchool.E2E.Infrastructure;

/// <summary>
/// Base class for browser tests. Each test gets a fresh browser context (no cookies from other tests)
/// and a page whose relative URLs resolve against the running app. JavaScript errors are collected
/// so tests can assert that a page ran cleanly.
/// </summary>
[Collection(AppCollection.Name)]
public abstract class BrowserTest(AppFixture app) : IAsyncLifetime
{
    private IBrowserContext? _context;

    protected AppFixture App { get; } = app;

    protected IPage Page { get; private set; } = null!;

    protected List<string> JavaScriptErrors { get; } = [];

    public async ValueTask InitializeAsync()
    {
        _context = await App.Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = App.BaseUrl });
        _context.SetDefaultTimeout(15_000);

        Page = await _context.NewPageAsync();
        Page.Console += (_, message) =>
        {
            if (message.Type == "error")
            {
                JavaScriptErrors.Add(message.Text);
            }
        };
        Page.PageError += (_, error) => JavaScriptErrors.Add(error);
    }

    public async ValueTask DisposeAsync()
    {
        if (_context is not null)
        {
            await _context.CloseAsync();
        }

        GC.SuppressFinalize(this);
    }

    protected async Task SignInAsync(TestAccount account)
    {
        await Page.GotoAsync("/Account/Login");
        await FillSignInFormAsync(account);
        await Expect(Page.GetByTestId("nav-user")).ToContainTextAsync(account.DisplayName);
    }

    protected async Task FillSignInFormAsync(TestAccount account)
    {
        await Page.GetByLabel("E-mail").FillAsync(account.Email);
        await Page.GetByLabel("Password", new() { Exact = true }).FillAsync(account.Password);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Sign in", Exact = true }).ClickAsync();
    }

    /// <summary>Registers a brand-new member through the UI, so the test does not share data with others.</summary>
    protected async Task<TestAccount> RegisterNewMemberAsync(string displayName = "E2E Student")
    {
        var account = TestAccounts.NewMember(displayName);
        await Page.GotoAsync("/Account/Register");
        await Page.GetByLabel("Display name").FillAsync(account.DisplayName);
        await Page.GetByLabel("E-mail").FillAsync(account.Email);
        await Page.GetByLabel("Password", new() { Exact = true }).FillAsync(account.Password);
        await Page.GetByLabel("Confirm password").FillAsync(account.Password);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Register" }).ClickAsync();
        await Expect(Page.GetByTestId("members-welcome")).ToHaveTextAsync($"Welcome, {account.DisplayName}!");
        return account;
    }
}
