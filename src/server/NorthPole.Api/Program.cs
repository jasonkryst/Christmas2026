using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using NorthPole.Api.Endpoints;
using NorthPole.Api.Persistence;
using NorthPole.Api.Realtime;
using NorthPole.Api.Security;
using NorthPole.Api.Startup;
using NorthPole.Core.Abstractions;
using NorthPole.Core.Content;
using NorthPole.Core.Games;
using NorthPole.Core.Rooms;
using NorthPole.Data;

// The built client lands in wwwroot (Docker copies it there). In development it may not exist yet;
// make sure it does so static-file hosting doesn't refuse to start.
Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"));

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------- configuration
builder.Services.Configure<PartyOptions>(builder.Configuration.GetSection("Party"));
builder.Services.Configure<AdminBootstrapOptions>(builder.Configuration.GetSection("Admin"));

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Host=localhost;Port=5432;Database=northpole;Username=northpole;Password=northpole";
builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));

// ---------------------------------------------------------------- game engine
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton(GameCatalog.CreateDefault());
builder.Services.AddSingleton<ContentCache>();
builder.Services.AddSingleton<IContentSource>(sp => sp.GetRequiredService<ContentCache>());
builder.Services.AddSingleton<GameSettingsStore>();
builder.Services.AddSingleton<IGameSettingsSource>(sp => sp.GetRequiredService<GameSettingsStore>());
builder.Services.AddSingleton<DbWriteQueue>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<DbWriteQueue>());
builder.Services.AddSingleton<IRoomObserver, GameRecorder>();
builder.Services.AddSingleton<RoomManager>();
builder.Services.AddSingleton<RoomSaver>();
builder.Services.AddSingleton<ConnectionRegistry>();
builder.Services.AddHostedService<RoomTicker>();
builder.Services.AddSignalR(o =>
{
    o.MaximumReceiveMessageSize = 64 * 1024;
    o.KeepAliveInterval = TimeSpan.FromSeconds(10);
    o.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
});

// ---------------------------------------------------------------- security
builder.Services.AddSingleton<PasswordService>();
builder.Services.AddSingleton<HostPinService>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "northpole.admin";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.SlidingExpiration = true;
        // An API: answer 401/403 instead of redirecting to a login page.
        o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
    });
builder.Services.AddAuthorization();
var keysPath = builder.Configuration["DataProtection:KeysPath"];
var dataProtection = builder.Services.AddDataProtection().SetApplicationName("NorthPole");
// In Docker, keep keys on a volume so admin logins survive container restarts.
if (!string.IsNullOrWhiteSpace(keysPath)) dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    static string Ip(HttpContext c) => c.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    // Logins and room creation: slow brute force right down.
    o.AddPolicy("strict", c => RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    // Room-code lookups: generous for a family sharing one Wi-Fi IP, but no code scanning.
    o.AddPolicy("lookup", c => RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1) }));
});

// Behind Nginx Proxy Manager: trust X-Forwarded-* so rate limits see real client IPs and HTTPS is detected.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);

var app = builder.Build();

app.UseForwardedHeaders();
await app.InitializeDatabaseAsync();

app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        // Vite fingerprints /assets/*; cache them forever. Everything else revalidates.
        if (ctx.Context.Request.Path.StartsWithSegments("/assets"))
            ctx.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
    },
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapPublicEndpoints();
app.MapAdminEndpoints();
app.MapHub<GameHub>("/hub");
app.MapFallback("/api/{**rest}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();

/// <summary>Exposed for integration tests.</summary>
public partial class Program;
