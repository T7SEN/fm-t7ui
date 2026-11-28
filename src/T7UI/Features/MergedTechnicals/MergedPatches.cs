// SPDX-License-Identifier: GPL-3.0-only
using System.Reflection;

using HarmonyLib;

using Il2CppInterop.Runtime;

using SI.Bindable;
using SI.UI;

using T7UI.Guard;

using UnityEngine.UIElements;

using Il2CppArrayList = Il2CppSystem.Collections.ArrayList;
using Il2CppCollection = Il2CppSystem.Collections.ICollection;
using Il2CppList = Il2CppSystem.Collections.IList;

namespace T7UI.Features.MergedTechnicals;

/// <summary>
/// The merged-technicals feature's own game patches and their guarded bodies (REQ-CORE-03,
/// REQ-CORE-05). Every anchor is resolved by name before anything is patched. The bodies only
/// note what the game did (a list given items, a list on or off a panel); every change to a list
/// or the tree waits for the frame step. The SetList and attach bodies run in SafeHook.Run for
/// the feature, so the forced-error test and repeated failures switch it off; the detach body
/// does one pointer lookup and cannot fail. Every body returns normally and never rethrows, and
/// returns after one or two cheap tests for lists that are not attribute lists (REQ-PERF-01).
/// </summary>
internal static class MergedPatches
{
    private const string NativeMethodPrefix = "NativeMethodInfoPtr_";

    /// <summary>The patched methods, for the install line.</summary>
    internal const string PatchedList = "StreamedObjectList.SetList, StreamedListView.OnAttachToPanel and OnDetachFromPanel postfixes";

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action<ListCall> BoundBody = static call => MergedPairs.OnGameBound(call.List, call.Items);
    private static readonly Action<StreamedListView> AttachBody = MergedPairs.OnAttached;

    // SetList calls the game made on any object list since the frame timer last read them.
    private static int s_listBinds;

    /// <summary>The SetList calls counted since the last read, then starts again from 0 (Dev.FrameTimer).</summary>
    internal static int TakeListBinds()
    {
        int binds = s_listBinds;
        s_listBinds = 0;
        return binds;
    }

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

