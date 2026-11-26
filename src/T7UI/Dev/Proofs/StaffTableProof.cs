// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;
using System.Reflection;

using HarmonyLib;

using Il2CppInterop.Runtime;

using SI.Bindable;

using T7UI.Core;
using T7UI.Core.StaffTable;
using T7UI.Features;
using T7UI.Guard;

using UnityEngine.UIElements;

namespace T7UI.Dev.Proofs;

/// <summary>
/// M0 proof B (REQ-STAFF-04, REQ-STAFF-06, REQ-PERF-01): staff table attribute cells show the
/// 1 to 20 number instead of the word, while Dev.ProofStaffTable is on.
/// <para>
/// The word cell (NonPlayerAttributeTableCell) binds its text through the visual function
/// BindAndMapToText, which maps the cell parameter "binding" (the number) to a word. The game's
/// own WhiteTextCell binds the same parameter name directly and shows the number as text (for
/// example Age). So when a table creates a word cell, the proof switches that cell's text binding
/// from the visual function to a direct binding of "binding". The game then binds the number
/// itself on every bind and rebind, so recycling stays the game's job and a row never keeps
/// another person's value. There is no work per row after a cell's first change.
/// </para>
/// <para>
/// Row bind, rebind and unbind calls of staff tables are counted with plain counters for M0
/// question (d). Each changed cell keeps a copy of its own word binding, so switching the proof
/// off, or the fail-safe switching it off, puts the words back live.
/// </para>
/// </summary>
internal static class StaffTableProof
{
    internal const string Feature = FeatureTable.ProofStaffTable;

    // Anchors by name from the game's templates on 27.1.1.
    private const string StaffSearchTableName = "nonplayertable";
    private const string WordTextName = "text";
    private const string CellValueParameter = "binding";
    private const string NativeMethodPrefix = "NativeMethodInfoPtr_";

    private const string RestoreTool = "staff-table-restore";
    private const string ReportTool = "staff-table-report";
    private const int MaxSamplesPerTable = 3;
    private const long SampleSettleMs = 2_000;
    private const long ReportCheckMs = 1_000;
    private const int MaxWaitingCells = 4_096;
    private const int MaxFindAttempts = 5;
    private const int MaxTables = 64;
    private const int MaxSkipLines = 3;
    private const int MaxTextDepth = 6;

    // About ten builds of the staff search table. The list holds the cells alive until the switch
    // goes off, so it is capped; later cells still change but stay numbers until a rebuild.
    private const int MaxChanged = 10_000;

    private static readonly Dictionary<IntPtr, TableState> Tables = new();
    private static readonly List<WaitingCell> Waiting = new();
    private static readonly List<Sample> Samples = new();
    private static readonly List<ChangedText> Changed = new();
    private static readonly RowTally Tally = new(RowTally.DefaultIntervalMs);

    private static bool s_ready;
    private static DirectBinding? s_direct;
    private static long s_nextReportCheck;
    private static long s_reportNow;
    private static int s_skipLines;
    private static bool s_changedFullLogged;

    private enum RowEvent
    {
        Bind,
        Rebind,
        Unbind,
    }

    /// <summary>
    /// Resolves the game members it needs by name and installs its patches. Never throws. On a
    /// missing anchor it logs one warning and returns false, and the proof stays off.
    /// </summary>
    internal static bool Install(Harmony harmony)
    {
        string? reason;
        try
        {
            reason = InstallPatches(harmony);
        }
        catch (Exception ex)
        {
            reason = ex.GetType().Name + ": " + ex.Message;
        }

        if (reason is not null)
        {
            Plugin.L.LogWarning("T7UI staff-table not available: " + LogText.OneLine(reason));
            return false;
        }

        return true;
    }

