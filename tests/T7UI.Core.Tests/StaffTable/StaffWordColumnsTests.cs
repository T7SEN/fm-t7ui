// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffTable;

using Xunit;

namespace T7UI.Core.Tests.StaffTable;

public sealed class StaffWordColumnsTests
{
    [Fact]
    [Trait("req", "REQ-STAFF-04")]
    public void EveryWordColumnOfBothFactoriesIsKnown()
    {
        Assert.Equal(27, StaffWordColumns.Count);
    }

    [Theory]
    [Trait("req", "REQ-STAFF-04")]
    [InlineData("attackingcoachingattribute")]
    [InlineData("workingwithyoungstersattribute")]
    [InlineData("judgingplayerpotentialattribute")]
    [InlineData("sportsscienceattribute")]
    [InlineData("judgeability")]
    [InlineData("tacticalknowledge")]
    public void WordColumnsAreRecognised(string columnId)
    {
        Assert.True(StaffWordColumns.Contains(columnId));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-04")]
    [InlineData("attackingcoachingattribute-number")]
    [InlineData("hidden-adaptability")]
    [InlineData("age")]
    [InlineData("non-player")]
    [InlineData("")]
    [InlineData(null)]
    public void OtherColumnsAreLeftAlone(string? columnId)
    {
        Assert.False(StaffWordColumns.Contains(columnId));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-04")]
    public void CaseDoesNotMatter()
    {
        Assert.True(StaffWordColumns.Contains("AttackingCoachingAttribute"));
    }
}
