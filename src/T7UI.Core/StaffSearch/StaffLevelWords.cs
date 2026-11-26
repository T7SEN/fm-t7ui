// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffSearch;

/// <summary>
/// The game's own word for each staff attribute band, mapped back to its band (REQ-STAFF-05).
/// Both sides of the match come from the game: the table is filled with the words the game's
/// translation table gives for each band, and a level text is looked up with the word the game
/// bound to it. So the match is exact (ordinal), no text is parsed, no number is read from text
/// and any game language works (REQ-CORE-06). A word that two bands share, or that no band has,
/// keeps the game's word. The ranges come from the game's bands too (<see cref="Ranges"/>); without
/// them every word is kept. A lookup allocates nothing.
/// </summary>
public sealed class StaffLevelWords
{
    /// <summary>
    /// The second translation column of NonPlayerAttributeDataCollection. Its words are read as
    /// well as the column the word cells use (StaffWordFunctions.WordColumn), because the filter
    /// items' names may come from either.
    /// </summary>
    public const string GenderedColumn = "Translation";

    private const int Ambiguous = -1;

    private readonly Dictionary<string, int> _bands = new(StringComparer.Ordinal);

    /// <summary>The ranges of the game's bands, read with the words; null keeps every word.</summary>
    public StaffLevelRanges? Ranges { get; set; }

    /// <summary>The number of distinct words held, ambiguous ones included.</summary>
    public int Count => _bands.Count;

    /// <summary>Forgets every word.</summary>
    public void Clear()
    {
        _bands.Clear();
    }

    /// <summary>Adds the game's word for a band. Empty words and bands outside the table are ignored.</summary>
    public void Add(int band, string? word)
    {
        if (band < 0 || band > StaffLevelRanges.MaxBand || string.IsNullOrEmpty(word))
        {
            return;
        }

        if (_bands.TryGetValue(word, out int known))
        {
            if (known != band)
            {
                _bands[word] = Ambiguous;
            }

            return;
        }

        _bands.Add(word, band);
    }

    /// <summary>The one band whose word this is. False for an unknown or ambiguous word.</summary>
    public bool TryBand(string? word, out int band)
    {
        band = -1;
        if (string.IsNullOrEmpty(word) || !_bands.TryGetValue(word, out int found) || found == Ambiguous)
        {
            return false;
        }

        band = found;
        return true;
    }

    /// <summary>The range to show for the game's word, or null to keep the word.</summary>
    public string? RangeFor(string? word)
    {
        return Ranges is not null && TryBand(word, out int band) ? Ranges.RangeText(band) : null;
    }
}
