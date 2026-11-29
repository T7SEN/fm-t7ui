// SPDX-License-Identifier: GPL-3.0-only
using System.Reflection;

using FM.UI;

using HarmonyLib;

using Il2CppInterop.Runtime;

using SI.Bindable;
using SI.Core;
using SI.Translation;

using T7UI.Core.StaffNumbers;
using T7UI.Core.StaffTable;
using T7UI.Guard;

using UnityEngine.UIElements;

namespace T7UI.Features.StaffCells;

/// <summary>
/// The engine's game patches and their guarded bodies (REQ-CORE-03, REQ-CORE-05). Every anchor
/// is resolved by name before anything is patched; every feature body runs in SafeHook.Run for
/// the right feature and the table bookkeeping (the classification too while staff-numbers is
/// not on, and the restore at bind after the fail-safe stopped it) in a staff tool (StaffTools,
/// through SafeHook.RunTool), each returns normally on failure and never rethrows; the prefix
/// returns void, so the game method always runs. The bodies return after one cheap test for
/// everything that is not a staff cell (REQ-PERF-01).
/// </summary>
internal static class StaffCellPatches
{
    private const string NativeMethodPrefix = "NativeMethodInfoPtr_";
    private const string ValueLambdaPrefix = "_set_TextBinding_b__";
    private const string LambdaClassName = "__c";
    private const string AttachTool = "staff-cells-attach";
    private const string DetachTool = "staff-cells-detach";
    private const string ClassifyOffTool = "staff-classify-off";
    private const string BindRestoreTool = "staff-cells-bind-restore";

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action<SIText> ProfileBind = static text => StaffLooseCells.ApplyProfile(text, StaffCellEngine.ProfileOn, inBind: true);
    private static readonly Action<SIText> ScoutBind = static text => StaffLooseCells.ApplyScout(text, StaffCellEngine.ScoutOn, inBind: true);
    private static readonly Action<ValueCall> ValueBody = StaffValueGuard.OnValue;
    private static readonly Action<CellCall> ClassifyBody = Classify;
    private static readonly Action ClassifyOffBody = static () => Classify(s_classifying);
    private static readonly Action<CellCall> CellBody = static call => StaffTables.OnCellCreated(call.State!, call.ColumnId, call.Cell, call.Shape);
    private static readonly Action AttachBody = static () => StaffTables.OnAttached(s_attaching!);
    private static readonly Action DetachBody = static () => StaffTables.Drop(s_detaching);
    private static readonly Action BindRestoreBody = RestoreAtBind;

    // The table the attach or detach tool body works on; the tools take no state. Main thread only.
    private static StreamedTable? s_attaching;
    private static IntPtr s_detaching;

    // The cell the classify tool body works on while staff-numbers is not on. Main thread only.
    private static CellCall s_classifying;

    // The profile or scout cell the bind restore tool body works on, and which of the two it is. Main thread only.
    private static SIText? s_restoring;
    private static bool s_restoringProfile;

    // Calls of the value callback postfix since the frame timer last read them.
    private static int s_valueCalls;

    /// <summary>The value callback calls counted since the last read, then starts again from 0 (Dev.FrameTimer).</summary>
    internal static int TakeValueCalls()
    {
        int calls = s_valueCalls;
        s_valueCalls = 0;
        return calls;
    }

