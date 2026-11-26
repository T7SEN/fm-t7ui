// SPDX-License-Identifier: GPL-3.0-only
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

using HarmonyLib;

using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

using SI.Bindable;
using SI.Core;
using SI.Interop;

using T7UI.Core.Jadedness;
using T7UI.Features;
using T7UI.Guard;

using UnityEngine.UIElements;

namespace T7UI.Dev.Proofs;

/// <summary>
/// M0 proof C (REQ-SQUAD-06, REQ-CORE-06): when the squad table binds its rows, read each
/// player's name and the jadedness candidates (Fatigue, MatchLoad, MatchWorkload, Condition,
/// Sharpness) from the game's binding tree and log one line per player per screen open. It
/// changes nothing on screen and writes nothing to the game.
/// </summary>
internal static class JadednessProof
{
    internal const string Feature = FeatureTable.ProofJadedness;

    // The squad screen's table binds this list (in-game UI dump, 2026-11-26). An anchor by
    // binding name, not by displayed text.
    private const string SquadListPath = "team.FilteredPlayers";

    // The squad table's row parameter (PlayerTableFactory): cells bind "binding.<Property>".
    private const string RowParameter = "binding";

    // The interop's generated wrapper for this overload passes the boxed span object instead of
    // a pointer to the span's data, so the proof calls the native method itself.
    private const string BindMethodField = "NativeMethodInfoPtr_Bind_Public_Key_byref_Key_byref_ReadOnlySpan_1_Char_Object_ValueChangedCallback_0";

    private const string CleanupTool = "jadedness-cleanup";

    // Enough for every row a squad table shows at once, with room for fast scrolling.
    private const int SlotCount = 48;
    private const int MaxTableKinds = 64;
    private const int MaxScopeNames = 8;

    // Values normally arrive within a few frames; after this the line is logged with "?".
    private static readonly long s_timeoutTicks = Stopwatch.Frequency * 3;

    private static readonly PlayerReading[] s_slots = CreateSlots();
    private static readonly ulong[] s_leafKeys = new ulong[SlotCount * JadednessFields.Count];
    private static readonly Dictionary<ulong, int> s_leafCodes = new(SlotCount * JadednessFields.Count);
    private static readonly Dictionary<IntPtr, bool> s_tableKinds = new();
    private static readonly JadednessScreen s_screen = new();
    private static readonly string?[] s_valueKinds = new string?[JadednessFields.Count];
    private static readonly IntPtr[] s_args = new IntPtr[4];
    private static readonly bool[] s_bindFailureLogged = new bool[JadednessFields.Count];

    private static bool s_installed;
    private static IntPtr s_bindMethod;
    private static Bindings.ValueChangedCallback? s_callback;
    private static PathSpan[]? s_paths;
    private static IntPtr s_rootKeyBuffer;

    private static IntPtr s_tablePtr;
    private static IntPtr s_listPtr;
    private static BindingSubsystem? s_bindings;
    private static int s_pending;
    private static int s_bindingCode = -1;
    private static bool s_firstRowLogged;
    private static bool s_valueKindsLogged;
    private static bool s_strayLogged;

    /// <summary>
    /// Resolves the types and members by name and installs the Harmony patches. Never throws; on
    /// a missing anchor it logs one warning and returns false, and nothing is patched.
    /// </summary>
    internal static bool Install(Harmony harmony)
    {
        if (s_installed)
        {
            return true;
        }

        try
        {
            string? reason = Resolve(out PatchPlan[] plans);
            if (reason is null)
            {
                reason = ApplyPatches(harmony, plans, out int applied, out string missing);
                if (reason is null)
                {
                    s_installed = true;
                    Plugin.L.LogInfo($"T7UI jadedness ready: {applied} of {plans.Length} hooks{missing}");
                    return true;
                }
            }

            Plugin.L.LogWarning($"T7UI jadedness not available: {reason}");
            return false;
        }
        catch (Exception ex)
        {
            Plugin.L.LogWarning($"T7UI jadedness not available: {ex.GetType().Name}: {T7UI.Core.LogText.OneLine(ex.Message)}");
            return false;
        }
    }

