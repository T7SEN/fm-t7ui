// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

using T7UI.Core.MergedTechnicals;

using Xunit;

namespace T7UI.Core.Tests.MergedTechnicals;

public sealed class CultureChoiceTests
{
    [Theory]
    [Trait("req", "REQ-PLAYER-03")]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData(" ", "\t")]
    [InlineData(null, " ")]
    public void NoLanguageStringSetIsUnread(string? language, string? defaultCulture)
    {
        Assert.True(CultureChoice.IsUnread(language, defaultCulture));
    }

    [Theory]
    [Trait("req", "REQ-PLAYER-03")]
    [InlineData("en-GB", null)]
    [InlineData(null, "en-GB")]
    [InlineData("English", "")]
    [InlineData("not a culture", "neither is this")]
    public void AnyLanguageStringSetIsRead(string? language, string? defaultCulture)
    {
        // A string that names no culture is still the game's answer, so it counts as read.
        Assert.False(CultureChoice.IsUnread(language, defaultCulture));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void TheGamesLanguageComesFirst()
    {
        CultureChoice choice = CultureChoice.Pick("de-DE", "en-GB");

        Assert.Equal(CultureSource.GameLanguage, choice.Source);
        Assert.Equal("de-DE", choice.Name);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void ALanguageNameThatIsNoCultureFallsToTheDefaultCulture()
    {
        CultureChoice choice = CultureChoice.Pick("English (UK)", "en-GB");

        Assert.Equal(CultureSource.GameDefaultCulture, choice.Source);
        Assert.Equal("en-GB", choice.Name);
    }

    [Theory]
    [Trait("req", "REQ-PLAYER-03")]
    [InlineData(null, null)]
    [InlineData("", " ")]
    [InlineData("not a culture", "neither is this")]
    public void NeitherGivesTheInvariantCulture(string? language, string? defaultCulture)
    {
        CultureChoice choice = CultureChoice.Pick(language, defaultCulture);

        Assert.Equal(CultureSource.Invariant, choice.Source);
        Assert.Same(CultureInfo.InvariantCulture, choice.Culture);
        Assert.Equal("invariant", choice.Name);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void AnUnderscoreIsReadAsAHyphen()
    {
        Assert.True(CultureChoice.TryCulture(" en_GB ", out CultureInfo culture));
        Assert.Equal("en-GB", culture.Name);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void TheInvariantCultureNameIsNoChoice()
    {
        Assert.False(CultureChoice.TryCulture("", out _));
        Assert.False(CultureChoice.TryCulture(null, out CultureInfo culture));
        Assert.Same(CultureInfo.InvariantCulture, culture);
    }
}
