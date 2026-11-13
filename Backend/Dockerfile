# The backend as a Docker image. Build it from the Backend folder:
#   docker build -t ridevasil-api .
#
# Two stages: the first has the full .NET SDK to compile the app; the second, which becomes the
# image, only has the small ASP.NET runtime and the compiled app (about 5 times smaller, and no
# compiler or source code inside).

# ---------------------------------------------------------------- 1. build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project files first and restore the NuGet packages. Docker caches each step, so as
# long as no .csproj changes, later builds skip the (slow) package download.
COPY RideVasil.Domain/RideVasil.Domain.csproj RideVasil.Domain/
COPY RideVasil.Repository/RideVasil.Repositories.csproj RideVasil.Repository/
COPY RideVasil.Services/RideVasil.Services.csproj RideVasil.Services/
COPY RideVasil.Web/RideVasil.Web.csproj RideVasil.Web/
RUN dotnet restore RideVasil.Web/RideVasil.Web.csproj

# then the code, and compile (tests aren't part of the image; CI runs them)
COPY RideVasil.Domain/ RideVasil.Domain/
COPY RideVasil.Repository/ RideVasil.Repository/
COPY RideVasil.Services/ RideVasil.Services/
COPY RideVasil.Web/ RideVasil.Web/
RUN dotnet publish RideVasil.Web/RideVasil.Web.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------------------------------------------------------------- migrations (separate image)
# The app doesn't change the database schema on startup. Instead, an EF "migration bundle" (one
# small program that applies any pending migrations) runs before a new version goes live:
# docker-compose runs it locally, and the deployment workflow runs it against Azure.
#   docker build --target migrations -t ridevasil-migrations .
#   docker run --rm ridevasil-migrations --connection "Host=...;Database=...;..."
FROM build AS migrations-build
RUN dotnet tool install --global dotnet-ef --version 10.0.3
ENV PATH="${PATH}:/root/.dotnet/tools"
# EF creates the database context through DesignTimeDbContextFactory (RideVasil.Web), so it never
# starts the app; the bundle gets the real connection string with --connection when it runs.
RUN dotnet ef migrations bundle \
      --project RideVasil.Repository --startup-project RideVasil.Web \
      --configuration Release --self-contained --target-runtime linux-x64 \
      --output /app/efbundle

# just the bundle on a minimal Linux base (no .NET installed: the bundle carries its own)
FROM mcr.microsoft.com/dotnet/runtime-deps:10.0 AS migrations
COPY --from=migrations-build /app/efbundle /app/efbundle
USER $APP_UID
ENTRYPOINT ["/app/efbundle"]

# ---------------------------------------------------------------- 2. run (the default image)
# "10.0" always means the newest .NET 10 patch, so every build gets the latest security fixes
# (10.0.13+ is needed for the SignalR fix, CVE-2026-70159).
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# links the image published on GitHub's container registry (ghcr.io) to this repository
LABEL org.opencontainers.image.source="https://github.com/vasiltasev/RideVasil" \
      org.opencontainers.image.description="Ride Fixer backend (ASP.NET Core API)"

# Port 8080 inside the container (Azure's HTTPS front door forwards to it).
# Profile pictures go to /app/uploads, where Azure Files is mounted so they survive restarts.
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    Storage__UploadsPath=/app/uploads

COPY --from=build /app/publish .

# Run as the image's built-in non-root user ("app"), so a bug in the app can't take over the
# container. The uploads folder must be writable by that user. (wwwroot is empty, but the app
# expects it to exist; local uploads are deliberately left out of the image.)
RUN mkdir -p /app/uploads /app/wwwroot && chown -R $APP_UID /app/uploads
USER $APP_UID

EXPOSE 8080
ENTRYPOINT ["dotnet", "RideVasil.Web.dll"]