    /// <summary>
    /// Called every frame. Costs one comparison while nothing waits. Logs finished readings and
    /// unbinds them here, outside the game's own value notifications.
    /// </summary>
    internal static void Tick()
    {
        if (s_pending == 0 && !s_screen.IsOpen)
        {
            return;
        }

        if (!DevSettings.JadednessOn || SafeHook.IsDisabled(Feature))
        {
            // Switched off live or by the fail-safe: release everything this proof bound.
            _ = SafeHook.RunTool(CleanupTool, static () => CloseScreen(logClose: false));
            return;
        }

        if (s_pending == 0 && !s_screen.HasNews)
        {
            return;
        }

        _ = SafeHook.Run(Feature, static () => FinishReadings(Stopwatch.GetTimestamp()));
    }

    // ---- Harmony patch bodies: switch first, then everything through the guard. ----

    private static void BindItemPostfix(StreamedTable __instance, VisualElement element, int index)
    {
        if (!DevSettings.JadednessOn)
        {
            return;
        }

        _ = SafeHook.Run(Feature, new RowEvent(__instance, element, index), static e => OnRowBound(e));
    }

    private static void UnbindItemPrefix(StreamedTable __instance, VisualElement element)
    {
        if (!DevSettings.JadednessOn)
        {
            return;
        }

        _ = SafeHook.Run(Feature, new RowEvent(__instance, element, -1), static e => OnRowUnbound(e));
    }

    private static void DetachPostfix(StreamedTable __instance)
    {
        if (!DevSettings.JadednessOn)
        {
            return;
        }

        _ = SafeHook.Run(Feature, __instance, static t => OnTableDetached(t));
    }

    private static void SetListPostfix(StreamedTable __instance, Il2CppSystem.Collections.IList items)
    {
        if (!DevSettings.JadednessOn)
        {
            return;
        }

        _ = SafeHook.Run(Feature, new ListEvent(__instance, items), static e => OnListSet(e));
    }

    // The game's value callback. It only stores the value; Tick does the rest.
    private static void OnValue(Bindings.Key key, TypedValue value)
    {
        if (!DevSettings.JadednessOn)
        {
            return;
        }

        _ = SafeHook.Run(Feature, new ValueEvent(key.m_key, value), static e => StoreValue(e));
    }

    // ---- Guarded work ----

    private static void OnRowBound(RowEvent e)
    {
        if (!IsSquadTable(e.Table))
        {
            return;
        }

        OpenScreen(e.Table);
        BindingRoot? row = e.Element?.TryCast<BindingRoot>();
        TypedValue? item = ItemOf(e.Table, e.Index);
        LogFirstRow(e.Element, row, item);
        if (row is null)
        {
            s_screen.RecordNoRowKey();
            return;
        }

        Request(row.Key.m_key, item);
    }

    // The row's item only gives the identity that stops a player being logged twice; when the
    // game cannot give it, the proof falls back to the name instead of switching itself off.
    private static TypedValue? ItemOf(StreamedTable table, int index)
    {
        try
        {
            return table.GetItemFromView(index)?.TryCast<TypedValue>();
        }
        catch (Il2CppInterop.Runtime.Il2CppException)
        {
            return null;
        }
    }

    private static void OnRowUnbound(RowEvent e)
    {
        if (e.Table.Pointer != s_tablePtr || s_pending == 0)
        {
            return;
        }

        BindingRoot? row = e.Element?.TryCast<BindingRoot>();
        if (row is not null)
        {
            CancelRow(row.Key.m_key);
        }
    }

    private static void OnTableDetached(StreamedTable table)
    {
        IntPtr pointer = table.Pointer;
        _ = s_tableKinds.Remove(pointer);
        if (pointer == s_tablePtr)
        {
            CloseScreen(logClose: true);
        }
    }

    private static void OnListSet(ListEvent e)
    {
        if (e.Table.Pointer != s_tablePtr)
        {
            return;
        }

        IntPtr list = e.Items?.Pointer ?? IntPtr.Zero;
        if (list != s_listPtr)
        {
            s_listPtr = list;
            s_screen.ListChanged();
        }
    }

