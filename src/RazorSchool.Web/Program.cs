using RazorSchool.Web.Data;
using RazorSchool.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// 1. Services: everything the app needs is registered in the DI container.
//    The order of registrations does not matter.
// ---------------------------------------------------------------------------
builder.Services.AddRazorSchoolPages();
builder.Services.AddRazorSchoolSecurity();
builder.Services.AddRazorSchoolServices(builder.Configuration);
builder.AddRazorSchoolData();
builder.AddRazorSchoolTelemetry();

// Serve wwwroot (including the LibMan libraries) from the build output in every environment,
// so "dotnet run --environment Production" works too. A published app ignores this.
builder.WebHost.UseStaticWebAssets();

var app = builder.Build();

// ---------------------------------------------------------------------------
// 2. Middleware: every request flows through these steps, top to bottom.
//    Here the order DOES matter.
// ---------------------------------------------------------------------------
if (!app.Environment.IsDevelopment())
{
    // In Development the detailed developer exception page is used instead.
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// Turns empty 404/403/... responses into a friendly page (/StatusCode?code=404).
app.UseStatusCodePagesWithReExecute("/StatusCode", "?code={0}");

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication(); // Who are you? (reads the auth cookie)
app.UseAuthorization();  // Are you allowed? (checks policies)

// ---------------------------------------------------------------------------
// 3. Endpoints: static files (bootstrap, css, js) and the Razor Pages.
// ---------------------------------------------------------------------------
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

// ---------------------------------------------------------------------------
// 4. Apply EF Core migrations and seed data, then start listening.
// ---------------------------------------------------------------------------
await app.InitializeDatabaseAsync();
await app.RunAsync();
