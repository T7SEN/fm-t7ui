// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Squad;

/// <summary>
/// The full column names read from the game so far, by text id, for one game language at a time
/// (REQ-SQUAD-05). The game changes its language without a restart, so the first name stored in
/// another language drops the old ones. A language that could not be read counts as one of its
/// own. A null name is an id the game has no text for.
/// </summary>
public sealed class HeaderNameCache
{
    private readonly Dictionary<int, string?> _names = new();
    private string? _language;

    /// <summary>The name stored for the id in this language; false when there is none.</summary>
    public bool TryGet(string? language, int id, out string? name)
    {
        name = null;
        return string.Equals(language, _language, StringComparison.Ordinal) && _names.TryGetValue(id, out name);
    }

    /// <summary>Stores a name; the names of any other language go first.</summary>
    public void Set(string? language, int id, string? name)
    {
        if (!string.Equals(language, _language, StringComparison.Ordinal))
        {
            _names.Clear();
            _language = language;
        }

        _names[id] = name;
    }

    /// <summary>Forgets every name.</summary>
    public void Clear()
    {
        _names.Clear();
    }
}
