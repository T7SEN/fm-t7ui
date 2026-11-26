// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffNumbers;
using T7UI.Core.StaffTable;

using Xunit;

namespace T7UI.Core.Tests.StaffTable;

public sealed class StaffCellNamesTests
{
    [Theory]
    [Trait("req", "REQ-STAFF-01")]
    [InlineData(StaffCellShape.Profile, "attribute-value")]
    [InlineData(StaffCellShape.Table, "text")]
    [InlineData(StaffCellShape.DataTable, "value")]
    [InlineData(StaffCellShape.Scout, "value")]
    public void EachShapeHasItsTextElementName(StaffCellShape shape, string name)
    {
        Assert.Equal(name, StaffCellNames.TextName(shape));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-01")]
    public void TheProfileNameIsTheProofAName()
    {
        Assert.Equal(StaffAttributeBinding.ValueElementName, StaffCellNames.TextName(StaffCellShape.Profile));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-04")]
    [InlineData("text", StaffCellShape.Table, true)]
    [InlineData("Text", StaffCellShape.Table, false)]
    [InlineData("value", StaffCellShape.Table, false)]
    [InlineData("value", StaffCellShape.DataTable, true)]
    [InlineData(null, StaffCellShape.Scout, false)]
    public void NamesMatchExactly(string? name, StaffCellShape shape, bool expected)
    {
        Assert.Equal(expected, StaffCellNames.IsTextName(name, shape));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-04")]
    public void TheTableCellParameterIsBinding()
    {
        Assert.Equal("binding", StaffCellNames.TableValueParameter);
    }
}
