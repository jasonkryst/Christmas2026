using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NorthPole.Api.Startup;
using NorthPole.Data;
using NorthPole.Data.Entities;

namespace NorthPole.Api.Security;

/// <summary>
/// The optional PIN needed to start a party on a TV. Stored hashed in settings; the
/// Party:HostPin config value seeds it on first run. No PIN = anyone may host.
/// </summary>
public sealed class HostPinService(IServiceScopeFactory scopes, PasswordService passwords, IOptions<PartyOptions> options)
{
    public const string SettingKey = "host-pin-hash";
    private volatile string? _hash;
    private volatile bool _loaded;

    public bool IsRequired => _hash is not null;

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var setting = await db.Settings.FirstOrDefaultAsync(s => s.Key == SettingKey, ct);
        if (setting is null && !string.IsNullOrWhiteSpace(options.Value.HostPin))
        {
            setting = new AppSetting { Key = SettingKey, Value = passwords.Hash(options.Value.HostPin.Trim()) };
            db.Settings.Add(setting);
            await db.SaveChangesAsync(ct);
        }
        _hash = string.IsNullOrEmpty(setting?.Value) ? null : setting.Value;
        _loaded = true;
    }

    public bool Check(string? pin)
    {
        if (!_loaded || _hash is null) return true;
        return !string.IsNullOrWhiteSpace(pin) && passwords.Verify(_hash, pin.Trim());
    }

    /// <summary>Sets (or clears, when null/empty) the PIN.</summary>
    public async Task SetAsync(string? pin, CancellationToken ct = default)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var setting = await db.Settings.FirstOrDefaultAsync(s => s.Key == SettingKey, ct);
        var value = string.IsNullOrWhiteSpace(pin) ? "" : passwords.Hash(pin.Trim());
        if (setting is null) db.Settings.Add(new AppSetting { Key = SettingKey, Value = value });
        else { setting.Value = value; setting.UpdatedAt = DateTimeOffset.UtcNow; }
        await db.SaveChangesAsync(ct);
        _hash = value.Length == 0 ? null : value;
    }
}
