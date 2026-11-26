// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.Settings;

public sealed class RgbaColourTests
{
    [Fact]
    [Trait("req", "REQ-COL-03")]
    public void ReadsEachChannel()
    {
        Assert.True(RgbaColour.TryParse("#FF980080", out RgbaColour colour));

        Assert.Equal(new RgbaColour(255, 152, 0, 128), colour);
    }

    [Fact]
    [Trait("req", "REQ-COL-03")]
    public void ReadsLowerCaseHex()
    {
        Assert.True(RgbaColour.TryParse("#9e9e9eff", out RgbaColour colour));

        Assert.Equal(new RgbaColour(158, 158, 158, 255), colour);
    }

    [Fact]
    [Trait("req", "REQ-SET-01")]
    public void IgnoresSurroundingSpaces()
    {
        Assert.True(RgbaColour.TryParse("  #4CAF50FF ", out RgbaColour colour));

        Assert.Equal(new RgbaColour(76, 175, 80, 255), colour);
    }

    [Theory]
    [Trait("req", "REQ-SET-01")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("FF9800FF")]
    [InlineData("#FF9800")]
    [InlineData("#FF9800FFF")]
    [InlineData("#GG9800FF")]
    [InlineData("# F9800FF")]
    [InlineData("#FF98 0FF")]
    [InlineData("#+F9800FF")]
    [InlineData("##FF9800F")]
    [InlineData("0xFF9800F")]
    public void RefusesAnythingElse(string? text)
    {
        Assert.False(RgbaColour.TryParse(text, out RgbaColour colour));
        Assert.Equal(default, colour);
    }

    [Fact]
    [Trait("req", "REQ-COL-03")]
    public void WritesUpperCaseHex()
    {
        Assert.Equal("#FF980080", new RgbaColour(255, 152, 0, 128).ToString());
        Assert.Equal("#00000000", default(RgbaColour).ToString());
    }

    [Fact]
    [Trait("req", "REQ-COL-03")]
    public void ReadAndWriteGiveTheSameColour()
    {
        Assert.True(RgbaColour.TryParse("#0a1b2c3d", out RgbaColour colour));

        Assert.Equal("#0A1B2C3D", colour.ToString());
    }
}
