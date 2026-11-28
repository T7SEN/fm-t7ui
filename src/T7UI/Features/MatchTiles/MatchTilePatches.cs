// SPDX-License-Identifier: GPL-3.0-only
using System.Reflection;

using HarmonyLib;

using Il2CppInterop.Runtime;

using SI.Bindable;
using SI.Core;

using T7UI.Features.StaffCells;
using T7UI.Guard;

using UnityEngine.UIElements;

namespace T7UI.Features.MatchTiles;

/// <summary>
/// The match tiles' own game patches and their guarded bodies (REQ-CORE-03, REQ-CORE-05), apart
/// from the staff and squad engines', so a match tile failure never counts against another
/// feature (D-043). Every anchor is resolved by name before anything is patched. A tile's text
/// and its values run in SafeHook.Run for match-tiles, so repeated failures switch it off;
/// following lists that leave the screen runs as a tool whose stop switches match-tiles off too
/// (MatchTileTools). Every body returns normally on failure and never rethrows; the prefix
/// returns void, so the game method always runs. Each body returns after one cheap test for
/// everything that is not a squad bar list or a T7UI text (REQ-PERF-01).
/// </summary>
internal static class MatchTilePatches
{
    private const string NativeMethodPrefix = "NativeMethodInfoPtr_";
    private const string AttachTool = "match-tiles-attach";
    private const string DetachTool = "match-tiles-detach";

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action<MatchTileValueCall> ValueBody = MatchTileGuard.OnValue;
    private static readonly Action<IntPtr> BindBody = MatchTileGuard.OnBind;
    private static readonly Action<MatchTileRowCall> RowBody = MatchTileLists.OnRow;
    private static readonly Action AttachBody = static () => MatchTileLists.OnAttached(s_attaching!);
    private static readonly Action DetachBody = static () => MatchTileLists.OnDetached(s_detaching);

    // What the tool bodies work on; the tools take no state. Main thread only.
    private static StreamedObjectList? s_attaching;
    private static IntPtr s_detaching;

    // Calls of the value callback postfix since the frame timer last read them.
    private static int s_valueCalls;

    /// <summary>The patched methods, for the install line.</summary>
    internal static string PatchedList { get; private set; } = string.Empty;

    /// <summary>True once the game's detach event reached a followed list: lists then need no on-screen check.</summary>
    internal static bool DetachSeen { get; private set; }

    /// <summary>The value callback calls counted since the last read, then starts again from 0 (Dev.FrameTimer).</summary>
    internal static int TakeValueCalls()
    {
        int calls = s_valueCalls;
        s_valueCalls = 0;
        return calls;
    }

