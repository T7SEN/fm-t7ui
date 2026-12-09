// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;
using T7UI.Core.Squad;

using Xunit;

namespace T7UI.Core.Tests.Squad;

public sealed class SquadTableScreensTests
{
    [Theory]
    [Trait("req", "REQ-SET-04")]
    [InlineData(SquadTableKind.Squad, Screen.SquadTable)]
    [InlineData(SquadTableKind.Tactics, Screen.TacticsTable)]
    public void EachSquadTableKindHasItsScreen(SquadTableKind kind, Screen expected)
    {
        Assert.True(SquadTableScreens.TryScreenOf(kind, out Screen screen));
        Assert.Equal(expected, screen);
    }

    [Theory]
    [Trait("req", "REQ-SET-04")]
    [InlineData(SquadTableKind.None)]
    [InlineData((SquadTableKind)99)]
    public void AnyOtherKindHasNoScreen(SquadTableKind kind)
    {
        Assert.False(SquadTableScreens.TryScreenOf(kind, out _));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void TheKindsWithAScreenAreSquadThenTactics()
    {
        Assert.Equal(new[] { SquadTableKind.Squad, SquadTableKind.Tactics }, SquadTableScreens.TableKinds);
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void EveryScreenOnLeavesBothKindsOn()
    {
        Assert.True(SquadTableScreens.IsOn(SquadTableKind.Squad, ScreenSwitches.AllOn));
        Assert.True(SquadTableScreens.IsOn(SquadTableKind.Tactics, ScreenSwitches.AllOn));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void AScreenSwitchedOffTurnsOnlyItsKindOff()
    {
        ScreenSwitches screens = ScreenSwitches.AllOn.With(Screen.TacticsTable, on: false);

        Assert.True(SquadTableScreens.IsOn(SquadTableKind.Squad, screens));
        Assert.False(SquadTableScreens.IsOn(SquadTableKind.Tactics, screens));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void OtherScreensDoNotTouchTheSquadKinds()
    {
        ScreenSwitches screens = ScreenSwitches.AllOn
            .With(Screen.PlayerProfile, on: false)
            .With(Screen.MatchScreen, on: false)
            .With(Screen.PlayerTooltip, on: false);

        Assert.True(SquadTableScreens.IsOn(SquadTableKind.Squad, screens));
        Assert.True(SquadTableScreens.IsOn(SquadTableKind.Tactics, screens));
        Assert.False(SquadTableScreens.Changed(SquadTableKind.Squad, screens, ScreenSwitches.AllOn));
        Assert.False(SquadTableScreens.Changed(SquadTableKind.Tactics, screens, ScreenSwitches.AllOn));
    }

    [Fact]
    [Trait("req", "REQ-SET-04")]
    public void TheNoneKindIsNeverOn()
    {
        Assert.False(SquadTableScreens.IsOn(SquadTableKind.None, ScreenSwitches.AllOn));
    }

    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void AChangeIsSeenOnlyForTheKindWhoseScreenChanged()
    {
        ScreenSwitches before = ScreenSwitches.AllOn;
        ScreenSwitches now = before.With(Screen.SquadTable, on: false);

        Assert.True(SquadTableScreens.Changed(SquadTableKind.Squad, now, before));
        Assert.True(SquadTableScreens.Changed(SquadTableKind.Squad, before, now));
        Assert.False(SquadTableScreens.Changed(SquadTableKind.Tactics, now, before));
        Assert.False(SquadTableScreens.Changed(SquadTableKind.None, now, before));
    }
}
