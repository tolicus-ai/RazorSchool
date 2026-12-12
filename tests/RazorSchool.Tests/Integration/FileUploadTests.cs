using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using RazorSchool.Tests.Infrastructure;
using RazorSchool.Tests.Unit;
using RazorSchool.TestSupport;
using RazorSchool.Web.Models;

namespace RazorSchool.Tests.Integration;

public sealed class FileUploadTests(RazorSchoolFactory factory) : IClassFixture<RazorSchoolFactory>
{
    private const string FilesPage = "/Members/Files";

    private static Task<HttpResponseMessage> UploadAsync(HttpClient client, string fileName, byte[] content, string contentType = "application/octet-stream") =>
        client.PostMultipartAsync(FilesPage, $"{FilesPage}?handler=Upload", form =>
        {
            var file = new ByteArrayContent(content);
            file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            form.Add(file, "Upload.File", fileName);
            form.Add(new StringContent("uploaded by a test"), "Upload.Description");
        });

    private Task<StoredFile> FindAsync(string originalName) =>
        factory.WithDbAsync(db => db.StoredFiles.AsNoTracking().SingleAsync(f => f.OriginalName == originalName));

    private static string UniqueName(string extension) => $"file-{Guid.NewGuid():N}{extension}";

    [Fact]
    public async Task A_member_uploads_lists_and_downloads_a_file()
    {
        var member = await factory.CreateSignedInClientAsync(TestAccounts.Member);
        var name = UniqueName(".png");

        var upload = await UploadAsync(member, name, SampleFiles.Png, "image/png");
        var list = await member.FollowRedirectAsync(upload);
        var stored = await FindAsync(name);
        var download = await member.GetAsync($"{FilesPage}?handler=Download&id={stored.Id}");
        var preview = await member.GetAsync($"{FilesPage}?handler=Preview&id={stored.Id}");

        Assert.Contains(name, list);
        Assert.Equal(SampleFiles.Png, await download.Content.ReadAsByteArrayAsync());
        Assert.Equal("attachment", download.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal(name, download.Content.Headers.ContentDisposition.FileNameStar ?? download.Content.Headers.ContentDisposition.FileName);
        Assert.Equal("nosniff", download.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Null(preview.Content.Headers.ContentDisposition); // inline
        Assert.Equal("image/png", preview.Content.Headers.ContentType!.MediaType);

        // Stored outside wwwroot under a generated name.
        Assert.True(File.Exists(Path.Combine(factory.UploadsPath, stored.StoredName)));
        Assert.NotEqual(name, stored.StoredName);
    }

    [Theory]
    [InlineData("setup.exe", "not allowed")]
    [InlineData("photo.png", "does not match its extension")] // text pretending to be an image
    public async Task Dangerous_files_are_rejected(string fileName, string expectedError)
    {
        var member = await factory.CreateSignedInClientAsync(TestAccounts.Member);

        var response = await UploadAsync(member, fileName, SampleFiles.Text);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(expectedError, html);
    }

    [Fact]
    public async Task Files_over_the_limit_are_rejected_with_a_message()
    {
        var member = await factory.CreateSignedInClientAsync(TestAccounts.Member);
        var tooLarge = new byte[(2 * 1024 * 1024) + 1];

        var html = await (await UploadAsync(member, "big.txt", tooLarge)).Content.ReadAsStringAsync();

        Assert.Contains("The file is too large. The limit is 2 MB.", html);
    }

    [Fact]
    public async Task Missing_file_is_a_validation_error()
    {
        var member = await factory.CreateSignedInClientAsync(TestAccounts.Member);

        var response = await member.PostMultipartAsync(FilesPage, $"{FilesPage}?handler=Upload", form => form.Add(new StringContent("no file"), "Upload.Description"));

        Assert.Contains("Choose a file to upload.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Only_the_owner_or_an_admin_may_download_or_delete()
    {
        var owner = await factory.CreateSignedInClientAsync(TestAccounts.Member);
        var other = await factory.CreateSignedInClientAsync(TestAccounts.OtherMember);
        var admin = await factory.CreateSignedInClientAsync(TestAccounts.Admin);
        var name = UniqueName(".txt");
        await UploadAsync(owner, name, SampleFiles.Text, "text/plain");
        var file = await FindAsync(name);

        var otherDownload = await other.GetAsync($"{FilesPage}?handler=Download&id={file.Id}");
        var otherDelete = await other.PostFormAsync(FilesPage, new Dictionary<string, string>(), $"{FilesPage}?handler=Delete&id={file.Id}");
        var adminDownload = await admin.GetAsync($"{FilesPage}?handler=Download&id={file.Id}");
        var otherList = await other.GetStringAsync(FilesPage);

        Assert.StartsWith("/Account/AccessDenied", otherDownload.RedirectPath());
        Assert.StartsWith("/Account/AccessDenied", otherDelete.RedirectPath());
        Assert.Equal(HttpStatusCode.OK, adminDownload.StatusCode);
        Assert.DoesNotContain(name, otherList);

        var ownerDelete = await owner.PostFormAsync(FilesPage, new Dictionary<string, string>(), $"{FilesPage}?handler=Delete&id={file.Id}");
        Assert.Equal(HttpStatusCode.Redirect, ownerDelete.StatusCode);
        Assert.False(await factory.WithDbAsync(db => db.StoredFiles.AnyAsync(f => f.Id == file.Id)));
        Assert.False(File.Exists(Path.Combine(factory.UploadsPath, file.StoredName)));
    }

    [Fact]
    public async Task Admins_can_list_everybodys_files()
    {
        var owner = await factory.CreateSignedInClientAsync(TestAccounts.OtherMember);
        var name = UniqueName(".pdf");
        await UploadAsync(owner, name, SampleFiles.Pdf, "application/pdf");
        var admin = await factory.CreateSignedInClientAsync(TestAccounts.Admin);

        var mine = await admin.GetStringAsync(FilesPage);
        var all = await admin.GetStringAsync($"{FilesPage}?all=true");

        Assert.DoesNotContain(name, mine);
        Assert.Contains(name, all);
        Assert.Contains($"owner: {TestAccounts.OtherMember.DisplayName}", all);
    }

    [Fact]
    public async Task The_page_shows_the_configured_limits_once()
    {
        var member = await factory.CreateSignedInClientAsync(TestAccounts.Member);

        var html = await member.GetStringAsync(FilesPage);

        Assert.Contains("Up to 2 MB;", html);
        Assert.Equal(1, html.CountOccurrences("allowed: .png, .jpg, .jpeg, .gif, .pdf, .txt."));
        Assert.Contains("accept=\".png,.jpg,.jpeg,.gif,.pdf,.txt\"", html);
    }

    [Fact]
    public async Task Unknown_files_are_404()
    {
        var member = await factory.CreateSignedInClientAsync(TestAccounts.Member);

        Assert.Equal(HttpStatusCode.NotFound, (await member.GetAsync($"{FilesPage}?handler=Download&id=424242")).StatusCode);
    }
}
