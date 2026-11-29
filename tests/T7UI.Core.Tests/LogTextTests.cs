// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

using T7UI.Core;

using Xunit;

namespace T7UI.Core.Tests;

public sealed class LogTextTests
{
    [Theory]
    [Trait("req", "REQ-REL-06")]
    [InlineData(1, "1 cell")]
    [InlineData(0, "0 cells")]
    [InlineData(2, "2 cells")]
    [InlineData(-1, "-1 cells")]
    public void ACountTakesTheSingularOnlyForOne(int count, string expected)
    {
        Assert.Equal(expected, LogText.Count(count, "cell"));
    }

    [Fact]
    [Trait("req", "REQ-REL-06")]
    public void ACountKeepsTheWholeNounAndAddsTheEnding()
    {
        Assert.Equal("1 squad bar list", LogText.Count(1, "squad bar list"));
        Assert.Equal("3 squad bar lists", LogText.Count(3, "squad bar list"));
    }

    [Fact]
    [Trait("req", "REQ-REL-06")]
    public void ACountCanTakeAnIrregularPlural()
    {
        Assert.Equal("1 property", LogText.Count(1, "property", "properties"));
        Assert.Equal("4 properties", LogText.Count(4, "property", "properties"));
        Assert.Equal("0 properties", LogText.Count(0, "property", "properties"));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void ACountIsWrittenTheSameInEveryCulture()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            // On .NET 10 with ICU, ar-SA puts an Arabic letter mark before the minus sign.
            CultureInfo.CurrentCulture = new CultureInfo("ar-SA");

            Assert.Equal("12000 cells", LogText.Count(12000, "cell"));
            Assert.Equal("-1 cells", LogText.Count(-1, "cell"));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [Trait("req", "REQ-REL-06")]
    [InlineData(1, "was")]
    [InlineData(0, "were")]
    [InlineData(5, "were")]
    public void OneOrManyPicksTheFirstWordOnlyForOne(int count, string expected)
    {
        Assert.Equal(expected, LogText.OneOrMany(count, "was", "were"));
    }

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

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void BoundedTurnsNullIntoEmpty()
    {
        Assert.Equal(string.Empty, LogText.Bounded(null, 100));
        Assert.Equal(string.Empty, LogText.Bounded(string.Empty, 100));
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void BoundedKeepsLineBreaksAsNewLines()
    {
        Assert.Equal("a\nb\nc\n\nd\te", LogText.Bounded("a\r\nb\rc\n\r\nd\te", 100));
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void BoundedTrimsTheEndOnly()
    {
        Assert.Equal("  first\n  at Frame()", LogText.Bounded("  first\r\n  at Frame()\r\n  \t", 100));
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void BoundedCutsLongTextWithAMarker()
    {
        string text = new string('x', 30) + "\r\n" + new string('y', 30);

        string block = LogText.Bounded(text, 40);

        Assert.Equal(40, block.Length);
        Assert.EndsWith("...", block, StringComparison.Ordinal);
        Assert.DoesNotContain('\r', block);
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void BoundedKeepsTextOfExactlyTheLimit()
    {
        string text = new('z', 40);

        Assert.Equal(text, LogText.Bounded(text, 40));
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void BoundedMarksACutEvenWhenTheRestIsSpaces()
    {
        string text = new string('a', 10) + new string(' ', 30) + "b";

        Assert.Equal("aaaaaaa...", LogText.Bounded(text, 10));
    }

    [Fact]
    [Trait("req", "REQ-SET-05")]
    public void BoundedWithATinyLimitCutsWithoutAMarker()
    {
        Assert.Equal("ab", LogText.Bounded("abcdef", 2));
        Assert.Equal(string.Empty, LogText.Bounded("abcdef", 0));
        Assert.Equal(string.Empty, LogText.Bounded("abcdef", -5));
    }
}
