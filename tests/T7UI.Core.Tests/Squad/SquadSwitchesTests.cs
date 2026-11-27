// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Squad;
using T7UI.Core.StaffTable;

using Xunit;

namespace T7UI.Core.Tests.Squad;

public sealed class SquadSwitchesTests
{
    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void TheStartingStateIsNotAChange()
    {
        SquadSwitches switches = new(conditionOn: true, jadednessOn: false);

        Assert.Equal(SwitchChange.None, switches.Update(SquadFeature.Condition, true));
        Assert.Equal(SwitchChange.None, switches.Update(SquadFeature.Jadedness, false));
        Assert.True(switches.IsApplied(SquadFeature.Condition));
        Assert.False(switches.IsApplied(SquadFeature.Jadedness));
    }

    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void SwitchingOffAndOnAgainIsSeenOnceEachWay()
    {
        SquadSwitches switches = new(conditionOn: true, jadednessOn: true);

        Assert.Equal(SwitchChange.TurnedOff, switches.Update(SquadFeature.Jadedness, false));
        Assert.Equal(SwitchChange.None, switches.Update(SquadFeature.Jadedness, false));
        Assert.Equal(SwitchChange.TurnedOn, switches.Update(SquadFeature.Jadedness, true));
        Assert.Equal(SwitchChange.None, switches.Update(SquadFeature.Jadedness, true));
        Assert.True(switches.IsApplied(SquadFeature.Condition));
    }

    [Fact]
    [Trait("req", "REQ-SET-02")]
    public void TheFeaturesSwitchIndependently()
    {
        SquadSwitches switches = new(conditionOn: false, jadednessOn: false);

        Assert.Equal(SwitchChange.TurnedOn, switches.Update(SquadFeature.Condition, true));

        Assert.True(switches.IsApplied(SquadFeature.Condition));
        Assert.False(switches.IsApplied(SquadFeature.Jadedness));
        Assert.Equal(SwitchChange.TurnedOff, switches.Update(SquadFeature.Condition, false));
        Assert.Equal(SwitchChange.None, switches.Update(SquadFeature.Jadedness, false));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void ARequestedRemovalTurnsAnAppliedFeatureOffOnce()
    {
        SquadSwitches switches = new(conditionOn: true, jadednessOn: true);
        switches.RequestRemove(SquadFeature.Condition);

        Assert.Equal(SwitchChange.TurnedOff, switches.Update(SquadFeature.Condition, false));
        Assert.Equal(SwitchChange.None, switches.Update(SquadFeature.Condition, false));
        Assert.True(switches.IsApplied(SquadFeature.Jadedness));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void ARequestedRemovalComesFirstEvenWhileTheSwitchIsOn()
    {
        SquadSwitches switches = new(conditionOn: true, jadednessOn: true);
        switches.RequestRemove(SquadFeature.Jadedness);

        Assert.Equal(SwitchChange.TurnedOff, switches.Update(SquadFeature.Jadedness, true));
        Assert.False(switches.IsApplied(SquadFeature.Jadedness));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void ARequestedRemovalOfAFeatureThatIsOffChangesNothing()
    {
        SquadSwitches switches = new(conditionOn: false, jadednessOn: false);
        switches.RequestRemove(SquadFeature.Jadedness);

        Assert.Equal(SwitchChange.None, switches.Update(SquadFeature.Jadedness, false));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void ForceOffReportsWhetherTheFeatureWasApplied()
    {
        SquadSwitches switches = new(conditionOn: true, jadednessOn: false);

        Assert.True(switches.ForceOff(SquadFeature.Condition));
        Assert.False(switches.ForceOff(SquadFeature.Condition));
        Assert.False(switches.ForceOff(SquadFeature.Jadedness));
        Assert.Equal(SwitchChange.None, switches.Update(SquadFeature.Condition, false));
    }

    [Fact]
    [Trait("req", "REQ-CORE-04")]
    public void ARemovalAlreadyDoneIsNotRepeated()
    {
        SquadSwitches switches = new(conditionOn: true, jadednessOn: false);
        switches.RequestRemove(SquadFeature.Condition);
        Assert.True(switches.ForceOff(SquadFeature.Condition));

        Assert.Equal(SwitchChange.None, switches.Update(SquadFeature.Condition, false));
    }
}
