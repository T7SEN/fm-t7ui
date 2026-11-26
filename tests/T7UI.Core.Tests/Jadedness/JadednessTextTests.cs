// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Jadedness;

using Xunit;

namespace T7UI.Core.Tests.Jadedness;

public sealed class JadednessTextTests
{
    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void LineListsEveryCandidateInOrder()
    {
        string?[] values = { "Some Player", "512", "3", "7", "9800", "87" };

        Assert.Equal(
            "T7UI jadedness Some Player: fatigue 512 matchload 3 workload 7 condition 9800 sharpness 87",
            JadednessText.Line(values));
    }

    [Fact]
    [Trait("req", "REQ-CORE-06")]
    public void MissingValuesAreQuestionMarksNeverZero()
    {
        string?[] values = { null, "512", null, string.Empty, "9800", null };

        Assert.Equal(
            "T7UI jadedness ?: fatigue 512 matchload ? workload ? condition 9800 sharpness ?",
            JadednessText.Line(values));
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void ANameWithLineBreaksStaysOnOneLine()
    {
        string?[] values = { "Some\r\nPlayer", "1", "2", "3", "4", "5" };

        Assert.StartsWith("T7UI jadedness Some Player:", JadednessText.Line(values), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void LineNeedsOneValuePerField()
    {
        string?[] tooFew = { "a", "b" };

        _ = Assert.Throws<ArgumentException>(() => JadednessText.Line(tooFew));
    }

    [Theory]
    [Trait("req", "REQ-CORE-06")]
    [InlineData(-1L, "-1")]
    [InlineData(0L, "0")]
    [InlineData(10000L, "10000")]
    public void WholeNumbersIgnoreTheCulture(long value, string expected)
    {
        Assert.Equal(expected, JadednessText.WholeSigned(value));
    }

    [Fact]
    [Trait("req", "REQ-CORE-06")]
    public void UnsignedNumbersIgnoreTheCulture()
    {
        Assert.Equal("18446744073709551615", JadednessText.WholeUnsigned(ulong.MaxValue));
    }

    [Theory]
    [Trait("req", "REQ-CORE-06")]
    [InlineData(1.5, "1.5")]
    [InlineData(0.12345, "0.123")]
    [InlineData(2.0, "2")]
    [InlineData(double.NaN, "?")]
    [InlineData(double.PositiveInfinity, "?")]
    public void FractionsUseAPointAndNoGuess(double value, string expected)
    {
        Assert.Equal(expected, JadednessText.Fraction(value));
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void PropertyNamesAreTheGameBindingNames()
    {
        Assert.Equal("Name", JadednessFields.PropertyName(JadednessFields.Name));
        Assert.Equal("Fatigue", JadednessFields.PropertyName(JadednessFields.Fatigue));
        Assert.Equal("MatchLoad", JadednessFields.PropertyName(JadednessFields.MatchLoad));
        Assert.Equal("MatchWorkload", JadednessFields.PropertyName(JadednessFields.Workload));
        Assert.Equal("Condition", JadednessFields.PropertyName(JadednessFields.Condition));
        Assert.Equal("Sharpness", JadednessFields.PropertyName(JadednessFields.Sharpness));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => JadednessFields.PropertyName(JadednessFields.Count));
    }
}
