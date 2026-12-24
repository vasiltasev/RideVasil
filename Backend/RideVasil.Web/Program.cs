using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Models;
using RideVasil.Domain.Enums;
using RideVasil.Repositories.Data;
using RideVasil.Repositories.Implementations;
using RideVasil.Repositories.Implemetations;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services;
using RideVasil.Services.Implementations;
using RideVasil.Services.Interfaces;
using RideVasil.Web;
using RideVasil.Web.Background;
using RideVasil.Web.Health;
using RideVasil.Web.Hubs;
using RideVasil.Web.Middleware;
using RideVasil.Web.Realtime;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Services
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // a missing field or a value of the wrong type (e.g. letters in a number): answer with the
        // same { statusCode, message } shape as ExceptionMiddleware, so the frontend can show it
        options.InvalidModelStateResponseFactory = context =>
        {
            // the field itself ("$.carYear") comes before the side effect on the whole body ("request")
            var (key, entry) = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .OrderBy(e => e.Key.StartsWith("$.") ? 0 : e.Key.StartsWith("$") ? 1 : 2)
                .First();
            var missing = entry!.Errors.Any(e => e.ErrorMessage.Contains("required", StringComparison.OrdinalIgnoreCase));
            var field = FieldLabel(key);

            return new BadRequestObjectResult(new
            {
                statusCode = 400,
                message = context.HttpContext.Translate(missing ? $"{field} is required" : $"{field} has an invalid value")
            });
        };
    });

// "$.externalPassengers[0].lastName" -> "Last name"; an empty key means the whole request body
static string FieldLabel(string key)
{
    var last = key.Split('.').Last();
    last = System.Text.RegularExpressions.Regex.Replace(last, @"\[\d+\]", "");
    if (string.IsNullOrWhiteSpace(last) || last == "$" || last.Equals("request", StringComparison.OrdinalIgnoreCase))
        return "Request body";
    var words = System.Text.RegularExpressions.Regex.Replace(last, "(?<=[a-z0-9])([A-Z])", " $1").ToLowerInvariant();
    return char.ToUpperInvariant(words[0]) + words[1..];
}
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter: Bearer {your JWT token}"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Repositories
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IRideRepository, RideRepository>();
builder.Services.AddScoped<ICityRepository, CityRepository>();
builder.Services.AddScoped<IRideRequestRepository, RideRequestRepository>();
builder.Services.AddScoped<IRatingRepository, RatingRepository>();
builder.Services.AddScoped<IExternalPassengerRepository, ExternalPassengerRepository>();

// Services
// the clock services read "now" from (tests replace it with a fake clock they can move forward)
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IRideService, RideService>();
builder.Services.AddScoped<IRideRequestService, RideRequestService>();
builder.Services.AddScoped<IRatingService, RatingService>();
builder.Services.AddScoped<ICityRepository, CityRepository>();
builder.Services.AddScoped<ICityService, CityService>();

builder.Services.AddScoped<IRideMessageRepository, RideMessageRepository>();
builder.Services.AddScoped<IRideMessageService, RideMessageService>();

builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
builder.Services.AddScoped<IAdminRepository, AdminRepository>();
builder.Services.AddScoped<IUserReportRepository, UserReportRepository>();
builder.Services.AddScoped<IUserBlockRepository, UserBlockRepository>();
builder.Services.AddScoped<IRideAlertRepository, RideAlertRepository>();
builder.Services.AddScoped<IWaitlistRepository, WaitlistRepository>();
builder.Services.AddScoped<ISavedCarRepository, SavedCarRepository>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IBlockService, BlockService>();
builder.Services.AddScoped<IRideAlertService, RideAlertService>();
builder.Services.AddScoped<IWaitlistService, WaitlistService>();
builder.Services.AddScoped<ISavedCarService, SavedCarService>();
builder.Services.AddScoped<IAccountClosureService, AccountClosureService>();
// Profile pictures. Locally: a folder on disk (Storage:UploadsPath, default wwwroot/uploads).
// In production (Storage:Provider = AzureBlob): a private Azure Blob Storage container
// (Storage:BlobConnectionString, Storage:BlobContainer default "uploads"). Either way they are
// served at /uploads/<name> (see below), so stored URLs and the frontend don't change.
var uploadsPath = Path.GetFullPath(Path.Combine(
    builder.Environment.ContentRootPath,
    builder.Configuration["Storage:UploadsPath"] is { Length: > 0 } configuredPath ? configuredPath : "wwwroot/uploads"));
