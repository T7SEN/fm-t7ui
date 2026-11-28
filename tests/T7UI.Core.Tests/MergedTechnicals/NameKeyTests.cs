// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MergedTechnicals;

using Xunit;

namespace T7UI.Core.Tests.MergedTechnicals;

public sealed class NameKeyTests
{
    [Theory]
    [Trait("req", "REQ-PLAYER-03")]
    [InlineData("Crossing", "Crossing")]
    [InlineData("  First Touch ", "First Touch")]
    [InlineData("<b>Corners</b>", "Corners")]
    [InlineData("<color=#FFFFFF>Free Kick Taking</color>", "Free Kick Taking")]
    [InlineData("Lancers <i>francs</i>", "Lancers francs")]
    [InlineData("Ballannahme", "Ballannahme")]
    [InlineData("Técnica", "Técnica")]
    public void TagsAreStrippedAndEndsTrimmed(string text, string expected)
    {
        Assert.Equal(expected, NameKey.Clean(text));
    }

    [Theory]
    [Trait("req", "REQ-PLAYER-03")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("<b></b>")]
    [InlineData("<br>")]
    public void NothingReadableIsNoName(string? text)
    {
        Assert.Null(NameKey.Clean(text));
    }

    [Fact]
    [Trait("req", "REQ-CORE-06")]
    public void ALessThanSignWithNoCloseIsKept()
    {
        Assert.Equal("a < b", NameKey.Clean("a < b"));
    }

    [Fact]
    [Trait("req", "REQ-CORE-06")]
    public void DigitsAreKeptAsTextNeverParsed()
    {
        Assert.Equal("15", NameKey.Clean("<b>15</b>"));
    }
}