    private static void StoreValue(ValueEvent e)
    {
        if (!s_leafCodes.TryGetValue(e.Leaf, out int code))
        {
            // The value can arrive inside the Bind call, before Bind has returned its key.
            if (s_bindingCode < 0)
            {
                NoteStrayValue(e.Leaf);
                return;
            }

            code = s_bindingCode;
        }

        int field = code % JadednessFields.Count;
        PlayerReading reading = s_slots[code / JadednessFields.Count];
        if (reading.InUse)
        {
            reading.Set(field, ReadValue(field, e.Value));
        }
    }

    private static void FinishReadings(long now)
    {
        for (int slot = 0; slot < SlotCount; slot++)
        {
            PlayerReading reading = s_slots[slot];
            if (!reading.InUse || !(reading.IsComplete || reading.HasTimedOut(now, s_timeoutTicks)))
            {
                continue;
            }

            UnbindSlot(slot);
            if (s_screen.TryRecordLine(reading.Identity, reading.Values[JadednessFields.Name], reading.MissingCount))
            {
                Plugin.L.LogInfo(reading.FormatLine());
                LogValueKindsOnce();

                // The proof applied: the health panel shows it as OK until it is switched off again.
                FeatureTable.MarkOk(Feature);
            }

            reading.Release();
            s_pending--;
        }

        string? summary = s_screen.TakeSummary(s_pending);
        if (summary is not null)
        {
            Plugin.L.LogInfo(summary);
        }
    }

    // ---- Screens and readings ----

    private static bool IsSquadTable(StreamedTable table)
    {
        IntPtr pointer = table.Pointer;
        if (pointer == s_tablePtr)
        {
            return true;
        }

        if (s_tableKinds.TryGetValue(pointer, out bool isSquad))
        {
            return isSquad;
        }

        if (s_tableKinds.Count >= MaxTableKinds)
        {
            s_tableKinds.Clear();
        }

        // Read once per table: the list binding's path, a name the game's templates define.
        string? path = table.m_binding.Direct.Path.Path;
        isSquad = string.Equals(path, SquadListPath, StringComparison.Ordinal);
        s_tableKinds[pointer] = isSquad;
        return isSquad;
    }

    private static void OpenScreen(StreamedTable table)
    {
        IntPtr pointer = table.Pointer;
        if (pointer == s_tablePtr)
        {
            return;
        }

        if (s_tablePtr != IntPtr.Zero)
        {
            CloseScreen(logClose: true);
        }

        BindingSubsystem bindings = table.m_bindings
            ?? throw new InvalidOperationException("the squad table has no binding subsystem");
        PrepareNative();
        s_bindings = bindings;
        s_tablePtr = pointer;
        s_listPtr = IntPtr.Zero;
        _ = s_screen.Open(pointer.ToInt64());
        Plugin.L.LogInfo($"T7UI jadedness squad table opened: list {SquadListPath}");
    }

    // Cancels every reading and forgets the table, so no element, key or subsystem reference
    // outlives the screen (main menu then reload must leave nothing stale).
    private static void CloseScreen(bool logClose)
    {
        for (int slot = 0; slot < SlotCount; slot++)
        {
            if (s_slots[slot].InUse)
            {
                UnbindSlot(slot);
                s_slots[slot].Release();
                s_screen.RecordCancelled();
            }
        }

        s_pending = 0;
        s_leafCodes.Clear();
        if (s_screen.IsOpen)
        {
            string line = s_screen.Close();
            if (logClose)
            {
                Plugin.L.LogInfo(line);
            }
        }

        s_tablePtr = IntPtr.Zero;
        s_listPtr = IntPtr.Zero;
        s_bindings = null;
        s_tableKinds.Clear();
    }

