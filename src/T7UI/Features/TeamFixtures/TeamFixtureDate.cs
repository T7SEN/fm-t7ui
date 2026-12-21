// SPDX-License-Identifier: GPL-3.0-only
using System.Reflection;
using System.Runtime.InteropServices;

using HarmonyLib;

using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

using SI.Bindable;
using SI.VisualScripting;

using T7UI.Core.TeamFixtures;

using UnityEngine.UIElements;

using AssetGUID = SI.Core.AssetGUID;
using DateFunction = SI.VisualScripting.DataDrivenVisualRunnerConfig<SI.VisualScripting.VisualArgs<SI.Bindable.BindingBag, SI.Bindable.SIText>, SI.VisualScripting.VisualArgs>;
using TranslationID = SI.Translation.TranslationID;

namespace T7UI.Features.TeamFixtures;

/// <summary>
/// The rows' date in the game's own short format (REQ-FIX-02). The game's date box in the top
/// bar formats today's date with a visual function: a translation with one argument, whose
/// binding is the game date. T7UI reads that function once and builds its own copy for each
/// team, with only the argument's binding changed to the team's next fixture date. T7UI only
/// reads the date box, its binding, its function and their arguments. Every write goes into an
/// object T7UI made, and T7UI keeps every such object and source box for the session (the rule
/// MatchTileIconPath follows). Main thread only.
/// </summary>
internal static class TeamFixtureDate
{
    private const string DateBoxName = "DateAndFixture";

    // The date box's parent in the bar. A switch above it, bound to the transfer deadline day
    // option, builds only one of its two children, so the game builds this one only while the
    // switch picks the date box.
    private const string PlaceName = "CurrentDayTutorialAnchor";
    private const string MonthName = "Month";
    private const string SourcePath = "game.CurrentGameDate";
    private const int SearchDepth = 24;
    private const int ArgumentCount = 2;
    private const int DateBoxQuickSearches = 30;
    private const int DateBoxSearchStep = 30;

    private static readonly List<Il2CppObjectBase> Kept = new();
    private static readonly Dictionary<string, BindingMethod<SIText>> Bindings = new(StringComparer.Ordinal);

    // Where VisualArg<TranslationID> keeps its value inside the object; -1 until resolved.
    private static int s_translationOffset = -1;

    // The date box CurrentDateBox found last, the anchor it was found under (by pointer, so no
    // element is kept for it), and the searches that missed since it was lost.
    private static VisualElement? s_dateBox;
    private static IntPtr s_dateBoxPlace;
    private static int s_dateBoxMisses;

    /// <summary>True once the date binding of every slot is built.</summary>
    internal static bool IsReady { get; private set; }

