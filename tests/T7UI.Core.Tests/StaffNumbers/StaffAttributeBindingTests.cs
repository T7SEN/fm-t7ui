// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffNumbers;

using Xunit;

namespace T7UI.Core.Tests.StaffNumbers;

public sealed class StaffAttributeBindingTests
{
    [Fact]
    [Trait("req", "REQ-STAFF-01")]
    public void TheWordCellIsFoundByNameAndPath()
    {
        Assert.True(StaffAttributeBinding.IsWordCell("attribute-value", "attributebind.DisplayString"));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-01")]
    [InlineData("attribute-name", "attributebind.DisplayString")]
    [InlineData("attribute-value", "attributebind.Name")]
    [InlineData("attribute-value", "attributebind.PropertyValue")]
    [InlineData("attribute-value", null)]
    [InlineData(null, "attributebind.DisplayString")]
    [InlineData("Attribute-Value", "attributebind.DisplayString")]
    [InlineData("attribute-value", "AttributeBind.DisplayString")]
    public void OtherElementsAreNotWordCells(string? name, string? path)
    {
        Assert.False(StaffAttributeBinding.IsWordCell(name, path));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-01")]
    public void ARetargetedCellIsANumberCellAndNoLongerAWordCell()
    {
        Assert.True(StaffAttributeBinding.IsNumberCell("attribute-value", StaffAttributeBinding.NumberPath));
        Assert.False(StaffAttributeBinding.IsWordCell("attribute-value", StaffAttributeBinding.NumberPath));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-01")]
    public void TheWordCellIsNotANumberCell()
    {
        Assert.False(StaffAttributeBinding.IsNumberCell("attribute-value", StaffAttributeBinding.WordPath));
    }
}
