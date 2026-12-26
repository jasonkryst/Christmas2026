using System.Text.Json;
using NorthPole.Core.Abstractions;
using NorthPole.Core.Content;
using NorthPole.Core.Editions;
using NorthPole.Core.Games;
using NorthPole.Core.Rooms;
using NorthPole.Core.Tests.Support;

namespace NorthPole.Core.Tests.Editions;

public class DateRuleTests
{
    [Theory]
    [InlineData("12-25", 2027, "2027-12-25")]
    [InlineData("easter", 2027, "2027-03-28")]
    [InlineData("easter", 2028, "2028-04-16")]
    [InlineData("easter-21d", 2027, "2027-03-07")]
    [InlineData("nov-thu-4", 2027, "2027-11-25")]
    [InlineData("nov-thu-4", 2028, "2028-11-23")]
    [InlineData("nov-thu-4+1d", 2027, "2027-11-26")]
    [InlineData("nov-thu-4+3d", 2027, "2027-11-28")]
    [InlineData("may-mon-last", 2027, "2027-05-31")]
    [InlineData("02-29", 2027, "2027-02-28")]
    [InlineData("12-31+1d", 2027, "2028-01-01")]
    public void Rules_land_on_the_right_day(string rule, int year, string expected) =>
        Assert.Equal(DateOnly.Parse(expected), DateRule.Parse(rule).In(year));

