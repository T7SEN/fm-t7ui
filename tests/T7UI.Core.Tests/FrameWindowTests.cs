// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

using T7UI.Core;

using Xunit;

namespace T7UI.Core.Tests;

public sealed class FrameWindowTests
{
    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void NoLineBeforeTheWindowIsFull()
    {
        FrameWindow window = new(4);

        Assert.Null(window.Add(10));
        Assert.Null(window.Add(20));
        Assert.Null(window.Add(30));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void FullWindowGivesAverageAndWorst()
    {
        FrameWindow window = new(4);
        _ = window.Add(10);
        _ = window.Add(40);
        _ = window.Add(20);

        string? line = window.Add(30);

        Assert.Equal("T7UI frames: avg 25.00 ms, worst 40.00 ms over 4 frames", line);
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void WindowStartsAgainAfterALine()
    {
        FrameWindow window = new(2);
        _ = window.Add(100);
        _ = window.Add(100);

        Assert.Null(window.Add(5));
        Assert.Equal("T7UI frames: avg 6.00 ms, worst 7.00 ms over 2 frames", window.Add(7));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void ResetDropsAPartWindow()
    {
        FrameWindow window = new(2);
        _ = window.Add(100);

        window.Reset();

        Assert.Null(window.Add(4));
        Assert.Equal("T7UI frames: avg 4.00 ms, worst 4.00 ms over 2 frames", window.Add(4));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void LineUsesAFullStopWhateverTheCulture()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            FrameWindow window = new(1);

            Assert.Equal("T7UI frames: avg 16.67 ms, worst 16.67 ms over 1 frames", window.Add(16.666));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [Trait("req", "REQ-PERF-01")]
    [InlineData(0)]
    [InlineData(-1)]
    public void WindowSizeMustBePositive(int frames)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new FrameWindow(frames));
    }
}
