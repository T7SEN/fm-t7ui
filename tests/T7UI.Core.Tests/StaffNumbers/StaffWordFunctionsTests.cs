// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.StaffNumbers;

using Xunit;

namespace T7UI.Core.Tests.StaffNumbers;

public sealed class StaffWordFunctionsTests
{
    [Theory]
    [Trait("req", "REQ-STAFF-03")]
    [InlineData("e281793f1cc6505468b78ca3cc9222da")]
    [InlineData("E281793F1CC6505468B78CA3CC9222DA")]
    public void TheTableWordFunctionIsKnownByItsGuid(string assetGuid)
    {
        Assert.True(StaffWordFunctions.IsTableWordFunction(assetGuid));
        Assert.False(StaffWordFunctions.IsScoutWordFunction(assetGuid));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-03")]
    public void TheScoutWordFunctionIsKnownByItsGuid()
    {
        Assert.True(StaffWordFunctions.IsScoutWordFunction("7db0bcde6ef65b944b7da89aa864c4f9"));
        Assert.False(StaffWordFunctions.IsTableWordFunction("7db0bcde6ef65b944b7da89aa864c4f9"));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-03")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("4a641eaac3243834da3039a8246f896b")]
    [InlineData("e281793f1cc6505468b78ca3cc9222d")]
    public void OtherFunctionsAreNotWordFunctions(string? assetGuid)
    {
        Assert.False(StaffWordFunctions.IsTableWordFunction(assetGuid));
        Assert.False(StaffWordFunctions.IsScoutWordFunction(assetGuid));
    }

    [Theory]
    [Trait("req", "REQ-STAFF-03")]
    [InlineData("6ca49d57d37736844bf51500ea465cca", true)]
    [InlineData("6CA49D57D37736844BF51500EA465CCA", true)]
    [InlineData("eee5be259972d164dab68fc16d810beb", false)]
    [InlineData(null, false)]
    public void OnlyTheStaffAttributeCollectionCounts(string? assetGuid, bool expected)
    {
        Assert.Equal(expected, StaffWordFunctions.IsStaffCollection(assetGuid));
    }

    [Theory]
    [Trait("req", "REQ-CORE-06")]
    [InlineData("NonPlayerAttributeDataCollection", true)]
    [InlineData("NonPlayerAttributeDataCollection(Clone)", true)]
    [InlineData("NonPlayerAttributeNameDataCollection", false)]
    [InlineData("nonplayerattributedatacollection", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void TheWordCollectionIsFoundByItsAssetName(string? name, bool expected)
    {
        Assert.Equal(expected, StaffWordFunctions.IsCollectionName(name));
    }

    [Fact]
    [Trait("req", "REQ-CORE-06")]
    public void TheWordColumnIsTheNonGenderedTranslation()
    {
        Assert.Equal("TranslationNonGendered", StaffWordFunctions.WordColumn);
    }
}
