// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MatchTiles;

/// <summary>
/// Every text T7UI added to a squad bar tile, keyed by the text's native pointer, so the game's
/// value callback finds a T7UI text with one lookup and no allocation (REQ-PERF-01). Grouped by
/// list, so a list that leaves the screen lets go of all its texts at once (REQ-CORE-08).
/// Bounded: a list holds at most listTextLimit texts and the book at most listLimit lists; at a
/// limit the add is refused (returns false) and the tile stays as the game shows it. Main thread only.
/// </summary>
public sealed class MatchTileBook
{
    private readonly int _listLimit;
    private readonly int _listTextLimit;
    private readonly Dictionary<IntPtr, MatchTileTag> _texts = new();

    // Only lists with at least one text are kept, so the count is ListCount.
    private readonly Dictionary<IntPtr, List<IntPtr>> _lists = new();

    /// <summary>Limits must be at least 1, else ArgumentOutOfRangeException.</summary>
    public MatchTileBook(int listLimit, int listTextLimit)
    {
        if (listLimit < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(listLimit), listLimit, "The limit must be at least 1.");
        }

        if (listTextLimit < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(listTextLimit), listTextLimit, "The limit must be at least 1.");
        }

        _listLimit = listLimit;
        _listTextLimit = listTextLimit;
    }

    /// <summary>The number of texts in the book.</summary>
    public int Count => _texts.Count;

    /// <summary>The number of lists with at least one text.</summary>
    public int ListCount => _lists.Count;

    /// <summary>The tag of a T7UI text; false for any other pointer, IntPtr.Zero included.</summary>
    public bool TryGet(IntPtr text, out MatchTileTag tag)
    {
        // IntPtr.Zero is never added, so it is never found.
        return _texts.TryGetValue(text, out tag);
    }

    /// <summary>
    /// Adds a text of a list. False when a pointer is IntPtr.Zero, the kind is None, or a limit
    /// is reached. Adding a pointer already in the book replaces its tag (a reused native
    /// address) and moves it to the new list.
    /// </summary>
    public bool Add(IntPtr list, IntPtr text, MatchTileKind kind)
    {
        if (list == IntPtr.Zero || text == IntPtr.Zero || kind is <= MatchTileKind.None or > MatchTileKind.Collapsed)
        {
            return false;
        }

        if (_texts.TryGetValue(text, out MatchTileTag existing))
        {
            if (existing.List == list)
            {
                _texts[text] = new MatchTileTag(kind, list);
                return true;
            }

            // The address now holds a text of another list; the old entry is stale even if the add below is refused.
            Forget(text, existing.List);
        }

        if (!_lists.TryGetValue(list, out List<IntPtr>? texts))
        {
            if (_lists.Count >= _listLimit)
            {
                return false;
            }

            texts = new List<IntPtr>();
            _lists.Add(list, texts);
        }
        else if (texts.Count >= _listTextLimit)
        {
            return false;
        }

        texts.Add(text);
        _texts[text] = new MatchTileTag(kind, list);
        return true;
    }

    /// <summary>Removes one text. True when it was in the book.</summary>
    public bool Remove(IntPtr text)
    {
        if (!_texts.TryGetValue(text, out MatchTileTag existing))
        {
            return false;
        }

        Forget(text, existing.List);
        return true;
    }

    /// <summary>Removes every text of a list and copies their pointers into removed (cleared first); returns how many.</summary>
    public int DropList(IntPtr list, List<IntPtr> removed)
    {
        ArgumentNullException.ThrowIfNull(removed);
        removed.Clear();
        if (!_lists.Remove(list, out List<IntPtr>? texts))
        {
            return 0;
        }

        foreach (IntPtr text in texts)
        {
            _ = _texts.Remove(text);
            removed.Add(text);
        }

        return texts.Count;
    }

    /// <summary>The number of texts of a list.</summary>
    public int TextsOf(IntPtr list)
    {
        return _lists.TryGetValue(list, out List<IntPtr>? texts) ? texts.Count : 0;
    }

    /// <summary>Empties the book.</summary>
    public void Clear()
    {
        _texts.Clear();
        _lists.Clear();
    }

    private void Forget(IntPtr text, IntPtr list)
    {
        _ = _texts.Remove(text);
        if (_lists.TryGetValue(list, out List<IntPtr>? texts) && texts.Remove(text) && texts.Count == 0)
        {
            _ = _lists.Remove(list);
        }
    }
}
