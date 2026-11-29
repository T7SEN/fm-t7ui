// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;
using SI.UI;

using T7UI.Core;
using T7UI.Core.Settings;
using T7UI.Core.StaffNumbers;
using T7UI.Core.StaffTable;
using T7UI.Guard;
using T7UI.Settings;

using UnityEngine.UIElements;

namespace T7UI.Features.StaffCells;

/// <summary>
/// Staff tables (REQ-STAFF-03, REQ-STAFF-04, REQ-STAFF-06): word cells are switched to the number
/// when the table creates them (proof B), live tables are tracked, not cells, and a switch change
/// walks only the tracked tables of that feature, a screen switch change only the tables of that
/// screen (REQ-SET-04). A table leaves the tracking when it leaves the
/// screen and is checked again if it comes back without a rebuild; any binding change that check
/// finds is made at the next frame step, never inside the game's attach event. Main thread only.
/// </summary>
internal static class StaffTables
{
    // Live staff tables at once; more means detach events were missed, so detached ones go first.
    private const int MaxTables = 64;
    private const int MaxPlaceKeys = 64;

    private static readonly Dictionary<IntPtr, StaffTableState> Tables = new();
    private static readonly HashSet<string> LoggedPlaces = new(StringComparer.Ordinal);
    private static readonly List<IntPtr> Scratch = new();
    private static readonly List<int> StaffIndexes = new();
    private static readonly List<StaffCellShape> StaffShapes = new();
    private static readonly List<string> StaffIds = new();
    private static readonly List<IntPtr> Queued = new();

    // Re-attached tables whose number cells are bound again once at the frame step, so their
    // values arrive again and take the preset colour their links lost when the table detached.
    private static readonly List<IntPtr> RecolourQueued = new();

    private static IntPtr s_firstConfig;
    private static bool s_tableFailLogged;
    private static bool s_functionLogged;
    private static bool s_sharedLogged;
    private static bool s_otherFunctionLogged;
    private static bool s_fullLogged;
    private static bool s_tablesFullLogged;
    private static bool s_dataPathLogged;
    private static bool s_textMissingLogged;

    // Set by a check-only walk when a cell would need a binding change.
    private static bool s_swapNeeded;

    /// <summary>True when data-table word cells (place 1c) are handled.</summary>
    internal static bool DataTables { get; set; }

    /// <summary>True once any staff table was tracked this session.</summary>
    internal static bool AnySeen { get; private set; }

    /// <summary>Cells the last walks could not set; one cell that fails never stops the others.</summary>
    internal static int Failed { get; set; }

    /// <summary>How many tables are tracked.</summary>
    internal static int Count => Tables.Count;

    /// <summary>Tables a walk could not finish this session; the other tables were still walked.</summary>
    internal static int FailedTables { get; private set; }

    /// <summary>True while re-attached tables wait for the frame step to set their cells.</summary>
    internal static bool HasQueued => Queued.Count > 0;

    /// <summary>True while re-attached tables wait for the frame step to take their preset colours again.</summary>
    internal static bool HasRecolourQueued => RecolourQueued.Count > 0;

    /// <summary>
    /// Cells the walks reached per screen, indexed by the screen's value, for the per-screen
    /// switch lines. The caller clears it before a walk.
    /// </summary>
    internal static int[] ScreenCells { get; } = new int[ScreenCatalogue.All.Count];

    /// <summary>The shape of a column's word cell, or null for every other column.</summary>
    internal static StaffCellShape? ShapeOf(string? columnId)
    {
        if (StaffWordColumns.Contains(columnId))
        {
            return StaffCellShape.Table;
        }

        return DataTables && StaffDataTableColumns.IsCandidate(columnId) ? StaffCellShape.DataTable : null;
    }

    /// <summary>True when the pointer is a tracked table.</summary>
    internal static bool IsTracked(IntPtr table)
    {
        return Tables.ContainsKey(table);
    }

    /// <summary>
    /// The tracked state of a table, made and classified once. Null when no more tables can be
    /// tracked, or for a new table (<paramref name="newTable"/>) whose feature the fail-safe has
    /// switched off: its cells keep the game's words, so there is nothing to track.
    /// </summary>
    internal static StaffTableState? Track(StreamedTable table, bool newTable)
    {
        IntPtr pointer = table.Pointer;
        if (Tables.TryGetValue(pointer, out StaffTableState? state))
        {
            return state;
        }

        // Read when a table is first seen: the list binding's path and the factory, names the templates define.
        string? listPath = table.m_binding.Direct.Path.Path;
        StaffFeature feature = StaffTableClass.FeatureOf(listPath);
        if (newTable && SafeHook.IsDisabled(StaffFeatures.Id(feature)))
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
                    Plugin.L.LogWarning($"T7UI staff-cells table limit reached: {MaxTables} live staff tables; further tables keep the game's words");
                }

