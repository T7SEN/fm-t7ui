// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

using Xunit;

namespace T7UI.Core.Tests.Settings;

public sealed class ValueScaleTests
{
    [Fact]
    [Trait("req", "REQ-COL-03")]
    public void FourScalesWithTheirRanges()
    {
        Assert.Equal(
            new[]
            {
                new ValueScale("Attribute", 1, 20),
                new ValueScale("Condition", 0, 100),
                new ValueScale("Sharpness", 0, 100),
                new ValueScale("Jadedness", -500, 1000),
            },
            ValueScale.All);
    }

    [Fact]
    [Trait("req", "REQ-COL-03")]
    public void AllHoldsTheNamedScales()
    {
        Assert.Same(ValueScale.Attribute, ValueScale.All[0]);
        Assert.Same(ValueScale.Condition, ValueScale.All[1]);
        Assert.Same(ValueScale.Sharpness, ValueScale.All[2]);
        Assert.Same(ValueScale.Jadedness, ValueScale.All[3]);
    }
}
