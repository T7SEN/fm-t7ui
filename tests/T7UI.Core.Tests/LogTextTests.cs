// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core;

using Xunit;

namespace T7UI.Core.Tests;

public sealed class LogTextTests
{
    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void NullBecomesEmpty()
    {
        Assert.Equal(string.Empty, LogText.OneLine(null));
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void LineBreaksAndTabsBecomeSingleSpaces()
    {
        Assert.Equal("a b c d", LogText.OneLine("  a\r\nb\n\n\tc \r d  "));
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void LongTextIsCutWithAMarker()
    {
        string text = new('x', 50);

        string line = LogText.OneLine(text, 20);

        Assert.Equal(20, line.Length);
        Assert.EndsWith("...", line, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-CORE-03")]
    public void ShortTextIsKept()
    {
        Assert.Equal("T7UI test throw", LogText.OneLine("T7UI test throw", 20));
    }
}
