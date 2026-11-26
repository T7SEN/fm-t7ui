// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Badge;

using Xunit;

namespace T7UI.Core.Tests.Badge;

public sealed class BadgeGlyphsTests
{
    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void CrossBecomesTheGameFontCross()
    {
        Assert.Equal("T7UI × 0/9", BadgeGlyphs.ForGameFont("T7UI ✗ 0/9"));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-07")]
    public void EveryCrossIsReplaced()
    {
        Assert.Equal("× a\n× b", BadgeGlyphs.ForGameFont("✗ a\n✗ b"));
    }

    [Theory]
    [InlineData("T7UI ✓ 9/9")]
    [InlineData("T7UI ⚠ 8/9")]
    [InlineData("○ Health badge: off")]
    [InlineData("? Staff numbers: not checked yet")]
    [InlineData("")]
    [Trait("req", "REQ-HEALTH-07")]
    public void GlyphsTheGameDrawsAreKept(string text)
    {
        Assert.Same(text, BadgeGlyphs.ForGameFont(text));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-06")]
    public void NullIsReturnedUnchanged()
    {
        Assert.Null(BadgeGlyphs.ForGameFont(null!));
    }
}