                return null;
            }
        }

        string? factory = table.m_loadedFactoryAsset?.name;
        state = new StaffTableState(table, feature, StaffScreens.ForTable(listPath, factory), table.name, listPath, factory);
        Tables.Add(pointer, state);
        AnySeen = true;
        return state;
    }

    /// <summary>A cell the table just created. Switches a word cell to the number while the feature is on.</summary>
    internal static void OnCellCreated(StaffTableState state, string columnId, VisualElement cell, StaffCellShape shape)
    {
        bool on = StaffCellEngine.IsOnFor(state);
        if (!ApplyCell(state, cell, shape, columnId, on, swap: true, out bool converted))
        {
            // M0 found the text in every created cell; a cell without it keeps the game's word.
            if (!s_textMissingLogged)
            {
                s_textMissingLogged = true;
                Plugin.L.LogWarning($"T7UI {state.FeatureId} cell kept the game's word: no word text in column {LogText.OneLine(columnId, 60)} when the table created it");
            }

            return;
        }

        if (converted)
        {
            LogApplied(state);
        }
    }

    /// <summary>The table left the screen: forget it and its cells.</summary>
    internal static void Drop(IntPtr table)
    {
        if (Tables.Remove(table))
        {
            _ = StaffCellEngine.Book.DropTable(table);
            _ = Queued.Remove(table);
            _ = RecolourQueued.Remove(table);
            StaffColourLinks.ForgetTable(table);
        }
    }

    /// <summary>
    /// A table came onto the screen, inside the game's attach event. A staff table re-attached
    /// without a rebuild still has its cells, so it is tracked again and the cells already in the
    /// feature's current state are known to the value guard at once. No binding is changed here:
    /// when any cell needs one, the table waits for <see cref="WalkQueued"/> at the next frame step.
    /// While staff colours are in use its shown numbers lost their colours when it detached, so
    /// it also waits for <see cref="RecolourQueuedTables"/>; under Game with no override it does not.
    /// </summary>
    internal static void OnAttached(StreamedTable table)
    {
        if (Tables.ContainsKey(table.Pointer) || !CollectStaffColumns(table))
        {
            return;
        }

        StaffTableState? state = Track(table, newTable: false);
        if (state is null)
        {
            return;
        }

        int columnCells = 0;
        int rowCells = 0;
        bool on = StaffCellEngine.IsOnFor(state);
        s_swapNeeded = false;
        Walk(state, on, swap: false, ref columnCells, ref rowCells);
        if (s_swapNeeded && !Queued.Contains(state.Pointer))
        {
            Queued.Add(state.Pointer);
        }

        if (on && StaffColours.Active && !RecolourQueued.Contains(state.Pointer))
        {
            RecolourQueued.Add(state.Pointer);
        }
    }

    /// <summary>
    /// Main thread, from the frame step: sets the cells of the re-attached tables that need it.
    /// A table that also waits for its colours is bound again in the same walk, so no cell is
    /// bound twice.
    /// </summary>
    internal static void WalkQueued()
    {
        int columnCells = 0;
        int rowCells = 0;
        try
        {
            foreach (IntPtr pointer in Queued)
            {
                if (!Tables.TryGetValue(pointer, out StaffTableState? state))
                {
                    continue;
                }

                StaffColours.RebindWalk = RecolourQueued.Remove(pointer) && StaffColours.Active;
                try
                {
                    Walk(state, StaffCellEngine.IsOnFor(state), swap: true, ref columnCells, ref rowCells);
                }
                catch (Exception)
                {
                    // A table from a closed screen; its cells change at their next build.
                    Failed++;
                }
                finally
                {
                    StaffColours.RebindWalk = false;
                }
            }
        }
        finally
        {
            Queued.Clear();
        }
    }

    /// <summary>
    /// Main thread, from the frame step, never inside a game callback: binds the shown number
    /// cells of each re-attached table again once, the walk a move from Game to a colour preset
    /// makes, so their values arrive and take their colour. Nothing happens once the colours are
    /// back to the game's own.
    /// </summary>
    internal static void RecolourQueuedTables()
    {
        int columnCells = 0;
        int rowCells = 0;
        try
        {
            if (!StaffColours.Active)
            {
                return;
            }

            StaffColours.RebindWalk = true;
            foreach (IntPtr pointer in RecolourQueued)
            {
                if (!Tables.TryGetValue(pointer, out StaffTableState? state) || !StaffCellEngine.IsOnFor(state))
                {
                    continue;
                }

                try
                {
                    Walk(state, on: true, swap: true, ref columnCells, ref rowCells);
                }
                catch (Exception)
                {
                    // A table from a closed screen; its numbers take their colour at their next value.
                    Failed++;
                }
            }
        }
        finally
        {
            StaffColours.RebindWalk = false;
            RecolourQueued.Clear();
        }
    }

    /// <summary>
    /// Sets every staff cell of the feature's tracked tables to the number (on, where the table's
    /// screen is on) or the word (off or screen off). Adds the cells reached to <see cref="ScreenCells"/>.
    /// </summary>
    internal static void Apply(StaffFeature feature, bool on, ref int columnCells, ref int rowCells)
    {
        // Only tracked tables are walked: a table is dropped when it leaves the screen, and one
        // that comes back without a rebuild is checked again when it attaches.
        foreach (KeyValuePair<IntPtr, StaffTableState> entry in Tables)
        {
            StaffTableState state = entry.Value;
            if (state.Feature == feature)
            {
                WalkCounted(state, on && T7UISettings.ScreenOn(state.Screen), ref columnCells, ref rowCells);
            }
        }
    }

    /// <summary>
    /// A screen switch change: sets the cells of the feature's tables whose screen differs
    /// between the two snapshots, to the number when the feature is on and the screen now on,
    /// else to the word. Adds the cells reached to <see cref="ScreenCells"/>.
    /// </summary>
    internal static void ApplyScreens(StaffFeature feature, bool featureOn, ScreenSwitches now, ScreenSwitches before, ref int columnCells, ref int rowCells)
    {
        foreach (KeyValuePair<IntPtr, StaffTableState> entry in Tables)
        {
            StaffTableState state = entry.Value;
            if (state.Feature == feature && now.Changed(state.Screen, before))
            {
                WalkCounted(state, featureOn && now.IsOn(state.Screen), ref columnCells, ref rowCells);
            }
        }
    }

    // One table's walk, its cells added to its screen's count. A table that throws (one from a
    // closed screen) is counted and the walk goes on, so one bad table neither leaves the others
    // unset nor counts against the tool that runs the walk.
    private static void WalkCounted(StaffTableState state, bool on, ref int columnCells, ref int rowCells)
    {
        int before = columnCells + rowCells;
        try
        {
            Walk(state, on, swap: true, ref columnCells, ref rowCells);
        }
        catch (Exception ex)
        {
            FailedTables++;
            if (!s_tableFailLogged)
            {
                s_tableFailLogged = true;
                Plugin.L.LogWarning(StaffCellLines.TableWalkFailed(state.FeatureId, state.Name, ex.GetType().Name));
            }
        }

        int index = (int)state.Screen;
        if (index >= 0 && index < ScreenCells.Length)
        {
            ScreenCells[index] += columnCells + rowCells - before;
        }
    }

    // Both routes the interop offers: each column's cells, and each row's cell at a staff column.
    // Pooled rows hold their cells in both, so none keeps a number while the feature is off.
    // Applying twice is harmless: the second visit finds the cell already in the wanted state.
    // With swap false the walk changes no binding and only records that one is needed.
    private static void Walk(StaffTableState state, bool on, bool swap, ref int columnCells, ref int rowCells)
    {
        if (!CollectStaffColumns(state.Table))
        {
            return;
        }

        bool converted = false;
        Il2CppSystem.Collections.Generic.List<StreamedTable.Column>? columns = state.Table.m_columns;
        for (int k = 0; k < StaffIndexes.Count; k++)
        {
            StreamedTable.Column? column = columns?[StaffIndexes[k]];
            Il2CppSystem.Collections.Generic.List<StreamedTable.Cell>? cells = column?.Cells;
            int count = cells?.Count ?? 0;
            for (int i = 0; i < count; i++)
            {
                StreamedTable.Cell? cell = cells![i];
                if (cell is not null && TryApplyCell(state, cell, StaffShapes[k], StaffIds[k], on, swap, ref converted))
                {
                    columnCells++;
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
            for (int k = 0; k < StaffIndexes.Count; k++)
            {
                StreamedTable.Cell? cell = FindRowCell(content, StaffIndexes[k]) ?? FindRowCell(root, StaffIndexes[k]);
                if (cell is not null && TryApplyCell(state, cell, StaffShapes[k], StaffIds[k], on, swap, ref converted))
                {
                    rowCells++;
                }
            }
        }

        if (converted)
        {
            LogApplied(state);
        }
    }

    // The row's cell at a column index; which tuple element is the row content the interop does
    // not say, so both are tried and the in-game round reads the counts.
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

    private static bool TryApplyCell(StaffTableState state, VisualElement cell, StaffCellShape shape, string columnId, bool on, bool swap, ref bool converted)
    {
        try
        {
            bool reached = ApplyCell(state, cell, shape, columnId, on, swap, out bool changed);
            converted |= changed;
            return reached;
        }
        catch (Exception)
        {
            Failed++;
            return false;
        }
    }

    // Fills StaffIndexes, StaffShapes and StaffIds with the table's staff word columns. True when any.
    private static bool CollectStaffColumns(StreamedTable table)
    {
        StaffIndexes.Clear();
        StaffShapes.Clear();
        StaffIds.Clear();
        Il2CppSystem.Collections.Generic.List<StreamedTable.Column>? columns = table.m_columns;
        int count = columns?.Count ?? 0;
        for (int i = 0; i < count; i++)
        {
            string? id = columns![i]?.ColumnID;
            StaffCellShape? shape = ShapeOf(id);
            if (shape is null)
            {
                continue;
            }

            StaffIndexes.Add(i);
            StaffShapes.Add(shape.Value);
            StaffIds.Add(id!);
        }

        return StaffIndexes.Count > 0;
    }

    // One cell to the wanted state. Returns false when the cell's word text was not found;
    // changed is true when a word cell now binds the number. With swap false no binding changes:
    // a cell already in the wanted state is registered, and one that needs a change only sets
    // s_swapNeeded.
    private static bool ApplyCell(StaffTableState state, VisualElement cell, StaffCellShape shape, string columnId, bool on, bool swap, out bool changed)
    {
        changed = false;
        SIText? text = StaffTexts.FindCellText(cell, shape);
        if (text is null)
        {
            return false;
        }

        StaffCellBook book = StaffCellEngine.Book;
        IntPtr pointer = text.Pointer;
        BindingMethod<SIText> method = text.m_textBinding;
        if (method.m_kind == BindingMethodKind.VisualFunction)
        {
            if (!on)
            {
                return true;
            }

            BindingMethod<SIText>? number = NumberFor(state, shape, columnId, method);
            if (number is null)
            {
                return true;
            }

            if (!swap)
            {
                s_swapNeeded = true;
                return true;
            }

            // Known to the value guard before the number can arrive.
            if (!book.AddTableCell(state.Pointer, pointer, state.Feature, shape))
            {
                LogFullOnce(state);
                return true;
            }

            StaffTexts.Swap(text, number);
            changed = true;
            return true;
        }

        string? path = StaffTexts.DirectPath(method);
        if (path is null || !StaffBindings.IsNumberPath(shape, path))
        {
            return true;
        }

        if (on)
        {
            _ = book.AddTableCell(state.Pointer, pointer, state.Feature, shape);
            if (swap)
            {
                StaffColours.RebindIfWalking(text);
            }

            return true;
        }

        if (!swap)
        {
            s_swapNeeded = true;
            return true;
        }

        StaffColourLinks.Forget(pointer);
        BindingMethod<SIText>? word = StaffBindings.WordFor(shape, path);
        if (word is not null)
        {
            StaffTexts.Swap(text, word);
        }

        _ = book.Remove(pointer);
        return true;
    }

    // The number binding for a word cell of the shape, or null when the cell is not a staff word cell.
    private static BindingMethod<SIText>? NumberFor(StaffTableState state, StaffCellShape shape, string columnId, BindingMethod<SIText> method)
    {
        if (shape == StaffCellShape.Table)
        {
            StaffFunctionRead read = StaffFunctions.Read(method, withArguments: !s_functionLogged);
            if (StaffFunctions.Available && !StaffWordFunctions.IsTableWordFunction(read.Guid))
            {
                if (!s_otherFunctionLogged)
                {
                    s_otherFunctionLogged = true;
                    Plugin.L.LogWarning($"T7UI {state.FeatureId} cell kept the game's word: column {LogText.OneLine(columnId, 60)} uses function {read.Guid ?? "(none)"}");
                }

                return null;
            }

            NoteTableFunction(read);
            return StaffBindings.TableNumber(method);
        }

        return DataNumberFor(state, columnId, method);
    }

    // Place 1c: gated by the cell's own function and data collection, and by the factory when the
    // collection argument cannot be read. A column id never decides alone.
    private static BindingMethod<SIText>? DataNumberFor(StaffTableState state, string columnId, BindingMethod<SIText> method)
    {
        StaffFunctionRead read = StaffFunctions.Read(method, withArguments: true);
        if (!StaffWordFunctions.IsTableWordFunction(read.Guid))
        {
            return null;
        }

        bool factoryMatches = StaffDataTableColumns.FactoryMatches(state.Factory, columnId);
        if (read.CollectionGuid is not null ? !StaffWordFunctions.IsStaffCollection(read.CollectionGuid) : !factoryMatches)
        {
            return null;
        }

        string? path = read.BindingPath;
        bool fromTemplate = string.IsNullOrEmpty(path);
        if (fromTemplate)
        {
            if (!factoryMatches)
            {
                return null;
            }

            path = StaffDataTableColumns.TemplateValueParameter;
        }

        if (!s_dataPathLogged && T7UISettings.DebugLogOn)
        {
            s_dataPathLogged = true;
            Plugin.L.LogInfo(StaffCellLines.Fact(fromTemplate
                ? $"data-table cells bind {path}, the template's cell parameter: the function's Binding argument could not be read (factory {state.Factory ?? "unknown"})"
                : $"data-table cells bind {path}, read from the function's Binding argument (factory {state.Factory ?? "unknown"}, collection {read.CollectionGuid ?? "not read"})"));
        }

        return StaffBindings.DataNumber(method, path!);
    }

    // Once per session: the first table word cell's function and argument count, then whether a
    // second cell shares the same function config object.
    private static void NoteTableFunction(StaffFunctionRead read)
    {
        if (!StaffFunctions.Available)
        {
            return;
        }

        // The flags are set whatever DebugLog says: the first cell decides how many arguments
        // later cells read, so the cost stays as it was.
        if (!s_functionLogged)
        {
            s_functionLogged = true;
            s_firstConfig = read.Config;
            if (!T7UISettings.DebugLogOn)
            {
                return;
            }

            Plugin.L.LogInfo(StaffCellLines.Fact(
                $"first table word cell: function {read.Guid ?? "(none)"}, "
                + (read.ArgumentsRead ? $"{LogText.Count(read.ArgumentCount, "argument")}, collection {read.CollectionGuid ?? "not found"}, binding {read.BindingPath ?? "not found"}" : "arguments not readable")));
            return;
        }

        if (!s_sharedLogged && read.Config != IntPtr.Zero)
        {
            s_sharedLogged = true;
            if (!T7UISettings.DebugLogOn)
            {
                return;
            }

            Plugin.L.LogInfo(StaffCellLines.Fact("two table word cells share one function config object: " + (read.Config == s_firstConfig ? "yes" : "no")));
        }
    }

    private static void LogApplied(StaffTableState state)
    {
        if (state.Logged)
        {
            return;
        }

        state.Logged = true;
        string key = state.FeatureId + "|" + state.Name + "|" + state.ListPath;
        if (LoggedPlaces.Count >= MaxPlaceKeys || !LoggedPlaces.Add(key))
        {
            return;
        }

        int staffColumns = CollectStaffColumns(state.Table) ? StaffIndexes.Count : 0;
        string? screenKey = T7UISettings.DebugLogOn ? state.ScreenKey : null;
        Plugin.L.LogInfo(StaffCellLines.AppliedTable(state.FeatureId, state.Name, state.ListPath, state.Factory, staffColumns, screenKey));
    }

    private static void LogFullOnce(StaffTableState state)
    {
        if (s_fullLogged)
        {
            return;
        }

        s_fullLogged = true;
        Plugin.L.LogWarning($"T7UI {state.FeatureId} table cell limit reached in {state.Name ?? "a table"}: further cells keep the game's words until the table is rebuilt");
    }

    // Tables whose screen closed without a detach event are let go first.
    private static void DropDetached()
    {
        Scratch.Clear();
        foreach (KeyValuePair<IntPtr, StaffTableState> entry in Tables)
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
}