RideVasil.Services.Storage.BlobFileStorage? blobStorage = null;

if (string.Equals(builder.Configuration["Storage:Provider"], "AzureBlob", StringComparison.OrdinalIgnoreCase))
{
    var blobConnectionString = builder.Configuration["Storage:BlobConnectionString"];
    if (string.IsNullOrWhiteSpace(blobConnectionString))
        throw new InvalidOperationException(
            "Storage:Provider is AzureBlob but Storage:BlobConnectionString is not set. Set the Storage__BlobConnectionString environment variable (a secret).");

    var containerName = builder.Configuration["Storage:BlobContainer"] is { Length: > 0 } configuredContainer ? configuredContainer : "uploads";
    blobStorage = new RideVasil.Services.Storage.BlobFileStorage(
        new Azure.Storage.Blobs.BlobContainerClient(blobConnectionString, containerName));
    builder.Services.AddSingleton<IFileStorage>(blobStorage);
}
else
{
    builder.Services.AddSingleton<IFileStorage>(new RideVasil.Services.Storage.LocalFileStorage(uploadsPath));
}

builder.Services.AddScoped<IDemoRepository, DemoRepository>();
builder.Services.AddScoped<IDemoService, DemoService>();

builder.Services.AddScoped<IEmailTokenRepository, EmailTokenRepository>();
builder.Services.AddScoped<IAccountEmailService, AccountEmailService>();

// Emails ("Confirm your email", "Reset your password"). The links point to App:FrontendUrl.
if (string.IsNullOrWhiteSpace(builder.Configuration["App:FrontendUrl"]))
    throw new InvalidOperationException("App:FrontendUrl is not set (the website address used in email links). Add it to appsettings.json or the App__FrontendUrl environment variable.");

// With a Brevo API key the emails are really sent; without one they are only written to the console.
if (!string.IsNullOrWhiteSpace(builder.Configuration["Brevo:ApiKey"]))
{
    if (string.IsNullOrWhiteSpace(builder.Configuration["Email:FromAddress"]))
        throw new InvalidOperationException("Brevo:ApiKey is set but Email:FromAddress is not. Set it to the sender you verified in Brevo (user-secrets locally, Email__FromAddress on a server).");

    builder.Services.AddHttpClient<IEmailSender, RideVasil.Services.Email.BrevoEmailSender>(client =>
    {
        client.BaseAddress = new Uri("https://api.brevo.com/");
        client.Timeout = TimeSpan.FromSeconds(15);
    });
}
else
{
    builder.Services.AddSingleton<IEmailSender, RideVasil.Services.Email.ConsoleEmailSender>();
}

// live chat messages + notification pings over /hubs/ride
builder.Services.AddSignalR();

// Health checks for Azure Container Apps and the deployment workflow (mapped below):
// the database check runs only for /health/ready, and gives up after 5 seconds
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: new[] { "ready" }, timeout: TimeSpan.FromSeconds(5));
builder.Services.AddScoped<IRealtimeNotifier, SignalRRealtimeNotifier>();

// completes / cancels rides automatically 6 hours after departure (checks every 15 minutes)
builder.Services.AddHostedService<RideAutoFinishService>();

// reminds drivers and passengers 2 hours before departure (checks every 5 minutes)
builder.Services.AddHostedService<RideReminderService>();

// lifts temporary suspensions when they end (checks every 5 minutes)
builder.Services.AddHostedService<SuspensionExpiryService>();

// demo accounts and rides for visitors (Demo:Enabled, or Demo__Enabled as an environment variable; off by default)
var demoEnabled = DemoService.IsEnabled(builder.Configuration);
if (demoEnabled)
    builder.Services.AddHostedService<DemoDataService>();

