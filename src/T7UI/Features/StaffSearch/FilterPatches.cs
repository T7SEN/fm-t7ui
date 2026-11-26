// SPDX-License-Identifier: GPL-3.0-only
using System.Reflection;

using HarmonyLib;

using Il2CppInterop.Runtime;

using SI.Bindable;
using SI.Core;

using T7UI.Features.StaffCells;
using T7UI.Guard;

using UnityEngine.UIElements;

namespace T7UI.Features.StaffSearch;

/// <summary>
/// The staff search filters' game patches and their guarded bodies (REQ-STAFF-05,
/// REQ-CORE-03, REQ-CORE-05). Every anchor is resolved by name before anything is patched; every
/// body runs in SafeHook.Run for staff-search, returns normally on failure and never rethrows;
/// all patches are postfixes, so the game method always runs first and in full. Each body
/// returns after one cheap test for everything that is not a tracked level dropdown or text
/// (REQ-PERF-01).
/// </summary>
internal static class FilterPatches
{
    private const string NativeMethodPrefix = "NativeMethodInfoPtr_";

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action<SIDropdown> ConsiderBody = static dropdown => _ = FilterDropdowns.Consider(dropdown);
    private static readonly Action<ElementCall> PreviewBody = FilterDropdowns.OnPreviewCreated;
    private static readonly Action<ElementCall> RowBindBody = FilterDropdowns.OnRowBound;
    private static readonly Action<VisualElement> ForeignRowBody = FilterDropdowns.OnForeignRowBound;
    private static readonly Action<ElementCall> RowUnbindBody = FilterDropdowns.OnRowUnbound;
    private static readonly Action<IntPtr> DetachBody = FilterLevelTexts.DropOwner;
    private static readonly Action<LevelValue> ValueBody = OnValue;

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

        // The same game callback the cell engine patches, resolved the same way (name prefix and
        // parameter types); this second postfix only looks at texts the filters track.
        MethodInfo? valueLambda = StaffCellPatches.FindValueLambda(out reason);
        if (valueLambda is null)
        {
            return reason;
        }

