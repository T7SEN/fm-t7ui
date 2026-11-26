// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffTable;

using Xunit;

namespace T7UI.Core.Tests.StaffTable;

public sealed class StaffSwitchesTests
{
    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void TheStartingStateIsNotAChange()
    {
        StaffSwitches switches = new(numbersOn: true, searchOn: false);

        Assert.Equal(SwitchChange.None, switches.Update(StaffFeature.Numbers, true));
        Assert.Equal(SwitchChange.None, switches.Update(StaffFeature.Search, false));
        Assert.True(switches.IsApplied(StaffFeature.Numbers));
        Assert.False(switches.IsApplied(StaffFeature.Search));
    }

    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void SwitchingOffAndOnAgainIsSeenOnceEachWay()
    {
        StaffSwitches switches = new(numbersOn: true, searchOn: true);

        Assert.Equal(SwitchChange.TurnedOff, switches.Update(StaffFeature.Search, false));
        Assert.Equal(SwitchChange.None, switches.Update(StaffFeature.Search, false));
        Assert.Equal(SwitchChange.TurnedOn, switches.Update(StaffFeature.Search, true));
        Assert.Equal(SwitchChange.None, switches.Update(StaffFeature.Search, true));
        Assert.True(switches.IsApplied(StaffFeature.Numbers));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void ARequestedRemovalTurnsAnAppliedFeatureOffOnce()
    {
        StaffSwitches switches = new(numbersOn: true, searchOn: true);
        switches.RequestRemove(StaffFeature.Numbers);

        Assert.Equal(SwitchChange.TurnedOff, switches.Update(StaffFeature.Numbers, false));
        Assert.Equal(SwitchChange.None, switches.Update(StaffFeature.Numbers, false));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void ARequestedRemovalOfAFeatureThatIsOffChangesNothing()
    {
        StaffSwitches switches = new(numbersOn: false, searchOn: false);
        switches.RequestRemove(StaffFeature.Search);

        Assert.Equal(SwitchChange.None, switches.Update(StaffFeature.Search, false));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void ForceOffReportsWhetherTheFeatureWasApplied()
    {
        StaffSwitches switches = new(numbersOn: true, searchOn: false);

        Assert.True(switches.ForceOff(StaffFeature.Numbers));
        Assert.False(switches.ForceOff(StaffFeature.Numbers));
        Assert.False(switches.ForceOff(StaffFeature.Search));
        Assert.Equal(SwitchChange.None, switches.Update(StaffFeature.Numbers, false));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void ARemovalAlreadyDoneIsNotRepeated()
    {
        StaffSwitches switches = new(numbersOn: true, searchOn: false);
        switches.RequestRemove(StaffFeature.Numbers);
        Assert.True(switches.ForceOff(StaffFeature.Numbers));

        Assert.Equal(SwitchChange.None, switches.Update(StaffFeature.Numbers, false));
    }
}
