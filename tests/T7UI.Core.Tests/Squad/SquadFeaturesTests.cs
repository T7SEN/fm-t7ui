// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Squad;

using Xunit;

namespace T7UI.Core.Tests.Squad;

public sealed class SquadFeaturesTests
{
    [Theory]
    [Trait("req", "REQ-HEALTH-01")]
    [InlineData(SquadFeature.Condition, "squad-condition")]
    [InlineData(SquadFeature.Jadedness, "jadedness")]
    public void EachFeatureHasItsCatalogueId(SquadFeature feature, string expected)
    {
        Assert.Equal(expected, SquadFeatures.Id(feature));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void TheIdsAreTheConstants()
    {
        Assert.Same(SquadFeatures.ConditionId, SquadFeatures.Id(SquadFeature.Condition));
        Assert.Same(SquadFeatures.JadednessId, SquadFeatures.Id(SquadFeature.Jadedness));
    }

    [Fact]
    [Trait("req", "REQ-HEALTH-01")]
    public void AnUnknownFeatureHasNoId()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SquadFeatures.Id((SquadFeature)99));
    }
}
