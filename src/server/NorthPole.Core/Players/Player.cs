namespace NorthPole.Core.Players;

/// <summary>A person in a room. Survives disconnects so a locked phone can rejoin its seat.</summary>
public sealed class Player
{
    public required Guid Id { get; init; }
    /// <summary>Secret kept in the phone's localStorage; presenting it rejoins this seat.</summary>
    public required string Token { get; init; }
    public required string Name { get; set; }
    public required string Avatar { get; set; }
    public required int JoinOrder { get; init; }
    public int Score { get; set; }
    public bool Connected { get; set; } = true;
    public DateTimeOffset JoinedAt { get; init; }
    /// <summary>Optional id remembered by the phone across parties, for long-term stats.</summary>
    public Guid? ProfileId { get; set; }
}
