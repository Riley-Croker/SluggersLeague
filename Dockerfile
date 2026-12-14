# Multi-stage: the .NET SDK image builds and publishes, then the much smaller ASP.NET
# runtime image runs the result, carrying neither the SDK nor the source.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# The project file alone first: this restore layer is cached and reused on every build
# where the NuGet packages haven't changed, so only a package change re-downloads them.
COPY SluggersLeague.csproj ./
RUN dotnet restore
COPY . .
RUN dotnet publish SluggersLeague.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
# Folder for the sign-in cookie keys (DataProtection__KeysPath, a volume in compose).
# Made here and handed to the image's non-root "app" user: a new named volume copies this
# folder's owner, so the app can write keys without running as root.
RUN mkdir /keys && chown app:app /keys
COPY --from=build /app ./
ENV DataProtection__KeysPath=/keys
# The aspnet image already listens on 8080 (ASPNETCORE_HTTP_PORTS); Caddy proxies to it.
EXPOSE 8080
USER app
# The same entry point runs the site and the one-off commands:
#   docker compose run --rm sluggers migrate | import-ratings | add-editor <email> | import <xlsx>
ENTRYPOINT ["dotnet", "SluggersLeague.dll"]