    /// <summary>
    /// Called by the dev tools every frame on the main thread. While the switch is off and no
    /// cell is changed it costs three reads. It puts the words back once when the switch goes off
    /// or the fail-safe stops the proof, and while the switch is on it writes due summary and
    /// sample lines about once a second.
    /// </summary>
    internal static void Tick()
    {
        if (!s_ready)
        {
            return;
        }

        bool on = DevSettings.StaffTableOn;
        if (Changed.Count > 0)
        {
            if (SafeHook.IsDisabled(Feature))
            {
                // The forced-error switch does not apply to the restore, so it always runs.
                _ = SafeHook.RunTool(RestoreTool, static () => RestoreAll("the fail-safe stopped the proof"));
                return;
            }

            if (!on)
            {
                _ = SafeHook.RunTool(RestoreTool, static () => RestoreAll("the switch went off"));
                return;
            }
        }

        if (!on)
        {
            return;
        }

        long now = Environment.TickCount64;
        if (now < s_nextReportCheck)
        {
            return;
        }

        s_nextReportCheck = now + ReportCheckMs;

        // Diagnostics run as a tool, so the forced-error switch only ever throws inside the
        // patched game methods, which is what the test is for.
        s_reportNow = now;
        _ = SafeHook.RunTool(ReportTool, ReportFromTick);
    }

    private static string? InstallPatches(Harmony harmony)
    {
        string? reason = CheckMembers();
        if (reason is not null)
        {
            return reason;
        }

        Type table = typeof(StreamedTable);
        Type[] rowArgs = { typeof(VisualElement), typeof(int) };
        reason = Patch(harmony, table, nameof(StreamedTable.CreateRowCell), null, nameof(CreateRowCellPostfix))
            ?? Patch(harmony, table, nameof(StreamedTable.OnBindItem), rowArgs, nameof(OnBindItemPostfix))
            ?? Patch(harmony, table, nameof(StreamedTable.OnRebindItem), rowArgs, nameof(OnRebindItemPostfix));
        if (reason is not null)
        {
            return reason;
        }

        // Unbind is only counted for M0 question (d); the numbers do not need it.
        string? unbind = Patch(harmony, table, nameof(StreamedTable.OnUnbindItem), rowArgs, nameof(OnUnbindItemPostfix));
        s_ready = true;
        Plugin.L.LogInfo(unbind is null
            ? "T7UI staff-table ready: StreamedTable.CreateRowCell, OnBindItem, OnRebindItem and OnUnbindItem patched"
            : "T7UI staff-table ready: StreamedTable.CreateRowCell, OnBindItem and OnRebindItem patched; unbind not counted: " + LogText.OneLine(unbind));
        return null;
    }

    // Every member the patch bodies use, checked by name before anything is patched.
    private static string? CheckMembers()
    {
        if (Il2CppClassPointerStore<BindingMethod<SIText>>.NativeClassPtr == IntPtr.Zero)
        {
            return "SI.Bindable.BindingMethod<SIText> not found";
        }

        if (Il2CppClassPointerStore<DirectBinding>.NativeClassPtr == IntPtr.Zero)
        {
            return "SI.Bindable.DirectBinding not found";
        }

        return Need(typeof(SIText), AccessTools.Property(typeof(SIText), nameof(SIText.m_textBinding)), "m_textBinding")
            ?? Need(typeof(SIText), AccessTools.Property(typeof(SIText), nameof(SIText.m_bindingHandler)), "m_bindingHandler")
            ?? Need(typeof(SIText), AccessTools.PropertySetter(typeof(SIText), nameof(SIText.TextBinding)), "TextBinding")
            ?? Need(typeof(SIText), AccessTools.Method(typeof(SIText), nameof(SIText.BindToData)), "BindToData")
            ?? Need(typeof(SIText), AccessTools.Method(typeof(SIText), nameof(SIText.UnbindFromData)), "UnbindFromData")
            ?? Need(typeof(BindingMethod<SIText>), AccessTools.Property(typeof(BindingMethod<SIText>), nameof(BindingMethod<SIText>.m_kind)), "m_kind")
            ?? Need(typeof(BindingMethod<SIText>), AccessTools.Property(typeof(BindingMethod<SIText>), nameof(BindingMethod<SIText>.m_direct)), "m_direct")
            ?? Need(typeof(DirectBinding), AccessTools.Property(typeof(DirectBinding), nameof(DirectBinding.Path)), "Path")
            ?? Need(typeof(BindingPath), AccessTools.Method(typeof(BindingPath), nameof(BindingPath.Create), new[] { typeof(string) }), "Create")
            ?? Need(typeof(IBindingHandler), AccessTools.Property(typeof(IBindingHandler), nameof(IBindingHandler.IsBound)), "IsBound");
    }