    /// <summary>
    /// Checks every type and member the route uses, by name. Null when all are there, else a
    /// short reason; the install then fails with it.
    /// </summary>
    internal static string? Resolve()
    {
        try
        {
            return NeedClass<SIText>("SI.Bindable.SIText")
                ?? NeedClass<BindingMethod<SIText>>("SI.Bindable.BindingMethod<SIText>")
                ?? NeedClass<BindingPath>("SI.Bindable.BindingPath")
                ?? NeedClass<TranslationArg>("SI.Bindable.TranslationArg")
                ?? NeedClass<TranslationID>("SI.Translation.TranslationID")
                ?? NeedClass<AssetGUID>("SI.Core.AssetGUID")
                ?? NeedClass<DateFunction>("SI.VisualScripting.DataDrivenVisualRunnerConfig<SIText>")
                ?? NeedClass<DataDrivenVisualArgs<VisualArgs<BindingBag, SIText>>>("SI.VisualScripting.DataDrivenVisualArgs<SIText>")
                ?? NeedClass<VariableVisualArgs>("SI.VisualScripting.VariableVisualArgs")
                ?? NeedClass<IVisualArg>("SI.VisualScripting.IVisualArg")
                ?? NeedClass<GenericVisualArg<TranslationID>>("SI.VisualScripting.GenericVisualArg<TranslationID>")
                ?? NeedClass<VisualArg<TranslationID>>("SI.VisualScripting.VisualArg<TranslationID>")
                ?? NeedClass<StructListVisualArg<TranslationArg>>("SI.VisualScripting.StructListVisualArg<TranslationArg>")
                ?? Need(AccessTools.Property(typeof(SIText), nameof(SIText.m_textBinding)), "SIText.m_textBinding")
                ?? Need(AccessTools.Property(typeof(BindingMethod<SIText>), nameof(BindingMethod<SIText>.m_kind)), "BindingMethod<SIText>.m_kind")
                ?? Need(AccessTools.Property(typeof(BindingMethod<SIText>), nameof(BindingMethod<SIText>.m_visualFunction)), "BindingMethod<SIText>.m_visualFunction")
                ?? Need(AccessTools.Constructor(typeof(BindingMethod<SIText>), new[] { typeof(DateFunction) }), "BindingMethod<SIText>(function)")
                ?? Need(AccessTools.Property(typeof(DateFunction), nameof(DateFunction.m_target)), "DataDrivenVisualRunnerConfig.m_target")
                ?? Need(AccessTools.Property(typeof(DateFunction), nameof(DateFunction.m_inputs)), "DataDrivenVisualRunnerConfig.m_inputs")
                ?? Need(AccessTools.Property(typeof(DateFunction), nameof(DateFunction.IsValid)), "DataDrivenVisualRunnerConfig.IsValid")
                ?? Need(AccessTools.Property(typeof(DataDrivenVisualArgs<VisualArgs<BindingBag, SIText>>), nameof(DataDrivenVisualArgs<VisualArgs<BindingBag, SIText>>.m_variable)), "DataDrivenVisualArgs.m_variable")
                ?? Need(AccessTools.Property(typeof(VariableVisualArgs), nameof(VariableVisualArgs.m_arguments)), "VariableVisualArgs.m_arguments")
                ?? Need(AccessTools.Property(typeof(StructListVisualArg<TranslationArg>), nameof(StructListVisualArg<TranslationArg>.m_items)), "StructListVisualArg<TranslationArg>.m_items")
                ?? Need(AccessTools.Property(typeof(TranslationArg), nameof(TranslationArg.Binding)), "TranslationArg.Binding")
                ?? Need(AccessTools.Property(typeof(BindingPath), nameof(BindingPath.m_path)), "BindingPath.m_path")
                ?? Need(AccessTools.Method(typeof(BindingPath), nameof(BindingPath.Create), new[] { typeof(string) }), "BindingPath.Create")
                ?? ResolveTranslationOffset();
        }
        catch (Exception ex)
        {
            return ex.GetType().Name + ": " + ex.Message;
        }
    }

    /// <summary>
    /// Reads the date box under the top bar layer and builds the date binding of every slot.
    /// True when ready. False with a null failure while it cannot find the date box or its
    /// month text; false with a failure when they differ from what the route expects or a
    /// build fails. A failure is final for the session: the caller logs it and switches the
    /// feature off.
    /// </summary>
    internal static bool TryPrepare(VisualElement layer, out string? failure)
    {
        failure = null;
        if (IsReady)
        {
            return true;
        }

        VisualElement? box = TeamFixtureBlock.FindByName(layer, DateBoxName, SearchDepth);
        SIText? month = box is null ? null : TeamFixtureBlock.FindByName(box, MonthName, SearchDepth)?.TryCast<SIText>();
        if (month is null)
        {
            return false;
        }

        try
        {
            failure = Build(month);
        }
        catch (Exception ex)
        {
            failure = ex.GetType().Name + ": " + ex.Message;
        }

        IsReady = failure is null;
        return IsReady;
    }

    /// <summary>
    /// True when the date box's place in the bar is on screen, so a date box missing from it is a
    /// changed bar rather than a day the game shows something else there.
    /// </summary>
    internal static bool HasPlace(VisualElement layer)
    {
        return TeamFixtureBlock.FindByName(layer, PlaceName, SearchDepth) is not null;
    }

