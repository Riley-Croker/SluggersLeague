# Deploying Sluggers League

The site runs at **rcroker.dev/sluggers**, in its own container next to the platform's other
apps. Like them, the image is built **on the droplet** from a clone of this repo. The compose
service, database user and Caddy route live in `rcroker-infra`.

Every command is tagged with where it runs:
**💻 PC**: PowerShell on Windows · **🖥️ SERVER**: `ssh riley@rcroker.dev`

---

## Every deploy after the first

💻 PC: push this repo.

```powershell
cd C:\Users\rcrok\Desktop\Dev\SluggersLeague; git push
```

🖥️ SERVER: pull, build, apply any new migrations, restart.

```bash
cd /opt/rcroker/sluggers && git pull && cd /opt/rcroker && docker compose build sluggers && docker compose run --rm sluggers migrate && docker compose up -d sluggers
```

`migrate` is safe every time: it says "up to date" when there's nothing new. Run it
**before** `up -d`, so the new code never starts against old tables.

---

## First deploy (once)

### 1. 💻 PC: push both repos

```powershell
cd C:\Users\rcrok\Desktop\Dev\SluggersLeague; git push
```

```powershell
cd C:\Users\rcrok\Desktop\Dev\rcroker-infra; git push
```

### 2. 🖥️ SERVER: pull the infra changes and add the database password

```bash
cd /opt/rcroker && git pull
```

This makes a random password and adds it to `.env` without showing it. Hex only, because a
`;` would end the connection string early.

```bash
cd /opt/rcroker && echo "SLUGGERS_DB_PASSWORD=$(openssl rand -hex 24)" >> .env && grep -c SLUGGERS_DB_PASSWORD .env
```

It should print `1`. (A `2` means it was added twice: open `.env` with `nano .env` and delete
the extra line.)

### 3. 🖥️ SERVER: create the database and its user

`sql/` scripts only run by themselves on an empty data volume, so on the live server they're
run by hand. First the empty database:

```bash
cd /opt/rcroker && docker compose exec -T db sh -c 'mariadb -uroot -p"$MARIADB_ROOT_PASSWORD"' < sql/005-sluggers-database.sql
```

Then the `sluggers` user. The db container only sees the new password after it's recreated,
which restarts MariaDB for a few seconds (the other apps reconnect by themselves):

```bash
cd /opt/rcroker && docker compose up -d db && sleep 10 && docker compose exec db bash /docker-entrypoint-initdb.d/003-grants.sh
```

It should end with `Grants applied: workout, portfolio, spending, sluggers, readonly, editor`.

### 4. 🖥️ SERVER: clone and build

The repo is public, so plain HTTPS works (no deploy key).

```bash
cd /opt/rcroker && git clone https://github.com/Riley-Croker/SluggersLeague.git sluggers
```

```bash
cd /opt/rcroker && docker compose build sluggers
```

The first build downloads the .NET SDK image and the NuGet packages, so it takes a while.

### 5. 🖥️ SERVER: tables, ratings and seasons 1–2

```bash
cd /opt/rcroker && docker compose run --rm sluggers migrate
```

```bash
cd /opt/rcroker && docker compose run --rm sluggers import-ratings
```

Seasons 1–2 come from the old league spreadsheet. 💻 PC: copy it to the server.

```powershell
scp "C:\Users\rcrok\Downloads\New and Improved Database.xlsx" riley@rcroker.dev:/tmp/season2.xlsx
```

🖥️ SERVER: import it, then delete the copy.

```bash
cd /opt/rcroker && docker compose run --rm -v /tmp/season2.xlsx:/import/season2.xlsx:ro sluggers import /import/season2.xlsx && rm /tmp/season2.xlsx
```

It should end with these totals, then `Done.`: 14 teams, 48 games (14 season 1, 30 season 2
regular season, 4 season 2 playoff games), 540 game lines and 73 season-1 summary lines,
68 roster moves; the log also shows 5 playoff series, 14 award finalists and 18 All-Stars. The 5 warnings
about run totals and one stadium are expected: the spreadsheet has them too.

**Re-importing.** Seasons 1–2 also take data from `Import/LeagueHistory.cs` (season 1's
games, season 2's playoffs, awards and All-Stars). After a deploy that changes that file, run the same
two steps again with `--replace` added after `/import/season2.xlsx`: it deletes seasons 1–2
and imports them again in one transaction. Seasons 3 and later are never touched.

### 6. 🖥️ SERVER: editors

Your account first. If the email already has a platform account (from the workout app), it's
reused, password and all; otherwise it asks for a new password (typing doesn't show).

```bash
cd /opt/rcroker && docker compose run --rm sluggers add-editor YOUR_EMAIL --admin
```

Then your roommate (no `--admin`):

```bash
cd /opt/rcroker && docker compose run --rm sluggers add-editor THEIR_EMAIL --name "Their Name"
```

### 7. 🖥️ SERVER: start it and route it

```bash
cd /opt/rcroker && docker compose up -d sluggers
```

Check the Caddyfile in a throwaway container before restarting the real one. The log goes to a
file, never a pipe: a pipe's exit code is the last command's, so a failed validate would still
restart Caddy.

```bash
cd /opt/rcroker && docker run --rm -v "$PWD/Caddyfile:/etc/caddy/Caddyfile:ro" caddy:2-alpine caddy validate --config /etc/caddy/Caddyfile > /tmp/caddy-validate.log 2>&1 && grep -E '"warn"|Valid' /tmp/caddy-validate.log && docker compose restart caddy
```

`restart`, not `reload`: the Caddyfile is a single-file mount, and a reload reads the old copy.

### 8. Check it

🌐 Browser: <https://rcroker.dev/sluggers>. The standings, schedule and records should match
local. Then sign in at <https://rcroker.dev/sluggers/account/sign-in>.

🖥️ SERVER: memory with everything running (the limit is 384 MiB):

```bash
docker stats --no-stream
```

---

## When something's wrong

- **502 from Caddy:** the container isn't running or isn't listening.
  `docker compose ps sluggers`, then `docker compose logs --tail 50 sluggers`.
- **"Missing connection string":** `SLUGGERS_DB_PASSWORD` isn't in `.env`, or the container
  started before it was added. Fix `.env`, then `docker compose up -d sluggers`.
- **"Access denied for user 'sluggers'":** the grants step didn't run, or ran before the db
  container had the password. Redo step 3's second command.
- **Health:** <https://rcroker.dev/sluggers/health> says `Healthy` when the app is up and can
  reach the database, and `Unhealthy` when the database is the problem.
