using System.Text;
using RazorSchool.E2E.Infrastructure;

namespace RazorSchool.E2E;

public sealed class FileUploadTests(AppFixture app) : BrowserTest(app)
{
    /// <summary>A real 1x1 pixel PNG, so the browser can actually display the thumbnail.</summary>
    private static readonly byte[] OnePixelPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=");

    private async Task UploadAsync(string name, string mimeType, byte[] content)
    {
        await Page.GetByLabel("File", new() { Exact = true }).SetInputFilesAsync(new FilePayload { Name = name, MimeType = mimeType, Buffer = content });
        await Page.GetByRole(AriaRole.Button, new() { Name = "Upload" }).ClickAsync();
    }

    [Fact]
    public async Task A_member_uploads_downloads_and_deletes_a_file()
    {
        await RegisterNewMemberAsync();
        await Page.GotoAsync("/Members/Files");
        await Expect(Page.GetByTestId("no-files")).ToBeVisibleAsync();

        await UploadAsync("notes.txt", "text/plain", Encoding.UTF8.GetBytes("Remember to study Razor."));

        await Expect(Page.GetByTestId("status-message")).ToContainTextAsync("Uploaded 'notes.txt'.");
        await Expect(Page.GetByTestId("file-list")).ToContainTextAsync("notes.txt");

        var download = await Page.RunAndWaitForDownloadAsync(() => Page.GetByTestId("file-link").ClickAsync());
        Assert.Equal("notes.txt", download.SuggestedFilename);
        Assert.Equal("Remember to study Razor.", await File.ReadAllTextAsync((await download.PathAsync())!));

        await Page.GetByRole(AriaRole.Button, new() { Name = "Delete notes.txt" }).ClickAsync();
        await Expect(Page.GetByTestId("status-message")).ToContainTextAsync("Deleted 'notes.txt'.");
        await Expect(Page.GetByTestId("no-files")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Images_get_a_protected_thumbnail()
    {
        await RegisterNewMemberAsync();
        await Page.GotoAsync("/Members/Files");

        await UploadAsync("pixel.png", "image/png", OnePixelPng);

        var thumbnail = Page.GetByTestId("file-list").Locator("img");
        await Expect(thumbnail).ToHaveAttributeAsync("src", new System.Text.RegularExpressions.Regex("handler=Preview"));
        await Expect(thumbnail).ToHaveJSPropertyAsync("naturalWidth", 1); // the image really loaded
    }

    [Fact]
    public async Task Dangerous_files_are_refused()
    {
        await RegisterNewMemberAsync();
        await Page.GotoAsync("/Members/Files");

        await UploadAsync("setup.exe", "application/octet-stream", [0x4D, 0x5A, 0x90, 0x00]);
        await Expect(Page.GetByTestId("upload-error")).ToContainTextAsync("not allowed");

        await UploadAsync("holiday.png", "image/png", Encoding.UTF8.GetBytes("not really a picture"));
        await Expect(Page.GetByTestId("upload-error")).ToContainTextAsync("does not match its extension");

        await Expect(Page.GetByTestId("no-files")).ToBeVisibleAsync();
    }
}