    /// <summary>
    /// The game's date box under the bar's anchor (the element that holds the badge's group and
    /// the date box), for the box's look. The one found last is kept while it is in a live panel
    /// under the same anchor, so a reload or a new bar never hands back an old element. After a
    /// loss or under a new anchor it looks on every call for 30 calls, then on one call in
    /// thirty, so a date box the deadline day switch leaves out costs no tree walk every step.
    /// </summary>
    internal static VisualElement? CurrentDateBox(VisualElement anchor)
    {
        VisualElement? box = s_dateBox;
        if (box is not null && box.panel is not null && s_dateBoxPlace == anchor.Pointer)
        {
            return box;
        }

        if (box is not null || s_dateBoxPlace != anchor.Pointer)
        {
            s_dateBoxMisses = 0;
        }

        s_dateBox = null;
        s_dateBoxPlace = anchor.Pointer;
        int misses = s_dateBoxMisses;
        if (misses >= DateBoxQuickSearches && misses % DateBoxSearchStep != 0)
        {
            s_dateBoxMisses++;
            return null;
        }

        box = TeamFixtureBlock.FindByName(anchor, DateBoxName, SearchDepth);
        s_dateBox = box;
        s_dateBoxMisses = box is null ? misses + 1 : 0;
        return box;
    }

    /// <summary>Lets go of the date box CurrentDateBox keeps (REQ-CORE-08).</summary>
    internal static void ForgetDateBox()
    {
        s_dateBox = null;
        s_dateBoxPlace = IntPtr.Zero;
        s_dateBoxMisses = 0;
    }

    /// <summary>The date binding of a fixture date path, or null when it was not built.</summary>
    internal static BindingMethod<SIText>? For(string path)
    {
        return Bindings.TryGetValue(path, out BindingMethod<SIText>? binding) ? binding : null;
    }

    // Reads the date box's function and builds one copy per slot. Null when every slot has its
    // binding, else what differed. Reads go through TryCast and checked lengths rather than fixed
    // indexes, so a changed template fails here instead of building a half-right function.
    private static string? Build(SIText month)
    {
        BindingMethod<SIText> method = month.m_textBinding;
        if (method.m_kind != BindingMethodKind.VisualFunction)
        {
            return "the date box text does not use a visual function";
        }

        DateFunction? function = method.m_visualFunction;
        Il2CppReferenceArray<IVisualArg>? arguments = function?.m_inputs?.m_variable?.m_arguments;
        if (function is null || arguments is null)
        {
            return "the date box function has no arguments";
        }

        if (arguments.Length != ArgumentCount)
        {
            return "the date box function has " + arguments.Length + " arguments, not " + ArgumentCount;
        }

        GenericVisualArg<TranslationID>? translation = null;
        StructListVisualArg<TranslationArg>? list = null;
        int translationIndex = -1;
        for (int i = 0; i < ArgumentCount; i++)
        {
            IVisualArg? argument = arguments[i];
            GenericVisualArg<TranslationID>? asTranslation = argument?.TryCast<GenericVisualArg<TranslationID>>();
            StructListVisualArg<TranslationArg>? asList = asTranslation is null ? argument?.TryCast<StructListVisualArg<TranslationArg>>() : null;
            if (asTranslation is not null && translation is null)
            {
                translation = asTranslation;
                translationIndex = i;
            }
            else if (asList is not null && list is null)
            {
                list = asList;
            }
            else
            {
                return "the date box function's argument " + i + " is not the expected type";
            }
        }

        if (translation is null || list is null)
        {
            return "the date box function lacks its translation or its argument list";
        }

        Il2CppArrayBase<TranslationArg>? items = list.m_items;
        if (items is null || items.Length != 1)
        {
            return "the date box argument list does not hold one item";
        }

        // The array wraps a struct item in a box of its own, so this is T7UI's copy.
        TranslationArg? item = items[0];
        if (item is null || !string.Equals(item.Binding?.m_path, SourcePath, StringComparison.Ordinal))
        {
            return "the date box item does not bind the game date";
        }

        if (s_translationOffset < 0)
        {
            return "the date box translation could not be read";
        }

        TranslationID text = ReadTranslation(translation);

        // The getter boxes the struct once, so this is T7UI's copy too.
        AssetGUID target = function.m_target;
        Kept.Add(item);
        Kept.Add(target);

        IReadOnlyList<TeamSlot> slots = TeamFixturePaths.Slots;
        for (int i = 0; i < slots.Count; i++)
        {
            string path = TeamFixturePaths.For(slots[i], TilePart.Date);
            if (!Bindings.ContainsKey(path))
            {
                Bindings.Add(path, BuildFor(path, target, text, item, translationIndex));
            }
        }

        return null;
    }

