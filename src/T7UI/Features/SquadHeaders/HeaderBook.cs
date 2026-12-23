// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;
using SI.Translation;

using T7UI.Core.Squad;
using T7UI.Features.SquadCells;

namespace T7UI.Features.SquadHeaders;

/// <summary>
/// The live squad and tactics tables and their target headers. A header shows the full name
/// through the game's own header text setter, and its own text is kept so a switch-off, a table
/// that leaves the screen or a replaced header puts it back; no header keeps T7UI's text without
/// being tracked. Every cache is bounded and keyed by native pointer, and a table's entries go
/// when it leaves the screen, so main menu and reload leave nothing behind (REQ-CORE-08). Main
/// thread only.
/// </summary>
internal static class HeaderBook
{
    // Live squad and tactics tables at once; more means detach events were missed.
    private const int MaxTables = 32;

    // Other tables remembered as not squad or tactics, so their header binds return at once.
    private const int MaxOtherTables = 128;

    private const int MaxHeaders = 256;
    private const int MaxPending = 128;
    private const int MaxQueued = 16;
    private const int MaxLogged = 64;
    private const int MaxNotReadyLogged = 16;

    // Frame steps a bound header may wait for its text or its column's cell template.
    private const int MaxTries = 300;

    private static readonly Dictionary<IntPtr, HeaderTable> Tables = new();
    private static readonly HashSet<IntPtr> Others = new();
    private static readonly Dictionary<IntPtr, HeaderEntry> Headers = new();
    private static readonly HeaderNameCache Names = new();
    private static readonly HashSet<(SquadTableKind Kind, string ColumnId)> Logged = new();
    private static readonly HashSet<int> NamesMissingLogged = new();
    private static readonly HashSet<(SquadTableKind Kind, string ColumnId)> NotReadyLogged = new();
    private static readonly List<IntPtr> Scratch = new();
    private static readonly List<PendingHeader> Pending = new();
    private static readonly List<PendingHeader> Retry = new();
    private static readonly List<StreamedTable> Queued = new();
    private static readonly List<StreamedTable> QueuedNow = new();

    private static long s_sequence;
    private static bool s_tablesFullLogged;
    private static bool s_headersFullLogged;

    /// <summary>True while T7UI itself sets a header's text, so the text postfix leaves that write alone.</summary>
    internal static bool Writing { get; private set; }

    /// <summary>How many headers are tracked.</summary>
    internal static int HeaderCount => Headers.Count;

    /// <summary>How many squad and tactics tables are tracked.</summary>
    internal static int TableCount => Tables.Count;

    /// <summary>How many tables are known to be neither squad nor tactics tables.</summary>
    internal static int OtherCount => Others.Count;

    /// <summary>How many headers wait for their text or their column's cell template.</summary>
    internal static int PendingCount => Pending.Count;

    /// <summary>True while any table is known, squad, tactics or other.</summary>
    internal static bool AnyTable => Tables.Count > 0 || Others.Count > 0;

    /// <summary>True while headers wait for their text or tables wait for the frame step walk.</summary>
    internal static bool HasWork => Pending.Count > 0 || Queued.Count > 0;

    /// <summary>Headers the last walk or restore could not handle; one that fails never stops the others.</summary>
    internal static int Failed { get; private set; }

    /// <summary>True when the table is known, squad, tactics or other.</summary>
    internal static bool Knows(IntPtr table)
    {
        return Tables.ContainsKey(table) || Others.Contains(table);
    }

    /// <summary>True when the table is known to be neither a squad nor a tactics table.</summary>
    internal static bool IsOther(IntPtr table)
    {
        return Others.Contains(table);
    }

    /// <summary>The tracked entry of a header.</summary>
    internal static bool TryGet(IntPtr header, out HeaderEntry entry)
    {
        return Headers.TryGetValue(header, out entry!);
    }

    /// <summary>A header the game just bound, its text already set by the game.</summary>
    internal static void OnBound(StreamedTable table, StreamedTable.Header header)
    {
        HeaderTable? state = Track(table);
        if (state is not null)
        {
            _ = Consider(table, state, header, ++s_sequence, 0, retry: true);
        }
    }

    /// <summary>The game set a tracked header's text again: keep it as the game's text, then show the full name again.</summary>
    internal static void OnGameText(HeaderEntry entry, string? text)
    {
        if (string.IsNullOrEmpty(text) || string.Equals(text, entry.Name, StringComparison.Ordinal))
        {
            return;
        }

        // The game also writes its texts again after a language change, so the full name is looked
        // up again in the game's current language.
        entry.Name = NameOf(entry.NameId, entry.Table.Kind, entry.ColumnId) ?? entry.Name;
        entry.GameText = text;
        Show(entry);
    }

