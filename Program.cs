using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SluggersLeague.Accounts;
using SluggersLeague.Controllers;
using SluggersLeague.Art;
using SluggersLeague.Data;
using SluggersLeague.Health;
using SluggersLeague.Import;
using SluggersLeague.Stats;

// "dotnet run -- import <file.xlsx>" runs the one-off season 1–2 importer and exits,
// using the same configuration and database setup as the web app. Its arguments are
// kept away from the host, which would otherwise try to read them as settings.
var isImport = args is ["import", ..];
// "dotnet run -- add-editor <email> [--admin]" lets someone sign in and edit (no sign-up page).
var isAddEditor = args is ["add-editor", ..];
// "dotnet run -- import-ratings [file.csv]" loads the characters' game ratings spreadsheet.
var isImportRatings = args is ["import-ratings", ..];
// "dotnet run -- migrate" applies the database migrations (the server has no EF tools).
var isMigrate = args is ["migrate"];
var isCommand = isImport || isAddEditor || isImportRatings || isMigrate;
var builder = WebApplication.CreateBuilder(isCommand ? [] : args);
if (isCommand)
{
    // Hundreds of INSERTs would otherwise each log their SQL.
    builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
}

// ---- Configuration -------------------------------------------------------------
// Locally the connection string comes from user-secrets (see the .csproj); in
// production from the environment variable ConnectionStrings__Sluggers. Fail at
// startup rather than on the first request if it is missing.
var connectionString = builder.Configuration.GetConnectionString("Sluggers")
    ?? throw new InvalidOperationException(
        "Missing connection string 'Sluggers'. Locally: dotnet user-secrets set " +
        "\"ConnectionStrings:Sluggers\" \"...\". In production: ConnectionStrings__Sluggers.");

// The site lives at rcroker.dev/sluggers. Caddy forwards the path unchanged (handle,
// not handle_path), so the app must know its own prefix to route requests and to
// generate links that include it.
var pathBase = builder.Configuration["PathBase"] ?? "/sluggers";

// ---- Services --------------------------------------------------------------------
// Every form post must carry the anti-forgery token the form tag helper adds, so another
// site can't make a signed-in editor's browser submit changes.
builder.Services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

// Editors sign in with a cookie (see Accounts/EditorAccounts.cs). The cookie is limited to
// /sluggers so the platform's other apps never see it.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/account/sign-in";
        options.AccessDeniedPath = "/account/sign-in";
        options.Cookie.Name = "sluggers_editor";
        options.Cookie.Path = pathBase;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;
        // Removing an editor, or changing their role, takes effect on their next request.
        options.Events.OnValidatePrincipal = EditorCookieCheck.ValidateAsync;
    });
builder.Services.AddAuthorization();

// The keys that encrypt the sign-in cookie. ASP.NET makes them at startup; inside a container
// they'd vanish on every redeploy and sign everyone out. In production DataProtection__KeysPath
// points at a Docker volume so they survive. Locally the default (your user profile) is fine.
if (builder.Configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
{
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(keysPath))
        .SetApplicationName("SluggersLeague");
}

// Caddy terminates HTTPS and forwards plain HTTP, saying in X-Forwarded-Proto that the visitor
// used https. Trusting that header makes the app see https: the sign-in cookie is then marked
// Secure, and any absolute URL it builds starts https://. Any sender is trusted because the
// container publishes no port: only Caddy, on the Docker network, can reach it.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(RateLimits.SignIn, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.AddDbContext<SluggersDbContext>(options =>
    // A fixed server version instead of ServerVersion.AutoDetect: AutoDetect opens a
    // connection while the app starts, so a database hiccup would stop the app from
    // starting at all. Production runs mariadb:11 (11.8 LTS); local is 12.3, which
    // supports everything 11.8 does.
    options.UseMySql(connectionString, new MariaDbServerVersion(new Version(11, 8)))
        // snake_case table and column names (stat_lines.at_bats), matching the platform's
        // other databases. Also sidesteps a trap: Windows MariaDB treats table names
        // case-insensitively but the Linux server doesn't, so "Seasons" vs "seasons"
        // could work locally and fail in production. All-lowercase names can't differ.
        .UseSnakeCaseNamingConvention());

builder.Services.AddScoped<LeagueService>();
builder.Services.AddScoped<PostseasonService>();
builder.Services.AddScoped<LineupService>();
builder.Services.AddSingleton<ArtService>();
builder.Services.AddScoped<TeamBadges>();
builder.Services.AddScoped<EditorAccounts>();

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");

var app = builder.Build();

if (isImport)
{
    return await ImportCommand.RunAsync(app.Services, args[1..]);
}
if (isAddEditor)
{
    return await AddEditorCommand.RunAsync(app.Services, args[1..]);
}
if (isMigrate)
{
    return await MigrateCommand.RunAsync(app.Services);
}
if (isImportRatings)
{
    return await RatingsImportCommand.RunAsync(app.Services, app.Environment.ContentRootPath, args[1..]);
}

// ---- Request pipeline (order matters) ---------------------------------------------
// Forwarded headers first, so everything after sees the visitor's https and IP address.
app.UseForwardedHeaders();

// UsePathBase must run first: it moves "/sluggers" from Request.Path to
// Request.PathBase, so everything after it sees "/standings" rather than
// "/sluggers/standings", and generated URLs get the prefix put back on.
app.UsePathBase(pathBase);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    // No UseHttpsRedirection/UseHsts here: Caddy terminates HTTPS in front of the app
    // and already redirects http -> https; UseForwardedHeaders (above) tells the app.
}

// A bare 404 (bad link, unknown id) re-runs as /error/404 so visitors get a real page
// instead of a blank one. The status code stays 404.
app.UseStatusCodePagesWithReExecute("/error/{0}");

// Character and stadium pictures dropped into wwwroot/img after a build aren't in
// MapStaticAssets' build-time list, so plain static files serve those.
app.UseStaticFiles();

app.UseRouting();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapHealthChecks("/health");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
return 0;