    private static string? Need(Type owner, MemberInfo? member, string name)
    {
        return member is null ? owner.FullName + "." + name + " not found" : null;
    }

    private static string? Patch(Harmony harmony, Type type, string name, Type[]? args, string postfix)
    {
        MethodInfo? original = args is null ? AccessTools.Method(type, name) : AccessTools.Method(type, name, args);
        if (original is null || original.DeclaringType != type)
        {
            return type.FullName + "." + name + " not found";
        }

        // Harmony can only detour interop methods that call a native method.
        if (!HasNativeMethod(type, name))
        {
            return type.FullName + "." + name + " has no native method";
        }

        try
        {
            _ = harmony.Patch(original, postfix: new HarmonyMethod(AccessTools.Method(typeof(StaffTableProof), postfix)));
            return null;
        }
        catch (Exception ex)
        {
            return type.FullName + "." + name + " patch failed: " + ex.GetType().Name + ": " + ex.Message;
        }
    }

    private static bool HasNativeMethod(Type type, string name)
    {
        string prefix = NativeMethodPrefix + name + "_";
        foreach (FieldInfo field in type.GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
        {
            if (field.Name.StartsWith(prefix, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    // Harmony patch bodies. Each checks the switch first, then runs all its work in the guard.
    // The parameter names must match the game method's own names.
    private static void CreateRowCellPostfix(StreamedTable __instance, string columnID, StreamedTable.Cell __result)
    {
        if (!s_ready || !DevSettings.StaffTableOn)
        {
            return;
        }

        _ = SafeHook.Run(Feature, new CellCall(__instance, columnID, __result), static call => OnCellCreated(call));
    }

    private static void OnBindItemPostfix(StreamedTable __instance, VisualElement element)
    {
        if (!s_ready || !DevSettings.StaffTableOn)
        {
            return;
        }

        _ = SafeHook.Run(Feature, new RowCall(__instance, element, RowEvent.Bind), static call => OnRow(call));
    }

    private static void OnRebindItemPostfix(StreamedTable __instance, VisualElement element)
    {
        if (!s_ready || !DevSettings.StaffTableOn)
        {
            return;
        }

        _ = SafeHook.Run(Feature, new RowCall(__instance, element, RowEvent.Rebind), static call => OnRow(call));
    }

    private static void OnUnbindItemPostfix(StreamedTable __instance, VisualElement element)
    {
        if (!s_ready || !DevSettings.StaffTableOn)
        {
            return;
        }

        _ = SafeHook.Run(Feature, new RowCall(__instance, element, RowEvent.Unbind), static call => OnRow(call));
    }

    // A table made a cell for one column of one row. Runs once per cell, not per scroll.
    private static void OnCellCreated(CellCall call)
    {
        if (call.Table is null || call.Cell is null || !StaffWordColumns.Contains(call.ColumnId))
        {
            return;
        }

        string columnId = call.ColumnId!;
        TableState table = TableFor(call.Table);
        table.IsStaff = true;
        _ = table.WordCells.Add(call.Cell.Pointer);
        if (table.Columns.Add(columnId))
        {
            // A new attribute column, so the next bound row is described again.
            table.FirstRowLogged = false;
        }

        SIText? text = FindWordText(call.Cell);
        if (text is null)
        {
            // The cell's content may arrive after the cell; try again on the next row binds.
            if (Waiting.Count < MaxWaitingCells)
            {
                Waiting.Add(new WaitingCell(call.Cell, columnId, table));
            }
            else
            {
                Skip(columnId, "too many cells waiting for their content");
            }

            return;
        }

        _ = SetNumber(table, text, columnId);
    }

    private static void OnRow(RowCall call)
    {
        if (call.Table is not null)
        {
            TableState table = TableFor(call.Table);
            if (table.IsStaff)
            {
                Count(call.Event);
                if (call.Event != RowEvent.Unbind)
                {
                    if (Waiting.Count > 0)
                    {
                        RetryWaiting();
                    }

                    if (!table.FirstRowLogged && call.Row is not null)
                    {
                        LogFirstRow(table, call.Row);
                    }
                }
            }
        }

        long now = Environment.TickCount64;
        if (now >= s_nextReportCheck)
        {
            s_nextReportCheck = now + ReportCheckMs;
            Report(now);
        }
    }

    private static void Count(RowEvent rowEvent)
    {
        switch (rowEvent)
        {
            case RowEvent.Bind:
                Tally.Bind();
                break;
            case RowEvent.Rebind:
                Tally.Rebind();
                break;
            default:
                Tally.Unbind();
                break;
        }
    }

    // Switches one word cell's text from the word function to the number. Returns true when the
    // cell now binds the number.
    private static bool SetNumber(TableState table, SIText text, string columnId)
    {
        BindingMethod<SIText> method = text.m_textBinding;
        BindingMethodKind kind = method.m_kind;
        if (kind == BindingMethodKind.Direct)
        {
            return true;
        }

        if (kind != BindingMethodKind.VisualFunction)
        {
            Skip(columnId, "text binding is " + kind.ToString());
            return false;
        }

        bool takeSample = table.Samples < MaxSamplesPerTable;
        string before = takeSample ? text.text ?? string.Empty : string.Empty;

        // A second copy, untouched, to put the word back when the switch goes off.
        BindingMethod<SIText> original = text.m_textBinding;

        // The copy keeps the cell's own settings; only the kind and the direct path change, to the
        // same shape as the game's WhiteTextCell.
        method.m_kind = BindingMethodKind.Direct;
        method.m_direct = s_direct ??= MakeDirectBinding();
        bool wasBound = SwapBinding(text, method);

        if (text.m_textBinding.m_kind != BindingMethodKind.Direct)
        {
            Skip(columnId, "the text binding did not change");
            return false;
        }

        if (Changed.Count < MaxChanged)
        {
            Changed.Add(new ChangedText(text, original));
        }
        else if (!s_changedFullLogged)
        {
            s_changedFullLogged = true;
            Plugin.L.LogWarning("T7UI staff-table restore list full: cells changed from now on keep numbers until the table is rebuilt");
        }

        Tally.CellSet();
        table.Numbers++;

        // The proof applied: the health panel shows it as OK until it is switched off again.
        FeatureTable.MarkOk(Feature);
        if (takeSample)
        {
            table.Samples++;
            Samples.Add(new Sample(text, table.Name, columnId, before, wasBound, Environment.TickCount64));
        }

        return true;
    }

    // Gives the text element a new binding. The handler keeps its own copy of the old one, so a
    // bound element is unbound first (or the old binding would keep writing) and bound again
    // after. Returns whether it was bound.
    private static bool SwapBinding(SIText text, BindingMethod<SIText> binding)
    {
        IBindingHandler? handler = text.m_bindingHandler;
        bool wasBound = handler is not null && handler.IsBound;
        if (wasBound)
        {
            text.UnbindFromData();
        }

        text.TextBinding = binding;
        if (wasBound)
        {
            text.BindToData();
        }

        return wasBound;
    }

    // Puts every changed cell back to the game's word binding and forgets all state. Runs once
    // when the switch goes off or the fail-safe stops the proof.
    private static void RestoreAll(string why)
    {
        int restored = 0;
        int failed = 0;
        try
        {
            foreach (ChangedText changed in Changed)
            {
                try
                {
                    _ = SwapBinding(changed.Text, changed.Original);
                    restored++;
                }
                catch (Exception)
                {
                    // One cell that cannot go back must not stop the others; the count says so.
                    failed++;
                }
            }
        }
        finally
        {
            Changed.Clear();
            Waiting.Clear();
            Samples.Clear();
            Tables.Clear();
            s_changedFullLogged = false;
        }

        Plugin.L.LogInfo(string.Format(
            CultureInfo.InvariantCulture,
            "T7UI staff-table restored {0} cells to the game's words ({1} failed) because {2}",
            restored,
            failed,
            why));
    }

    private static DirectBinding MakeDirectBinding()
    {
        DirectBinding direct = new();
        direct.Path = BindingPath.Create(CellValueParameter);
        direct.Nullable = false;
        return direct;
    }

    // The word cell is BindingExpect > VisualElement > SIStyleSetter > SIText#text. The number cell
    // has no style setter above its text, so it is never matched.
    private static SIText? FindWordText(VisualElement root)
    {
        return FindWordText(root, 0);
    }

    private static SIText? FindWordText(VisualElement parent, int depth)
    {
        VisualElement.Hierarchy hierarchy = parent.hierarchy;
        int count = hierarchy.childCount;
        for (int i = 0; i < count; i++)
        {
            VisualElement? child = hierarchy[i];
            if (child is null)
            {
                continue;
            }

            SIText? text = child.TryCast<SIText>();
            if (text is not null)
            {
                if (string.Equals(text.name, WordTextName, StringComparison.Ordinal) && parent.TryCast<SIStyleSetter>() is not null)
                {
                    return text;
                }

                continue;
            }

            if (depth < MaxTextDepth)
            {
                SIText? found = FindWordText(child, depth + 1);
                if (found is not null)
                {
                    return found;
                }
            }
        }

        return null;
    }

    // A cell whose screen has closed never gets content; let it go instead of keeping its tree.
    private static void DropDetachedWaiting()
    {
        for (int i = Waiting.Count - 1; i >= 0; i--)
        {
            if (Waiting[i].Cell.panel is null)
            {
                RemoveWaiting(i);
            }
        }
    }

    private static void RetryWaiting()
    {
        // Backwards, so the swap with the last entry only moves an entry already handled.
        for (int i = Waiting.Count - 1; i >= 0; i--)
        {
            WaitingCell waiting = Waiting[i];
            SIText? text = FindWordText(waiting.Cell);
            if (text is not null)
            {
                _ = SetNumber(waiting.Table, text, waiting.ColumnId);
                RemoveWaiting(i);
                continue;
            }

            waiting.Attempts++;
            if (waiting.Attempts >= MaxFindAttempts)
            {
                Skip(waiting.ColumnId, "no word text element in the cell");
                RemoveWaiting(i);
            }
        }
    }

    private static void RemoveWaiting(int index)
    {
        int last = Waiting.Count - 1;
        Waiting[index] = Waiting[last];
        Waiting.RemoveAt(last);
    }

    // Once per table and new attribute column set: what the first bound row holds, so one run
    // shows whether the cells were found and changed.
    private static void LogFirstRow(TableState table, VisualElement row)
    {
        table.FirstRowLogged = true;
        VisualElement.Hierarchy hierarchy = row.hierarchy;
        int count = hierarchy.childCount;
        int cells = 0;
        int attributeCells = 0;
        int numbers = 0;
        for (int i = 0; i < count; i++)
        {
            VisualElement? child = hierarchy[i];
            if (child is null || child.TryCast<StreamedTable.Cell>() is null)
            {
                continue;
            }

            cells++;
            if (!table.WordCells.Contains(child.Pointer))
            {
                continue;
            }

            attributeCells++;
            SIText? text = FindWordText(child);
            if (text is not null && text.m_textBinding.m_kind == BindingMethodKind.Direct)
            {
                numbers++;
            }
        }

        string rowType = row.GetIl2CppType()?.Name ?? "?";
        Plugin.L.LogInfo(string.Format(
            CultureInfo.InvariantCulture,
            "T7UI staff-table first row in {0}: {1} with {2} cells, {3} attribute cells, {4} set to numbers",
            table.Name,
            rowType,
            cells,
            attributeCells,
            numbers));
    }

    private static void ReportFromTick()
    {
        Report(s_reportNow);
    }

    private static void Report(long now)
    {
        DropDetachedWaiting();
        string? line = Tally.TakeReport(now, Waiting.Count);
        if (line is not null)
        {
            Plugin.L.LogInfo(line);
            ReportTables();
        }

        if (Samples.Count > 0)
        {
            FlushSamples(now);
        }
    }

    private static void ReportTables()
    {
        foreach (KeyValuePair<IntPtr, TableState> entry in Tables)
        {
            TableState table = entry.Value;
            if (table.Numbers == table.ReportedNumbers)
            {
                continue;
            }

            table.ReportedNumbers = table.Numbers;
            Plugin.L.LogInfo(string.Format(
                CultureInfo.InvariantCulture,
                "T7UI staff-table {0}: {1} attribute cells in {2} columns set to numbers",
                table.Name,
                table.Numbers,
                table.Columns.Count));
        }
    }

    // A sample is written once the game has had time to bind the number, so it shows the text the
    // cell really has.
    private static void FlushSamples(long now)
    {
        int i = 0;
        while (i < Samples.Count)
        {
            Sample sample = Samples[i];
            if (now - sample.TakenAt < SampleSettleMs)
            {
                i++;
                continue;
            }

            string after = sample.Text.text ?? string.Empty;
            Plugin.L.LogInfo(string.Format(
                CultureInfo.InvariantCulture,
                "T7UI staff-table sample in {0} {1}: \"{2}\" -> \"{3}\"{4}",
                sample.Table,
                sample.ColumnId,
                LogText.OneLine(sample.Before, 40),
                LogText.OneLine(after, 40),
                sample.WasBound ? " (changed while bound)" : string.Empty));
            Samples.RemoveAt(i);
        }
    }

    private static void Skip(string columnId, string reason)
    {
        Tally.CellSkipped();
        if (s_skipLines >= MaxSkipLines)
        {
            return;
        }

        s_skipLines++;
        Plugin.L.LogWarning("T7UI staff-table cell " + columnId + " keeps the game's word: " + reason);
    }

    // Tables are keyed by their native pointer, so a bind costs one lookup and no allocation. The
    // name is read once per table.
    private static TableState TableFor(StreamedTable table)
    {
        IntPtr key = table.Pointer;
        if (Tables.TryGetValue(key, out TableState? state))
        {
            return state;
        }

        if (Tables.Count >= MaxTables)
        {
            // Closed screens leave entries behind; starting again costs one name read per table.
            Tables.Clear();
        }

        string name = table.name ?? string.Empty;
        state = new TableState(name.Length == 0 ? "(unnamed table)" : name)
        {
            IsStaff = string.Equals(name, StaffSearchTableName, StringComparison.Ordinal),
        };
        Tables.Add(key, state);
        return state;
    }

    private readonly struct CellCall
    {
        internal CellCall(StreamedTable table, string? columnId, StreamedTable.Cell? cell)
        {
            Table = table;
            ColumnId = columnId;
            Cell = cell;
        }

        internal StreamedTable? Table { get; }

        internal string? ColumnId { get; }

        internal StreamedTable.Cell? Cell { get; }
    }

    private readonly struct RowCall
    {
        internal RowCall(StreamedTable table, VisualElement? row, RowEvent rowEvent)
        {
            Table = table;
            Row = row;
            Event = rowEvent;
        }

        internal StreamedTable? Table { get; }

        internal VisualElement? Row { get; }

        internal RowEvent Event { get; }
    }

    private sealed class TableState
    {
        internal TableState(string name)
        {
            Name = name;
        }

        internal string Name { get; }

        internal bool IsStaff { get; set; }

        internal bool FirstRowLogged { get; set; }

        internal int Numbers { get; set; }

        internal int ReportedNumbers { get; set; }

        internal int Samples { get; set; }

        internal HashSet<IntPtr> WordCells { get; } = new();

        internal HashSet<string> Columns { get; } = new(StringComparer.Ordinal);
    }

    private sealed class WaitingCell
    {
        internal WaitingCell(StreamedTable.Cell cell, string columnId, TableState table)
        {
            Cell = cell;
            ColumnId = columnId;
            Table = table;
        }

        internal StreamedTable.Cell Cell { get; }

        internal string ColumnId { get; }

        internal TableState Table { get; }

        internal int Attempts { get; set; }
    }

    private sealed class ChangedText
    {
        internal ChangedText(SIText text, BindingMethod<SIText> original)
        {
            Text = text;
            Original = original;
        }

        internal SIText Text { get; }

        internal BindingMethod<SIText> Original { get; }
    }

    private sealed class Sample
    {
        internal Sample(SIText text, string table, string columnId, string before, bool wasBound, long takenAt)
        {
            Text = text;
            Table = table;
            ColumnId = columnId;
            Before = before;
            WasBound = wasBound;
            TakenAt = takenAt;
        }

        internal SIText Text { get; }

        internal string Table { get; }

        internal string ColumnId { get; }

        internal string Before { get; }

        internal bool WasBound { get; }

        internal long TakenAt { get; }
    }
}
