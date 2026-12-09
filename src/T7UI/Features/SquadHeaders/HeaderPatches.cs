// SPDX-License-Identifier: GPL-3.0-only
using System.Reflection;

using HarmonyLib;

using Il2CppInterop.Runtime;

using SI.Bindable;
using SI.Translation;

using T7UI.Guard;

using UnityEngine.AddressableAssets;
using UnityEngine.UIElements;

namespace T7UI.Features.SquadHeaders;

/// <summary>
/// The full headers' game patches and their guarded bodies (REQ-SQUAD-05, REQ-CORE-03,
/// REQ-CORE-05). Every anchor is resolved by name before anything is patched; every body runs in
/// SafeHook.Run for squad-condition, returns normally on failure and never rethrows; all patches
/// are postfixes, so the game method always runs first and in full. Headers bind only when a
/// table builds or rebuilds its columns, never while scrolling, and each body returns after one
/// cheap test for every header and table T7UI does not track (REQ-PERF-01). Patches of their own,
/// apart from the cell engines' (recon 2026-11-27).
/// </summary>
internal static class HeaderPatches
{
    private const string NativeMethodPrefix = "NativeMethodInfoPtr_";

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action<HeaderCall> BindBody = static call => HeaderBook.OnBound(call.Table, call.Header);
    private static readonly Action<HeaderTextCall> TextBody = static call => HeaderBook.OnGameText(call.Entry, call.Text);
    private static readonly Action<StreamedTable> AttachBody = HeaderBook.OnAttached;
    private static readonly Action<IntPtr> DetachBody = HeaderBook.OnDetached;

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