    /// <summary>
    /// A table came onto the screen. A squad or tactics table not tracked yet is walked at the
    /// next frame step, never inside the game's attach event.
    /// </summary>
    internal static void OnAttached(StreamedTable table)
    {
        if (Track(table) is null || Queued.Count >= MaxQueued)
        {
            return;
        }

        IntPtr pointer = table.Pointer;
        foreach (StreamedTable queued in Queued)
        {
            if (queued.Pointer == pointer)
            {
                return;
            }
        }

        Queued.Add(table);
    }

    /// <summary>A table left the screen: its headers get the game's text back and it is no longer tracked.</summary>
    internal static void OnDetached(IntPtr table)
    {
        _ = Others.Remove(table);
        if (!Tables.ContainsKey(table))
        {
            return;
        }

        Failed = 0;
        _ = ForgetTable(table);
    }

    /// <summary>
    /// A live screen switch-off: every tracked table of the kind gets the game's headers back and
    /// is no longer tracked, so its headers stay the game's while the screen is off (Track leaves
    /// such tables alone). Returns how many headers changed back.
    /// </summary>
    internal static int RestoreKind(SquadTableKind kind)
    {
        Failed = 0;
        Scratch.Clear();
        foreach (KeyValuePair<IntPtr, HeaderTable> entry in Tables)
        {
            if (entry.Value.Kind == kind)
            {
                Scratch.Add(entry.Key);
            }
        }

        int restored = 0;
        foreach (IntPtr table in Scratch)
        {
            restored += ForgetTable(table);
        }

        Scratch.Clear();
        return restored;
    }

    /// <summary>How many tracked headers of tables of the kind show the full name.</summary>
    internal static int ShownCount(SquadTableKind kind)
    {
        int shown = 0;
        foreach (KeyValuePair<IntPtr, HeaderTable> entry in Tables)
        {
            if (entry.Value.Kind != kind)
            {
                continue;
            }

            foreach (HeaderEntry header in entry.Value.Headers)
            {
                if (header.Shown)
                {
                    shown++;
                }
            }
        }

        return shown;
    }

    /// <summary>
    /// Shows the full name on the target headers of a squad or tactics table found by a walk.
    /// Returns how many headers show it.
    /// </summary>
    internal static int WalkTable(StreamedTable table)
    {
        HeaderTable? state = Track(table);
        if (state is null)
        {
            return 0;
        }

        Il2CppSystem.Collections.Generic.List<StreamedTable.Column>? columns = table.m_columns;
        int count = columns?.Count ?? 0;
        int shown = 0;
        for (int i = 0; i < count; i++)
        {
            try
            {
                StreamedTable.Header? header = columns![i]?.Header;
                if (header is not null && Consider(table, state, header, ++s_sequence, 0, retry: false))
                {
                    shown++;
                }
            }
            catch (Exception)
            {
                Failed++;
            }
        }

        return shown;
    }

    /// <summary>Main thread, frame step: walks the tables that came back onto the screen.</summary>
    internal static void WalkQueued()
    {
        if (Queued.Count == 0)
        {
            return;
        }

        Failed = 0;
        QueuedNow.Clear();
        QueuedNow.AddRange(Queued);
        Queued.Clear();
        foreach (StreamedTable table in QueuedNow)
        {
            try
            {
                _ = WalkTable(table);
            }
            catch (Exception)
            {
                Failed++;
            }
        }

        QueuedNow.Clear();
    }

    /// <summary>Main thread, frame step: tries the waiting headers again.</summary>
    internal static void RetryPending()
    {
        if (Pending.Count == 0)
        {
            return;
        }

        Retry.Clear();
        Retry.AddRange(Pending);
        Pending.Clear();
        foreach (PendingHeader pending in Retry)
        {
            try
            {
                if (Tables.TryGetValue(pending.Table.Pointer, out HeaderTable? state))
                {
                    _ = Consider(pending.Table, state, pending.Header, pending.Sequence, pending.Tries + 1, retry: true);
                }
            }
            catch (Exception)
            {
                Failed++;
            }
        }

        Retry.Clear();
    }

    /// <summary>Puts the game's text back on every tracked header and forgets every table. Returns how many headers changed back.</summary>
    internal static int RestoreAndClear()
    {
        Failed = 0;
        int restored = 0;
        foreach (HeaderEntry entry in Headers.Values)
        {
            try
            {
                if (Restore(entry))
                {
                    restored++;
                }
            }
            catch (Exception)
            {
                Failed++;
            }
        }

        Headers.Clear();
        Tables.Clear();
        Others.Clear();
        Pending.Clear();
        Queued.Clear();
        Names.Clear();
        return restored;
    }

    /// <summary>Forgets the cached full names, so a switch-on reads them again in the game's current language.</summary>
    internal static void ForgetNames()
    {
        Names.Clear();
    }

