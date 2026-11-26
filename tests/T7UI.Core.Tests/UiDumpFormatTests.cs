// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core;

using Xunit;

namespace T7UI.Core.Tests;

public sealed class UiDumpFormatTests
{
    private static readonly string[] AttrClasses = { "attr", "attr-good" };

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void FullLineShowsEveryPart()
    {
        string line = UiDumpFormat.Line(2, "Label", "value", AttrClasses, "Excellent", 0, "staff.Coaching");

        Assert.Equal("2     Label #value .attr.attr-good children=0 text=\"Excellent\" bind=staff.Coaching", line);
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void EmptyPartsAreLeftOut()
    {
        string line = UiDumpFormat.Line(0, "VisualElement", null, Array.Empty<string>(), null, 3, null);

        Assert.Equal("0 VisualElement children=3", line);
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void TextIsOneLineAndQuotesAreEscaped()
    {
        string line = UiDumpFormat.Line(0, "Label", string.Empty, Array.Empty<string>(), "a \"b\"\nc", 0, " ");

        Assert.Equal("0 Label children=0 text=\"a \\\"b\\\" c\"", line);
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void IndentGrowsWithDepth()
    {
        string line = UiDumpFormat.Line(3, "Button", null, Array.Empty<string>(), null, 1, null);

        Assert.StartsWith("3       Button", line, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void FileNameUsesDateAndTime()
    {
        Assert.Equal("dump-20261126-021503.txt", UiDumpFormat.FileName(new DateTime(2026, 11, 26, 2, 15, 3)));
    }
}