    /// <summary>
    /// Resolves and patches. Returns null when every required anchor is in place, else the
    /// reason; on a failure nothing stays patched. The list's element-ready hook is optional:
    /// without it, tiles get their text when the list binds them.
    /// </summary>
    internal static string? Install(Harmony harmony)
    {
        string? reason = CheckRequired();
        if (reason is not null)
        {
            return reason;
        }

        // The same game callback the staff and squad engines patch, resolved the same way; this
        // postfix only looks at T7UI's match tile texts.
        MethodInfo? valueLambda = StaffCellPatches.FindValueLambda(out reason);
        if (valueLambda is null)
        {
            return reason;
        }

        Type list = typeof(StreamedObjectList);
        Type view = typeof(StreamedListView);
        Type[] row = { typeof(VisualElement), typeof(int) };
        PatchPlan[] plans =
        {
            new("SIText.BindToData prefix", typeof(SIText), AccessTools.DeclaredMethod(typeof(SIText), nameof(SIText.BindToData), Type.EmptyTypes), nameof(BindPrefix), prefix: true, optional: false),
            new("SIText value callback postfix", valueLambda.DeclaringType!, valueLambda, nameof(ValuePostfix), prefix: false, optional: false),
            new("StreamedObjectList.OnBindItem postfix", list, AccessTools.DeclaredMethod(list, nameof(StreamedObjectList.OnBindItem), row), nameof(RowPostfix), prefix: false, optional: false),
            new("StreamedObjectList.OnRebindItem postfix", list, AccessTools.DeclaredMethod(list, nameof(StreamedObjectList.OnRebindItem), row), nameof(RowPostfix), prefix: false, optional: false),
            new("StreamedListView.OnAttachToPanel postfix", view, AccessTools.DeclaredMethod(view, nameof(StreamedListView.OnAttachToPanel), new[] { typeof(AttachToPanelEvent) }), nameof(AttachPostfix), prefix: false, optional: false),
            new("StreamedListView.OnDetachFromPanel postfix", view, AccessTools.DeclaredMethod(view, nameof(StreamedListView.OnDetachFromPanel), new[] { typeof(DetachFromPanelEvent) }), nameof(DetachPostfix), prefix: false, optional: false),
            new("StreamedObjectList.OnElementReady postfix", list, AccessTools.DeclaredMethod(list, nameof(StreamedObjectList.OnElementReady), new[] { typeof(VisualElement) }), nameof(ElementReadyPostfix), prefix: false, optional: true),
        };

        foreach (PatchPlan plan in plans)
        {
            if (plan.Optional)
            {
                continue;
            }

            if (plan.Original is null)
            {
                return plan.Name + ": method not found";
            }

            // Harmony can only detour interop methods that call a native method.
            if (!HasNativeMethod(plan.Owner, plan.Original.Name))
            {
                return plan.Name + ": method has no native method";
            }
        }

        List<PatchPlan> done = new();
        List<string> names = new();
        foreach (PatchPlan plan in plans)
        {
            if (plan.Optional && (plan.Original is null || !HasNativeMethod(plan.Owner, plan.Original.Name)))
            {
                names.Add(plan.Name + " skipped (not found)");
                continue;
            }

            try
            {
                HarmonyMethod patch = new(AccessTools.DeclaredMethod(typeof(MatchTilePatches), plan.PatchName));
                _ = plan.Prefix ? harmony.Patch(plan.Original, prefix: patch) : harmony.Patch(plan.Original, postfix: patch);
                done.Add(plan);
                names.Add(plan.Name);
            }
            catch (Exception ex)
            {
                if (plan.Optional)
                {
                    names.Add(plan.Name + " skipped (" + ex.GetType().Name + ")");
                    continue;
                }

                Unpatch(harmony, done);
                return plan.Name + " could not be patched: " + ex.GetType().Name + ": " + ex.Message;
            }
        }

        PatchedList = string.Join("; ", names);
        return null;
    }

    // ---- Harmony bodies. Parameter names follow Harmony's rules (__instance, __N). ----