    // The tracked state of a squad or tactics table, made once; null for every other table.
    private static HeaderTable? Track(StreamedTable table)
    {
        IntPtr pointer = table.Pointer;
        if (Tables.TryGetValue(pointer, out HeaderTable? state))
        {
            return state;
        }

        if (Others.Contains(pointer))
        {
            return null;
        }

        // The list binding's path, a name the templates define; a table without one yet is read
        // again at its next header bind.
        string? listPath = table.m_binding?.Direct?.Path?.Path;
        if (string.IsNullOrEmpty(listPath))
        {
            return null;
        }

        SquadTableKind kind = SquadColumns.TableKindOf(listPath);
        if (kind == SquadTableKind.None)
        {
            if (Others.Count >= MaxOtherTables)
            {
                Others.Clear();
            }

            _ = Others.Add(pointer);
            return null;
        }

        // Screen switched off (REQ-SET-04): the game's headers stay and the table is not tracked,
        // nor remembered as another table, so a switch-on walk finds it again.
        if (!FullHeaders.ScreenApplied(kind))
        {
            return null;
        }

        if (Tables.Count >= MaxTables)
        {
            DropDetached();
            if (Tables.Count >= MaxTables)
            {
                if (!s_tablesFullLogged)
                {
                    s_tablesFullLogged = true;
                    Plugin.L.LogWarning(SquadHeaderLines.TablesFull(MaxTables));
                }

                return null;
            }
        }

        state = new HeaderTable(table, pointer, kind);
        Tables.Add(pointer, state);
        return state;
    }

    // One header: when its column is a target, the full name replaces the game's text. Returns
    // true when the header shows the full name. A header bound before its text or its column's
    // cell template is there waits for the next frame steps when retry is true.
    private static bool Consider(StreamedTable table, HeaderTable state, StreamedTable.Header header, long sequence, int tries, bool retry)
    {
        // Only a target column goes further, so no other column waits for its template.
        string? columnId = header.ColumnID;
        if (string.IsNullOrEmpty(columnId) || !SquadHeaderNames.IsCandidate(state.Kind, columnId))
        {
            return false;
        }

        string? template = TemplateOf(table, columnId);
        if (template is null)
        {
            AddPending(retry, table, state, header, columnId, tries, sequence);
            return false;
        }

        int? nameId = SquadHeaderNames.FullNameId(state.Kind, columnId, template);
        if (nameId is null)
        {
            return false;
        }

        string? name = NameOf(nameId.Value, state.Kind, columnId);
        if (name is null)
        {
            return false;
        }

        string? gameText = GameText(header);
        if (string.IsNullOrEmpty(gameText))
        {
            AddPending(retry, table, state, header, columnId, tries, sequence);
            return false;
        }

        HeaderEntry? entry = Entry(state, header, columnId, template, nameId.Value, name, sequence);
        if (entry is null)
        {
            return false;
        }

        // The game's own text, unless the header still shows the full name.
        if (!string.Equals(gameText, name, StringComparison.Ordinal) || entry.GameText is null)
        {
            entry.GameText = gameText;
        }

        Show(entry);
        return true;
    }

    // The entry of a header, made when it is new. A new header of a column already tracked in the
    // table replaces the old one (the game made it again, for example after a view switch), unless
    // the old one is the later of the two.
    private static HeaderEntry? Entry(HeaderTable state, StreamedTable.Header header, string columnId, string template, int nameId, string name, long sequence)
    {
        IntPtr pointer = header.Pointer;
        if (Headers.TryGetValue(pointer, out HeaderEntry? entry))
        {
            entry.Name = name;
            entry.Sequence = Math.Max(entry.Sequence, sequence);
            return entry;
        }

        HeaderEntry? old = state.Find(columnId);
        if (old is not null)
        {
            if (old.Sequence > sequence)
            {
                return null;
            }

            RestoreSafely(old);
            _ = state.Headers.Remove(old);
            _ = Headers.Remove(old.Pointer);
        }

        if (Headers.Count >= MaxHeaders)
        {
            if (!s_headersFullLogged)
            {
                s_headersFullLogged = true;
                Plugin.L.LogWarning(SquadHeaderLines.HeadersFull(MaxHeaders));
            }

            return null;
        }

        entry = new HeaderEntry(header, pointer, state, columnId, template, nameId, name, sequence);
        Headers.Add(pointer, entry);
        state.Headers.Add(entry);
        return entry;
    }