    /// <summary>
    /// Resolves and patches. Returns null when every required anchor is in place, else the
    /// reason; on a failure nothing stays patched. The optional places are switched on in the
    /// table and loose-cell classes when their anchors resolve.
    /// </summary>
    internal static string? Install(Harmony harmony)
    {
        string? reason = CheckRequired();
        if (reason is not null)
        {
            return reason;
        }

        MethodInfo? valueLambda = FindValueLambda(out reason);
        if (valueLambda is null)
        {
            return reason;
        }

        Type table = typeof(StreamedTable);
        PatchPlan[] plans =
        {
            new("SI.Bindable.SIText.BindToData", typeof(SIText), AccessTools.DeclaredMethod(typeof(SIText), nameof(SIText.BindToData), Type.EmptyTypes), nameof(BindToDataPrefix), prefix: true),
            new("SI.Bindable.SIText value callback", valueLambda.DeclaringType!, valueLambda, nameof(ValuePostfix), prefix: false),
            new("SI.Bindable.StreamedTable.CreateRowCell", table, AccessTools.DeclaredMethod(table, nameof(StreamedTable.CreateRowCell)), nameof(CreateRowCellPostfix), prefix: false),
            new("SI.Bindable.StreamedTable.OnAttachToPanel", table, AccessTools.DeclaredMethod(table, nameof(StreamedTable.OnAttachToPanel), new[] { typeof(AttachToPanelEvent) }), nameof(AttachPostfix), prefix: false),
            new("SI.Bindable.StreamedTable.OnDetachFromPanel", table, AccessTools.DeclaredMethod(table, nameof(StreamedTable.OnDetachFromPanel), new[] { typeof(DetachFromPanelEvent) }), nameof(DetachPostfix), prefix: false),
        };

        foreach (PatchPlan plan in plans)
        {
            if (plan.Original is null)
            {
                return plan.Name + " not found";
            }

            // Harmony can only detour interop methods that call a native method.
            if (!HasNativeMethod(plan.Owner, plan.Original.Name))
            {
                return plan.Name + " has no native method";
            }
        }

        List<PatchPlan> done = new();
        foreach (PatchPlan plan in plans)
        {
            try
            {
                HarmonyMethod patch = new(AccessTools.DeclaredMethod(typeof(StaffCellPatches), plan.PatchName));
                _ = plan.Prefix ? harmony.Patch(plan.Original, prefix: patch) : harmony.Patch(plan.Original, postfix: patch);
                done.Add(plan);
            }
            catch (Exception ex)
            {
                Unpatch(harmony, done);
                return plan.Name + " could not be patched: " + ex.GetType().Name + ": " + ex.Message;
            }
        }

        return null;
    }

    // ---- Harmony bodies. Parameter names follow Harmony's rules (__instance, __result, __N). ----

    // Prefix: returns void, so the game's BindToData always runs. Every text in the game binds
    // through here; the element name is the first and only test for all but two names.
    private static void BindToDataPrefix(SIText __instance)
    {
        bool profile;
        try
        {
            // Off (or both loose-cell screens off) and nothing ever changed: nothing to put back
            // either, so the name is not read.
            if (!StaffCellEngine.IsReady || __instance is null
                || (!StaffCellEngine.ProfileOn && !StaffCellEngine.ScoutOn && !StaffLooseCells.AnyChanged))
            {
                return;
            }

            string? name = __instance.name;
            profile = string.Equals(name, StaffAttributeBinding.ValueElementName, StringComparison.Ordinal);
            if (!profile && !(StaffLooseCells.ScoutCells && string.Equals(name, StaffCellNames.ValueTextName, StringComparison.Ordinal)))
            {
                return;
            }
        }
        catch (Exception)
        {
            // The cheap tests cannot reasonably fail; if they do, the game's bind goes on untouched.
            return;
        }

        if (SafeHook.IsDisabled(FeatureTable.StaffNumbers))
        {
            // The fail-safe stopped staff-numbers, so its guarded body would not run. A cell the
            // restore walk could not reach (off the panel then, such as a pooled hover card) gets
            // the game's word back here at its next bind, as after a switch-off in the settings
            // (D-033), so it never keeps a number without the value guard.
            RestoreStopped(__instance, profile);
            return;
        }

        _ = SafeHook.Run(FeatureTable.StaffNumbers, __instance, profile ? ProfileBind : ScoutBind);
    }

    private static void RestoreStopped(SIText text, bool profile)
    {
        s_restoring = text;
        s_restoringProfile = profile;
        try
        {
            _ = StaffTools.Run(BindRestoreTool, BindRestoreBody, FeatureTable.StaffNumbers);
        }
        finally
        {
            s_restoring = null;
        }
    }

