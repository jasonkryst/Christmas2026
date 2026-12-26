using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NorthPole.Api.Persistence;
using NorthPole.Api.Security;
using NorthPole.Data;
using NorthPole.Data.Entities;
using NorthPole.Data.Services;

namespace NorthPole.Api.Startup;

public static class DatabaseStartup
{
    /// <summary>Migrate (retrying while Postgres boots), seed content, bootstrap the first admin, warm caches.</summary>
    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        var log = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await db.Database.MigrateAsync();
                    break;
                }
                catch (Exception ex) when (attempt < 30)
                {
                    log.LogWarning("Database not ready ({Message}); retry {Attempt}/30 in 2s", ex.GetBaseException().Message, attempt);
                    await Task.Delay(TimeSpan.FromSeconds(2));
                }
            }

            var added = await DatabaseSeeder.SeedContentAsync(db);
            if (added > 0) log.LogInformation("Seeded {Count} starter content items", added);

            // Bring back parties that were running before the restart. Any other game left
            // "playing" can never finish now.
            var live = await app.Services.GetRequiredService<RoomSaver>().RestoreAsync(db, app.Services.GetRequiredService<NorthPole.Core.Rooms.RoomManager>());
            await db.Games.Where(g => g.Status == "playing" && !live.Contains(g.Id)).ExecuteUpdateAsync(s => s.SetProperty(g => g.Status, "abandoned"));

            await BootstrapAdminAsync(db, scope.ServiceProvider, log);
        }

        await app.Services.GetRequiredService<ContentCache>().ReloadAsync();
        await app.Services.GetRequiredService<HostPinService>().InitializeAsync();
        await app.Services.GetRequiredService<GameSettingsStore>().LoadAsync();
        var editions = app.Services.GetRequiredService<EditionService>();
        await editions.LoadAsync();
        // Parties restored while still in the lobby get their host's theme choices back (keeping their games).
        foreach (var room in app.Services.GetRequiredService<NorthPole.Core.Rooms.RoomManager>().Rooms.Where(r => r.Stage == NorthPole.Core.Rooms.RoomStage.Lobby && !r.EditionLocked))
            editions.Offer(room, resetPlaylist: false);
    }

    private static async Task BootstrapAdminAsync(AppDbContext db, IServiceProvider sp, ILogger log)
    {
        if (await db.AdminUsers.AnyAsync()) return;
        var opts = sp.GetRequiredService<IOptions<AdminBootstrapOptions>>().Value;
        var passwords = sp.GetRequiredService<PasswordService>();
        var username = PasswordService.NormalizeUsername(string.IsNullOrWhiteSpace(opts.Username) ? "admin" : opts.Username);
        var password = opts.Password;
        if (PasswordService.ValidatePassword(password) is not null)
        {
            password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(12)).TrimEnd('=').Replace('+', 'x').Replace('/', 'y');
            log.LogWarning("No valid Admin__Password configured. Created admin '{User}' with generated password: {Password}  (change it in the admin panel)", username, password);
        }
        db.AdminUsers.Add(new AdminUser { Username = username, PasswordHash = passwords.Hash(password!) });
        await db.SaveChangesAsync();
        log.LogInformation("Created first admin user '{User}'", username);
    }
}
