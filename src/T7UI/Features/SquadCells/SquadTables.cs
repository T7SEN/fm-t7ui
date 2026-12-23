// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;
using SI.UI;

using T7UI.Core;
using T7UI.Core.Squad;
using T7UI.Guard;
using T7UI.Settings;

using UnityEngine.UIElements;

namespace T7UI.Features.SquadCells;

/// <summary>
/// Squad and tactics tables (REQ-SQUAD-01 to REQ-SQUAD-04, REQ-SQUAD-06): a text is added next
/// to the game's element when the table creates the cell, which happens once per table build and
/// never while rows recycle. Live tables are tracked, not cells; a table leaves the tracking when
/// it leaves the screen and its texts are found again if it comes back without a rebuild. Every
/// tree and binding change outside cell creation happens at the frame step, never inside a game
/// event (D-033, D-039). One table that fails never stops a walk of the others. T7UI never adds,
/// removes or resizes a column, so no saved table view changes. Main thread only.
/// </summary>
internal static class SquadTables
{
    // Live squad and tactics tables at once; more means detach events were missed.
    private const int MaxTables = 32;

    // Tables known not to be squad or tactics tables; forgotten when they leave the screen.
    private const int MaxIgnored = 256;

    private const int MaxCandidateIds = 512;
    private const int MaxBindQueue = 1024;

    // Cells made before their content: checked at each frame step for about ten seconds, then
    // once a second.
    private const int MaxPendingCells = 4096;
    private const int MaxLoggedTables = 16;

    // Distinct list paths of ignored tables written to the debug log a session.
    private const int MaxIgnoredLogged = 32;
    private const int NoOwner = -1;

    private static readonly SquadTableKind[] TableKinds = { SquadTableKind.Squad, SquadTableKind.Tactics };

    private static readonly string[] CellTemplates =
    {
        SquadColumns.ConditionIconCell,
        SquadColumns.ConditionCell,
        SquadColumns.SharpnessCell,
        SquadColumns.FatigueIconCell,
        SquadColumns.MoraleIconOnlyCell,
        SquadColumns.MoraleCell,
    };

    private static readonly Dictionary<IntPtr, SquadTableState> Tables = new();
    private static readonly HashSet<IntPtr> Ignored = new();
    // A candidate column's owning feature as its number, or NoOwner.
    private static readonly Dictionary<string, int> Candidates = new(StringComparer.Ordinal);
    private static readonly HashSet<string> LoggedTables = new(StringComparer.Ordinal);
    private static readonly HashSet<string> IgnoredLogged = new(StringComparer.Ordinal);
    private static readonly List<IntPtr> Queued = new();
    private static readonly List<SquadCellLink> BindQueue = new();
    private static readonly List<PendingCell> PendingCells = new();

    // Moves only while a cell waits (InsertPending).
    private static float s_pendingClock;
    private static readonly List<IntPtr> Scratch = new();
    private static readonly List<int> ColumnIndexes = new();
    private static readonly List<SquadCellKind> ColumnKinds = new();
    private static readonly List<string> ColumnIds = new();

    private static bool s_tablesFullLogged;
    private static bool s_cellsFullLogged;
    private static bool s_bindQueueFullLogged;
    private static bool s_queuedBindLogged;
    private static bool s_pendingLogged;
    private static bool s_pendingFullLogged;
    private static string? s_firstMissingColumn;
    private static string? s_firstMissingTemplate;

    private enum WalkMode
    {
        // Inside the game's attach event: texts already in place are known again; nothing changes.
        Register,

        // A switch change: texts added or taken out to match the switch.
        Apply,

        // A table that came back: as Apply, and every bound text is bound again so its value and
        // colour are read afresh from the game's data.
        Refresh,
    }

    /// <summary>True once any squad or tactics table was tracked this session.</summary>
    internal static bool AnySeen { get; private set; }

    /// <summary>How many tables are tracked.</summary>
    internal static int Count => Tables.Count;

    /// <summary>How many tables are known not to be squad or tactics tables.</summary>
    internal static int IgnoredCount => Ignored.Count;

