# Sluggers League

Site for our Mario Super Sluggers fantasy league: standings, box scores, player and team
stats. Lives at **rcroker.dev/sluggers**.

- **Stack:** ASP.NET Core MVC (Razor views) on .NET 10, EF Core 9 + Pomelo for MariaDB.
- **Plan and reasoning:** `Dev/SLUGGERS-PLAN.md` (outside this repo).
- **Tickets:** Jira project [SLUG](https://rilesman.atlassian.net/browse/SLUG).

## Run locally

Needs the .NET 10 SDK and a local MariaDB with a `sluggers` database and user.

```powershell
dotnet user-secrets set "ConnectionStrings:Sluggers" "Server=localhost;Port=3306;Database=sluggers;User=sluggers;Password=<password>"
dotnet tool restore
dotnet run --launch-profile http
```

Then open <http://localhost:5215/sluggers>. The app always serves under `/sluggers`
(`PathBase` setting), matching production behind Caddy. `/sluggers/health` reports
`Healthy` when the database is reachable.

### Visual Studio

Open `SluggersLeague.slnx` and press F5 (the `http` profile opens `/sluggers`). VS reads
the same user-secrets: right-click the project → **Manage User Secrets**.

## Importing seasons 1–2

One-off, from the league's season 2 Google Sheet downloaded as `.xlsx`:

```powershell
dotnet run -- import "C:\path\to\New and Improved Database.xlsx"
```

It runs in one transaction (all or nothing), prints counts and warnings, and refuses to run
twice; add `--replace` to delete the imported seasons 1–2 data and import again. League facts
the sheet doesn't record reliably (owners, divisions, home fields, trades) are in
`Import/LeagueHistory.cs`.

## Migrations: two equivalent ways

Both run the same EF Core code; use whichever is handy.

| Task | Visual Studio Package Manager Console | Terminal |
|---|---|---|
| Create a migration | `Add-Migration <Name>` | `dotnet ef migrations add <Name>` |
| See its SQL | `Script-Migration` | `dotnet ef migrations script` |
| Apply to the database | `Update-Database` | `dotnet ef database update` |
| Undo the last (unapplied) one | `Remove-Migration` | `dotnet ef migrations remove` |

The console commands come from the `Microsoft.EntityFrameworkCore.Tools` package; the
terminal ones from the `dotnet-ef` local tool (`dotnet tool restore`).

## Version pins (read before updating packages)

Pomelo, the MariaDB provider, has no EF Core 10 build, so **every
`Microsoft.EntityFrameworkCore.*` package and the `dotnet-ef` tool stay on 9.0.x**.
`MySqlConnector` is pinned to 2.6.2 (above Pomelo's minimum) for a security fix; keep it
on 2.x. Details in the comment in `SluggersLeague.csproj`.
