// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

using T7UI.Core.MergedTechnicals;

using Xunit;

namespace T7UI.Core.Tests.MergedTechnicals;

public sealed class NameComparerTests
{
    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void CaseIsIgnored()
    {
        NameComparer comparer = new(CultureInfo.GetCultureInfo("en-GB"));

        Assert.Equal(0, comparer.Compare("first touch", "First Touch"));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void AccentedLettersSortBesideTheirBaseLetterNotAfterZ()
    {
        NameComparer comparer = new(CultureInfo.InvariantCulture);

        // Ordinal would put "É" after every ASCII letter.
        Assert.True(comparer.Compare("Éclat", "Finishing") < 0);
        Assert.True(comparer.Compare("Dribbling", "Éclat") < 0);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void TheCultureIsKept()
    {
        CultureInfo culture = CultureInfo.GetCultureInfo("fr-FR");

        Assert.Same(culture, new NameComparer(culture).Culture);
        _ = Assert.Throws<ArgumentNullException>(() => new NameComparer(null!));
    }
}