    /// <summary>True while returning tables wait for the frame step.</summary>
    internal static bool HasQueued => Queued.Count > 0;

    /// <summary>True while texts made in rows that were already bound wait for the frame step.</summary>
    internal static bool HasBindQueue => BindQueue.Count > 0;

    /// <summary>True while cells the table made before their content wait for it.</summary>
    internal static bool HasPendingCells => PendingCells.Count > 0;

    /// <summary>How many cells wait for their content.</summary>
    internal static int PendingCount => PendingCells.Count;

    /// <summary>Cells whose game element was not found when the table made them, this session.</summary>
    internal static int Missing { get; private set; }

    /// <summary>The column of the first such cell, for the debug fact line.</summary>
    internal static string MissingWhere => LogText.OneLine(s_firstMissingColumn ?? "unknown", 60) + ", cell " + LogText.OneLine(s_firstMissingTemplate ?? "unknown", 80);

    /// <summary>Counts of the last walk: cells visited, texts added, bound, taken out, failed.</summary>
    internal static int Visits { get; private set; }

    internal static int Added { get; private set; }

    internal static int Bound { get; private set; }

    internal static int Removed { get; set; }

    internal static int Failed { get; set; }

    /// <summary>Starts the counts of a walk from 0.</summary>
    internal static void ResetCounts()
    {
        Visits = 0;
        Added = 0;
        Bound = 0;
        Removed = 0;
        Failed = 0;
    }

    /// <summary>
    /// True when the column id is one T7UI may change in some squad or tactics table, from the
    /// Core table of columns. The first test for every created cell in the game, so the answer is
    /// kept per id.
    /// </summary>
    internal static bool IsCandidateColumn(string? columnId)
    {
        return CandidateFeature(columnId, out _);
    }

    /// <summary>
    /// As <see cref="IsCandidateColumn"/>, and gives the feature that owns the column: Jadedness
    /// for the Fatigue columns, Condition for the others. A column's cells are classified under
    /// that feature's fail-safe.
    /// </summary>
    internal static bool CandidateFeature(string? columnId, out SquadFeature feature)
    {
        feature = SquadFeature.Condition;
        if (columnId is null)
        {
            return false;
        }

        if (!Candidates.TryGetValue(columnId, out int known))
        {
            known = OwnerOf(columnId);
            if (Candidates.Count >= MaxCandidateIds)
            {
                Candidates.Clear();
            }

            Candidates[columnId] = known;
        }

        if (known == NoOwner)
        {
            return false;
        }

        feature = (SquadFeature)known;
        return true;
    }

    // The feature of the first kind the Core table gives this id in any squad or tactics table
    // with any of the known cell templates; the morale word counts only while its place runs.
    private static int OwnerOf(string columnId)
    {
        foreach (SquadTableKind table in TableKinds)
        {
            foreach (string template in CellTemplates)
            {
                SquadCellKind kind = SquadColumns.CellKindOf(table, columnId, template);
                if (kind != SquadCellKind.None && SquadTexts.IsKindOn(kind))
                {
                    return (int)SquadColumns.FeatureOf(kind);
                }
            }
        }

        return NoOwner;
    }

    /// <summary>True when the pointer is a tracked table.</summary>
    internal static bool IsTracked(IntPtr table)
    {
        return Tables.ContainsKey(table);
    }

    /// <summary>True when the pointer is a table known not to be a squad or tactics table.</summary>
    internal static bool IsIgnored(IntPtr table)
    {
        return Ignored.Contains(table);
    }

    /// <summary>
    /// What T7UI adds to a cell of this column of this table; the table is tracked and its kind
    /// read the first time. None, and a null state, for any other table.
    /// </summary>
    internal static SquadCellKind Classify(StreamedTable table, string columnId, out SquadTableState? state)
    {
        state = Track(table);
        return state is null ? SquadCellKind.None : state.KindOf(columnId);
    }