    private static void Request(ulong rowKey, TypedValue? item)
    {
        // The native bind call uses shared buffers, so a row bind that arrives while one is in
        // progress waits for its next bind instead of overwriting them.
        if (s_bindingCode >= 0)
        {
            s_screen.RecordBusy();
            return;
        }

        // A recycled row now shows another player: drop what was asked for the old one first,
        // so a late value can never land on the new player's line.
        CancelRow(rowKey);

        long identity = IdentityOf(item);
        if (s_screen.IsLogged(identity) || IsWaitingFor(identity))
        {
            return;
        }

        int slot = FreeSlot();
        if (slot < 0)
        {
            s_screen.RecordBusy();
            return;
        }

        BindingSubsystem bindings = s_bindings ?? throw new InvalidOperationException("no binding subsystem");
        PathSpan[] paths = s_paths ?? throw new InvalidOperationException("paths not prepared");
        s_slots[slot].Start(identity, rowKey, Stopwatch.GetTimestamp());
        s_pending++;
        for (int field = 0; field < JadednessFields.Count; field++)
        {
            int code = (slot * JadednessFields.Count) + field;
            ulong leaf;
            try
            {
                leaf = BindRelative(bindings, rowKey, paths[field].Data, code);
            }
            catch (Il2CppInterop.Runtime.Il2CppException ex)
            {
                // Which candidate the game refuses is itself a finding: that field stays "?"
                // and the other candidates are still read.
                NoteBindFailure(field, ex);
                continue;
            }

            s_leafKeys[code] = leaf;
            s_leafCodes[leaf] = code;
        }
    }

    private static void CancelRow(ulong rowKey)
    {
        for (int slot = 0; slot < SlotCount; slot++)
        {
            PlayerReading reading = s_slots[slot];
            if (reading.InUse && reading.RowKey == rowKey)
            {
                UnbindSlot(slot);
                reading.Release();
                s_pending--;
                s_screen.RecordCancelled();
            }
        }
    }

    private static bool IsWaitingFor(long identity)
    {
        if (identity == 0)
        {
            return false;
        }

        for (int slot = 0; slot < SlotCount; slot++)
        {
            if (s_slots[slot].InUse && s_slots[slot].Identity == identity)
            {
                return true;
            }
        }

        return false;
    }

    private static int FreeSlot()
    {
        for (int slot = 0; slot < SlotCount; slot++)
        {
            if (!s_slots[slot].InUse)
            {
                return slot;
            }
        }

        return -1;
    }

    private static void UnbindSlot(int slot)
    {
        Bindings.ValueChangedCallback? callback = s_callback;
        BindingSubsystem? bindings = s_bindings;
        for (int field = 0; field < JadednessFields.Count; field++)
        {
            int code = (slot * JadednessFields.Count) + field;
            ulong leaf = s_leafKeys[code];
            if (leaf == 0)
            {
                continue;
            }

            s_leafKeys[code] = 0;
            _ = s_leafCodes.Remove(leaf);
            if (bindings is null || callback is null)
            {
                continue;
            }

            try
            {
                Bindings.Key key = new(leaf);
                bindings.Unbind(ref key, callback);
            }
            catch (Il2CppInterop.Runtime.Il2CppException)
            {
                // The game may already have removed the row's nodes; nothing is left to release.
                s_screen.RecordUnbindError();
            }
        }
    }

    // The player's identity from the row item's reference id pairs; 0 when there is none.
    private static long IdentityOf(TypedValue? item)
    {
        InteropReference? reference = item?.Get()?.TryCast<InteropReference>();
        Il2CppSystem.Collections.Generic.List<InteropReference.Pair>? ids = reference?.m_id;
        if (ids is null || ids.Count == 0)
        {
            return 0;
        }

        long identity = PlayerIdentity.Seed;
        int count = ids.Count;
        for (int i = 0; i < count; i++)
        {
            InteropReference.Pair pair = ids[i];
            identity = PlayerIdentity.Add(identity, pair.m_id, pair.m_value);
        }

        return PlayerIdentity.Finish(identity);
    }

    // The bound value as text: numbers from the game's numeric value, the name as the game's
    // string. Never the displayed word, and null (shown as "?") when there is no data.
    private static string? ReadValue(int field, TypedValue? value)
    {
        if (value is null || value.IsNull)
        {
            return null;
        }

        if (field == JadednessFields.Name)
        {
            NoteKind(field, "text");
            return value.AsString();
        }

        NumericTypedValue? number = value.TryCast<NumericTypedValue>();
        if (number is null)
        {
            NoteOtherKind(field, value);
            return null;
        }

        DynamicNumber amount = number.Value;
        switch (amount.Kind)
        {
            case DynamicNumber.NumberKind.SignedWhole:
                NoteKind(field, "whole");
                return JadednessText.WholeSigned(amount.m_value.SignedWhole);
            case DynamicNumber.NumberKind.UnsignedWhole:
                NoteKind(field, "unsigned");
                return JadednessText.WholeUnsigned(amount.m_value.UnsignedWhole);
            case DynamicNumber.NumberKind.FloatingPoint:
                NoteKind(field, "fraction");
                return JadednessText.Fraction(amount.m_value.FloatingPoint);
            default:
                NoteKind(field, "invalid number");
                return null;
        }
    }

