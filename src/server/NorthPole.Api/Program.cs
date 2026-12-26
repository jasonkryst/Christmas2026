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
builder.Services.Configure<AnalyticsOptions>(builder.Configuration.GetSection("Analytics"));
var analyticsId = builder.Configuration.GetSection("Analytics").Get<AnalyticsOptions>()?.ValidMeasurementId;
if (!string.IsNullOrWhiteSpace(builder.Configuration["Analytics:GoogleMeasurementId"]) && analyticsId is null)
    Console.WriteLine("Analytics: GA_MEASUREMENT_ID doesn't look like a GA4 ID (G-XXXXXXX); analytics is off.");

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Host=localhost;Port=5432;Database=northpole;Username=northpole;Password=northpole";
builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));

// ---------------------------------------------------------------- game engine
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton(GameCatalog.CreateDefault());
builder.Services.AddSingleton<ContentCache>();
builder.Services.AddSingleton<IContentSource>(sp => sp.GetRequiredService<ContentCache>());
builder.Services.AddSingleton<GameSettingsStore>();
builder.Services.AddSingleton<EditionService>();
builder.Services.AddSingleton<GamePopularity>();
builder.Services.AddSingleton<IGameSettingsSource>(sp => sp.GetRequiredService<GameSettingsStore>());
builder.Services.AddSingleton<DbWriteQueue>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<DbWriteQueue>());
builder.Services.AddSingleton<IRoomObserver, GameRecorder>();
builder.Services.AddSingleton<RoomManager>();
builder.Services.AddSingleton<RoomSaver>();
builder.Services.AddSingleton<ConnectionRegistry>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<HubGuard>();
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
    // Only believe X-Forwarded-* from the proxy's side of the network (Docker networks, the LAN,
    // loopback). Someone reaching the app port directly from the internet can't fake their IP
    // to slip past the rate limits.
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
    foreach (var net in new[] { "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "127.0.0.0/8", "100.64.0.0/10", "::1/128", "fc00::/7", "fe80::/10" })
        o.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(net));
});

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);

var app = builder.Build();

app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.Use((ctx, next) => SecurityHeaders(ctx, next, analyticsId is not null));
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
public partial class Program
{
    /// <summary>
    /// Browser hardening on every response. The CSP allows only this site's own scripts, styles,
    /// fonts and WebSocket; inline styles are allowed because React sets some style attributes.
    /// With Google Analytics configured, Google's tag script and its collection endpoints are allowed too.
    /// </summary>
    internal static Task SecurityHeaders(HttpContext ctx, Func<Task> next, bool analytics = false)
    {
        var h = ctx.Response.Headers;
        // Only host-name characters, so an odd Host header can't add CSP directives.
        var host = new string((ctx.Request.Host.Value ?? "").Where(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or ':' or '[' or ']').ToArray());
        h["X-Content-Type-Options"] = "nosniff";
        h["X-Frame-Options"] = "SAMEORIGIN";
        h["Referrer-Policy"] = "same-origin";
        h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=(), usb=()";
        h["Cross-Origin-Opener-Policy"] = "same-origin";
        // Google's documented GA4 CSP: the tag loads from googletagmanager.com and sends hits to
        // the (regional) google-analytics.com / analytics.google.com collectors.
        var gaScript = analytics ? " https://*.googletagmanager.com" : "";
        var gaConnect = analytics ? " https://*.google-analytics.com https://*.analytics.google.com https://*.googletagmanager.com" : "";
        var gaImg = analytics ? " https://*.google-analytics.com https://*.googletagmanager.com" : "";
        h["Content-Security-Policy"] =
            $"default-src 'self'; script-src 'self'{gaScript}; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:{gaImg}; " +
            $"font-src 'self' data:; connect-src 'self' wss://{host} ws://{host}{gaConnect}; media-src 'self' blob: data:; " +
            "object-src 'none'; base-uri 'self'; form-action 'self'; frame-src 'self'; frame-ancestors 'self'";
        return next();
    }
}