// Behind a hosting proxy (Render, Railway, Azure, nginx...) every request arrives from the proxy's
// address. The proxy puts the visitor's real address in the X-Forwarded-For header (and "https" in
// X-Forwarded-Proto); UseForwardedHeaders() below copies them back into the request, so the login
// limit, logs and HTTPS redirect see the real visitor. Locally there is no proxy and nothing changes.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

    // The host's proxy address isn't known in advance, so accept it from any address.
    // ForwardLimit = 1 only takes the LAST entry, the one our proxy added itself; anything a
    // visitor writes into the header (to fake another address) sits earlier and is ignored.
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    options.ForwardLimit = 1;
});

// at most 5 login attempts per minute from one IP address, to slow down password guessing
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy(RateLimitPolicies.Login, httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    // email links (confirm, resend, forgot / reset password): 10 per minute per IP address
    options.AddPolicy(RateLimitPolicies.EmailLinks, httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    // same JSON shape as ExceptionMiddleware
    options.OnRejected = async (context, cancellationToken) =>
    {
        var isLogin = context.HttpContext.Request.Path.StartsWithSegments("/api/users/login", StringComparison.OrdinalIgnoreCase);
        var message = isLogin
            ? "Too many login attempts. Please wait a minute and try again."
            : "Too many requests. Please wait a minute and try again.";

        context.HttpContext.Response.ContentType = "application/json; charset=utf-8";
        await context.HttpContext.Response.WriteAsync(
            $"{{\"statusCode\":429,\"message\":\"{context.HttpContext.Translate(message)}\"}}",
            cancellationToken);
    };
});

// Websites allowed to call this API, from "Cors:AllowedOrigins" in appsettings.json.
// On a server, override it with environment variables: Cors__AllowedOrigins__0=https://your-site.com
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?.Where(o => !string.IsNullOrWhiteSpace(o))
    .Select(o => o.Trim().TrimEnd('/'))
    .ToArray();

if (allowedOrigins is null || allowedOrigins.Length == 0)
    throw new InvalidOperationException("Cors:AllowedOrigins is missing. Add the frontend address(es) to appsettings.json or environment variables.");

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend",
        policy =>
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials(); // needed by the SignalR connection
        });
});


// Secrets are NOT in appsettings.json (it's in git). They come from:
//   - your PC:  dotnet user-secrets set "ConnectionStrings:DefaultConnection" "..."   (Development only)
//   - a server: environment variables ConnectionStrings__DefaultConnection and Jwt__Key
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection is not set. Use 'dotnet user-secrets set' locally or the ConnectionStrings__DefaultConnection environment variable on a server.");

// the token signing key must be long and random: HMAC-SHA256 needs at least 32 bytes
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException(
        "Jwt:Key is missing or shorter than 32 characters. Use 'dotnet user-secrets set' locally or the Jwt__Key environment variable on a server.");

// how long a login token lasts; every login would fail if this were missing
if (!int.TryParse(builder.Configuration["Jwt:ExpireMinutes"], out var jwtMinutes) || jwtMinutes <= 0)
    throw new InvalidOperationException(
        "Jwt:ExpireMinutes must be a positive number of minutes. Set it in appsettings.json or the Jwt__ExpireMinutes environment variable.");

// DbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// JWT

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,

        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],

        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtKey))
    };

    // browsers can't send an Authorization header on a WebSocket, so the SignalR client
    // passes the token as ?access_token=...; accept it only for the hub
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];

            if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments("/hubs/ride"))
                context.Token = accessToken;

            return Task.CompletedTask;
        },

        // Checked on every request: suspended or deleted accounts lose access right away (not only
        // when their token expires), and the role always comes from the database.
        OnTokenValidated = async context =>
        {
            var idValue = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!Guid.TryParse(idValue, out var userId))
            {
                context.Fail("Invalid token");
                return;
            }

            var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var account = await db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.Role, u.IsSuspended, u.IsDeleted })
                .FirstOrDefaultAsync();

            if (account == null || account.IsSuspended || account.IsDeleted)
            {
                context.Fail("Account is not active");
                return;
            }

            // also covers tokens issued before roles existed
            var identity = (ClaimsIdentity)context.Principal!.Identity!;
            foreach (var claim in identity.FindAll(ClaimTypes.Role).ToList())
                identity.RemoveClaim(claim);
            identity.AddClaim(new Claim(ClaimTypes.Role, account.Role.ToString()));
        }
    };
});

