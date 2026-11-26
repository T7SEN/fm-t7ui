// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Jadedness;

using Xunit;

namespace T7UI.Core.Tests.Jadedness;

public sealed class PlayerReadingTests
{
    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void CompleteOnlyWhenEveryFieldArrived()
    {
        PlayerReading reading = new();
        reading.Start(identity: 42, rowKey: 7, now: 0);
        for (int field = 0; field < JadednessFields.Count - 1; field++)
        {
            reading.Set(field, "1");
        }

        Assert.False(reading.IsComplete);
        Assert.Equal(1, reading.MissingCount);

        reading.Set(JadednessFields.Count - 1, "1");

        Assert.True(reading.IsComplete);
        Assert.Equal(0, reading.MissingCount);
    }

    [Fact]
    [Trait("req", "REQ-CORE-06")]
    public void EmptyOrNullTextIsNotAValue()
    {
        PlayerReading reading = new();
        reading.Start(1, 1, 0);

        reading.Set(JadednessFields.Fatigue, null);
        reading.Set(JadednessFields.Condition, string.Empty);

        Assert.Equal(JadednessFields.Count, reading.MissingCount);
        Assert.Null(reading.Values[JadednessFields.Fatigue]);
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void ALaterValueReplacesAnEarlierOne()
    {
        PlayerReading reading = new();
        reading.Start(1, 1, 0);

        reading.Set(JadednessFields.Fatigue, "100");
        reading.Set(JadednessFields.Fatigue, "120");

        Assert.Equal("120", reading.Values[JadednessFields.Fatigue]);
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void OutOfRangeFieldsAndUnusedReadingsIgnoreValues()
    {
        PlayerReading reading = new();
        reading.Set(JadednessFields.Fatigue, "1");
        reading.Start(1, 1, 0);
        reading.Set(-1, "1");
        reading.Set(JadednessFields.Count, "1");

        Assert.Equal(JadednessFields.Count, reading.MissingCount);
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-06")]
    public void TimesOutAfterTheTimeout()
    {
        PlayerReading reading = new();
        reading.Start(1, 1, now: 1_000);

        Assert.False(reading.HasTimedOut(3_999, 3_000));
        Assert.True(reading.HasTimedOut(4_000, 3_000));
    }

    [Fact]
    [Trait("req", "REQ-STAFF-06")]
    public void ReleaseForgetsTheOldPlayer()
    {
        PlayerReading reading = new();
        reading.Start(identity: 42, rowKey: 7, now: 5);
        reading.Set(JadednessFields.Name, "Old Player");

        reading.Release();
        reading.Start(identity: 43, rowKey: 7, now: 6);

        Assert.True(reading.InUse);
        Assert.Equal(43, reading.Identity);
        Assert.Null(reading.Values[JadednessFields.Name]);
        Assert.Equal(
            "T7UI jadedness ?: fatigue ? matchload ? workload ? condition ? sharpness ?",
            reading.FormatLine());
    }
}