    // ---- Native binding calls ----

    // Runs once, at the first squad table: the shared callback, the six relative paths and a
    // buffer for the by-ref root key. All live for the session, so a row bind allocates no
    // delegate, path or span.
    private static void PrepareNative()
    {
        if (s_paths is not null)
        {
            return;
        }

        s_callback ??= DelegateSupport.ConvertDelegate<Bindings.ValueChangedCallback>(
            new Action<Bindings.Key, TypedValue>(OnValue))
            ?? throw new InvalidOperationException("value callback could not be converted");
        if (s_rootKeyBuffer == IntPtr.Zero)
        {
            s_rootKeyBuffer = Marshal.AllocHGlobal(sizeof(ulong));
        }

        PathSpan[] paths = new PathSpan[JadednessFields.Count];
        for (int field = 0; field < JadednessFields.Count; field++)
        {
            paths[field] = new PathSpan(RowParameter + "." + JadednessFields.PropertyName(field));
        }

        s_paths = paths;
    }

    // Bindings.Bind(in Key root, in ReadOnlySpan<char> relativePath, object owner,
    // ValueChangedCallback callback), called natively with a pointer to the span's data.
    private static ulong BindRelative(BindingSubsystem bindings, ulong rowKey, IntPtr pathData, int code)
    {
        IntPtr callback = IL2CPP.Il2CppObjectBaseToPtrNotNull(s_callback ?? throw new InvalidOperationException("no value callback"));
        Marshal.WriteInt64(s_rootKeyBuffer, unchecked((long)rowKey));
        s_args[0] = s_rootKeyBuffer;
        s_args[1] = pathData;
        s_args[2] = callback;
        s_args[3] = callback;
        IntPtr exception = IntPtr.Zero;
        IntPtr boxedKey;
        s_bindingCode = code;
        try
        {
            boxedKey = RuntimeInvoke(s_bindMethod, IL2CPP.Il2CppObjectBaseToPtrNotNull(bindings), s_args, ref exception);
        }
        finally
        {
            s_bindingCode = -1;
        }

        Il2CppInterop.Runtime.Il2CppException.RaiseExceptionIfNecessary(exception);
        if (boxedKey == IntPtr.Zero)
        {
            throw new InvalidOperationException("Bind returned no key");
        }

        return unchecked((ulong)Marshal.ReadInt64(IL2CPP.il2cpp_object_unbox(boxedKey)));
    }