    // The game's own header text setter, so the label and a header whose template is still
    // loading behave exactly as for the game's own text.
    private static void Show(HeaderEntry entry)
    {
        bool write = !string.Equals(entry.GameText, entry.Name, StringComparison.Ordinal);
        if (write)
        {
            SetText(entry.Header, entry.Name);
        }

        entry.Shown = true;
        if (Logged.Count < MaxLogged && Logged.Add((entry.Table.Kind, entry.ColumnId)))
        {
            Plugin.L.LogInfo(SquadHeaderLines.Applied(entry.Table.Kind, entry.ColumnId, entry.Template, entry.NameId, entry.Name, entry.GameText));
        }
    }

    // True when the header changed back to the game's text.
    private static bool Restore(HeaderEntry entry)
    {
        if (!entry.Shown)
        {
            return false;
        }

        entry.Shown = false;
        if (entry.GameText is null || string.Equals(entry.GameText, entry.Name, StringComparison.Ordinal))
        {
            return false;
        }

        SetText(entry.Header, entry.GameText);
        return true;
    }

    // One tracked table: its headers get the game's text back and it is forgotten with its waiting
    // headers and its queued walk. Returns how many headers changed back.
    private static int ForgetTable(IntPtr table)
    {
        if (!Tables.Remove(table, out HeaderTable? state))
        {
            return 0;
        }

        int restored = 0;
        foreach (HeaderEntry entry in state.Headers)
        {
            try
            {
                if (Restore(entry))
                {
                    restored++;
                }
            }
            catch (Exception)
            {
                Failed++;
            }

            _ = Headers.Remove(entry.Pointer);
        }

        state.Headers.Clear();
        for (int i = Pending.Count - 1; i >= 0; i--)
        {
            if (Pending[i].Table.Pointer == table)
            {
                Pending.RemoveAt(i);
            }
        }

        for (int i = Queued.Count - 1; i >= 0; i--)
        {
            if (Queued[i].Pointer == table)
            {
                Queued.RemoveAt(i);
            }
        }

        return restored;
    }

    private static void RestoreSafely(HeaderEntry entry)
    {
        try
        {
            _ = Restore(entry);
        }
        catch (Exception)
        {
            Failed++;
        }
    }

    private static void SetText(StreamedTable.Header header, string text)
    {
        Writing = true;
        try
        {
            header.SetText(text);
        }
        finally
        {
            Writing = false;
        }
    }

    // The label's text once the header template is loaded, else the text the game keeps for it.
    private static string? GameText(StreamedTable.Header header)
    {
        SIText? label = header.TextLabel;
        string? text = label is null ? null : label.text;
        return string.IsNullOrEmpty(text) ? header.m_pendingText : text;
    }

    // The name of the column's cell template, read the same way as the squad cells read it.
    private static string? TemplateOf(StreamedTable table, string columnId)
    {
        return SquadTemplates.CellTemplateOf(table, columnId);
    }

    // Tables whose screen closed without a detach event are let go first when the book is full.
    private static void DropDetached()
    {
        Scratch.Clear();
        foreach (KeyValuePair<IntPtr, HeaderTable> entry in Tables)
        {
            bool gone;
            try
            {
                gone = entry.Value.Table.panel is null;
            }
            catch (Exception)
            {
                gone = true;
            }

            if (gone)
            {
                Scratch.Add(entry.Key);
            }
        }

        foreach (IntPtr table in Scratch)
        {
            OnDetached(table);
        }

        Scratch.Clear();
    }

    // The game's translated full name, read once per id and language; an id without text keeps the
    // game's header.
    private static string? NameOf(int nameId, SquadTableKind kind, string columnId)
    {
        string? language = GameLanguage.Read();
        if (Names.TryGet(language, nameId, out string? cached))
        {
            return cached;
        }

        TranslationID id = new() { GameID = nameId };
        string? text = id.GetTranslatedString();
        string? name = string.IsNullOrWhiteSpace(text) ? null : text;
        Names.Set(language, nameId, name);
        if (name is null && NamesMissingLogged.Count < MaxLogged && NamesMissingLogged.Add(nameId))
        {
            Plugin.L.LogWarning(SquadHeaderLines.NameMissing(kind, columnId, nameId));
        }

        return name;
    }

    private static void AddPending(bool retry, StreamedTable table, HeaderTable state, StreamedTable.Header header, string columnId, int tries, long sequence)
    {
        if (!retry)
        {
            return;
        }

        if (tries >= MaxTries)
        {
            if (NotReadyLogged.Count < MaxNotReadyLogged && NotReadyLogged.Add((state.Kind, columnId)))
            {
                Plugin.L.LogWarning(SquadHeaderLines.NotReady(state.Kind, columnId, MaxTries));
            }

            return;
        }

        IntPtr pointer = header.Pointer;
        if (Pending.Count >= MaxPending)
        {
            return;
        }

        foreach (PendingHeader pending in Pending)
        {
            if (pending.HeaderPointer == pointer)
            {
                return;
            }
        }

        Pending.Add(new PendingHeader(table, header, pointer, tries, sequence));
    }
}
