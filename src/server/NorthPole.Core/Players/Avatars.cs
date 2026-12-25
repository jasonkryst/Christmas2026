namespace NorthPole.Core.Players;

/// <summary>Festive avatars. Ids are stable; the client maps them to art (emoji) and colours.</summary>
public static class Avatars
{
    public static readonly IReadOnlyList<string> All =
    [
        "reindeer", "snowman", "gingerbread", "penguin", "polar-bear", "elf",
        "santa", "owl", "fox", "moose", "cookie", "star", "tree", "present"
    ];

    public static bool IsValid(string? id) => id is not null && All.Contains(id);
}