    // The same export Il2CppInterop uses, declared with an array so no unsafe code is needed.
    [DllImport("GameAssembly", EntryPoint = "il2cpp_runtime_invoke", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr RuntimeInvoke(IntPtr method, IntPtr instance, IntPtr[] args, ref IntPtr exception);

    // ---- Resolve and patch ----

    private static string? Resolve(out PatchPlan[] plans)
    {
        plans = Array.Empty<PatchPlan>();
        FieldInfo? bindField = AccessTools.Field(typeof(Bindings), BindMethodField);
        if (bindField is null)
        {
            return "Bindings.Bind(root, path, owner, callback) not found";
        }

        s_bindMethod = bindField.GetValue(null) is IntPtr method ? method : IntPtr.Zero;
        if (s_bindMethod == IntPtr.Zero)
        {
            return "Bindings.Bind(root, path, owner, callback) has no native method";
        }

        if (Il2CppClassPointerStore<Il2CppSystem.ReadOnlySpan<char>>.NativeClassPtr == IntPtr.Zero)
        {
            return "ReadOnlySpan<char> not found";
        }

        Type table = typeof(StreamedTable);
        Type[] row = { typeof(VisualElement), typeof(int) };
        plans = new[]
        {
            new PatchPlan("StreamedTable.OnBindItem", AccessTools.DeclaredMethod(table, "OnBindItem", row), nameof(BindItemPostfix), prefix: false, required: true),
            new PatchPlan("StreamedTable.OnRebindItem", AccessTools.DeclaredMethod(table, "OnRebindItem", row), nameof(BindItemPostfix), prefix: false, required: true),
            new PatchPlan("StreamedTable.OnUnbindItem", AccessTools.DeclaredMethod(table, "OnUnbindItem", row), nameof(UnbindItemPrefix), prefix: true, required: true),
            new PatchPlan("StreamedTable.OnDetachFromPanel", AccessTools.DeclaredMethod(table, "OnDetachFromPanel", new[] { typeof(DetachFromPanelEvent) }), nameof(DetachPostfix), prefix: false, required: false),
            new PatchPlan("StreamedTable.SetList", AccessTools.DeclaredMethod(table, "SetList", new[] { typeof(Il2CppSystem.Collections.IList) }), nameof(SetListPostfix), prefix: false, required: false),
        };

        foreach (PatchPlan plan in plans)
        {
            if (plan.Required && plan.Original is null)
            {
                return plan.Name + " not found";
            }
        }

        return null;
    }

    private static string? ApplyPatches(Harmony harmony, PatchPlan[] plans, out int applied, out string missing)
    {
        applied = 0;
        missing = string.Empty;
        List<string> skipped = new();
        List<PatchPlan> done = new();
        foreach (PatchPlan plan in plans)
        {
            if (plan.Original is null)
            {
                skipped.Add(plan.Name);
                continue;
            }

            try
            {
                HarmonyMethod patch = new(AccessTools.DeclaredMethod(typeof(JadednessProof), plan.PatchName));
                _ = plan.Prefix
                    ? harmony.Patch(plan.Original, prefix: patch)
                    : harmony.Patch(plan.Original, postfix: patch);
                done.Add(plan);
            }
            catch (Exception ex)
            {
                if (plan.Required)
                {
                    Unpatch(harmony, done);
                    return $"{plan.Name} could not be patched: {ex.GetType().Name}: {T7UI.Core.LogText.OneLine(ex.Message)}";
                }

                skipped.Add(plan.Name);
            }
        }

        applied = done.Count;
        if (skipped.Count > 0)
        {
            missing = " (optional hooks missing: " + string.Join(", ", skipped) + ")";
        }

        return null;
    }

    private static void Unpatch(Harmony harmony, List<PatchPlan> done)
    {
        foreach (PatchPlan plan in done)
        {
            try
            {
                harmony.Unpatch(plan.Original, AccessTools.DeclaredMethod(typeof(JadednessProof), plan.PatchName));
            }
            catch (Exception)
            {
                // A patch that stays is still switched off and guarded; Install reports the reason.
            }
        }
    }

    // ---- Diagnostics: a few lines per session, never one per row per frame ----

    private static void LogFirstRow(VisualElement? element, BindingRoot? row, TypedValue? item)
    {
        if (s_firstRowLogged)
        {
            return;
        }

        s_firstRowLogged = true;
        string elementType = element?.GetIl2CppType().Name ?? "none";
        string itemType = item?.Get()?.GetIl2CppType().FullName ?? "none";
        string identity = IdentityOf(item) != 0 ? "yes" : "no";
        string scope = row is null ? "none" : ScopeNames(row.Key);
        Plugin.L.LogInfo($"T7UI jadedness first row: element {elementType}, item {itemType}, identity {identity}, scope children {scope}");
    }

    // The names under the row's scope key, to show whether "binding" is there.
    private static string ScopeNames(Bindings.Key rowKey)
    {
        BindingSubsystem? bindings = s_bindings;
        if (bindings is null)
        {
            return "unknown";
        }

        try
        {
            if (!bindings.TryGetNode(ref rowKey, out IReadOnlyNode node) || node is null)
            {
                return "no node";
            }

            List<string> names = new();
            IReadOnlyNode? child = node.FirstChild;
            while (child is not null && names.Count < MaxScopeNames)
            {
                names.Add(child.Name ?? "?");
                child = child.NextSibling;
            }

            return names.Count == 0 ? "none" : string.Join(" ", names);
        }
        catch (Il2CppInterop.Runtime.Il2CppException ex)
        {
            return "unreadable (" + T7UI.Core.LogText.OneLine(ex.Message, 80) + ")";
        }
    }

    private static void NoteBindFailure(int field, Exception ex)
    {
        if (s_bindFailureLogged[field])
        {
            return;
        }

        s_bindFailureLogged[field] = true;
        Plugin.L.LogInfo($"T7UI jadedness bind failed for {JadednessFields.Label(field)}: {T7UI.Core.LogText.OneLine(ex.Message, 160)}");
    }

    // A value for a key the proof did not bind means Bind's key and the callback's key differ;
    // then every line would read "?", so the first one is logged to show why.
    private static void NoteStrayValue(ulong leaf)
    {
        if (s_strayLogged)
        {
            return;
        }

        s_strayLogged = true;
        Plugin.L.LogInfo($"T7UI jadedness value for an unknown key {leaf:x16} ({s_leafCodes.Count} keys bound)");
    }

    private static void NoteKind(int field, string kind)
    {
        s_valueKinds[field] ??= kind;
    }

    private static void NoteOtherKind(int field, TypedValue value)
    {
        if (s_valueKinds[field] is not null)
        {
            return;
        }

        string type = value.GetIl2CppType().Name;
        string sample = T7UI.Core.LogText.OneLine(value.AsString(), 40);
        s_valueKinds[field] = $"{type} \"{sample}\"";
    }

    private static void LogValueKindsOnce()
    {
        if (s_valueKindsLogged)
        {
            return;
        }

        s_valueKindsLogged = true;
        string[] parts = new string[JadednessFields.Count];
        for (int field = 0; field < JadednessFields.Count; field++)
        {
            parts[field] = JadednessFields.Label(field) + " " + (s_valueKinds[field] ?? "none yet");
        }

        Plugin.L.LogInfo("T7UI jadedness value kinds: " + string.Join(", ", parts));
    }

    private static PlayerReading[] CreateSlots()
    {
        PlayerReading[] slots = new PlayerReading[SlotCount];
        for (int i = 0; i < SlotCount; i++)
        {
            slots[i] = new PlayerReading();
        }

        return slots;
    }

    // ---- Small types ----

    private readonly struct RowEvent
    {
        public RowEvent(StreamedTable table, VisualElement? element, int index)
        {
            Table = table;
            Element = element;
            Index = index;
        }

        public StreamedTable Table { get; }

        public VisualElement? Element { get; }

        public int Index { get; }
    }

    private readonly struct ListEvent
    {
        public ListEvent(StreamedTable table, Il2CppSystem.Collections.IList? items)
        {
            Table = table;
            Items = items;
        }

        public StreamedTable Table { get; }

        public Il2CppSystem.Collections.IList? Items { get; }
    }

    private readonly struct ValueEvent
    {
        public ValueEvent(ulong leaf, TypedValue? value)
        {
            Leaf = leaf;
            Value = value;
        }

        public ulong Leaf { get; }

        public TypedValue? Value { get; }
    }

    private sealed class PatchPlan
    {
        public PatchPlan(string name, MethodInfo? original, string patchName, bool prefix, bool required)
        {
            Name = name;
            Original = original;
            PatchName = patchName;
            Prefix = prefix;
            Required = required;
        }

        public string Name { get; }

        public MethodInfo? Original { get; }

        public string PatchName { get; }

        public bool Prefix { get; }

        public bool Required { get; }
    }

    // A relative binding path as a game span. The char array and the boxed span stay referenced
    // for the session, so the data pointer handed to Bind stays valid.
    private sealed class PathSpan
    {
        private readonly Il2CppStructArray<char> _chars;
        private readonly Il2CppSystem.ReadOnlySpan<char> _span;

        public PathSpan(string path)
        {
            _chars = new Il2CppStructArray<char>(path.ToCharArray());
            _span = new Il2CppSystem.ReadOnlySpan<char>(_chars);
            Data = IL2CPP.il2cpp_object_unbox(IL2CPP.Il2CppObjectBaseToPtrNotNull(_span));
        }

        public IntPtr Data { get; }
    }
}
