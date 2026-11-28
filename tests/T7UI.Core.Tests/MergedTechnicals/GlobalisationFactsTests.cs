// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

using T7UI.Core.MergedTechnicals;

using Xunit;

namespace T7UI.Core.Tests.MergedTechnicals;

public sealed class GlobalisationFactsTests
{
    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void AnIcuSortVersionCarriesItsVersionInTheSortId()
    {
        int version = 0x0A0B0C0D;
        byte[] bytes = new byte[16];
        bytes[0] = 0x0D;
        bytes[1] = 0x0C;
        bytes[2] = 0x0B;
        bytes[3] = 0x0A;

        Assert.True(GlobalisationFacts.IsIcu(new SortVersion(version, new Guid(bytes))));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void AnotherSortIdOrAZeroVersionIsNotIcu()
    {
        byte[] bytes = new byte[16];
        bytes[0] = 1;

        Assert.False(GlobalisationFacts.IsIcu(new SortVersion(2, new Guid(bytes))));
        Assert.False(GlobalisationFacts.IsIcu(new SortVersion(0, Guid.Empty)));
        Assert.False(GlobalisationFacts.IsIcu(null!));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void SwitchValuesReadAsText()
    {
        Assert.Equal("not set", GlobalisationFacts.SwitchText(null));
        Assert.Equal("True", GlobalisationFacts.SwitchText(true));
        Assert.Equal("false", GlobalisationFacts.SwitchText("false"));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void TheSwitchNamesAreTheRuntimes()
    {
        Assert.Equal("System.Globalization.Invariant", GlobalisationFacts.InvariantSwitch);
        Assert.Equal("System.Globalization.UseNls", GlobalisationFacts.UseNlsSwitch);
    }
}
