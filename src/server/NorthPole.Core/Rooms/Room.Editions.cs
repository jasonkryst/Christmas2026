using NorthPole.Core.Editions;
using NorthPole.Core.Games;

namespace NorthPole.Core.Rooms;

/// <summary>
/// The party's edition (Christmas, Party Night…): its words, avatars, game names and content.
/// Picked when the room is created; the host may switch in the lobby (within what the admin
/// allows) until the first game starts. After that it's fixed for the life of the room.
/// </summary>
public sealed partial class Room
{
    public Edition Edition { get; private set; }

    /// <summary>True once the first game has started: the edition can no longer change.</summary>
    public bool EditionLocked { get; private set; }

    private IReadOnlyList<Edition> _editionOptions = [];
    private string? _suggestedEdition;
    private string _editionReason = "";
    private Func<Edition, IReadOnlyList<string>>? _gamesFor;

    private string Host => Edition.Word("host");

    /// <summary>A game's info as this party's edition presents it.</summary>
    private GameInfo Info(string gameId) => Edition.Skin(_catalog.Info(gameId));

    private List<string> DefaultGames(Edition e)
    {
        var games = (_gamesFor?.Invoke(e) ?? e.Games).Where(_catalog.Contains).Distinct().Take(MaxRounds).ToList();
        return games.Count > 0 ? games : _catalog.All.Select(g => g.Id).ToList();
    }

    /// <summary>
    /// What the host may switch to in the lobby, set by whoever created the room.
    /// <paramref name="gamesFor"/> gives an edition's default games (admin overrides included).
    /// </summary>
    public void OfferEditions(IReadOnlyList<Edition> options, string? suggested, string reason, Func<Edition, IReadOnlyList<string>>? gamesFor = null, bool resetPlaylist = true)
    {
        lock (_sync)
        {
            _editionOptions = options;
            _suggestedEdition = suggested;
            _editionReason = reason;
            _gamesFor = gamesFor;
            if (resetPlaylist && Stage == RoomStage.Lobby && !EditionLocked) _playlist = DefaultGames(Edition);
            MarkDirty();
        }
    }

    /// <summary>The host switches edition in the lobby. Returns an error, or null.</summary>
    public string? ChooseEdition(Guid byPlayer, string? editionId)
    {
        lock (_sync)
        {
            Touch();
            if (HeadElf()?.Id != byPlayer) return $"Only the {Host} can change the theme.";
            if (Stage != RoomStage.Lobby || EditionLocked) return "The theme is fixed once the party has started.";
            var next = _editionOptions.FirstOrDefault(e => e.Id.Equals(editionId, StringComparison.OrdinalIgnoreCase));
            if (next is null) return "That theme isn't available right now.";
            if (next.Id == Edition.Id) return null;
            Edition = next;
            _playlist = DefaultGames(next);
            // Keep avatars that exist in the new edition; give everyone else a free one, in join order.
            foreach (var p in _players.OrderBy(p => p.JoinOrder))
            {
                if (next.IsAvatar(p.Avatar) && _players.Count(x => x.Avatar == p.Avatar) == 1) continue;
                var taken = _players.Where(x => x != p).Select(x => x.Avatar).ToHashSet();
                p.Avatar = next.Avatars.FirstOrDefault(a => !taken.Contains(a)) ?? next.Avatars[0];
            }
            MarkDirty();
            Changed();
            return null;
        }
    }

    /// <summary>Every game for the host's picker, named as this edition names them.</summary>
    private object LobbyCatalog()
    {
        var native = DefaultGames(Edition).Concat(Edition.Games).Concat(Edition.Skins.Keys).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var defaults = DefaultGames(Edition);
        return _catalog.All.Select(g =>
        {
            var info = Edition.Skin(g);
            var isNative = native.Contains(g.Id);
            var home = isNative ? null : EditionCatalog.Shared.All.FirstOrDefault(e => e.Games.Contains(g.Id));
            return new
            {
                id = info.Id,
                name = info.Name,
                icon = info.Icon,
                tagline = info.Tagline,
                howTo = info.HowTo,
                minPlayers = info.MinPlayers,
                approxMinutes = info.ApproxMinutes,
                recommended = defaults.Contains(g.Id),
                // A game themed for another edition (e.g. a Christmas game at Party Night).
                themedFor = home is null ? null : $"{home.Emoji} {home.Label}",
            };
        }).ToList();
    }

    private object EditionChoiceView() => new
    {
        current = Edition.Id,
        reason = _editionReason,
        suggested = _suggestedEdition,
        locked = EditionLocked,
        options = _editionOptions.Select(e => new { id = e.Id, label = e.Label, emoji = e.Emoji }),
    };
}