// A plain [Authorize] means "a regular user". The admin account only manages the app, so it
// can't post or join rides, chat or rate; it uses the admin endpoints ([Authorize(Roles = "Admin")]).
builder.Services.AddAuthorization(options =>
{
    options.DefaultPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireRole(nameof(UserRole.User))
        .Build();

    options.AddPolicy(AuthPolicies.AnyAccount, policy => policy.RequireAuthenticatedUser());
});

var app = builder.Build();

// Seed DB
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    SeedData.Initialize(context);

    if (blobStorage != null)
        await blobStorage.EnsureContainerAsync();

    // the admin account comes from settings (Admin:Email / Admin:Password via user-secrets or
    // environment variables, never in appsettings.json); created once if it doesn't exist
    var adminEmail = app.Configuration["Admin:Email"];
    var adminPassword = app.Configuration["Admin:Password"];

    if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
    {
        var userService = scope.ServiceProvider.GetRequiredService<IUserService>();
        app.Logger.LogInformation("{Result}", await userService.EnsureAdminAccountAsync(adminEmail, adminPassword));
    }

    // The server sleeps when nobody visits, so a nightly job alone could miss days: also bring the
    // demo data up to date here, before the first request is answered.
    if (demoEnabled)
    {
        try
        {
            var refreshed = await scope.ServiceProvider.GetRequiredService<IDemoService>().RefreshIfNeededAsync();
            app.Logger.LogInformation("Demo data {Result}", refreshed ? "refreshed" : "is up to date");
        }
        catch (Exception ex)
        {
            // the app works without the demo; the background job tries again
            app.Logger.LogError(ex, "Refreshing the demo data failed");
        }
    }
}

// Middleware
// must run first, so everything after it (HTTPS redirect, rate limiter, logging) sees the real visitor
app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseMiddleware<ExceptionMiddleware>();

app.UseHttpsRedirection();

app.UseCors("AllowFrontend");

app.UseRateLimiter();


app.UseAuthentication();
app.UseAuthorization();
// profile pictures at /uploads/<name>: from the blob container in production...
if (blobStorage != null)
{
    app.MapGet("/uploads/{fileName}", async (string fileName, HttpContext http) =>
    {
        var picture = await blobStorage.OpenAsync(fileName);
        if (picture == null)
            return Results.NotFound();

        // browsers must treat it as exactly the image type it claims to be; the names are random
        // and never reused, so browsers may keep a picture for a year
        http.Response.Headers["X-Content-Type-Options"] = "nosniff";
        http.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        return Results.Stream(picture.Value.Content, picture.Value.ContentType);
    }).AllowAnonymous();
}
// ...or from the uploads folder locally
else
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploadsPath),
        RequestPath = "/uploads",
        // browsers must treat these files as exactly the image type they claim to be
        OnPrepareResponse = ctx => ctx.Context.Response.Headers["X-Content-Type-Options"] = "nosniff"
    });
}

// everything else in wwwroot
app.UseStaticFiles();
app.MapControllers();
app.MapHub<RideHub>("/hubs/ride");

// /health/live:  is the app running at all? (no database check, so a short database outage
//                doesn't make Azure restart the app again and again)
// /health/ready: can it serve requests? (includes the database check)
// Both answer one word (Healthy / Unhealthy) with 200 or 503, need no login and reveal no details.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") }).AllowAnonymous();

app.Run();

// lets the integration tests start this app (WebApplicationFactory<Program>); top-level
// statements otherwise make the Program class invisible to other projects
public partial class Program { }
