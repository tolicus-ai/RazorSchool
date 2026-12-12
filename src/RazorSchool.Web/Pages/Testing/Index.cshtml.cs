using Microsoft.AspNetCore.Mvc.RazorPages;

namespace RazorSchool.Web.Pages.Testing;

/// <summary>
/// The tests live outside this project (tests/RazorSchool.Tests and tests/RazorSchool.E2E),
/// so this page shows short excerpts of the key techniques instead of whole files.
/// </summary>
public sealed class IndexModel : PageModel
{
    public void OnGet()
    {
    }

    public static class Snippets
    {
        public const string UnitTest = """
            public sealed class CourseServiceTests : IAsyncLifetime
            {
                private SqliteTestDatabase _database = null!; // in-memory SQLite, real SQL, real migrations

                public async ValueTask InitializeAsync()
                {
                    _database = await SqliteTestDatabase.CreateAsync();
                    await _database.AddCourseAsync("100% Coverage");
                    // ...
                }

                [Theory]
                [InlineData("razor", 2)]
                [InlineData("100%", 1)] // % is escaped, so it is matched literally
                public async Task Search_filters_on_title_and_summary(string term, int expected)
                {
                    await using var db = _database.CreateContext();
                    var service = new CourseService(db, new FixedTimeProvider(), NullLogger<CourseService>.Instance);

                    var result = await service.SearchAsync(new CourseQuery { Search = term });

                    Assert.Equal(expected, result.TotalCount);
                }
            }
            """;

        public const string Factory = """
            public class RazorSchoolFactory : WebApplicationFactory<Program>
            {
                protected override void ConfigureWebHost(IWebHostBuilder builder)
                {
                    builder.UseEnvironment("Testing");
                    builder.UseSetting("ConnectionStrings:Default", $"Data Source={DatabasePath};Pooling=False");
                    builder.UseSetting("FileUploads:StoragePath", UploadsPath);
                    builder.UseSetting("Seed:Accounts:0:Email", TestAccounts.Admin.Email);
                    // ... more accounts

                    // Replace a service after Program.cs registered it:
                    builder.ConfigureTestServices(services =>
                        services.AddDataProtection().UseEphemeralDataProtectionProvider());
                }
            }
            """;

        public const string IntegrationTest = """
            [Theory]
            [MemberData(nameof(MemberPages))]
            public async Task Anonymous_visitors_are_sent_to_the_sign_in_page(string page)
            {
                var response = await factory.CreateNonRedirectingClient().GetAsync(page);

                Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
                Assert.Equal($"/Account/Login?ReturnUrl={Uri.EscapeDataString(page)}", response.RedirectPath());
            }

            [Fact]
            public async Task Valid_message_is_saved_and_followed_by_a_redirect()
            {
                var client = factory.CreateNonRedirectingClient();

                // PostFormAsync GETs the page first to read the anti-forgery token, then posts the fields with it.
                var response = await client.PostFormAsync("/Forms/Contact", ValidForm(subject));
                var page = await client.FollowRedirectAsync(response);

                Assert.Contains("Thank you, Ada! Your message has been sent.", page);
                Assert.True(await factory.WithDbAsync(db => db.ContactMessages.AnyAsync(m => m.Subject == subject)));
            }
            """;

        public const string Playwright = """
            [Fact]
            public async Task A_member_uploads_downloads_and_deletes_a_file()
            {
                await RegisterNewMemberAsync();
                await Page.GotoAsync("/Members/Files");

                await Page.GetByLabel("File", new() { Exact = true }).SetInputFilesAsync(new FilePayload
                {
                    Name = "notes.txt", MimeType = "text/plain", Buffer = Encoding.UTF8.GetBytes("Remember to study Razor."),
                });
                await Page.GetByRole(AriaRole.Button, new() { Name = "Upload" }).ClickAsync();
                await Expect(Page.GetByTestId("file-list")).ToContainTextAsync("notes.txt");

                var download = await Page.RunAndWaitForDownloadAsync(() => Page.GetByTestId("file-link").ClickAsync());
                Assert.Equal("notes.txt", download.SuggestedFilename);
            }
            """;

        public const string Kestrel = """
            // .NET 10: WebApplicationFactory can host the app on a real port,
            // which a real browser (Playwright) can connect to.
            _factory = new RazorSchoolFactory();
            _factory.UseKestrel(0);   // 0 = any free port
            _factory.StartServer();

            var addresses = _factory.Services.GetRequiredService<IServer>().Features.GetRequiredFeature<IServerAddressesFeature>();
            BaseUrl = addresses.Addresses.First();
            """;
    }
}
