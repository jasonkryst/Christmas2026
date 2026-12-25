namespace NorthPole.Api.Startup;

/// <summary>Bound from configuration section "Party" (env vars: Party__HostPin, etc.).</summary>
public sealed class PartyOptions
{
    /// <summary>Initial host PIN, used only until an admin sets one in the admin panel. Empty = anyone can host.</summary>
    public string? HostPin { get; set; }
}

/// <summary>Bound from "Admin" (env: Admin__Username / Admin__Password). Creates the first admin if none exist.</summary>
public sealed class AdminBootstrapOptions
{
    public string? Username { get; set; }
    public string? Password { get; set; }
}
