// SPDX-License-Identifier: GPL-3.0-only
using System.Collections.ObjectModel;

namespace T7UI.Core.TeamFixtures;

/// <summary>
/// The data path each text of the team fixtures box binds (REQ-FIX-01, REQ-FIX-02), read in game
/// on 27.2.1. The game's short venue on the match is wrong for youth teams, so the venue
/// comes from the team's own next location. Each path is built once, so asking for one allocates
/// nothing.
/// </summary>
public static class TeamFixturePaths
{
    /// <summary>
    /// The game's text-format function, by its asset GUID. The Portal's message tiles use it with
    /// <see cref="DateFormat"/>. Nothing that is always on screen does, so T7UI names it rather
    /// than copying it from an element.
    /// </summary>
    public const string DateFunctionGuid = "aeb3536b8c3b6e64b8690d740a14587c";

    /// <summary>
    /// The game's date format with the weekday and no year. The game sets the words and their
    /// order: it showed "Wed Aug 12th" on 27.2.1, while the template's own preview reads "Wed 6th
    /// Aug".
    /// </summary>
    public const string DateFormat = "[%date#1-short_day_month]";

    /// <summary>
    /// The index the "#1" in <see cref="DateFormat"/> names. The date box's own item carries it on
    /// 27.2.1, and T7UI's copy keeps it, so the route checks it before it builds.
    /// </summary>
    public const string DateIndex = "1";

    /// <summary>
    /// The game's function that shows a fixed text in the game's language, by its asset GUID.
    /// </summary>
    public const string NoMatchFunctionGuid = "eae2be944eee9e2449baef416111a087";

    /// <summary>
    /// The number of the game's text "No upcoming fixtures". A game update could give it to another
    /// text, so it is on the list of things to look at after a patch.
    /// </summary>
    public const int NoMatchTextId = 18709;

    private const int PartCount = 10;

    private static readonly string[] TeamPaths =
    {
        "human.Club.ReservesTeam",
        "human.Club.HighestLevelYouthTeam",
        "human.Club.SecondHighestLevelYouthTeam",
    };

    // In the order of TilePart.
    private static readonly string[] PartPaths =
    {
        "TeamTypeStringTypeOnlyAbbreviated",
        "NextFixture.TeamOpponent.AbbreviatedName",
        "NextMatchLocationString",
        "NextMatchDaysText",
        "NextFixture.FixtureDate",
        "Name",
        "NextMatchLocation",
        "NextFixture.HomeTeam.Name",
        "NextFixture.TeamOpponent.NextMatchLocation",
        "NextFixture.MatchVenueShort",
    };

    private static readonly string[] Names = { "reserves", "top-youth", "next-youth" };

    private static readonly string[] Paths = BuildPaths();

    // Read only, so a caller cannot change the shared list through a cast.
    private static readonly ReadOnlyCollection<TeamSlot> SlotList = Array.AsReadOnly(new[]
    {
        TeamSlot.Reserves,
        TeamSlot.TopYouth,
        TeamSlot.NextYouth,
    });

    /// <summary>Every slot in bar order: reserves, top youth, next youth.</summary>
    public static IReadOnlyList<TeamSlot> Slots => SlotList;

    /// <summary>
    /// The path a text binds, such as "human.Club.ReservesTeam.NextMatchDaysText".
    /// </summary>
    public static string For(TeamSlot slot, TilePart part)
    {
        return Paths[(SlotIndex(slot) * PartCount) + PartIndex(part)];
    }

    /// <summary>
    /// The slot's short name for log lines and element names: reserves, top-youth or next-youth.
    /// </summary>
    public static string Name(TeamSlot slot)
    {
        return Names[SlotIndex(slot)];
    }

    private static string[] BuildPaths()
    {
        string[] paths = new string[TeamPaths.Length * PartCount];
        for (int team = 0; team < TeamPaths.Length; team++)
        {
            for (int part = 0; part < PartCount; part++)
            {
                paths[(team * PartCount) + part] = TeamPaths[team] + "." + PartPaths[part];
            }
        }

        return paths;
    }

    private static int SlotIndex(TeamSlot slot)
    {
        int index = (int)slot;
        if (index < 0 || index >= TeamPaths.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(slot), slot, null);
        }

        return index;
    }

    private static int PartIndex(TilePart part)
    {
        int index = (int)part;
        if (index < 0 || index >= PartCount)
        {
            throw new ArgumentOutOfRangeException(nameof(part), part, null);
        }

        return index;
    }
}