    // Inside the game's BindToData: only the binding is set, as the settings switch-off does.
    private static void RestoreAtBind()
    {
        SIText? text = s_restoring;
        if (text is null)
        {
            return;
        }

        if (s_restoringProfile)
        {
            StaffLooseCells.ApplyProfile(text, on: false, inBind: true);
        }
        else
        {
            StaffLooseCells.ApplyScout(text, on: false, inBind: true);
        }
    }

    // Postfix on the static callback that hands every direct-bound value to its SIText. It runs for
    // every direct-bound text in the game: one counter increment for the frame timer, one
    // dictionary lookup of the target pointer, no allocation of its own, and only T7UI cells go
    // further.
    private static void ValuePostfix(IBindableComponent __0, TypedValue __2)
    {
        s_valueCalls++;
        StaffCellTag tag;
        try
        {
            if (!StaffCellEngine.IsReady || __0 is null || !StaffCellEngine.Book.TryGet(__0.Pointer, out tag))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(StaffFeatures.Id(tag.Feature), new ValueCall(__0, __2, tag), ValueBody);
    }

    // Postfix: once per cell when a table builds it, never while scrolling. Only the staff word
    // columns go further; the table is classified first, then the cell is set under the table's
    // own feature. While staff-numbers is on, the classification counts against it.
    private static void CreateRowCellPostfix(StreamedTable __instance, string __0, StreamedTable.Cell __result)
    {
        StaffCellShape? shape;
        bool numbersOn;
        try
        {
            if (!StaffCellEngine.IsReady || __result is null || __instance is null)
            {
                return;
            }

            shape = StaffTables.ShapeOf(__0);
            if (shape is null)
            {
                return;
            }

            numbersOn = FeatureTable.IsOn(FeatureTable.StaffNumbers);
        }
        catch (Exception)
        {
            return;
        }

        CellCall call = new(__instance, __0, __result, shape.Value, null);
        if (numbersOn)
        {
            _ = SafeHook.Run(FeatureTable.StaffNumbers, call, ClassifyBody);
            return;
        }

        // Every staff table, staff search's included, is classified here. Under staff-numbers'
        // guard, a staff-numbers the fail-safe stopped (repeated errors, a failed resolve, a dry
        // run) would classify nothing, so staff search tables would keep the game's words while
        // staff-search still shows "not checked yet"; and a staff-numbers switched off in the
        // settings should not fail. So the classification runs as a tool of its own: Track still
        // refuses a new table whose own feature is stopped, so staff-numbers' cells stay as the
        // game made them, and each cell is set under its table's own feature.
        s_classifying = call;
        try
        {
            _ = StaffTools.Run(ClassifyOffTool, ClassifyOffBody, FeatureTable.StaffSearch);
        }
        finally
        {
            s_classifying = default;
        }
    }

    // Re-tracking is bookkeeping, so it runs as a tool whatever either feature's fail-safe state:
    // a staff-search table still comes back under its value guard while staff-numbers is off.
    // It changes no binding here; cells that need one are set at the next frame step.
    private static void AttachPostfix(StreamedTable __instance)
    {
        try
        {
            if (!StaffCellEngine.IsReady || !StaffTables.AnySeen || __instance is null || StaffTables.IsTracked(__instance.Pointer))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        s_attaching = __instance;
        try
        {
            _ = StaffTools.Run(AttachTool, AttachBody);
        }
        finally
        {
            s_attaching = null;
        }
    }

    // Dropping a table that left the screen is bookkeeping too: it runs as a tool, so the tables of
    // a feature the fail-safe switched off are still let go.
    private static void DetachPostfix(StreamedTable __instance)
    {
        IntPtr pointer;
        try
        {
            if (!StaffCellEngine.IsReady || StaffTables.Count == 0 || __instance is null)
            {
                return;
            }

            pointer = __instance.Pointer;
            if (!StaffTables.IsTracked(pointer))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        s_detaching = pointer;
        _ = StaffTools.Run(DetachTool, DetachBody);
        s_detaching = IntPtr.Zero;
    }

    private static void Classify(CellCall call)
    {
        StaffTableState? state = StaffTables.Track(call.Table, newTable: true);
        if (state is not null)
        {
            _ = SafeHook.Run(state.FeatureId, call.WithState(state), CellBody);
        }
    }

    // ---- Resolve ----

    // Every member the bodies, walks and restores use, checked by name before anything is patched.
    private static string? CheckRequired()
    {
        try
        {
            return NeedClass<SIText>("SI.Bindable.SIText")
                ?? NeedClass<BindingMethod<SIText>>("SI.Bindable.BindingMethod<SIText>")
                ?? NeedClass<DirectBinding>("SI.Bindable.DirectBinding")
                ?? NeedClass<BindingPath>("SI.Bindable.BindingPath")
                ?? NeedClass<StreamedTable>("SI.Bindable.StreamedTable")
                ?? NeedClass<StreamedTable.Column>("SI.Bindable.StreamedTable.Column")
                ?? NeedClass<SIStyleSetter>("SI.Bindable.SIStyleSetter")
                ?? NeedClass<NumericTypedValue>("SI.Core.NumericTypedValue")
                ?? NeedClass<DataCollection>("SI.Core.DataCollection")
                ?? NeedClass<TranslationDataSet>("FM.UI.TranslationDataSet")
                ?? Need(typeof(SIText), AccessTools.Property(typeof(SIText), nameof(SIText.m_textBinding)), "m_textBinding")
                ?? Need(typeof(SIText), AccessTools.Property(typeof(SIText), nameof(SIText.m_bindingHandler)), "m_bindingHandler")
                ?? Need(typeof(SIText), AccessTools.PropertySetter(typeof(SIText), nameof(SIText.TextBinding)), "TextBinding")
                ?? Need(typeof(SIText), AccessTools.Method(typeof(SIText), nameof(SIText.UnbindFromData), Type.EmptyTypes), "UnbindFromData")
                ?? Need(typeof(SIText), AccessTools.Method(typeof(SIText), nameof(SIText.SetText), new[] { typeof(string) }), "SetText")
                ?? Need(typeof(BindingMethod<SIText>), AccessTools.Property(typeof(BindingMethod<SIText>), nameof(BindingMethod<SIText>.m_kind)), "m_kind")
                ?? Need(typeof(BindingMethod<SIText>), AccessTools.Property(typeof(BindingMethod<SIText>), nameof(BindingMethod<SIText>.m_direct)), "m_direct")
                ?? Need(typeof(BindingMethod<SIText>), AccessTools.Method(typeof(BindingMethod<SIText>), nameof(BindingMethod<SIText>.Copy)), "Copy")
                ?? Need(typeof(DirectBinding), AccessTools.Property(typeof(DirectBinding), nameof(DirectBinding.Path)), "Path")
                ?? Need(typeof(BindingPath), AccessTools.Property(typeof(BindingPath), nameof(BindingPath.m_path)), "m_path")
                ?? Need(typeof(BindingPath), AccessTools.Method(typeof(BindingPath), nameof(BindingPath.Create), new[] { typeof(string) }), "Create")
                ?? Need(typeof(IBindingHandler), AccessTools.Property(typeof(IBindingHandler), nameof(IBindingHandler.IsBound)), "IsBound")
                ?? Need(typeof(StreamedTable), AccessTools.Property(typeof(StreamedTable), nameof(StreamedTable.m_columns)), "m_columns")
                ?? Need(typeof(StreamedTable), AccessTools.Property(typeof(StreamedTable), nameof(StreamedTable.m_rows)), "m_rows")
                ?? Need(typeof(StreamedTable), AccessTools.Property(typeof(StreamedTable), nameof(StreamedTable.m_loadedFactoryAsset)), "m_loadedFactoryAsset")
                ?? Need(typeof(StreamedTable), AccessTools.Method(typeof(StreamedTable), nameof(StreamedTable.FindCellAtColumn), new[] { typeof(VisualElement), typeof(int) }), "FindCellAtColumn")
                ?? Need(typeof(StreamedTable.Column), AccessTools.Property(typeof(StreamedTable.Column), nameof(StreamedTable.Column.Cells)), "Cells")
                ?? Need(typeof(StreamedTable.Column), AccessTools.Property(typeof(StreamedTable.Column), nameof(StreamedTable.Column.ColumnID)), "ColumnID")
                ?? Need(typeof(StreamedListView), AccessTools.Property(typeof(StreamedListView), nameof(StreamedListView.m_binding)), "m_binding")
                ?? Need(typeof(DataCollection), AccessTools.Method(typeof(DataCollection), nameof(DataCollection.Quantise), new[] { typeof(int) }), "Quantise")
                ?? Need(typeof(DataCollection), AccessTools.Method(typeof(DataCollection), nameof(DataCollection.GetColumn), new[] { typeof(string) }), "GetColumn")
                ?? Need(typeof(TranslationDataSet), AccessTools.Method(typeof(TranslationDataSet), nameof(TranslationDataSet.Get), new[] { typeof(int) }), "Get")
                ?? Need(typeof(TranslationID), AccessTools.Property(typeof(TranslationID), nameof(TranslationID.TranslatedString)), "TranslatedString");
        }
        catch (Exception ex)
        {
            return ex.GetType().Name + ": " + ex.Message;
        }
    }

    // The compiler-generated lambda that hands a direct-bound value to SIText. Found by its name
    // prefix and parameter types, never by its ordinal, which a game patch can change.
    internal static MethodInfo? FindValueLambda(out string? reason)
    {
        reason = null;
        Type? lambdas = typeof(SIText).GetNestedType(LambdaClassName, BindingFlags.Public | BindingFlags.NonPublic);
        if (lambdas is null)
        {
            reason = "SI.Bindable.SIText lambda class not found";
            return null;
        }

        MethodInfo? found = null;
        foreach (MethodInfo method in lambdas.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
        {
            if (!method.Name.StartsWith(ValueLambdaPrefix, StringComparison.Ordinal) || !HasValueParameters(method))
            {
                continue;
            }

            if (found is not null)
            {
                reason = "SI.Bindable.SIText value callback is ambiguous";
                return null;
            }

            found = method;
        }

        if (found is null)
        {
            reason = "SI.Bindable.SIText value callback not found";
        }

        return found;
    }

    private static bool HasValueParameters(MethodInfo method)
    {
        ParameterInfo[] parameters = method.GetParameters();
        return parameters.Length == 3
            && parameters[0].ParameterType == typeof(IBindableComponent)
            && parameters[1].ParameterType == typeof(Bindings.Key)
            && parameters[2].ParameterType == typeof(TypedValue);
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

    private static void Unpatch(Harmony harmony, List<PatchPlan> done)
    {
        foreach (PatchPlan plan in done)
        {
            try
            {
                harmony.Unpatch(plan.Original, AccessTools.DeclaredMethod(typeof(StaffCellPatches), plan.PatchName));
            }
            catch (Exception)
            {
                // A patch that stays is still guarded and returns at once while the engine is not ready.
            }
        }
    }

    private static string? NeedClass<T>(string name)
    {
        return Il2CppClassPointerStore<T>.NativeClassPtr == IntPtr.Zero ? name + " not found" : null;
    }

    private static string? Need(Type owner, MemberInfo? member, string name)
    {
        return member is null ? owner.FullName + "." + name + " not found" : null;
    }

    private sealed class PatchPlan
    {
        internal PatchPlan(string name, Type owner, MethodInfo? original, string patchName, bool prefix)
        {
            Name = name;
            Owner = owner;
            Original = original;
            PatchName = patchName;
            Prefix = prefix;
        }

        internal string Name { get; }

        internal Type Owner { get; }

        internal MethodInfo? Original { get; }

        internal string PatchName { get; }

        internal bool Prefix { get; }
    }
}