        Type objectList = typeof(StreamedObjectList);
        Type listView = typeof(StreamedListView);
        PatchPlan[] plans =
        {
            new("SI.Bindable.StreamedObjectList.SetList", objectList, AccessTools.DeclaredMethod(objectList, nameof(StreamedObjectList.SetList), new[] { typeof(Il2CppList) }), nameof(SetListPostfix)),
            new("SI.Bindable.StreamedListView.OnAttachToPanel", listView, AccessTools.DeclaredMethod(listView, nameof(StreamedListView.OnAttachToPanel), new[] { typeof(AttachToPanelEvent) }), nameof(AttachPostfix)),
            new("SI.Bindable.StreamedListView.OnDetachFromPanel", listView, AccessTools.DeclaredMethod(listView, nameof(StreamedListView.OnDetachFromPanel), new[] { typeof(DetachFromPanelEvent) }), nameof(DetachPostfix)),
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
                HarmonyMethod patch = new(AccessTools.DeclaredMethod(typeof(MergedPatches), plan.PatchName));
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

    // Postfix: every SetList on an object list in the game. T7UI's own calls, and while the
    // feature is not applied every list but a pair's, return after one or two tests; a list read
    // once and found to be no attribute list returns after one lookup.
    private static void SetListPostfix(StreamedObjectList __instance, Il2CppList __0)
    {
        s_listBinds++;
        try
        {
            if (!MergedEngine.IsReady || MergedLists.OwnCall || __instance is null)
            {
                return;
            }

            IntPtr pointer = __instance.Pointer;
            if (!MergedPairs.IsTracked(pointer)
                && (!MergedEngine.Applied || MergedPairs.IsIgnored(pointer) || MergedPairs.IsKnownOther(pointer)))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(FeatureTable.MergedTechnicals, new ListCall(__instance, __0), BoundBody);
    }

    // Postfix: a list came onto a panel. A pair's list needs nothing (the frame step checks its
    // panel); a returning attribute list is queued, so a list the game shows again without new
    // items is merged again.
    private static void AttachPostfix(StreamedListView __instance)
    {
        try
        {
            if (!MergedEngine.IsReady || !MergedEngine.Applied || __instance is null)
            {
                return;
            }

            IntPtr pointer = __instance.Pointer;
            if (MergedPairs.IsTracked(pointer) || MergedPairs.IsIgnored(pointer) || MergedPairs.IsKnownOther(pointer))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(FeatureTable.MergedTechnicals, __instance, AttachBody);
    }

    // Postfix: a list left a panel. Bookkeeping whatever the feature's state, so a pair is always
    // let go: one pointer lookup, no allocation; the frame step does the rest.
    private static void DetachPostfix(StreamedListView __instance)
    {
        try
        {
            if (!MergedEngine.IsReady || __instance is null)
            {
                return;
            }

            MergedPairs.OnDetached(__instance.Pointer);
        }
        catch (Exception)
        {
            // Bookkeeping only; the frame step's panel check lets the pair go anyway.
        }
    }

    // ---- Resolve ----

    // Every type and member the bodies, the frame step and the removal use, checked by name
    // before anything is patched. The game's language fields are not required: without them
    // the names are ordered by the invariant culture's linguistic comparison, with one log line.
    private static string? CheckRequired()
    {
        try
        {
            return NeedClass<StreamedObjectList>("SI.Bindable.StreamedObjectList")
                ?? NeedClass<StreamedListView>("SI.Bindable.StreamedListView")
                ?? NeedClass<VirtualisedList>("SI.UI.VirtualisedList")
                ?? NeedClass<VirtualisedList.VirtualisedElement>("SI.UI.VirtualisedList.VirtualisedElement")
                ?? NeedClass<SIText>("SI.Bindable.SIText")
                ?? NeedClass<BindingMethod<SIText>>("SI.Bindable.BindingMethod<SIText>")
                ?? NeedClass<BindingMethod<StreamedListView>>("SI.Bindable.BindingMethod<StreamedListView>")
                ?? NeedClass<DirectBinding>("SI.Bindable.DirectBinding")
                ?? NeedClass<BindingPath>("SI.Bindable.BindingPath")
                ?? NeedClass<Il2CppArrayList>("Il2CppSystem.Collections.ArrayList")
                ?? NeedClass<Il2CppList>("Il2CppSystem.Collections.IList")
                ?? NeedClass<Il2CppCollection>("Il2CppSystem.Collections.ICollection")
                ?? Need(typeof(StreamedListView), AccessTools.Property(typeof(StreamedListView), nameof(StreamedListView.m_binding)), "m_binding")
                ?? Need(typeof(StreamedListView), AccessTools.PropertyGetter(typeof(StreamedListView), nameof(StreamedListView.SourceData)), "SourceData")
                ?? Need(typeof(StreamedListView), AccessTools.PropertyGetter(typeof(StreamedListView), nameof(StreamedListView.ListElement)), "ListElement")
                ?? Need(typeof(StreamedListView), AccessTools.PropertyGetter(typeof(StreamedListView), nameof(StreamedListView.ItemCount)), "ItemCount")
                ?? Need(typeof(VirtualisedList), AccessTools.PropertyGetter(typeof(VirtualisedList), nameof(VirtualisedList.ActiveElements)), "ActiveElements")
                ?? Need(typeof(VirtualisedList.VirtualisedElement), AccessTools.PropertyGetter(typeof(VirtualisedList.VirtualisedElement), nameof(VirtualisedList.VirtualisedElement.Index)), "Index")
                ?? Need(typeof(VirtualisedList.VirtualisedElement), AccessTools.PropertyGetter(typeof(VirtualisedList.VirtualisedElement), nameof(VirtualisedList.VirtualisedElement.Content)), "Content")
                ?? Need(typeof(SIText), AccessTools.Property(typeof(SIText), nameof(SIText.m_textBinding)), "m_textBinding")
                ?? Need(typeof(BindingMethod<SIText>), AccessTools.Property(typeof(BindingMethod<SIText>), nameof(BindingMethod<SIText>.m_kind)), "m_kind")
                ?? Need(typeof(BindingMethod<SIText>), AccessTools.Property(typeof(BindingMethod<SIText>), nameof(BindingMethod<SIText>.m_direct)), "m_direct")
                ?? Need(typeof(BindingMethod<StreamedListView>), AccessTools.PropertyGetter(typeof(BindingMethod<StreamedListView>), nameof(BindingMethod<StreamedListView>.Kind)), "Kind")
                ?? Need(typeof(BindingMethod<StreamedListView>), AccessTools.PropertyGetter(typeof(BindingMethod<StreamedListView>), nameof(BindingMethod<StreamedListView>.Direct)), "Direct")
                ?? Need(typeof(DirectBinding), AccessTools.Property(typeof(DirectBinding), nameof(DirectBinding.Path)), "Path")
                ?? Need(typeof(BindingPath), AccessTools.Property(typeof(BindingPath), nameof(BindingPath.Path)), "Path")
                ?? Need(typeof(BindingPath), AccessTools.Property(typeof(BindingPath), nameof(BindingPath.m_path)), "m_path")
                ?? Need(typeof(Il2CppArrayList), AccessTools.Constructor(typeof(Il2CppArrayList), new[] { typeof(int) }), "ArrayList(int)")
                ?? Need(typeof(Il2CppArrayList), AccessTools.Method(typeof(Il2CppArrayList), nameof(Il2CppArrayList.Add), new[] { typeof(Il2CppSystem.Object) }), "Add")
                ?? Need(typeof(Il2CppCollection), AccessTools.PropertyGetter(typeof(Il2CppCollection), nameof(Il2CppCollection.Count)), "Count")
                ?? Need(typeof(Il2CppList), AccessTools.Method(typeof(Il2CppList), "get_Item", new[] { typeof(int) }), "get_Item");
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
                harmony.Unpatch(plan.Original, AccessTools.DeclaredMethod(typeof(MergedPatches), plan.PatchName));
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
