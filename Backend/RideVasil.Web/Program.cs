using Microsoft.AspNetCore.Authentication.JwtBearer;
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
                message = missing ? $"{field} is required" : $"{field} has an invalid value"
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

// live chat messages + notification pings over /hubs/ride
builder.Services.AddSignalR();
builder.Services.AddScoped<IRealtimeNotifier, SignalRRealtimeNotifier>();

// completes / cancels rides automatically 6 hours after departure (checks every 15 minutes)
builder.Services.AddHostedService<RideAutoFinishService>();

// reminds drivers and passengers 2 hours before departure (checks every 5 minutes)
builder.Services.AddHostedService<RideReminderService>();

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

    // same JSON shape as ExceptionMiddleware
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsync(
            "{\"statusCode\":429,\"message\":\"Too many login attempts. Please wait a minute and try again.\"}",
            cancellationToken);
    };
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend",
        policy =>
        {
            policy.WithOrigins("http://localhost:5173", "http://localhost:5174")
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials(); // needed by the SignalR connection
        });
});


// DbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// JWT
var jwtKey = builder.Configuration["Jwt:Key"];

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

    // the admin account comes from settings (Admin:Email / Admin:Password via user-secrets or
    // environment variables, never in appsettings.json); created once if it doesn't exist
    var adminEmail = app.Configuration["Admin:Email"];
    var adminPassword = app.Configuration["Admin:Password"];

    if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
    {
        var userService = scope.ServiceProvider.GetRequiredService<IUserService>();
        app.Logger.LogInformation("{Result}", await userService.EnsureAdminAccountAsync(adminEmail, adminPassword));
    }
}

// Middleware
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
app.UseStaticFiles();
app.MapControllers();
app.MapHub<RideHub>("/hubs/ride");

app.Run();