        Type dropdown = typeof(SIDropdown);
        Type list = typeof(StreamedDropdownList);
        Type[] rowParameters = { typeof(VisualElement), typeof(int) };
        PatchPlan[] plans =
        {
            new("SI.Bindable.SIDropdown.BindToData", dropdown, AccessTools.DeclaredMethod(dropdown, nameof(SIDropdown.BindToData), Type.EmptyTypes), nameof(DropdownBindPostfix)),
            new("SI.Bindable.SIDropdown.OnPreviewElementCreated", dropdown, AccessTools.DeclaredMethod(dropdown, nameof(SIDropdown.OnPreviewElementCreated), new[] { typeof(VisualElement) }), nameof(PreviewPostfix)),
            new("SI.Bindable.SIDropdown.OnDetachFromPanel", dropdown, AccessTools.DeclaredMethod(dropdown, nameof(SIDropdown.OnDetachFromPanel), new[] { typeof(DetachFromPanelEvent) }), nameof(DropdownDetachPostfix)),
            new("SI.Bindable.StreamedDropdownList.OnBindItem", list, AccessTools.DeclaredMethod(list, nameof(StreamedDropdownList.OnBindItem), rowParameters), nameof(RowBindPostfix)),
            new("SI.Bindable.StreamedDropdownList.OnUnbindItem", list, AccessTools.DeclaredMethod(list, nameof(StreamedDropdownList.OnUnbindItem), rowParameters), nameof(RowUnbindPostfix)),
            new("SI.Bindable.SIText value callback", valueLambda.DeclaringType!, valueLambda, nameof(ValuePostfix)),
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
                HarmonyMethod patch = new(AccessTools.DeclaredMethod(typeof(FilterPatches), plan.PatchName));
                _ = harmony.Patch(plan.Original, postfix: patch);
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

    // ---- Harmony bodies. Parameter names follow Harmony's rules (__instance, __N). ----

    // Every dropdown in the game binds through here, only while staff-search is on. The body reads
    // the dropdown's selection path and, for a rule row, its list's path: bind time only.
    private static void DropdownBindPostfix(SIDropdown __instance)
    {
        try
        {
            if (!StaffSearchFilters.Active || __instance is null)
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(FeatureTable.StaffSearch, __instance, ConsiderBody);
    }

    // The selected value element is made from the row template, possibly after the bind.
    private static void PreviewPostfix(SIDropdown __instance, VisualElement __0)
    {
        FilterDropdown? owner;
        try
        {
            if (!StaffSearchFilters.Active || FilterLevelTexts.DropdownCount == 0 || __instance is null || __0 is null
                || !FilterLevelTexts.TryDropdown(__instance.Pointer, out owner))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(FeatureTable.StaffSearch, new ElementCall(owner, __0), PreviewBody);
    }

    private static void DropdownDetachPostfix(SIDropdown __instance)
    {
        IntPtr pointer;
        try
        {
            if (FilterLevelTexts.DropdownCount == 0 || __instance is null)
            {
                return;
            }

            pointer = __instance.Pointer;
            if (!FilterLevelTexts.TryDropdown(pointer, out _))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(FeatureTable.StaffSearch, pointer, DetachBody);
    }

    // Every dropdown list row in the game binds through here; only rows of a tracked level
    // dropdown's list go further, and while level texts are tracked, rows of any other list, in
    // case a pooled row that showed a level is reused there without an unbind.
    private static void RowBindPostfix(StreamedDropdownList __instance, VisualElement __0)
    {
        FilterDropdown? owner;
        bool tracked;
        try
        {
            if (FilterLevelTexts.Count == 0 && (!StaffSearchFilters.Active || FilterLevelTexts.DropdownCount == 0))
            {
                return;
            }

            if (__instance is null || __0 is null)
            {
                return;
            }

            tracked = TryOwner(__instance, out owner);
            if (tracked ? !StaffSearchFilters.Active : FilterLevelTexts.Count == 0)
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = tracked
            ? SafeHook.Run(FeatureTable.StaffSearch, new ElementCall(owner, __0), RowBindBody)
            : SafeHook.Run(FeatureTable.StaffSearch, __0, ForeignRowBody);
    }

    private static void RowUnbindPostfix(StreamedDropdownList __instance, VisualElement __0)
    {
        FilterDropdown? owner;
        try
        {
            if (FilterLevelTexts.Count == 0 || __instance is null || __0 is null || !TryOwner(__instance, out owner))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(FeatureTable.StaffSearch, new ElementCall(owner, __0), RowUnbindBody);
    }

    // Postfix on the static callback that hands every direct-bound value to its SIText. It runs
    // for every direct-bound text in the game: with nothing tracked it returns after one integer
    // test, otherwise after one dictionary lookup of the target pointer, with no allocation of
    // its own. Only tracked level texts go further.
    private static void ValuePostfix(IBindableComponent __0, TypedValue __2)
    {
        FilterLevelText? entry;
        try
        {
            if (FilterLevelTexts.Count == 0 || __0 is null || !FilterLevelTexts.TryGet(__0.Pointer, out entry))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(FeatureTable.StaffSearch, new LevelValue(entry, __2), ValueBody);
    }

    // The game has just written its word; the bound value is that word.
    private static void OnValue(LevelValue call)
    {
        TypedValue? value = call.Value;
        FilterLevelTexts.OnValue(call.Entry, value is null || value.IsNull ? null : value.AsString());
    }

    private static bool TryOwner(StreamedDropdownList list, out FilterDropdown owner)
    {
        SIDropdown? parent = list.ParentDropdown;
        if (parent is null)
        {
            owner = null!;
            return false;
        }

        return FilterLevelTexts.TryDropdown(parent.Pointer, out owner);
    }

    // ---- Resolve ----

    // Every type and member the bodies use, checked by name before anything is patched.
    private static string? CheckRequired()
    {
        try
        {
            return NeedClass<SIDropdown>("SI.Bindable.SIDropdown")
                ?? NeedClass<StreamedDropdownList>("SI.Bindable.StreamedDropdownList")
                ?? NeedClass<StreamedListView>("SI.Bindable.StreamedListView")
                ?? NeedClass<DropdownRow>("SI.Bindable.DropdownRow")
                ?? NeedClass<SIText>("SI.Bindable.SIText")
                ?? NeedClass<BindingPath>("SI.Bindable.BindingPath")
                ?? NeedClass<TypedValue>("SI.Core.TypedValue")
                ?? Need(typeof(SIDropdown), AccessTools.PropertyGetter(typeof(SIDropdown), nameof(SIDropdown.SelectionValueBinding)), "SelectionValueBinding")
                ?? Need(typeof(SIDropdown), AccessTools.Property(typeof(SIDropdown), nameof(SIDropdown.m_previewContainer)), "m_previewContainer")
                ?? Need(typeof(StreamedDropdownList), AccessTools.PropertyGetter(typeof(StreamedDropdownList), nameof(StreamedDropdownList.ParentDropdown)), "ParentDropdown")
                ?? Need(typeof(StreamedListView), AccessTools.Property(typeof(StreamedListView), nameof(StreamedListView.m_binding)), "m_binding")
                ?? Need(typeof(SIText), AccessTools.PropertyGetter(typeof(SIText), nameof(SIText.text)), "text")
                ?? Need(typeof(SIText), AccessTools.Method(typeof(SIText), nameof(SIText.SetText), new[] { typeof(string) }), "SetText")
                ?? Need(typeof(SIText), AccessTools.Property(typeof(SIText), nameof(SIText.m_textBinding)), "m_textBinding")
                ?? Need(typeof(BindingPath), AccessTools.Property(typeof(BindingPath), nameof(BindingPath.m_path)), "m_path")
                ?? Need(typeof(TypedValue), AccessTools.Method(typeof(TypedValue), nameof(TypedValue.AsString), Type.EmptyTypes), "AsString")
                ?? Need(typeof(TypedValue), AccessTools.PropertyGetter(typeof(TypedValue), nameof(TypedValue.IsNull)), "IsNull");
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
                harmony.Unpatch(plan.Original, AccessTools.DeclaredMethod(typeof(FilterPatches), plan.PatchName));
            }
            catch (Exception)
            {
                // A patch that stays is still guarded and returns at once while the filters are not active.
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
        internal PatchPlan(string name, Type owner, MethodInfo? original, string patchName)
        {
            Name = name;
            Owner = owner;
            Original = original;
            PatchName = patchName;
        }

        internal string Name { get; }

        internal Type Owner { get; }

        internal MethodInfo? Original { get; }

        internal string PatchName { get; }
    }
}
