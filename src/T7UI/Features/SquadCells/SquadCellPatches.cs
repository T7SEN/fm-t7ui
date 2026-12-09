// SPDX-License-Identifier: GPL-3.0-only
using System.Reflection;

using HarmonyLib;

using Il2CppInterop.Runtime;

using SI.Bindable;
using SI.Core;

using T7UI.Core.Squad;
using T7UI.Guard;

using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UIElements;

namespace T7UI.Features.SquadCells;

/// <summary>
/// The squad cell engine's own game patches and their guarded bodies (REQ-CORE-03, REQ-CORE-05),
/// apart from the other engines', so a squad failure never counts against another feature and
/// the other way round. Every anchor is resolved by name before anything is patched. A cell's
/// classification, the cell itself and its values run in SafeHook.Run for the feature that owns
/// the column, so a jadedness failure never counts against squad-condition and repeated failures
/// switch the owning feature off; table bookkeeping runs as squad-cells tools whose stop switches
/// both features off (SquadTools). Every body returns normally on failure and never rethrows;
/// the prefix returns void, so the game method always runs. Each body returns after one cheap
/// test for everything that is not a squad cell or a T7UI text (REQ-PERF-01).
/// </summary>
internal static class SquadCellPatches
{
    private const string NativeMethodPrefix = "NativeMethodInfoPtr_";
    private const string ClassifyOffTool = "squad-cells-classify-off";
    private const string AttachTool = "squad-cells-attach";
    private const string DetachTool = "squad-cells-detach";

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action<SquadValueCall> ValueBody = SquadValueGuard.OnValue;
    private static readonly Action<IntPtr> BindBody = SquadValueGuard.OnBind;
    private static readonly Action<SquadCellCall> CellBody = SquadTables.OnCellCreated;
    private static readonly Action ClassifyBody = static () => s_kind = SquadTables.Classify(s_table!, s_columnId!, out s_state);
    private static readonly Action AttachBody = static () => SquadTables.OnAttached(s_attaching!);
    private static readonly Action DetachBody = static () => SquadTables.Drop(s_detaching);

    // What the tool bodies work on and give back; the tools take no state. Main thread only.
    private static StreamedTable? s_table;
    private static string? s_columnId;
    private static SquadTableState? s_state;
    private static SquadCellKind s_kind;
    private static StreamedTable? s_attaching;
    private static IntPtr s_detaching;

    // Calls of the value callback postfix since the frame timer last read them.
    private static int s_valueCalls;

    /// <summary>The value callback calls counted since the last read, then starts again from 0 (Dev.FrameTimer).</summary>
    internal static int TakeValueCalls()
    {
        int calls = s_valueCalls;
        s_valueCalls = 0;
        return calls;
    }

    /// <summary>The patched methods, for the install line.</summary>
    internal const string PatchedList = "SIText.BindToData prefix; SIText value callback, StreamedTable.CreateRowCell, OnAttachToPanel and OnDetachFromPanel postfixes";