    [Theory]
    [InlineData("13-01")]
    [InlineData("02-30")]
    [InlineData("christmas")]
    [InlineData("nov-xyz-4")]
    [InlineData("")]
    public void Bad_rules_are_rejected_with_a_message(string rule)
    {
        Assert.False(DateRule.TryParse(rule, out _, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }
}

public class EditionCatalogTests
{
    [Fact]
    public void Built_in_editions_are_valid() =>
        Assert.Empty(EditionCatalog.Shared.Validate(GameCatalog.CreateDefault()));

    [Fact]
    public void Christmas_is_the_default_and_party_night_has_no_calendar()
    {
        Assert.Equal("christmas", EditionCatalog.Shared.Default.Id);
        Assert.Null(EditionCatalog.Shared.Get("party-night").Calendar);
    }

    private static readonly string[] HolidayWords =
        ["christmas", "xmas", "santa", "claus", " elf", "elves", "reindeer", "sleigh", "north pole", "mistletoe", "jingle", "gingerbread", "tinsel", "carol", "rudolph", "grinch", "stocking", "yule"];

    private static void AssertNeutral(string what, string? text)
    {
        if (text is null) return;
        foreach (var w in HolidayWords)
            Assert.False(System.Text.RegularExpressions.Regex.IsMatch(text, $@"\b{w.Trim()}", System.Text.RegularExpressions.RegexOptions.IgnoreCase), $"{what} mentions '{w.Trim()}': {text}");
    }

    [Fact]
    public void Party_night_never_mentions_christmas()
    {
        var e = EditionCatalog.Shared.Get("party-night");
        foreach (var (k, v) in e.Words) AssertNeutral($"word {k}", v);
        foreach (var m in e.Missions) AssertNeutral("mission", m);
        foreach (var a in e.Awards.Values) { AssertNeutral("award", a.Title); AssertNeutral("award", a.Why); }
        foreach (var n in e.QuickNotes) AssertNeutral("quick note", n);
        foreach (var g in e.Games.Select(id => e.Skin(GameCatalog.CreateDefault().Info(id))))
        {
            AssertNeutral($"{g.Id} name", g.Name);
            AssertNeutral($"{g.Id} tagline", g.Tagline);
            foreach (var h in g.HowTo) AssertNeutral($"{g.Id} how-to", h);
        }
        foreach (var item in SeedContent.Packs.SelectMany(p => p.Items).Where(i => i.In("party-night")))
        {
            AssertNeutral($"{item.GameType} prompt", item.Prompt);
            AssertNeutral($"{item.GameType} answer", item.Answer);
            AssertNeutral($"{item.GameType} note", item.Note);
        }
    }

    [Fact]
    public void Party_night_has_enough_content_for_its_games()
    {
        var games = GameCatalog.CreateDefault();
        var e = EditionCatalog.Shared.Get("party-night");
        foreach (var id in e.Games.Where(id => games.Info(id).UsesContent && id != "elf-telephone"))
            Assert.True(SeedContent.For(id).Count(i => i.In(e.Id)) >= 8, $"{id} needs at least 8 Party Night items");
        Assert.True(SeedContent.For("ticker-facts").Count(i => i.In(e.Id)) >= 10);
    }

    [Fact]
    public void Original_seed_ids_are_unchanged_and_default_to_christmas()
    {
        var first = SeedContent.Packs.Single(p => p.Pack == "christmas" && p.GameType == "reindeer-quiz").Items[0];
        Assert.Equal(["christmas"], first.Editions);
        Assert.False(first.In("party-night"));
        var pack = SeedContent.Packs.Single(p => p.Pack == "party-night" && p.GameType == "reindeer-quiz");
        Assert.All(pack.Items, i => Assert.Equal(["party-night"], i.Editions));
    }
}

public class EditionResolverTests
{
    private static readonly DateTimeOffset Now = new(2027, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private static Edition Make(string id, EditionCalendar? cal) => new()
    {
        Id = id, Name = id, Label = id, Emoji = "*", Calendar = cal, Avatars = [], Games = [],
        Words = new Dictionary<string, string>(), Awards = new Dictionary<string, AwardText>(), Missions = [], QuickNotes = [], Reactions = [],
    };

    /// <summary>The planned calendar, with overlapping handover days.</summary>
    private static EditionResolver Planned() => new(new EditionCatalog(
    [
        Make("christmas", new("12-25", "nov-thu-4+1d", "12-26")),
        Make("thanksgiving", new("nov-thu-4", "11-02", "nov-thu-4+3d")),
        Make("nye", new("12-31", "12-26", "01-01")),
        Make("easter", new("easter", "easter-21d", "easter+1d")),
        Make("party-night", null),
    ]));

    [Theory]
    [InlineData("2027-07-04", "party-night", "fallback")]
    [InlineData("2027-03-07", "easter", "calendar")]
    [InlineData("2027-03-29", "easter", "calendar")]
    [InlineData("2027-03-30", "party-night", "fallback")]
    [InlineData("2027-11-24", "thanksgiving", "calendar")]
    [InlineData("2027-11-27", "thanksgiving", "calendar")] // leftovers weekend beats Christmas, 28 days away
    [InlineData("2027-11-28", "thanksgiving", "calendar")]
    [InlineData("2027-11-29", "christmas", "calendar")]
    [InlineData("2027-12-26", "christmas", "calendar")] // 1 day after (score 2) beats NYE 5 days away
    [InlineData("2027-12-27", "nye", "calendar")]       // 2 days after (score 4) ties NYE 4 days away: upcoming wins
    [InlineData("2027-12-31", "nye", "calendar")]
    [InlineData("2028-01-01", "nye", "calendar")]       // window crosses New Year
    [InlineData("2028-01-02", "party-night", "fallback")]
    public void Calendar_picks_the_nearest_holiday(string date, string expected, string source)
    {
        var d = Planned().Resolve(EditionSettings.Default, DateOnly.Parse(date), Now);
        Assert.Equal(expected, d.Edition.Id);
        Assert.Equal(source, d.Source);
        Assert.False(string.IsNullOrWhiteSpace(d.Reason));
    }

    [Fact]
    public void Overlaps_list_every_in_season_edition_and_explain()
    {
        var d = Planned().Resolve(EditionSettings.Default, new DateOnly(2027, 11, 27), Now);
        Assert.Equal(["thanksgiving", "christmas"], d.InSeason.Select(c => c.Edition.Id));
        Assert.Contains("nearest holiday wins", d.Reason);
    }

    [Fact]
    public void Built_in_christmas_runs_through_twelfth_night()
    {
        var r = new EditionResolver(EditionCatalog.Shared);
        Assert.Equal("christmas", r.Resolve(EditionSettings.Default, new DateOnly(2027, 1, 6), Now).Edition.Id);
        Assert.Equal("party-night", r.Resolve(EditionSettings.Default, new DateOnly(2027, 1, 7), Now).Edition.Id);
        Assert.Equal("party-night", r.Resolve(EditionSettings.Default, new DateOnly(2027, 11, 25), Now).Edition.Id);
        Assert.Equal("christmas", r.Resolve(EditionSettings.Default, new DateOnly(2027, 11, 26), Now).Edition.Id);
    }

    [Fact]
    public void Env_pin_beats_forced_which_beats_the_calendar()
    {
        var r = Planned();
        var forced = EditionSettings.Default with { Forced = "easter", ForcedUntil = Now.AddDays(1) };
        var day = new DateOnly(2027, 12, 20);
        Assert.Equal("easter", r.Resolve(forced, day, Now).Edition.Id);
        Assert.Equal("forced", r.Resolve(forced, day, Now).Source);
        Assert.Equal("nye", r.Resolve(forced, day, Now, envPin: "nye").Edition.Id);
        Assert.Equal("christmas", r.Resolve(forced, day, Now.AddDays(2)).Edition.Id); // expired
    }

    [Fact]
    public void Disabled_editions_are_skipped_and_the_fallback_is_configurable()
    {
        var r = Planned();
        var s = EditionSettings.Default with { Enabled = new() { ["christmas"] = false }, Fallback = "easter" };
        var d = r.Resolve(s, new DateOnly(2027, 12, 20), Now);
        Assert.Equal("easter", d.Edition.Id);
        Assert.Equal("fallback", d.Source);
    }

    [Fact]
    public void Admins_can_move_a_window()
    {
        var s = EditionSettings.Default with { Calendars = new() { ["easter"] = new("easter", "07-01", "07-10") } };
        Assert.Equal("easter", Planned().Resolve(s, new DateOnly(2027, 7, 4), Now).Edition.Id);
    }

    [Fact]
    public void Host_options_follow_the_admin_setting()
    {
        var r = Planned();
        var day = new DateOnly(2027, 12, 26);
        var d = r.Resolve(EditionSettings.Default, day, Now);
        Assert.Equal(5, r.HostOptions(EditionSettings.Default, d).Count);
        var inSeason = EditionSettings.Default with { HostChoice = HostChoice.InSeason };
        Assert.Equal(["christmas", "nye"], r.HostOptions(inSeason, d).Select(e => e.Id));
        Assert.Empty(r.HostOptions(EditionSettings.Default with { HostChoice = HostChoice.Off }, d));
        Assert.Empty(r.HostOptions(EditionSettings.Default, r.Resolve(EditionSettings.Default, day, Now, envPin: "easter")));
    }

    [Fact]
    public void Next_change_finds_the_next_handover()
    {
        var next = Planned().NextChange(EditionSettings.Default, new DateOnly(2027, 12, 20), Now);
        Assert.Equal((new DateOnly(2027, 12, 27), "nye"), (next!.Value.Date, next.Value.Edition.Id));
    }
}

public class RoomEditionTests
{
    private static readonly Edition Party = EditionCatalog.Shared.Get("party-night");
    private static readonly Edition Christmas = EditionCatalog.Shared.Default;

    private static Room NewRoom(Edition? e = null, IContentSource? content = null) =>
        new("TEST", GameCatalog.CreateDefault(), new FakeClock(), content ?? new EmptyContent(), edition: e);

    private static JsonElement View(object? v) => JsonSerializer.SerializeToElement(v);

    [Fact]
    public void Reactions_follow_the_edition()
    {
        var party = NewRoom(Party);
        var bo = party.Join("Bo", null).Player!;
        Assert.False(party.React(bo.Id, "🎄"));
        Assert.True(party.React(bo.Id, "🎉"));

        var xmas = NewRoom();
        var di = xmas.Join("Di", null).Player!;
        Assert.True(xmas.React(di.Id, "🎄"));
    }

    [Fact]
    public void Party_night_rooms_use_its_words_avatars_and_games()
    {
        var room = NewRoom(Party);
        var bo = room.Join("Bo", null).Player!;
        Assert.Contains(bo.Avatar, Party.Avatars);
        Assert.Equal(Party.Games, room.Playlist);
        var host = View(room.HostView());
        Assert.Equal("party-night", host.GetProperty("edition").GetString());
        Assert.Contains("arrived at the party", host.GetProperty("news")[0].GetProperty("text").GetString());
        Assert.Equal("Quick Quiz", host.GetProperty("playlist")[0].GetProperty("Name").GetString());
        Assert.Equal("Only the Party Captain can start the party.", room.StartGame(Guid.NewGuid()));
    }

    [Fact]
    public void Christmas_wording_is_unchanged()
    {
        var room = NewRoom();
        room.Join("Bo", null);
        Assert.Equal("🎄 Bo just hung their ornament on the tree!", View(room.HostView()).GetProperty("news")[0].GetProperty("text").GetString());
        Assert.Equal(GameCatalog.CreateDefault().All.Select(g => g.Id), room.Playlist);
    }

    [Fact]
    public void Content_is_drawn_for_the_party_edition()
    {
        var content = new ListContent(
            new ContentItem(Guid.NewGuid(), "naughty-or-nice", "Christmas only", null, [], null, ["nice"], ["christmas"]),
            new ContentItem(Guid.NewGuid(), "naughty-or-nice", "Party only", null, [], null, ["nice"], ["party-night"]),
            new ContentItem(Guid.NewGuid(), "naughty-or-nice", "Anyone", null, [], null, ["nice"], []));
        var h = new PartyHarness(content);
        h.Start("naughty-or-nice");
        var prompts = Enumerable.Range(0, 6).Select(_ => h.Prompt()).Where(p => p is not null).ToHashSet();
        Assert.DoesNotContain("Christmas only", prompts);
        Assert.NotEmpty(prompts);
    }

    [Fact]
    public void Host_can_switch_edition_in_the_lobby_until_the_party_starts()
    {
        var room = NewRoom();
        var host = room.Join("Host", "reindeer").Player!;
        var guest = room.Join("Guest", "santa").Player!;
        Assert.Equal("That theme isn't available right now.", room.ChooseEdition(host.Id, "party-night"));
        room.OfferEditions([Christmas, Party], "party-night", "test");
        Assert.NotNull(room.ChooseEdition(guest.Id, "party-night"));
        Assert.Null(room.ChooseEdition(host.Id, "party-night"));
        Assert.Equal("party-night", room.Edition.Id);
        Assert.Equal(Party.Games, room.Playlist);
        Assert.All(room.Players, p => Assert.Contains(p.Avatar, Party.Avatars));
        Assert.Equal(2, room.Players.Select(p => p.Avatar).Distinct().Count());
        var choice = View(room.PlayerView(host.Id)).GetProperty("editionChoice");
        Assert.Equal("party-night", choice.GetProperty("current").GetString());

        Assert.Null(room.StartGame(host.Id));
        Assert.NotNull(room.ChooseEdition(host.Id, "christmas"));
        Assert.True(room.EditionLocked);
    }

    [Fact]
    public void Games_from_another_edition_can_be_added_and_are_labelled()
    {
        var room = NewRoom(Party);
        var host = room.Join("Host", null).Player!;
        Assert.Null(room.Configure(host.Id, ["snowball-showdown", "reindeer-quiz"], null));
        Assert.Equal(["snowball-showdown", "reindeer-quiz"], room.Playlist);
        var catalog = View(room.PlayerView(host.Id)).GetProperty("catalog").EnumerateArray().ToList();
        var snow = catalog.Single(g => g.GetProperty("id").GetString() == "snowball-showdown");
        Assert.Equal("🎄 Christmas", snow.GetProperty("themedFor").GetString());
        Assert.False(snow.GetProperty("recommended").GetBoolean());
        var quiz = catalog.Single(g => g.GetProperty("id").GetString() == "reindeer-quiz");
        Assert.Equal(JsonValueKind.Null, quiz.GetProperty("themedFor").ValueKind);
        Assert.True(quiz.GetProperty("recommended").GetBoolean());
    }

    [Fact]
    public void Edition_survives_save_and_restore_and_old_saves_are_christmas()
    {
        var room = NewRoom(Party);
        room.Join("Bo", null);
        var state = room.ExportState();
        Assert.Equal("party-night", state.Edition);
        var back = Room.Restore(state, GameCatalog.CreateDefault(), new FakeClock(), new EmptyContent());
        Assert.Equal("party-night", back.Edition.Id);

        var json = JsonSerializer.Serialize(state);
        var old = JsonSerializer.Deserialize<RoomState>(json.Replace("\"Edition\":\"party-night\",", ""))!;
        Assert.Equal("christmas", old.Edition);
    }

    /// <summary>A one-game Party Night room for checking drawn content.</summary>
    private sealed class PartyHarness(IContentSource content)
    {
        private readonly FakeClock _clock = new();
        private Room? _room;

        public void Start(string game)
        {
            _room = new Room("TEST", GameCatalog.CreateDefault(), _clock, content, edition: Party);
            var a = _room.Join("A", null).Player!;
            _room.Join("B", null);
            _room.Join("C", null);
            Assert.Null(_room.Configure(a.Id, [game], null));
            Assert.Null(_room.StartGame(a.Id));
            Assert.Null(_room.Advance(a.Id));
        }

        public string? Prompt()
        {
            var round = JsonSerializer.SerializeToElement(_room!.HostView()).GetProperty("round");
            var text = round.ValueKind == JsonValueKind.Object && round.TryGetProperty("prompt", out var p) ? p.GetString() : null;
            _room.HostAdvance();
            return text;
        }
    }
}