        Type table = typeof(StreamedTable);
        Type header = typeof(StreamedTable.Header);
        PatchPlan[] plans =
        {
            new("SI.Bindable.StreamedTable.BindHeader", table, AccessTools.DeclaredMethod(table, nameof(StreamedTable.BindHeader), new[] { header }), nameof(BindHeaderPostfix)),
            new("SI.Bindable.StreamedTable.Header.SetText", header, AccessTools.DeclaredMethod(header, nameof(StreamedTable.Header.SetText), new[] { typeof(string) }), nameof(SetTextPostfix)),
            new("SI.Bindable.StreamedTable.OnAttachToPanel", table, AccessTools.DeclaredMethod(table, nameof(StreamedTable.OnAttachToPanel), new[] { typeof(AttachToPanelEvent) }), nameof(AttachPostfix)),
            new("SI.Bindable.StreamedTable.OnDetachFromPanel", table, AccessTools.DeclaredMethod(table, nameof(StreamedTable.OnDetachFromPanel), new[] { typeof(DetachFromPanelEvent) }), nameof(DetachPostfix)),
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
                HarmonyMethod patch = new(AccessTools.DeclaredMethod(typeof(HeaderPatches), plan.PatchName));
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

    // Every table header in the game binds through here, only while full headers are active; a
    // header of a table known to be neither squad nor tactics returns after one set lookup.
    private static void BindHeaderPostfix(StreamedTable __instance, StreamedTable.Header __0)
    {
        try
        {
            if (!FullHeaders.Active || __instance is null || __0 is null || HeaderBook.IsOther(__instance.Pointer))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(FeatureTable.SquadCondition, new HeaderCall(__instance, __0), BindBody);
    }

    // The game set a header's text. Only a tracked header goes further, and never T7UI's own write.
    private static void SetTextPostfix(StreamedTable.Header __instance, string? __0)
    {
        HeaderEntry? entry;
        try
        {
            if (!FullHeaders.Active || HeaderBook.Writing || HeaderBook.HeaderCount == 0 || __instance is null
                || !HeaderBook.TryGet(__instance.Pointer, out entry))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(FeatureTable.SquadCondition, new HeaderTextCall(entry, __0), TextBody);
    }

    // A table not known yet came onto the screen; a squad or tactics table is walked at the next
    // frame step.
    private static void AttachPostfix(StreamedTable __instance)
    {
        try
        {
            if (!FullHeaders.Active || __instance is null || HeaderBook.Knows(__instance.Pointer))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(FeatureTable.SquadCondition, __instance, AttachBody);
    }

    private static void DetachPostfix(StreamedTable __instance)
    {
        IntPtr pointer;
        try
        {
            if (!FullHeaders.Active || !HeaderBook.AnyTable || __instance is null)
            {
                return;
            }

            pointer = __instance.Pointer;
            if (!HeaderBook.Knows(pointer))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(FeatureTable.SquadCondition, pointer, DetachBody);
    }

    // ---- Resolve ----

    // Every type and member the bodies, walks and restores use, checked by name before anything is patched.
    private static string? CheckRequired()
    {
        try
        {
            Type header = typeof(StreamedTable.Header);
            Type row = typeof(TableTemplate.RowData);
            return NeedClass<StreamedTable>("SI.Bindable.StreamedTable")
                ?? NeedClass<StreamedTable.Header>("SI.Bindable.StreamedTable.Header")
                ?? NeedClass<StreamedTable.Column>("SI.Bindable.StreamedTable.Column")
                ?? NeedClass<TableTemplate.RowData>("SI.Bindable.TableTemplate.RowData")
                ?? NeedClass<SIText>("SI.Bindable.SIText")
                ?? NeedClass<BindingMethod<StreamedListView>>("SI.Bindable.BindingMethod<StreamedListView>")
                ?? NeedClass<DirectBinding>("SI.Bindable.DirectBinding")
                ?? NeedClass<BindingPath>("SI.Bindable.BindingPath")
                ?? NeedClass<TranslationID>("SI.Translation.TranslationID")
                ?? Need(header, AccessTools.PropertyGetter(header, nameof(StreamedTable.Header.ColumnID)), "ColumnID")
                ?? Need(header, AccessTools.PropertyGetter(header, nameof(StreamedTable.Header.TextLabel)), "TextLabel")
                ?? Need(header, AccessTools.Property(header, nameof(StreamedTable.Header.m_pendingText)), "m_pendingText")
                ?? Need(typeof(SIText), AccessTools.PropertyGetter(typeof(SIText), nameof(SIText.text)), "text")
                ?? Need(typeof(StreamedTable), AccessTools.Method(typeof(StreamedTable), nameof(StreamedTable.EntryForColumn), new[] { typeof(string) }), "EntryForColumn")
                ?? Need(typeof(StreamedTable), AccessTools.Property(typeof(StreamedTable), nameof(StreamedTable.m_columns)), "m_columns")
                ?? Need(typeof(StreamedTable.Column), AccessTools.PropertyGetter(typeof(StreamedTable.Column), nameof(StreamedTable.Column.Header)), "Header")
                ?? Need(row, AccessTools.Property(row, nameof(TableTemplate.RowData._Uxml_k__BackingField)), "_Uxml_k__BackingField")
                ?? Need(row, AccessTools.Property(row, nameof(TableTemplate.RowData.m_uxmlRef)), "m_uxmlRef")
                ?? Need(typeof(AssetReference), AccessTools.PropertyGetter(typeof(AssetReference), nameof(AssetReference.Asset)), "Asset")
                ?? Need(typeof(StreamedListView), AccessTools.Property(typeof(StreamedListView), nameof(StreamedListView.m_binding)), "m_binding")
                ?? Need(typeof(BindingMethod<StreamedListView>), AccessTools.PropertyGetter(typeof(BindingMethod<StreamedListView>), nameof(BindingMethod<StreamedListView>.Direct)), "Direct")
                ?? Need(typeof(DirectBinding), AccessTools.Property(typeof(DirectBinding), nameof(DirectBinding.Path)), "Path")
                ?? Need(typeof(BindingPath), AccessTools.PropertyGetter(typeof(BindingPath), nameof(BindingPath.Path)), "Path")
                ?? Need(typeof(TranslationID), AccessTools.Field(typeof(TranslationID), nameof(TranslationID.GameID)), "GameID")
                ?? Need(typeof(TranslationID), AccessTools.Method(typeof(TranslationID), nameof(TranslationID.GetTranslatedString), Type.EmptyTypes), "GetTranslatedString()");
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
                harmony.Unpatch(plan.Original, AccessTools.DeclaredMethod(typeof(HeaderPatches), plan.PatchName));
            }
            catch (Exception)
            {
                // A patch that stays is still guarded and returns at once while full headers are not active.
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