    // Prefix: returns void, so the game's BindToData always runs. Every text in the game binds
    // through here: with no T7UI match tile text it returns after one integer test, otherwise
    // after one lookup of the pointer. A T7UI text goes back to the game's icon before its new
    // player's value arrives.
    private static void BindPrefix(SIText __instance)
    {
        IntPtr pointer;
        try
        {
            if (!MatchTileEngine.IsReady || MatchTileEngine.Book.Count == 0 || __instance is null)
            {
                return;
            }

            pointer = __instance.Pointer;
            if (!MatchTileEngine.Book.TryGet(pointer, out _))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(FeatureTable.MatchTiles, pointer, BindBody);
    }

    // Postfix on the static callback that hands every direct-bound value to its SIText. It runs
    // for every direct-bound text in the game: one counter increment for the frame timer, one
    // integer test, one lookup of the target pointer, no allocation of its own; only T7UI texts
    // go further.
    private static void ValuePostfix(IBindableComponent __0, TypedValue __2)
    {
        s_valueCalls++;
        IntPtr pointer;
        try
        {
            if (!MatchTileEngine.IsReady || MatchTileEngine.Book.Count == 0 || __0 is null)
            {
                return;
            }

            pointer = __0.Pointer;
            if (!MatchTileEngine.Book.TryGet(pointer, out _))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(FeatureTable.MatchTiles, new MatchTileValueCall(pointer, __2), ValueBody);
    }

    // Postfix on OnBindItem and OnRebindItem: a list bound a row. Every object list in the game
    // binds through here; a list known not to be a squad bar list returns after one lookup.
    private static void RowPostfix(StreamedObjectList __instance, VisualElement __0)
    {
        OnRow(__instance, __0);
    }

    // Postfix on OnElementReady: the list made a row from its template, usually before binding it,
    // so the game's own bind then reaches the text T7UI adds.
    private static void ElementReadyPostfix(StreamedObjectList __instance, VisualElement __0)
    {
        OnRow(__instance, __0);
    }

    // A list came onto the screen. Lists T7UI does not follow and does not know are checked once;
    // the walk itself waits for the frame step.
    private static void AttachPostfix(StreamedListView __instance)
    {
        StreamedObjectList? list;
        try
        {
            if (!MatchTileEngine.IsApplied || __instance is null)
            {
                return;
            }

            IntPtr pointer = __instance.Pointer;
            if (MatchTileLists.IsKnownOther(pointer))
            {
                return;
            }

            list = __instance.TryCast<StreamedObjectList>();
            if (list is null)
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        s_attaching = list;
        try
        {
            _ = MatchTileTools.Run(AttachTool, AttachBody);
        }
        finally
        {
            s_attaching = null;
        }
    }

    // A list left the screen. Letting go of it is bookkeeping, so it runs as a tool whatever the
    // feature's state; texts come out at the next frame step, outside the game's event.
    private static void DetachPostfix(StreamedListView __instance)
    {
        IntPtr pointer;
        try
        {
            if (!MatchTileEngine.IsReady || __instance is null)
            {
                return;
            }

            pointer = __instance.Pointer;
            bool tracked = MatchTileLists.IsTracked(pointer);
            if (!tracked && !MatchTileLists.IsKnown(pointer))
            {
                return;
            }

            if (tracked)
            {
                DetachSeen = true;
            }
        }
        catch (Exception)
        {
            return;
        }

        s_detaching = pointer;
        _ = MatchTileTools.Run(DetachTool, DetachBody);
        s_detaching = IntPtr.Zero;
    }

    private static void OnRow(StreamedObjectList list, VisualElement row)
    {
        try
        {
            if (!MatchTileEngine.IsApplied || list is null || row is null || MatchTileLists.IsKnownOther(list.Pointer))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        _ = SafeHook.Run(FeatureTable.MatchTiles, new MatchTileRowCall(list, row), RowBody);
    }

    // ---- Resolve ----

    // Every type and member the bodies, walks and removals use, checked by name before anything is patched.
    private static string? CheckRequired()
    {
        try
        {
            return NeedClass<SIText>("SI.Bindable.SIText")
                ?? NeedClass<SIImage>("SI.Bindable.SIImage")
                ?? NeedClass<SIStyleSetter>("SI.Bindable.SIStyleSetter")
                ?? NeedClass<BindableSwitchElement>("SI.Bindable.BindableSwitchElement")
                ?? NeedClass<SITemporaryClassOnChange>("SI.Bindable.SITemporaryClassOnChange")
                ?? NeedClass<BindingRoot>("SI.Bindable.BindingRoot")
                ?? NeedClass<StreamedObjectList>("SI.Bindable.StreamedObjectList")
                ?? NeedClass<StreamedListView>("SI.Bindable.StreamedListView")
                ?? NeedClass<NumericTypedValue>("SI.Core.NumericTypedValue")
                ?? Need(typeof(SIText), AccessTools.PropertySetter(typeof(SIText), nameof(SIText.TextBinding)), "TextBinding")
                ?? Need(typeof(SIText), AccessTools.Property(typeof(SIText), nameof(SIText.m_bindingHandler)), "m_bindingHandler")
                ?? Need(typeof(SIText), AccessTools.Method(typeof(SIText), nameof(SIText.UnbindFromData), Type.EmptyTypes), "UnbindFromData")
                ?? Need(typeof(SIText), AccessTools.Method(typeof(SIText), nameof(SIText.SetText), new[] { typeof(string) }), "SetText")
                ?? Need(typeof(SIText), AccessTools.Constructor(typeof(SIText), Type.EmptyTypes), "SIText()")
                ?? Need(typeof(SIImage), AccessTools.Property(typeof(SIImage), nameof(SIImage.m_bindingHandler)), "m_bindingHandler")
                ?? Need(typeof(IBindingHandler), AccessTools.Property(typeof(IBindingHandler), nameof(IBindingHandler.IsBound)), "IsBound")
                ?? Need(typeof(StreamedListView), AccessTools.Property(typeof(StreamedListView), nameof(StreamedListView.m_binding)), "m_binding")
                ?? Need(typeof(StreamedListView), AccessTools.PropertyGetter(typeof(StreamedListView), nameof(StreamedListView.SourceData)), "SourceData")
                ?? Need(typeof(BindingPath), AccessTools.PropertyGetter(typeof(BindingPath), nameof(BindingPath.Path)), "Path");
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
                harmony.Unpatch(plan.Original, AccessTools.DeclaredMethod(typeof(MatchTilePatches), plan.PatchName));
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
        internal PatchPlan(string name, Type owner, MethodInfo? original, string patchName, bool prefix, bool optional)
        {
            Name = name;
            Owner = owner;
            Original = original;
            PatchName = patchName;
            Prefix = prefix;
            Optional = optional;
        }

        internal string Name { get; }

        internal Type Owner { get; }

        internal MethodInfo? Original { get; }

        internal string PatchName { get; }

        internal bool Prefix { get; }

        internal bool Optional { get; }
    }
}
