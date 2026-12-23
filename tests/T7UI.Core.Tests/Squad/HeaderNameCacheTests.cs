// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Squad;

using Xunit;

namespace T7UI.Core.Tests.Squad;

public sealed class HeaderNameCacheTests
{
    [Fact]
    [Trait("req", "REQ-SQUAD-05")]
    public void ANameIsRememberedInItsLanguage()
    {
        HeaderNameCache names = new();
        names.Set("en", 26889, "Condition");
        Assert.True(names.TryGet("en", 26889, out string? name));
        Assert.Equal("Condition", name);
        Assert.False(names.TryGet("en", 13695, out _));
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-05")]
    public void ANewLanguageForgetsEveryName()
    {
        // The Arabic bar of the 1.0.0-beta.4 round kept the English header names.
        HeaderNameCache names = new();
        names.Set("en", 26889, "Condition");
        names.Set("en", 13695, "Morale");
        Assert.False(names.TryGet("ar", 26889, out _));
        names.Set("ar", 26889, "A");
        Assert.True(names.TryGet("ar", 26889, out string? name));
        Assert.Equal("A", name);
        Assert.False(names.TryGet("en", 13695, out _));
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-05")]
    public void AnUnreadLanguageIsALanguageOfItsOwn()
    {
        HeaderNameCache names = new();
        names.Set(null, 26889, "Condition");
        Assert.True(names.TryGet(null, 26889, out _));
        Assert.False(names.TryGet("en", 26889, out _));
    }

    [Fact]
    [Trait("req", "REQ-SQUAD-05")]
    public void ANameThatCouldNotBeReadIsRememberedUntilCleared()
    {
        HeaderNameCache names = new();
        names.Set("en", 26889, null);
        Assert.True(names.TryGet("en", 26889, out string? name));
        Assert.Null(name);
        names.Clear();
        Assert.False(names.TryGet("en", 26889, out _));
    }
}
