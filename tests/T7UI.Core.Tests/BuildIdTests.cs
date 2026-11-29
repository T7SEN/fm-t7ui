// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core;

using Xunit;

namespace T7UI.Core.Tests;

public sealed class BuildIdTests
{
    [Fact]
    [Trait("req", "REQ-CORE-02")]
    public void GamePassBuildGivesProductStoreAndFileSafeName()
    {
        BuildId id = BuildId.Create("27.1.1+2511875", "0.9.2562.0");

        Assert.Equal("27.1.1+2511875", id.Product);
        Assert.Equal("GamePass 0.9.2562.0", id.Store);
        Assert.Equal("27.1.1-2511875", id.FileSafe);
    }

    [Fact]
    [Trait("req", "REQ-CORE-02")]
    public void NoAppxManifestMeansSteamOrEpic()
    {
        Assert.Equal("Steam/Epic", BuildId.Create("27.1.1+2511875", null).Store);
    }

    [Fact]
    [Trait("req", "REQ-CORE-02")]
    public void MissingProductVersionIsUnknown()
    {
        BuildId id = BuildId.Create(null, null);

        Assert.Equal("unknown", id.Product);
        Assert.Equal("unknown", id.FileSafe);
    }

    [Fact]
    [Trait("req", "REQ-CORE-02")]
    public void ReadsVersionFromNamespacedManifest()
    {
        const string manifest =
            "<Package xmlns=\"http://schemas.microsoft.com/appx/manifest/foundation/windows10\">" +
            "<Identity Name=\"SportsInteractive.FootballManager27\" Version=\"0.9.2562.0\" /></Package>";

        Assert.Equal("0.9.2562.0", BuildId.ReadAppxVersion(manifest));
    }

    [Fact]
    [Trait("req", "REQ-CORE-02")]
    public void BrokenManifestReturnsNull()
    {
        Assert.Null(BuildId.ReadAppxVersion("<Package"));
    }

    [Fact]
    [Trait("req", "REQ-CORE-02")]
    public void AManifestWithADtdIsRefused()
    {
        // An entity would be expanded if DTDs were read; the reader refuses the document instead.
        const string manifest =
            "<!DOCTYPE Package [<!ENTITY v \"0.9.2562.0\">]>" +
            "<Package><Identity Name=\"SportsInteractive.FootballManager27\" Version=\"&v;\" /></Package>";

        Assert.Null(BuildId.ReadAppxVersion(manifest));
        Assert.Equal("GamePass unknown", BuildId.FromGameFiles("27.1.1+2511875", manifest).Store);
    }

    [Fact]
    [Trait("req", "REQ-CORE-02")]
    public void NoManifestFileMeansSteamOrEpic()
    {
        BuildId id = BuildId.FromGameFiles("27.1.1+2511875", null);

        Assert.Equal("27.1.1+2511875", id.Product);
        Assert.Equal("Steam/Epic", id.Store);
    }

    [Fact]
    [Trait("req", "REQ-CORE-02")]
    public void UnreadableManifestMeansGamePassUnknown()
    {
        Assert.Equal("GamePass unknown", BuildId.FromGameFiles("27.1.1+2511875", "<Package").Store);
        Assert.Equal("GamePass unknown", BuildId.FromGameFiles("27.1.1+2511875", string.Empty).Store);
    }

    [Fact]
    [Trait("req", "REQ-CORE-02")]
    public void ReadableManifestGivesGamePassVersion()
    {
        const string manifest =
            "<Package xmlns=\"http://schemas.microsoft.com/appx/manifest/foundation/windows10\">" +
            "<Identity Name=\"SportsInteractive.FootballManager27\" Version=\"0.9.2562.0\" /></Package>";

        Assert.Equal("GamePass 0.9.2562.0", BuildId.FromGameFiles("27.1.1+2511875", manifest).Store);
    }
}