    /// <summary>A cell the table just made, of a kind whose feature is on: adds the text next to the game's element.</summary>
    internal static void OnCellCreated(SquadCellCall call)
    {
        VisualElement? element = SquadTexts.FindGameElement(call.Cell, call.Kind, out SIImage? image, out SIStyleSetter? setter);
        if (element is null)
        {
            // The game fills a new cell from its template when the template has loaded, which can
            // be after the cell is made (P4 round 1: a view switch made 78 empty cells). The cell is
            // looked at again at the frame step until its content is there.
            AddPending(call.State, call.ColumnId, call.Cell, call.Kind);
            return;
        }

        SquadCellLink? link = Insert(call.State, element, image, setter, call.Kind);

        // A cell made in a row that is already bound would wait for the next rebind; bound at the
        // frame step instead.
        if (link is not null && SquadTexts.IsElementBound(link))
        {
            QueueBind(link);
        }
    }

    private static void AddPending(SquadTableState state, string columnId, StreamedTable.Cell cell, SquadCellKind kind)
    {
        if (PendingCells.Count < MaxPendingCells)
        {
            PendingCells.Add(new PendingCell(state, columnId, cell, kind, s_pendingClock));
            return;
        }

        NoteMissing(state, columnId);
        if (!s_pendingFullLogged)
        {
            s_pendingFullLogged = true;
            Plugin.L.LogWarning($"T7UI squad-cells could not wait for more than {MaxPendingCells} new cells at once; the rest keep the game's look until their table is rebuilt");
        }
    }