    /// <summary>
    /// Resolves and patches. Returns null when every anchor is in place, else the reason; on a
    /// failure nothing stays patched.
    /// </summary>
    internal static string? Install(Harmony harmony)
    {
        string? reason = CheckRequired();
        if (reason is not null)
        {
            return reason;
        }

        // The same game callback the match tiles patch, resolved the same way; this postfix only
        // looks at T7UI's squad texts.
        MethodInfo? valueLambda = TextValueCallback.Find(out reason);
        if (valueLambda is null)
        {
            return reason;
        }

        Type table = typeof(StreamedTable);
        PatchPlan[] plans =
        {
            new("SI.Bindable.SIText.BindToData", typeof(SIText), AccessTools.DeclaredMethod(typeof(SIText), nameof(SIText.BindToData), Type.EmptyTypes), nameof(BindPrefix), prefix: true),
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
                HarmonyMethod patch = new(AccessTools.DeclaredMethod(typeof(SquadCellPatches), plan.PatchName));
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
    // through here: with no T7UI text it returns after one integer test, otherwise after one
    // lookup of the pointer. A T7UI text goes back to the game's icon before its new row binds.
    private static void BindPrefix(SIText __instance)
    {
        SquadCellTag tag;
        try
        {
            if (!SquadCellEngine.IsReady || SquadCellEngine.Book.Count == 0 || __instance is null
                || !SquadCellEngine.Book.TryGet(__instance.Pointer, out tag))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(SquadFeatures.Id(tag.Feature), __instance.Pointer, BindBody);
    }

    // Postfix on the static callback that hands every direct-bound value to its SIText. It runs
    // for every direct-bound text in the game: one counter increment for the frame timer, one
    // integer test, one lookup of the target pointer, no allocation of its own; only T7UI texts
    // go further.
    private static void ValuePostfix(IBindableComponent __0, TypedValue __2)
    {
        s_valueCalls++;
        SquadCellTag tag;
        IntPtr pointer;
        try
        {
            if (!SquadCellEngine.IsReady || SquadCellEngine.Book.Count == 0 || __0 is null)
            {
                return;
            }

            pointer = __0.Pointer;
            if (!SquadCellEngine.Book.TryGet(pointer, out tag))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(SquadFeatures.Id(tag.Feature), new SquadValueCall(pointer, __2), ValueBody);
    }

    // Postfix: once per cell when a table builds it, never while scrolling. Only the columns the
    // Core table names go further; the table is classified, then the cell is set, both under the
    // feature that owns the column, so repeated failures switch that feature off. While the
    // feature is switched off in the settings the table is still classified, so a live switch-on
    // reaches tables already on screen (D-047), but as a tool of its own that no feature's health
    // depends on: a feature that is not on never fails. A feature the fail-safe stopped
    // classifies nothing.
    private static void CreateRowCellPostfix(StreamedTable __instance, string __0, StreamedTable.Cell __result)
    {
        SquadFeature owner;
        try
        {
            if (!SquadCellEngine.IsReady || __instance is null || __result is null || !SquadTables.CandidateFeature(__0, out owner))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        s_table = __instance;
        s_columnId = __0;
        s_state = null;
        s_kind = SquadCellKind.None;
        try
        {
            string ownerId = SquadFeatures.Id(owner);
            if (FeatureTable.IsSwitchedOn(ownerId))
            {
                _ = SafeHook.Run(ownerId, ClassifyBody);
            }
            else if (!SafeHook.IsDisabled(ownerId))
            {
                _ = SafeHook.RunTool(ClassifyOffTool, ClassifyBody);
            }
        }
        catch (Exception)
        {
            // Reading the switch failed; the cell stays as the game made it.
            s_state = null;
        }
        finally
        {
            s_table = null;
            s_columnId = null;
        }

        SquadTableState? state = s_state;
        SquadCellKind kind = s_kind;
        s_state = null;
        string id;
        try
        {
            if (state is null || kind == SquadCellKind.None)
            {
                return;
            }

            // The table's screen switch was read once when the table was classified (REQ-SET-04).
            SquadFeature feature = SquadColumns.FeatureOf(kind);
            if (!state.ScreenOn || !SquadCellEngine.Switches.IsApplied(feature))
            {
                return;
            }

            id = SquadFeatures.Id(feature);
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(id, new SquadCellCall(state, __0, __result, kind), CellBody);
    }

    // Tracking a returning table is bookkeeping, so it runs as a tool whatever either feature's
    // fail-safe state. It changes no tree and no binding here; that waits for the frame step. A
    // table the game keeps and attaches again without a rebuild makes no cells, so this runs
    // before any squad table was seen too; a table known to be another table returns at once.
    private static void AttachPostfix(StreamedTable __instance)
    {
        try
        {
            if (!SquadCellEngine.IsReady || __instance is null)
            {
                return;
            }

            IntPtr pointer = __instance.Pointer;
            if (SquadTables.IsTracked(pointer) || SquadTables.IsIgnored(pointer))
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
            _ = SquadTools.Run(AttachTool, AttachBody);
        }
        finally
        {
            s_attaching = null;
        }
    }

    // Dropping a table that left the screen is bookkeeping too, so the tables of a feature the
    // fail-safe switched off are still let go.
    private static void DetachPostfix(StreamedTable __instance)
    {
        IntPtr pointer;
        try
        {
            if (!SquadCellEngine.IsReady || (SquadTables.Count == 0 && SquadTables.IgnoredCount == 0) || __instance is null)
            {
                return;
            }

            pointer = __instance.Pointer;
            if (!SquadTables.IsTracked(pointer))
            {
                SquadTables.Forget(pointer);
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        s_detaching = pointer;
        _ = SquadTools.Run(DetachTool, DetachBody);
        s_detaching = IntPtr.Zero;
    }

    // ---- Resolve ----

    // Every type and member the bodies, walks and removals use, checked by name before anything is patched.
    private static string? CheckRequired()
    {
        try
        {
            return NeedClass<SIText>("SI.Bindable.SIText")
                ?? NeedClass<SIImage>("SI.Bindable.SIImage")
                ?? NeedClass<BindingMethod<SIText>>("SI.Bindable.BindingMethod<SIText>")
                ?? NeedClass<DirectBinding>("SI.Bindable.DirectBinding")
                ?? NeedClass<BindingPath>("SI.Bindable.BindingPath")
                ?? NeedClass<StreamedTable>("SI.Bindable.StreamedTable")
                ?? NeedClass<StreamedTable.Column>("SI.Bindable.StreamedTable.Column")
                ?? NeedClass<StreamedTable.Cell>("SI.Bindable.StreamedTable.Cell")
                ?? NeedClass<TableTemplate.RowData>("SI.Bindable.TableTemplate.RowData")
                ?? NeedClass<NumericTypedValue>("SI.Core.NumericTypedValue")
                ?? NeedClass<VisualTreeAsset>("UnityEngine.UIElements.VisualTreeAsset")
                ?? Need(typeof(SIText), AccessTools.PropertySetter(typeof(SIText), nameof(SIText.TextBinding)), "TextBinding")
                ?? Need(typeof(SIText), AccessTools.Property(typeof(SIText), nameof(SIText.m_bindingHandler)), "m_bindingHandler")
                ?? Need(typeof(SIText), AccessTools.Method(typeof(SIText), nameof(SIText.UnbindFromData), Type.EmptyTypes), "UnbindFromData")
                ?? Need(typeof(SIText), AccessTools.Method(typeof(SIText), nameof(SIText.SetText), new[] { typeof(string) }), "SetText")
                ?? Need(typeof(SIText), AccessTools.Constructor(typeof(SIText), Type.EmptyTypes), "SIText()")
                ?? Need(typeof(SIImage), AccessTools.Property(typeof(SIImage), nameof(SIImage.m_bindingHandler)), "m_bindingHandler")
                ?? Need(typeof(BindingMethod<SIText>), AccessTools.Property(typeof(BindingMethod<SIText>), nameof(BindingMethod<SIText>.m_kind)), "m_kind")
                ?? Need(typeof(BindingMethod<SIText>), AccessTools.Property(typeof(BindingMethod<SIText>), nameof(BindingMethod<SIText>.m_direct)), "m_direct")
                ?? Need(typeof(DirectBinding), AccessTools.Property(typeof(DirectBinding), nameof(DirectBinding.Path)), "Path")
                ?? Need(typeof(BindingPath), AccessTools.Method(typeof(BindingPath), nameof(BindingPath.Create), new[] { typeof(string) }), "Create")
                ?? Need(typeof(IBindingHandler), AccessTools.Property(typeof(IBindingHandler), nameof(IBindingHandler.IsBound)), "IsBound")
                ?? Need(typeof(StreamedTable), AccessTools.Property(typeof(StreamedTable), nameof(StreamedTable.m_columns)), "m_columns")
                ?? Need(typeof(StreamedTable), AccessTools.Property(typeof(StreamedTable), nameof(StreamedTable.m_rows)), "m_rows")
                ?? Need(typeof(StreamedTable), AccessTools.Property(typeof(StreamedTable), nameof(StreamedTable.m_loadedFactoryAsset)), "m_loadedFactoryAsset")
                ?? Need(typeof(StreamedTable), AccessTools.Method(typeof(StreamedTable), nameof(StreamedTable.EntryForColumn), new[] { typeof(string) }), "EntryForColumn")
                ?? Need(typeof(StreamedTable), AccessTools.Method(typeof(StreamedTable), nameof(StreamedTable.FindCellAtColumn), new[] { typeof(VisualElement), typeof(int) }), "FindCellAtColumn")
                ?? Need(typeof(StreamedTable.Column), AccessTools.Property(typeof(StreamedTable.Column), nameof(StreamedTable.Column.Cells)), "Cells")
                ?? Need(typeof(StreamedTable.Column), AccessTools.Property(typeof(StreamedTable.Column), nameof(StreamedTable.Column.ColumnID)), "ColumnID")
                ?? Need(typeof(TableTemplate.RowData), AccessTools.Property(typeof(TableTemplate.RowData), nameof(TableTemplate.RowData._Uxml_k__BackingField)), "Uxml")
                ?? Need(typeof(TableTemplate.RowData), AccessTools.Property(typeof(TableTemplate.RowData), nameof(TableTemplate.RowData.m_uxmlRef)), "m_uxmlRef")
                ?? Need(typeof(AssetReference), AccessTools.PropertyGetter(typeof(AssetReference), nameof(AssetReference.Asset)), "Asset")
                ?? Need(typeof(AssetReference), AccessTools.PropertyGetter(typeof(AssetReference), nameof(AssetReference.AssetGUID)), "AssetGUID")
                ?? Need(typeof(StreamedListView), AccessTools.Property(typeof(StreamedListView), nameof(StreamedListView.m_binding)), "m_binding");
        }
        catch (Exception ex)
        {
            return ex.GetType().Name + ": " + ex.Message;
        }
    }

    /// <summary>
    /// The morale word's own anchors, apart from the shared ones: its game element is a
    /// SIStyleSetter, whose binding handler sits in its SIStyleSetterCore since 27.2.0. Null when
    /// they resolve, else the reason; the engine then skips the morale word place with one warning
    /// and runs everything else, jadedness included.
    /// </summary>
    internal static string? CheckMoraleWord()
    {
        try
        {
            return NeedClass<SIStyleSetter>("SI.Bindable.SIStyleSetter")
                ?? NeedClass<SIStyleSetterCore>("SI.Bindable.SIStyleSetterCore")
                ?? Need(typeof(SIStyleSetter), AccessTools.Property(typeof(SIStyleSetter), nameof(SIStyleSetter.m_core)), "m_core")
                ?? Need(typeof(SIStyleSetterCore), AccessTools.Property(typeof(SIStyleSetterCore), nameof(SIStyleSetterCore.m_bindingHandler)), "m_bindingHandler");
        }
        catch (Exception ex)
        {
            return ex.GetType().Name + ": " + ex.Message;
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

    private static void Unpatch(Harmony harmony, List<PatchPlan> done)
    {
        foreach (PatchPlan plan in done)
        {
            try
            {
                harmony.Unpatch(plan.Original, AccessTools.DeclaredMethod(typeof(SquadCellPatches), plan.PatchName));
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
