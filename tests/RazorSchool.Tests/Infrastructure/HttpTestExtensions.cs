using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using RazorSchool.TestSupport;

namespace RazorSchool.Tests.Infrastructure;

/// <summary>
/// Helpers that make an HttpClient behave like a browser submitting forms:
/// load the page, read the anti-forgery token from the hidden field, post it back.
/// </summary>
public static partial class HttpTestExtensions
{
    private static readonly Uri BaseUri = new("http://localhost");

    /// <summary>A client that does not follow redirects, so tests can assert on them. Cookies are kept.</summary>
    public static HttpClient CreateNonRedirectingClient(this WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    public static async Task<HttpClient> CreateSignedInClientAsync(this WebApplicationFactory<Program> factory, TestAccount account)
    {
        var client = factory.CreateNonRedirectingClient();
        var response = await client.SignInAsync(account);
        if (response.StatusCode != HttpStatusCode.Redirect)
        {
            throw new InvalidOperationException($"Signing in as {account.Email} failed with {(int)response.StatusCode}.");
        }

        return client;
    }

    public static Task<HttpResponseMessage> SignInAsync(this HttpClient client, TestAccount account, string? returnUrl = null)
    {
        var url = returnUrl is null ? "/Account/Login" : $"/Account/Login?ReturnUrl={Uri.EscapeDataString(returnUrl)}";
        return client.PostFormAsync(url, new Dictionary<string, string>
        {
            ["Input.Email"] = account.Email,
            ["Input.Password"] = account.Password,
        });
    }

    /// <summary>GETs <paramref name="pageUrl"/> for a fresh anti-forgery token, then posts the fields to it (or to <paramref name="actionUrl"/>).</summary>
    public static async Task<HttpResponseMessage> PostFormAsync(
        this HttpClient client,
        string pageUrl,
        IReadOnlyDictionary<string, string> fields,
        string? actionUrl = null)
    {
        var token = await client.GetAntiforgeryTokenAsync(pageUrl);
        var content = new FormUrlEncodedContent(fields.Append(new("__RequestVerificationToken", token)));
        return await client.PostAsync(actionUrl ?? pageUrl, content);
    }

    /// <summary>Like <see cref="PostFormAsync"/> but multipart, for file uploads.</summary>
    public static async Task<HttpResponseMessage> PostMultipartAsync(
        this HttpClient client,
        string pageUrl,
        string actionUrl,
        Action<MultipartFormDataContent> addFields)
    {
        var token = await client.GetAntiforgeryTokenAsync(pageUrl);
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(token), "__RequestVerificationToken");
        addFields(content);
        return await client.PostAsync(actionUrl, content);
    }

    public static async Task<string> GetAntiforgeryTokenAsync(this HttpClient client, string pageUrl)
    {
        var html = await client.GetStringAsync(pageUrl);
        return ExtractAntiforgeryToken(html);
    }

    public static string ExtractAntiforgeryToken(string html)
    {
        var match = AntiforgeryFieldRegex().Match(html);
        return match.Success
            ? WebUtility.HtmlDecode(match.Groups["token"].Value)
            : throw new InvalidOperationException("No anti-forgery token found in the page.");
    }

    /// <summary>The redirect target as a path, whether the Location header is absolute or relative.</summary>
    public static string RedirectPath(this HttpResponseMessage response) =>
        new Uri(BaseUri, response.Headers.Location ?? throw new InvalidOperationException("Not a redirect.")).PathAndQuery;

    /// <summary>Follows one redirect with GET and returns the page HTML.</summary>
    public static async Task<string> FollowRedirectAsync(this HttpClient client, HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return await client.GetStringAsync(response.RedirectPath());
    }

    public static int CountOccurrences(this string html, string text) =>
        Regex.Matches(html, Regex.Escape(text)).Count;

    [GeneratedRegex("""name="__RequestVerificationToken" type="hidden" value="(?<token>[^"]+)""")]
    private static partial Regex AntiforgeryFieldRegex();
}
