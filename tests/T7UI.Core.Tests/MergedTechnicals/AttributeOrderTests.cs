// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

using T7UI.Core.MergedTechnicals;

using Xunit;

namespace T7UI.Core.Tests.MergedTechnicals;

public sealed class AttributeOrderTests
{
    // The game's two outfield lists on 27.1.1 (profile dump), Technical first, then Set Pieces.
    private static readonly string[] Positions =
    {
        "Crossing", "Dribbling", "Finishing", "First Touch", "Heading", "Long Shots", "Marking", "Passing", "Tackling", "Technique",
        "Corners", "Free Kick Taking", "Long Throws", "Penalty Taking",
    };

    private static readonly string[] Alphabetical =
    {
        "Corners", "Crossing", "Dribbling", "Finishing", "First Touch", "Free Kick Taking", "Heading", "Long Shots", "Long Throws",
        "Marking", "Passing", "Penalty Taking", "Tackling", "Technique",
    };

    private static readonly string[] Ties = { "b", "a", "B", "A", "a" };
    private static readonly int[] TiesOrder = { 1, 3, 4, 0, 2 };
    private static readonly string[] German = { "Zug", "Äpfel", "Bäume" };
    private static readonly int[] GermanOrder = { 1, 2, 0 };
    private static readonly string[] Partial = { "c", "b", "a", "z" };
    private static readonly int[] PartialOrder = { 2, 1, 0, 9 };
    private static readonly string[] InOrder = { "a", "b", "b", "c" };
    private static readonly string[] OutOfOrder = { "a", "c", "b" };
    private static readonly int[] Shuffled = { 2, 0, 1 };
    private static readonly int[] Repeated = { 0, 0, 1 };
    private static readonly int[] Gap = { 0, 1, 3 };
    private static readonly int[] Negative = { 0, -1 };
    private static readonly int[] Short = { 0 };
    private static readonly int[] Longer = { 0, 7 };
    private static readonly string[] One = { "a" };

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void TheMergedListIsAlphabetical()
    {
        int[] order = new int[Positions.Length];

        AttributeOrder.Fill(Positions, Positions.Length, StringComparer.Ordinal, order);

        string[] shown = new string[Positions.Length];
        for (int k = 0; k < order.Length; k++)
        {
            shown[k] = Positions[order[k]];
        }

        Assert.Equal(Alphabetical, shown);
        Assert.True(AttributeOrder.IsPermutation(order, order.Length));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void TiesKeepTheGamesOrder()
    {
        int[] order = new int[Ties.Length];

        AttributeOrder.Fill(Ties, Ties.Length, StringComparer.OrdinalIgnoreCase, order);

        Assert.Equal(TiesOrder, order);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void TheCulturesComparerDecidesTheOrder()
    {
        int[] order = new int[German.Length];

        AttributeOrder.Fill(German, German.Length, new NameComparer(CultureInfo.GetCultureInfo("de-DE")), order);

        Assert.Equal(GermanOrder, order);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void OnlyTheCountIsOrdered()
    {
        int[] order = { 9, 9, 9, 9 };

        AttributeOrder.Fill(Partial, 3, StringComparer.Ordinal, order);

        Assert.Equal(PartialOrder, order);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void IsOrderedChecksNeighbours()
    {
        Assert.True(AttributeOrder.IsOrdered(InOrder, 4, StringComparer.Ordinal));
        Assert.False(AttributeOrder.IsOrdered(OutOfOrder, 3, StringComparer.Ordinal));
        Assert.True(AttributeOrder.IsOrdered(OutOfOrder, 2, StringComparer.Ordinal));
        Assert.True(AttributeOrder.IsOrdered(Array.Empty<string>(), 0, StringComparer.Ordinal));
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void IsPermutationRejectsRepeatsAndGaps()
    {
        Assert.True(AttributeOrder.IsPermutation(Shuffled, 3));
        Assert.False(AttributeOrder.IsPermutation(Repeated, 3));
        Assert.False(AttributeOrder.IsPermutation(Gap, 3));
        Assert.False(AttributeOrder.IsPermutation(Negative, 2));
        Assert.False(AttributeOrder.IsPermutation(Short, 2));
        Assert.False(AttributeOrder.IsPermutation(null, 1));
        Assert.True(AttributeOrder.IsPermutation(Longer, 1));
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void BadArgumentsThrow()
    {
        _ = Assert.Throws<ArgumentException>(() => AttributeOrder.Fill(One, 1, StringComparer.Ordinal, Array.Empty<int>()));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => AttributeOrder.Fill(One, 2, StringComparer.Ordinal, new int[2]));
        _ = Assert.Throws<ArgumentNullException>(() => AttributeOrder.IsOrdered(One, 1, null!));
    }
}
