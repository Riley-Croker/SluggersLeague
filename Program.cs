using Microsoft.EntityFrameworkCore;
using SluggersLeague.Art;
using SluggersLeague.Data;
using SluggersLeague.Health;
using SluggersLeague.Import;
using SluggersLeague.Stats;

// "dotnet run -- import <file.xlsx>" runs the one-off season 1–2 importer and exits,
// using the same configuration and database setup as the web app. Its arguments are
// kept away from the host, which would otherwise try to read them as settings.
var isImport = args is ["import", ..];
var builder = WebApplication.CreateBuilder(isImport ? [] : args);
if (isImport)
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
builder.Services.AddControllersWithViews();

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
builder.Services.AddSingleton<ArtService>();
builder.Services.AddScoped<TeamBadges>();

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");

var app = builder.Build();

if (isImport)
{
    return await ImportCommand.RunAsync(app.Services, args[1..]);
}

// ---- Request pipeline (order matters) ---------------------------------------------
// UsePathBase must run first: it moves "/sluggers" from Request.Path to
// Request.PathBase, so everything after it sees "/standings" rather than
// "/sluggers/standings", and generated URLs get the prefix put back on.
app.UsePathBase(pathBase);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    // No UseHttpsRedirection/UseHsts here: Caddy terminates HTTPS in front of the app
    // and already redirects http -> https. Forwarded headers are set up in Phase 7.
}

// Character and stadium pictures dropped into wwwroot/img after a build aren't in
// MapStaticAssets' build-time list, so plain static files serve those.
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapHealthChecks("/health");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
return 0;