    // One function of T7UI's own: the date box's target and translation, and a fresh copy of
    // its item with the binding set to the path. Every write goes into an object made here.
    private static BindingMethod<SIText> BuildFor(string path, AssetGUID target, TranslationID text, TranslationArg source, int translationIndex)
    {
        DateFunction function = new();
        function.m_target = target;

        GenericVisualArg<TranslationID> translation = new();
        translation.m_value = text;

        TranslationArg item = CopyOf(source);
        BindingPath binding = BindingPath.Create(path);
        item.Binding = binding;
        Il2CppReferenceArray<TranslationArg> items = new(1);
        items[0] = item;
        StructListVisualArg<TranslationArg> list = new();
        list.m_items = items;

        VariableVisualArgs variable = function.m_inputs?.m_variable
            ?? throw new InvalidOperationException("a new date function has no inputs");
        Il2CppReferenceArray<IVisualArg> arguments = new(ArgumentCount);
        arguments[translationIndex] = translation.Cast<IVisualArg>();
        arguments[1 - translationIndex] = list.Cast<IVisualArg>();
        variable.m_arguments = arguments;

        // The game's own constructor reads IsValid before it sets the kind, so a function the game
        // would not run fails the route here instead of showing an empty date.
        BindingMethod<SIText> method = new(function);
        if (!function.IsValid || method.m_kind != BindingMethodKind.VisualFunction)
        {
            throw new InvalidOperationException("the game does not take T7UI's date function as valid");
        }

        Kept.Add(function);
        Kept.Add(translation);
        Kept.Add(item);
        Kept.Add(binding);
        Kept.Add(items);
        Kept.Add(list);
        Kept.Add(arguments);
        Kept.Add(variable);
        Kept.Add(method);
        return method;
    }

    // A new box with the same bytes as the item box.
    private static TranslationArg CopyOf(TranslationArg source)
    {
        IntPtr boxed = IL2CPP.il2cpp_value_box(Il2CppClassPointerStore<TranslationArg>.NativeClassPtr, IL2CPP.il2cpp_object_unbox(source.Pointer));
        return boxed == IntPtr.Zero
            ? throw new InvalidOperationException("the date item could not be copied")
            : new TranslationArg(boxed);
    }

    // The generated getter of VisualArg<T>.m_value boxes a value type twice in the bundled
    // Il2CppInterop (D-038). In the interop TranslationID is a plain struct that holds only the
    // game id (the game looks the text up from it), so T7UI reads it straight from the field's
    // offset. The setter writes such a struct as it is.
    private static TranslationID ReadTranslation(GenericVisualArg<TranslationID> argument)
    {
        return Marshal.PtrToStructure<TranslationID>(argument.Pointer + s_translationOffset);
    }

    private static string? ResolveTranslationOffset()
    {
        if (s_translationOffset >= 0)
        {
            return null;
        }

        IntPtr field = IL2CPP.GetIl2CppField(Il2CppClassPointerStore<VisualArg<TranslationID>>.NativeClassPtr, "m_value");
        if (field == IntPtr.Zero)
        {
            return "SI.VisualScripting.VisualArg<TranslationID>.m_value field not found";
        }

        // T7UI reads and writes the struct as the interop lays it out, so its size must match the game's.
        uint align = 0;
        int size = IL2CPP.il2cpp_class_value_size(Il2CppClassPointerStore<TranslationID>.NativeClassPtr, ref align);
        if (size != Marshal.SizeOf<TranslationID>())
        {
            return "SI.Translation.TranslationID is " + size + " bytes in the game, not " + Marshal.SizeOf<TranslationID>();
        }

        s_translationOffset = checked((int)IL2CPP.il2cpp_field_get_offset(field));
        return null;
    }

    private static string? NeedClass<T>(string name)
    {
        return Il2CppClassPointerStore<T>.NativeClassPtr == IntPtr.Zero ? name + " not found" : null;
    }

    private static string? Need(MemberInfo? member, string name)
    {
        return member is null ? name + " not found" : null;
    }
}
