// SPDX-License-Identifier: GPL-3.0-only
using System.Collections.ObjectModel;

namespace T7UI.Core.TeamFixtures;

/// <summary>
/// The data path each text of the team fixtures box binds (REQ-FIX-01, REQ-FIX-02). The in-game
/// proof read the team paths and the opponent, venue, days and date paths on 27.2.1. The short
/// team name is a path the game's own 27.2.0 screens bind on a team; the box read it on 27.2.1 as
/// "U21" and "U18". Each path is built once, so asking for one allocates nothing.
/// </summary>
public static class TeamFixturePaths
{
    private const int PartCount = 5;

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
        "NextFixture.MatchVenueShort",
        "NextMatchDaysText",
        "NextFixture.FixtureDate",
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
