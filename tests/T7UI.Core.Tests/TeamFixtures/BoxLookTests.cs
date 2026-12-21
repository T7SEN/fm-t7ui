// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;
using T7UI.Core.TeamFixtures;

using Xunit;

namespace T7UI.Core.Tests.TeamFixtures;

public sealed class BoxLookTests
{
    private static readonly RgbaColour Clear = new(0, 0, 0, 0);
    private static readonly RgbaColour Faint = new(0, 0, 0, 97);
    private static readonly RgbaColour Solid = new(1, 2, 3, 4);
    private static readonly RgbaColour ClearGrey = new(9, 9, 9, 0);

    private static readonly RgbaColour?[] Mixed = { null, Clear, Faint, Solid };
    private static readonly RgbaColour?[] NoColour = { null, ClearGrey };
    private static readonly RgbaColour?[] ChildFirst = { Solid, Faint };

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void TheFirstWithColourWins()
    {
        Assert.Equal(Faint, BoxLook.Pick(Mixed));
        Assert.Equal(2, BoxLook.IndexOf(Mixed));
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void TheChildComesFirstWhenBothHaveColour()
    {
        Assert.Equal(Solid, BoxLook.Pick(ChildFirst));
        Assert.Equal(0, BoxLook.IndexOf(ChildFirst));
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void NoColourAnywhereGivesNone()
    {
        Assert.Null(BoxLook.Pick(NoColour));
        Assert.Null(BoxLook.Pick(Array.Empty<RgbaColour?>()));
        Assert.Equal(-1, BoxLook.IndexOf(NoColour));
        Assert.Equal(-1, BoxLook.IndexOf(Array.Empty<RgbaColour?>()));
    }

    [Fact]
    [Trait("req", "REQ-FIX-03")]
    public void NullCandidatesThrow()
    {
        _ = Assert.Throws<ArgumentNullException>(() => BoxLook.Pick(null!));
        _ = Assert.Throws<ArgumentNullException>(() => BoxLook.IndexOf(null!));
    }
}