    private static bool IsPending(StreamedTable.Cell cell)
    {
        IntPtr pointer = cell.Pointer;
        for (int i = 0; i < PendingCells.Count; i++)
        {
            if (PendingCells[i].Cell.Pointer == pointer)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The table left the screen: forget it and its texts. The texts stay in its cells in the
    /// game-icon state, so the game's icons show until the table is walked again.
    /// </summary>
    internal static void Drop(IntPtr table)
    {
        if (Tables.Remove(table))
        {
            SquadLinks.DropTable(table);
            _ = Queued.Remove(table);
            for (int i = BindQueue.Count - 1; i >= 0; i--)
            {
                if (BindQueue[i].Table == table)
                {
                    BindQueue.RemoveAt(i);
                }
            }

            for (int i = PendingCells.Count - 1; i >= 0; i--)
            {
                if (PendingCells[i].State.Pointer == table)
                {
                    PendingCells.RemoveAt(i);
                }
            }
        }
    }

    /// <summary>A table known not to be a squad table left the screen; its pointer may be reused.</summary>
    internal static void Forget(IntPtr table)
    {
        _ = Ignored.Remove(table);
    }

    /// <summary>
    /// A table came onto the screen, inside the game's attach event. A squad or tactics table that
    /// came back without a rebuild still has T7UI's texts, so they are known to the value guard at
    /// once; every change is left to <see cref="WalkQueued"/> at the next frame step.
    /// </summary>
    internal static void OnAttached(StreamedTable table)
    {
        IntPtr pointer = table.Pointer;
        if (Tables.ContainsKey(pointer) || !HasCandidateColumn(table))
        {
            return;
        }

        SquadTableState? state = Track(table);
        if (state is null)
        {
            return;
        }

        Walk(state, WalkMode.Register, null);
        if (!Queued.Contains(pointer))
        {
            Queued.Add(pointer);
        }
    }

    /// <summary>Frame step: brings the cells of returning tables to the switches' state and reads their values again.</summary>
    internal static void WalkQueued()
    {
        try
        {
            foreach (IntPtr pointer in Queued)
            {
                if (Tables.TryGetValue(pointer, out SquadTableState? state))
                {
                    WalkGuarded(state, WalkMode.Refresh, null);
                }
            }
        }
        finally
        {
            Queued.Clear();
        }
    }

    /// <summary>Frame step: adds (on) or takes out (off) the feature's texts in every tracked table.</summary>
    internal static void Apply(SquadFeature feature)
    {
        foreach (KeyValuePair<IntPtr, SquadTableState> entry in Tables)
        {
            WalkGuarded(entry.Value, WalkMode.Apply, feature);
        }
    }

    /// <summary>Forgets waiting binds of a feature, for example when it is switched off.</summary>
    internal static void ForgetBinds(SquadFeature feature)
    {
        for (int i = BindQueue.Count - 1; i >= 0; i--)
        {
            if (BindQueue[i].Feature == feature)
            {
                BindQueue.RemoveAt(i);
            }
        }

        for (int i = PendingCells.Count - 1; i >= 0; i--)
        {
            if (SquadColumns.FeatureOf(PendingCells[i].Kind) == feature)
            {
                PendingCells.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// A live screen switch: every tracked table of the kind takes the screen's state, so its cell
    /// gates read it from then on. Frame step only.
    /// </summary>
    internal static void SetScreen(SquadTableKind kind, bool on)
    {
        foreach (KeyValuePair<IntPtr, SquadTableState> entry in Tables)
        {
            if (entry.Value.Kind == kind)
            {
                entry.Value.ScreenOn = on;
            }
        }
    }

    /// <summary>Frame step: adds or takes out the feature's texts in the tracked tables of one kind, as their screen asks.</summary>
    internal static void ApplyKind(SquadTableKind kind, SquadFeature feature)
    {
        foreach (KeyValuePair<IntPtr, SquadTableState> entry in Tables)
        {
            if (entry.Value.Kind == kind)
            {
                WalkGuarded(entry.Value, WalkMode.Apply, feature);
            }
        }
    }

    /// <summary>Forgets waiting binds and cells of a feature in the tables of one kind, for example when its screen is switched off.</summary>
    internal static void ForgetBinds(SquadTableKind kind, SquadFeature feature)
    {
        for (int i = BindQueue.Count - 1; i >= 0; i--)
        {
            SquadCellLink link = BindQueue[i];
            if (link.Feature == feature && Tables.TryGetValue(link.Table, out SquadTableState? state) && state.Kind == kind)
            {
                BindQueue.RemoveAt(i);
            }
        }

        for (int i = PendingCells.Count - 1; i >= 0; i--)
        {
            PendingCell pending = PendingCells[i];
            if (pending.State.Kind == kind && SquadColumns.FeatureOf(pending.Kind) == feature)
            {
                PendingCells.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// Takes every text of the feature out of the tracked tables of one kind and forgets it, the
    /// texts a table walk did not reach included. Frame step only. Returns how many were taken
    /// out; failed counts the texts whose screen had already gone.
    /// </summary>
    internal static int RemoveKind(SquadTableKind kind, SquadFeature feature, ref int failed)
    {
        Scratch.Clear();
        foreach (KeyValuePair<IntPtr, SquadTableState> entry in Tables)
        {
            if (entry.Value.Kind == kind)
            {
                Scratch.Add(entry.Key);
            }
        }

        int removed = 0;
        foreach (IntPtr table in Scratch)
        {
            removed += SquadLinks.RemoveTableFeature(table, feature, ref failed);
        }

        Scratch.Clear();
        return removed;
    }

    /// <summary>
    /// Frame step: cells made before their content get their text once the content is there, and
    /// are bound at once when their row is bound. A cell still empty after about ten seconds, such
    /// as one in an empty substitute row, is counted for the session's one debug fact line and
    /// then looked at once a second for as long as its table is open.
    /// </summary>
    internal static void InsertPending()
    {
        s_pendingClock = PendingWait.Advance(s_pendingClock, UnityEngine.Time.unscaledDeltaTime);
        int added = 0;
        for (int i = PendingCells.Count - 1; i >= 0; i--)
        {
            PendingCell pending = PendingCells[i];
            if (!PendingWait.IsDue(pending.Born, pending.Looked, s_pendingClock))
            {
                continue;
            }

            // Each cell leaves the list once: the catch removes it only if nothing above did, so
            // an error after the removal is counted, not hidden behind an index error.
            bool removed = false;
            try
            {
                if (!Tables.ContainsKey(pending.State.Pointer) || !pending.State.ScreenOn || !IsApplied(SquadColumns.FeatureOf(pending.Kind)))
                {
                    PendingCells.RemoveAt(i);
                    removed = true;
                    continue;
                }

                VisualElement? element = SquadTexts.FindGameElement(pending.Cell, pending.Kind, out SIImage? image, out SIStyleSetter? setter);
                if (element is null)
                {
                    if (!PendingWait.IsOver(pending.Born, s_pendingClock))
                    {
                        continue;
                    }

                    if (!pending.IsCounted)
                    {
                        NoteMissing(pending.State, pending.ColumnId);
                    }

                    // A cell the table threw away is in no panel; it never gets content.
                    if (pending.Cell.panel is null)
                    {
                        PendingCells.RemoveAt(i);
                        removed = true;
                    }
                    else
                    {
                        PendingCells[i] = pending.LookedAt(s_pendingClock);
                    }

                    continue;
                }

                PendingCells.RemoveAt(i);
                removed = true;
                if (SquadTexts.FindText(element) is not null)
                {
                    // A table walk got there first.
                    continue;
                }

                SquadCellLink? link = Insert(pending.State, element, image, setter, pending.Kind);
                if (link is not null)
                {
                    added++;
                    _ = BindIfRowBound(link);
                }
            }
            catch (Exception)
            {
                // A cell of a closed screen; the others still get their text.
                if (!removed)
                {
                    PendingCells.RemoveAt(i);
                }

                Failed++;
            }
        }

        if (added > 0 && !s_pendingLogged && T7UISettings.DebugLogOn)
        {
            s_pendingLogged = true;
            Plugin.L.LogInfo(DebugLines.Fact(SquadCellEngine.DebugFeature, $"{LogText.Count(added, "cell")} got {LogText.OneOrMany(added, "its content after the table made it; T7UI added its text", "their content after the table made them; T7UI added their texts")} at the frame step"));
        }
    }

    private static void NoteMissing(SquadTableState state, string columnId)
    {
        // Shows the game's look until its content comes; one debug fact line a session gives the
        // count.
        if (Missing++ == 0)
        {
            s_firstMissingColumn = columnId;
            s_firstMissingTemplate = state.TemplateOf(columnId);
        }
    }

    /// <summary>Frame step: binds texts that were made in rows already bound, while they are still unbound.</summary>
    internal static void BindQueued()
    {
        int bound = 0;
        try
        {
            foreach (SquadCellLink link in BindQueue)
            {
                try
                {
                    if (SquadLinks.Contains(link.Pointer) && BindIfRowBound(link))
                    {
                        bound++;
                    }
                }
                catch (Exception)
                {
                    // A text from a closed screen; the others still bind.
                }
            }
        }
        finally
        {
            BindQueue.Clear();
        }

        if (bound > 0 && !s_queuedBindLogged && T7UISettings.DebugLogOn)
        {
            s_queuedBindLogged = true;
            Plugin.L.LogInfo(DebugLines.Fact(SquadCellEngine.DebugFeature, $"{LogText.Count(bound, "inserted text")} sat in {LogText.OneOrMany(bound, "a row that was already bound; T7UI bound it", "rows that were already bound; T7UI bound them")} at the frame step"));
        }
    }

    // The tracked state of a table, made and classified once; null for any other table and when
    // no more tables can be tracked.
    private static SquadTableState? Track(StreamedTable table)
    {
        IntPtr pointer = table.Pointer;
        if (Tables.TryGetValue(pointer, out SquadTableState? state))
        {
            return state;
        }

        if (Ignored.Contains(pointer))
        {
            return null;
        }

        // Read when a table is first seen: the list binding's path, a name the templates define.
        string? listPath = table.m_binding.Direct.Path.Path;
        SquadTableKind kind = SquadColumns.TableKindOf(listPath);
        if (kind == SquadTableKind.None)
        {
            LogIgnoredOnce(listPath);
            if (Ignored.Count >= MaxIgnored)
            {
                Ignored.Clear();
            }

            _ = Ignored.Add(pointer);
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
                    Plugin.L.LogWarning($"T7UI squad-cells table limit reached: {MaxTables} live squad and tactics tables; further tables are left as the game shows them");
                }

                return null;
            }
        }

        string? factory = table.m_loadedFactoryAsset?.name;
        state = new SquadTableState(table, kind, table.name, listPath, factory)
        {
            ScreenOn = SquadCellEngine.ScreenApplied(kind),
        };
        Tables.Add(pointer, state);
        AnySeen = true;
        return state;
    }

    // A new text next to the game's element, known to the book before it can receive a value.
    private static SquadCellLink? Insert(SquadTableState state, VisualElement element, SIImage? image, SIStyleSetter? setter, SquadCellKind kind)
    {
        SIText text = SquadTexts.Create(kind);
        SquadCellLink link = new(text, element, image, setter, kind, state.Pointer, SquadCellLink.Hidden);
        if (!SquadLinks.Add(link))
        {
            LogCellsFullOnce(state);
            return null;
        }

        try
        {
            SquadTexts.InsertAfter(element, text);
        }
        catch (Exception)
        {
            SquadLinks.Remove(link.Pointer);
            throw;
        }

        if (SquadColumns.HidesIconAlways(kind))
        {
            SquadValueGuard.HideIcon(link);
        }

        Added++;
        LogTableOnce(state);
        return link;
    }

    // A text found in a cell again, known to the book with an unknown display.
    private static SquadCellLink? Register(SquadTableState state, SIText text, VisualElement element, SIImage? image, SIStyleSetter? setter, SquadCellKind kind)
    {
        SquadCellLink link = new(text, element, image, setter, kind, state.Pointer, SquadCellLink.Unknown);
        if (!SquadLinks.Add(link))
        {
            LogCellsFullOnce(state);
            return null;
        }

        if (SquadColumns.HidesIconAlways(kind))
        {
            SquadValueGuard.HideIcon(link);
        }

        return link;
    }

    private static void WalkGuarded(SquadTableState state, WalkMode mode, SquadFeature? only)
    {
        try
        {
            Walk(state, mode, only);
        }
        catch (Exception)
        {
            // A table from a closed screen; its cells follow the switches at their next build.
            Failed++;
        }
    }

    // Both routes the interop offers: each column's cells, and each row's cell at a squad column.
    // Visiting a cell twice is harmless: the second visit finds it already in the wanted state.
    private static void Walk(SquadTableState state, WalkMode mode, SquadFeature? only)
    {
        CollectColumns(state, only);
        if (ColumnIndexes.Count == 0)
        {
            return;
        }

        Il2CppSystem.Collections.Generic.List<StreamedTable.Column>? columns = state.Table.m_columns;
        for (int k = 0; k < ColumnIndexes.Count; k++)
        {
            StreamedTable.Column? column = columns?[ColumnIndexes[k]];
            Il2CppSystem.Collections.Generic.List<StreamedTable.Cell>? cells = column?.Cells;
            int count = cells?.Count ?? 0;
            for (int i = 0; i < count; i++)
            {
                StreamedTable.Cell? cell = cells![i];
                if (cell is not null)
                {
                    TryVisit(state, ColumnIds[k], cell, ColumnKinds[k], mode);
                }
            }
        }

        Il2CppSystem.Collections.Generic.List<Il2CppSystem.ValueTuple<BindingRoot, VisualElement, ContextMenuDescriptionManipulator>>? rows = state.Table.m_rows;
        int rowCount = rows?.Count ?? 0;
        for (int r = 0; r < rowCount; r++)
        {
            Il2CppSystem.ValueTuple<BindingRoot, VisualElement, ContextMenuDescriptionManipulator> row = rows![r];
            VisualElement? content = row.Item2;
            VisualElement? root = row.Item1;
            for (int k = 0; k < ColumnIndexes.Count; k++)
            {
                StreamedTable.Cell? cell = FindRowCell(content, ColumnIndexes[k]) ?? FindRowCell(root, ColumnIndexes[k]);
                if (cell is not null)
                {
                    TryVisit(state, ColumnIds[k], cell, ColumnKinds[k], mode);
                }
            }
        }
    }

    private static void TryVisit(SquadTableState state, string columnId, StreamedTable.Cell cell, SquadCellKind kind, WalkMode mode)
    {
        try
        {
            Visit(state, columnId, cell, kind, mode);
        }
        catch (Exception)
        {
            Failed++;
        }
    }

    // One cell to the state its feature's switch asks for.
    private static void Visit(SquadTableState state, string columnId, StreamedTable.Cell cell, SquadCellKind kind, WalkMode mode)
    {
        VisualElement? element = SquadTexts.FindGameElement(cell, kind, out SIImage? image, out SIStyleSetter? setter);
        bool applied = state.ScreenOn && IsApplied(SquadColumns.FeatureOf(kind));
        if (element is null)
        {
            // An empty row's cell, or one whose template has not loaded: a switch-off or a table
            // that left the screen took it off the waiting list, so it goes back on.
            if (applied && mode != WalkMode.Register && !IsPending(cell))
            {
                AddPending(state, columnId, cell, kind);
            }

            return;
        }

        Visits++;
        SIText? text = SquadTexts.FindText(element);
        if (mode == WalkMode.Register)
        {
            if (text is not null && applied && !SquadLinks.Contains(text.Pointer))
            {
                _ = Register(state, text, element, image, setter, kind);
            }

            return;
        }

        if (!applied)
        {
            if (text is not null)
            {
                // Without a link T7UI cannot know who set the icon's display, so it is cleared.
                bool clearIcon = !SquadLinks.TryGet(text.Pointer, out SquadCellLink known) || known.IconHidden;
                SquadLinks.Remove(text.Pointer);
                if (SquadTexts.Remove(text, element, kind, clearIcon))
                {
                    Removed++;
                }
                else
                {
                    Failed++;
                }
            }

            return;
        }

        bool fresh = false;
        SquadCellLink? link;
        if (text is null)
        {
            link = Insert(state, element, image, setter, kind);
            fresh = true;
        }
        else if (!SquadLinks.TryGet(text.Pointer, out link!))
        {
            link = Register(state, text, element, image, setter, kind);
        }

        if (link is not null)
        {
            BindForWalk(link, rebind: mode == WalkMode.Refresh && !fresh);
        }
    }

    // A new text is bound at once when its row is bound; a returning table's bound texts are bound
    // again so the value guard sees their values with the current colours.
    private static void BindForWalk(SquadCellLink link, bool rebind)
    {
        if (SquadTexts.IsTextBound(link.Text))
        {
            if (rebind)
            {
                SquadValueGuard.OwnBind = true;
                try
                {
                    link.Text.UnbindFromData();
                    link.Text.BindToData();
                }
                finally
                {
                    SquadValueGuard.OwnBind = false;
                }

                Bound++;
            }

            return;
        }

        if (BindIfRowBound(link))
        {
            Bound++;
        }
    }

    private static bool BindIfRowBound(SquadCellLink link)
    {
        if (SquadTexts.IsTextBound(link.Text) || !SquadTexts.IsElementBound(link))
        {
            return false;
        }

        SquadValueGuard.OwnBind = true;
        try
        {
            link.Text.BindToData();
        }
        finally
        {
            SquadValueGuard.OwnBind = false;
        }

        return true;
    }

    /// <summary>True while the feature's changes show: applied by the engine and not switched off by the fail-safe.</summary>
    internal static bool IsApplied(SquadFeature feature)
    {
        return SquadCellEngine.Switches.IsApplied(feature) && !SafeHook.IsDisabled(SquadFeatures.Id(feature));
    }

    private static void QueueBind(SquadCellLink link)
    {
        if (BindQueue.Count >= MaxBindQueue)
        {
            if (!s_bindQueueFullLogged)
            {
                s_bindQueueFullLogged = true;
                Plugin.L.LogWarning($"T7UI squad-cells could not bind {MaxBindQueue} new texts at once; the rest show at their row's next bind");
            }

            return;
        }

        BindQueue.Add(link);
    }

    // The row's cell at a column index; which tuple element is the row content the interop does
    // not say, so both are tried.
    private static StreamedTable.Cell? FindRowCell(VisualElement? row, int column)
    {
        if (row is null)
        {
            return null;
        }

        try
        {
            return StreamedTable.FindCellAtColumn(row, column);
        }
        catch (Exception)
        {
            Failed++;
            return null;
        }
    }

    // Fills ColumnIndexes, ColumnKinds and ColumnIds with the table's columns T7UI changes (of one feature, or all).
    private static void CollectColumns(SquadTableState state, SquadFeature? only)
    {
        ColumnIndexes.Clear();
        ColumnKinds.Clear();
        ColumnIds.Clear();
        Il2CppSystem.Collections.Generic.List<StreamedTable.Column>? columns = state.Table.m_columns;
        int count = columns?.Count ?? 0;
        for (int i = 0; i < count; i++)
        {
            string? id = columns![i]?.ColumnID;
            if (!IsCandidateColumn(id))
            {
                continue;
            }

            SquadCellKind kind = state.KindOf(id!);
            if (kind == SquadCellKind.None || (only is not null && SquadColumns.FeatureOf(kind) != only.Value))
            {
                continue;
            }

            ColumnIndexes.Add(i);
            ColumnKinds.Add(kind);
            ColumnIds.Add(id!);
        }
    }

    private static bool HasCandidateColumn(StreamedTable table)
    {
        Il2CppSystem.Collections.Generic.List<StreamedTable.Column>? columns = table.m_columns;
        int count = columns?.Count ?? 0;
        for (int i = 0; i < count; i++)
        {
            if (IsCandidateColumn(columns![i]?.ColumnID))
            {
                return true;
            }
        }

        return false;
    }

    private static void LogTableOnce(SquadTableState state)
    {
        if (state.Logged)
        {
            return;
        }

        state.Logged = true;
        string key = state.Kind.ToString() + "|" + state.Name + "|" + state.ListPath;
        if (LoggedTables.Count >= MaxLoggedTables || !LoggedTables.Add(key))
        {
            return;
        }

        Plugin.L.LogInfo($"T7UI squad-cells table {LogText.OneLine(state.Name ?? "unnamed", 60)}: {state.Kind} table, list {LogText.OneLine(state.ListPath ?? "unknown", 80)}, factory {LogText.OneLine(state.Factory ?? "unknown", 80)}; texts added");
    }

    private static void LogCellsFullOnce(SquadTableState state)
    {
        if (s_cellsFullLogged)
        {
            return;
        }

        s_cellsFullLogged = true;
        Plugin.L.LogWarning($"T7UI squad-cells cell limit reached in {LogText.OneLine(state.Name ?? "a table", 60)}: further cells are left as the game shows them until the table is rebuilt");
    }

    // General.DebugLog: a table the engine leaves alone, once per distinct list path and a few a
    // session; read here, so a save applies at the next table.
    private static void LogIgnoredOnce(string? listPath)
    {
        if (!T7UISettings.DebugLogOn || IgnoredLogged.Count >= MaxIgnoredLogged || !IgnoredLogged.Add(listPath ?? string.Empty))
        {
            return;
        }

        Plugin.L.LogInfo(DebugLines.TableIgnored(SquadCellEngine.DebugFeature, listPath));
    }

    // Tables whose screen closed without a detach event are let go first.
    private static void DropDetached()
    {
        Scratch.Clear();
        foreach (KeyValuePair<IntPtr, SquadTableState> entry in Tables)
        {
            if (entry.Value.Table.panel is null)
            {
                Scratch.Add(entry.Key);
            }
        }

        foreach (IntPtr table in Scratch)
        {
            Drop(table);
        }

        Scratch.Clear();
    }

    private readonly struct PendingCell
    {
        internal PendingCell(SquadTableState state, string columnId, StreamedTable.Cell cell, SquadCellKind kind, float born)
        {
            State = state;
            ColumnId = columnId;
            Cell = cell;
            Kind = kind;
            Born = born;
            Looked = born;
            IsCounted = false;
        }

        private PendingCell(PendingCell cell, float looked)
        {
            this = cell;
            Looked = looked;
            IsCounted = true;
        }

        internal SquadTableState State { get; }

        internal string ColumnId { get; }

        internal StreamedTable.Cell Cell { get; }

        internal SquadCellKind Kind { get; }

        internal float Born { get; }

        internal float Looked { get; }

        // True once the cell is in the count of cells that waited too long.
        internal bool IsCounted { get; }

        internal PendingCell LookedAt(float now)
        {
            return new PendingCell(this, now);
        }
    }
}
