# RazorSchool

A Razor Pages tutorial you can run. RazorSchool is a small but complete ASP.NET Core web app. **Every screen is a lesson**: you use the page, then read its *How it works* boxes and the real source code shown underneath it.

**Stack:** .NET 10 · ASP.NET Core Razor Pages · Bootstrap 5 (restored with LibMan) · Entity Framework Core + SQLite · ASP.NET Core Identity · dependency injection · logging + OpenTelemetry tracing · xUnit · Playwright

## Quick start

Prerequisite: the [.NET 10 SDK](https://dotnet.microsoft.com/download). You don't need Node.js.

```bash
dotnet run --project src/RazorSchool.Web
```

Then open <http://localhost:5124>.

- The SQLite database (`src/RazorSchool.Web/App_Data/razorschool.db`) is created, migrated and seeded automatically on startup.
- Client libraries (Bootstrap, jQuery Validation, Bootstrap Icons, highlight.js) are restored by **LibMan** on every build, from `src/RazorSchool.Web/libman.json`.

Demo accounts (Development only, configured in `appsettings.Development.json` and listed on the sign-in page):

| Role   | E-mail                      | Password      |
|--------|-----------------------------|---------------|
| Admin  | `admin@razorschool.local`   | `Admin123!`   |
| Member | `student@razorschool.local` | `Student123!` |

## The lessons

| #  | Section         | Lesson                                | Page                      | Access  |
|----|-----------------|---------------------------------------|---------------------------|---------|
| 1  | Fundamentals    | Program.cs & the pipeline             | `/Basics/Startup`         | public  |
| 2  | Fundamentals    | Razor syntax                          | `/Basics/RazorSyntax`     | public  |
| 3  | Fundamentals    | Page models, handlers & routing       | `/Basics/PageHandlers`    | public  |
| 4  | Fundamentals    | Layouts, partials & view components   | `/Basics/Layouts`         | public  |
| 5  | Fundamentals    | Tag helpers (built-in and custom)     | `/Basics/TagHelpers`      | public  |
| 6  | Fundamentals    | Error handling                        | `/Basics/Errors`          | public  |
| 7  | Forms & data    | Forms & validation (PRG, TempData)    | `/Forms/Contact`          | public  |
| 8  | Forms & data    | Input controls & model binding        | `/Forms/InputControls`    | public  |
| 9  | Forms & data    | EF Core: querying, paging, SQL view   | `/Courses`                | public  |
| 10 | Forms & data    | EF Core: create, edit, delete         | `/Admin/Courses`          | admin   |
| 11 | Services        | Dependency injection                  | `/Services/DependencyInjection` | public |
| 12 | Services        | Logging & tracing                     | `/Services/Diagnostics`   | public  |
| 13 | Security        | Authentication (Identity)             | `/Account/Register`       | public  |
| 14 | Security        | Authorization (policies, resources)   | `/Security/Authorization` | public  |
| 15 | Security        | Private pages                         | `/Members`                | members |
| 16 | Security        | File uploads                          | `/Members/Files`          | members |
| 17 | Security        | Admin area                            | `/Admin`                  | admin   |
| 18 | Dynamic content | fetch(), partials, JSON, anti-forgery | `/Dynamic`                | public  |
| 19 | Quality         | Testing                               | `/Testing`                | public  |

The table of contents lives in one place, `Lessons/LessonCatalog.cs`. The menu, the home page, the lesson pager and the tests all read from it.

## Project layout

```
RazorSchool.slnx
global.json                    pins the .NET 10 SDK, opts dotnet test into Microsoft.Testing.Platform
Directory.Build.props          shared settings (nullable, warnings as errors, ...)
Directory.Packages.props       every NuGet version, in one place (Central Package Management)
.config/dotnet-tools.json      local tools: dotnet-ef, libman

src/RazorSchool.Web/
  Program.cs                   composition root: services, middleware, endpoints
  Infrastructure/              ServiceRegistration (DI setup), TempData status messages, pager model
  Data/                        AppDbContext, entity configurations, migrations, seeding
  Models/                      entities: Course, Enrollment, StoredFile, ContactMessage, ApplicationUser
  Services/                    application logic behind interfaces (courses, enrollments, contact, files, stats)
  Security/                    roles, policies, claims factory, resource-based authorization handler
  Diagnostics/                 ActivitySource, in-memory trace recorder and log provider, report generator
  Lessons/                     lesson catalog, embedded source code provider
  TagHelpers/                  <explain>, <source-view>, <level-badge>
  ViewComponents/              LessonPager, SiteStats
  Pages/                       the Razor Pages, one folder per topic
  wwwroot/                     site.css, site.js, dynamic.js (+ lib/ restored by LibMan)
  libman.json                  client-side libraries

tests/
  RazorSchool.Tests/           xUnit: unit tests (Unit/) and WebApplicationFactory integration tests (Integration/)
  RazorSchool.E2E/             xUnit + Playwright browser tests against the app hosted on Kestrel
  RazorSchool.TestSupport/     shared test host (RazorSchoolFactory) and test accounts
```

### Design choices

- **Thin page models.** Pages call services (`ICourseService`, `IFileService`, ...), and only services use EF Core. That keeps page models short and the logic unit-testable.
- **Folder-based authorization.** `AuthorizeFolder("/Members")` and `AuthorizeFolder("/Admin", "AdminOnly")` protect whole folders, so a new page can't be left unprotected by mistake.
- **Pages show their own source.** `.cs` and `.cshtml` files are embedded in the assembly, so `<source-view path="..."/>` also works after `dotnet publish`.
- **Structured, source-generated logging** (`[LoggerMessage]`) and custom OpenTelemetry spans in the services.

## Running the tests

```bash
dotnet test                              # everything: 253 tests
dotnet test tests/RazorSchool.Tests      # unit + integration (fast, no browser)
dotnet test tests/RazorSchool.E2E        # Playwright browser tests
```

- The first E2E run downloads Chromium (about 150 MB). After that it starts instantly.
- To watch the browser: `HEADED=1` (PowerShell: `$env:HEADED=1`). To slow it down: `SLOWMO=500`.
- Each test class gets its own temporary SQLite database and upload folder, seeded with the accounts in `tests/RazorSchool.TestSupport/TestAccounts.cs`.
- Unit tests use **SQLite in memory with the real migrations**, not the EF Core InMemory provider, so SQL, `LIKE`, foreign keys and unique indexes behave as they do in production. One test also fails if the model changes without a new migration.

## Common tasks

```bash
dotnet tool restore                                    # installs dotnet-ef and libman locally

# EF Core migrations (run in src/RazorSchool.Web)
dotnet ef migrations add <Name> --output-dir Data/Migrations
dotnet ef database update

# Client libraries
dotnet libman restore                                  # also runs automatically on build
dotnet libman install <library>@<version> --destination wwwroot/lib/<name>

# Other environments (uses the friendly error page instead of the developer exception page)
dotnet run --project src/RazorSchool.Web --environment Production
```

## Configuration

| Setting                           | Default                               | Purpose |
|-----------------------------------|---------------------------------------|---------|
| `ConnectionStrings:Default`       | `Data Source=App_Data/razorschool.db` | SQLite file, relative to the project folder |
| `FileUploads:MaxFileSizeBytes`    | `2097152` (2 MB)                      | Upload size limit |
| `FileUploads:AllowedExtensions`   | `.png .jpg .jpeg .gif .pdf .txt`      | Upload allow-list |
| `FileUploads:StoragePath`         | `App_Data/uploads`                    | Upload folder, outside `wwwroot` |
| `Seed:Accounts`                   | demo accounts in Development only     | Accounts created at startup |
| `Seed:ShowDemoAccounts`           | `true` in Development                 | Show the demo accounts on the sign-in page |
| `Telemetry:ConsoleExporter`       | `false`                               | Print every span to the console |
| `OTEL_EXPORTER_OTLP_ENDPOINT`     | (unset)                               | Export traces, metrics and logs over OTLP, for example to the .NET Aspire dashboard or Jaeger |

To view traces in the Aspire dashboard:

```bash
docker run --rm -p 18888:18888 -p 4317:18889 mcr.microsoft.com/dotnet/aspire-dashboard
# PowerShell: $env:OTEL_EXPORTER_OTLP_ENDPOINT="http://localhost:4317"; dotnet run --project src/RazorSchool.Web
```
