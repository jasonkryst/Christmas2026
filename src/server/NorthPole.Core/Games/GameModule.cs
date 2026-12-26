using System.Text.Json;
using NorthPole.Core.Players;

namespace NorthPole.Core.Games;

/// <summary>
/// Base class for a mini-game. One instance runs one round. The room calls these
/// members under its lock, so implementations need no thread-safety of their own.
///
/// Lifecycle: Attach → Start → (OnAction | Tick | Skip)* → IsFinished.
/// Views are plain objects serialised to camelCase JSON for the TV and each phone.
/// </summary>
public abstract class GameModule
{
    public abstract GameInfo Info { get; }

    /// <summary>Numbers an admin may tune for this game (see docs/admin.md). Defaults apply when unset.</summary>
    public virtual IReadOnlyList<GameSetting> Settings => [];

    /// <summary>The admin's value for a declared setting, clamped to its range, or its default.</summary>
    protected int Setting(string key)
    {
        var s = Settings.FirstOrDefault(x => x.Key == key) ?? throw new ArgumentException($"{Info.Id} declares no setting '{key}'.");
        return Ctx.SettingOverride(key) is { } v ? Math.Clamp(v, s.Min, s.Max) : s.Default;
    }

    protected RoundContext Ctx { get; private set; } = null!;

    /// <summary>Current phase name; the client switches UI on it.</summary>
    public string Phase { get; private set; } = "";

    public DateTimeOffset? PhaseEndsAt { get; private set; }

    /// <summary>True while the phase's end time must stay secret (e.g. a hidden catch moment): no timer is sent.</summary>
    protected virtual bool PhaseTimerIsSecret => false;

    /// <summary>What the TV and phones are told about the phase timer.</summary>
    public DateTimeOffset? VisiblePhaseEndsAt => PhaseTimerIsSecret ? null : PhaseEndsAt;

    public bool IsFinished { get; private set; }

    internal void Attach(RoundContext ctx) => Ctx = ctx;

    public abstract void Start();

    public virtual void OnAction(Player player, string action, JsonElement data) { }

    /// <summary>Called ~10x a second.</summary>
    public void Tick()
    {
        if (IsFinished) return;
        if (PhaseEndsAt is { } end && Ctx.Now >= end)
        {
            PhaseEndsAt = null;
            OnPhaseTimeout();
        }
        if (!IsFinished) OnTick();
    }

    /// <summary>Head Elf pressed "skip / next": behave as if the timer ran out.</summary>
    public void Skip()
    {
        if (IsFinished) return;
        PhaseEndsAt = null;
        OnPhaseTimeout();
    }

    protected virtual void OnTick() { }

    /// <summary>The current phase's timer expired (or was skipped). Move on.</summary>
    protected abstract void OnPhaseTimeout();

    /// <summary>Optional on-demand data (e.g. a full drawing) outside the regular snapshot.</summary>
    public virtual object? Query(string what) => null;

    public abstract object HostView();

    public abstract object PlayerView(Player player);

    protected void SetPhase(string phase, double seconds)
    {
        Phase = phase;
        PhaseEndsAt = Ctx.Now.AddSeconds(seconds * Ctx.TimeScale);
        Ctx.MarkDirty();
    }

    /// <summary>A phase with a fixed, un-scaled duration (countdowns, reveals that must be snappy).</summary>
    protected void SetPhaseExact(string phase, double seconds)
    {
        Phase = phase;
        PhaseEndsAt = Ctx.Now.AddSeconds(seconds);
        Ctx.MarkDirty();
    }

    protected void Finish()
    {
        IsFinished = true;
        PhaseEndsAt = null;
        Ctx.MarkDirty();
    }

    /// <summary>Ends the current phase now (e.g. everyone has answered).</summary>
    protected void EndPhaseEarly()
    {
        PhaseEndsAt = null;
        OnPhaseTimeout();
    }

    protected static string? GetString(JsonElement data, string name, int maxLength = 60)
    {
        if (data.ValueKind != JsonValueKind.Object || !data.TryGetProperty(name, out var v)) return null;
        var s = v.ValueKind switch
        {
            JsonValueKind.String => v.GetString(),
            JsonValueKind.Number => v.GetRawText(),
            _ => null
        };
        if (s is null) return null;
        s = s.Trim();
        return s.Length > maxLength ? s[..maxLength] : s;
    }

    protected static int? GetInt(JsonElement data, string name)
    {
        if (data.ValueKind != JsonValueKind.Object || !data.TryGetProperty(name, out var v)) return null;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i)) return i;
        if (v.ValueKind == JsonValueKind.String && int.TryParse(v.GetString(), out i)) return i;
        return null;
    }

    protected static double? GetDouble(JsonElement data, string name)
    {
        if (data.ValueKind != JsonValueKind.Object || !data.TryGetProperty(name, out var v)) return null;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d)) return d;
        if (v.ValueKind == JsonValueKind.String && double.TryParse(v.GetString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d)) return d;
        return null;
    }

    protected static Guid? GetGuid(JsonElement data, string name) =>
        Guid.TryParse(GetString(data, name, 64), out var g) ? g : null;

    /// <summary>Tiny public projection of a player for views.</summary>
    protected static object Who(Player p) => new { id = p.Id, name = p.Name, avatar = p.Avatar };

    protected static long Ms(DateTimeOffset? t) => t?.ToUnixTimeMilliseconds() ?? 0;
}
