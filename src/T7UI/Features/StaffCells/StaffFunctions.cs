// SPDX-License-Identifier: GPL-3.0-only
using System.Reflection;

using HarmonyLib;

using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

using SI.Bindable;
using SI.Core;
using SI.VisualScripting;

using T7UI.Core;

using UnityEngine.AddressableAssets;

using TextFunction = SI.VisualScripting.DataDrivenVisualRunnerConfig<SI.VisualScripting.VisualArgs<SI.Bindable.BindingBag, SI.Bindable.SIText>, SI.VisualScripting.VisualArgs>;

namespace T7UI.Features.StaffCells;

/// <summary>
/// Reads a text binding's visual function: its target asset GUID and, when asked, the data
/// collection and binding path among its arguments. These anchors are optional: without them the
/// data-table and scout places are skipped and the rest of both features runs (REQ-CORE-05).
/// </summary>
internal static class StaffFunctions
{
    // Where VisualArg<BindingPath> keeps its value inside the object; -1 until resolved.
    private static int s_pathOffset = -1;

    // Set after the first argument read that failed: later reads skip the arguments.
    private static bool s_argumentsBroken;

    /// <summary>True once <see cref="Resolve"/> found every member the reads use.</summary>
    internal static bool Available { get; private set; }

    /// <summary>Checks every type and member by name. Returns null when all are there, else a short reason.</summary>
    internal static string? Resolve()
    {
        try
        {
            string? reason = NeedClass<TextFunction>("SI.VisualScripting.DataDrivenVisualRunnerConfig<SIText>")
                ?? NeedClass<VariableVisualArgs>("SI.VisualScripting.VariableVisualArgs")
                ?? NeedClass<AssetReferenceVisualArg>("SI.VisualScripting.AssetReferenceVisualArg")
                ?? NeedClass<GenericVisualArg<BindingPath>>("SI.VisualScripting.GenericVisualArg<BindingPath>")
                ?? NeedClass<VisualArg<BindingPath>>("SI.VisualScripting.VisualArg<BindingPath>")
                ?? NeedClass<BindingPath>("SI.Bindable.BindingPath")
                ?? NeedClass<AssetReference>("UnityEngine.AddressableAssets.AssetReference")
                ?? NeedClass<AssetGUID>("SI.Core.AssetGUID")
                ?? Need(AccessTools.Property(typeof(BindingMethod<SIText>), nameof(BindingMethod<SIText>.m_visualFunction)), "BindingMethod.m_visualFunction")
                ?? Need(AccessTools.Property(typeof(TextFunction), nameof(TextFunction.m_target)), "DataDrivenVisualRunnerConfig.m_target")
                ?? Need(AccessTools.Property(typeof(TextFunction), nameof(TextFunction.m_inputs)), "DataDrivenVisualRunnerConfig.m_inputs")
                ?? Need(AccessTools.Property(typeof(DataDrivenVisualArgs<VisualArgs<BindingBag, SIText>>), "m_variable"), "DataDrivenVisualArgs.m_variable")
                ?? Need(AccessTools.Property(typeof(VariableVisualArgs), nameof(VariableVisualArgs.m_arguments)), "VariableVisualArgs.m_arguments")
                ?? Need(AccessTools.Property(typeof(AssetGUID), nameof(AssetGUID.m_guid)), "AssetGUID.m_guid")
                ?? Need(AccessTools.Property(typeof(AssetReference), nameof(AssetReference.m_AssetGUID)), "AssetReference.m_AssetGUID")
                ?? Need(AccessTools.Property(typeof(VisualArg<BindingPath>), "m_value"), "VisualArg<BindingPath>.m_value")
                ?? Need(AccessTools.Property(typeof(VisualArg<AssetReference>), "m_value"), "VisualArg<AssetReference>.m_value")
                ?? ResolvePathOffset();
            Available = reason is null;
            return reason;
        }
        catch (Exception ex)
        {
            Available = false;
            return ex.GetType().Name + ": " + ex.Message;
        }
    }

    /// <summary>The binding's function GUID and config pointer; null GUID when there is no function.</summary>
    internal static StaffFunctionRead Read(BindingMethod<SIText> method, bool withArguments)
    {
        if (!Available)
        {
            return default;
        }

        TextFunction? function = method.m_visualFunction;
        if (function is null)
        {
            return default;
        }

        string? guid = function.m_target.m_guid;
        if (!withArguments)
        {
            return new StaffFunctionRead(guid, function.Pointer, argumentsRead: false, 0, null, null);
        }

        if (s_argumentsBroken)
        {
            return new StaffFunctionRead(guid, function.Pointer, argumentsRead: false, 0, null, null);
        }

        try
        {
            return ReadArguments(function, guid);
        }
        catch (Exception ex)
        {
            // The arguments only serve the optional places and one log fact: a failed read must
            // not cost a feature. Those places then keep the game's words (D-035).
            s_argumentsBroken = true;
            Plugin.L.LogWarning("T7UI staff-cells function arguments not readable, data-table and scout cells keep the game's words: " + LogText.OneLine(ex.GetType().Name + ": " + ex.Message));
            return new StaffFunctionRead(guid, function.Pointer, argumentsRead: false, 0, null, null);
        }
    }

    private static StaffFunctionRead ReadArguments(TextFunction function, string? guid)
    {
        Il2CppReferenceArray<IVisualArg>? arguments = function.m_inputs?.m_variable?.m_arguments;
        if (arguments is null)
        {
            return new StaffFunctionRead(guid, function.Pointer, argumentsRead: false, 0, null, null);
        }

        string? collection = null;
        string? path = null;
        int count = arguments.Length;
        for (int i = 0; i < count; i++)
        {
            IVisualArg? argument = arguments[i];
            if (argument is null)
            {
                continue;
            }

            if (collection is null)
            {
                AssetReferenceVisualArg? asset = argument.TryCast<AssetReferenceVisualArg>();
                if (asset is not null)
                {
                    collection = asset.m_value?.m_AssetGUID;
                    continue;
                }
            }

            if (path is null)
            {
                GenericVisualArg<BindingPath>? binding = argument.TryCast<GenericVisualArg<BindingPath>>();
                if (binding is not null)
                {
                    path = ReadPath(binding);
                }
            }
        }

        return new StaffFunctionRead(guid, function.Pointer, argumentsRead: true, count, collection, path);
    }

    // The generated getter of VisualArg<T>.m_value boxes a value type twice in the bundled
    // Il2CppInterop (PointerToValueGeneric with a field pointer and no boxed value), so a
    // BindingPath read through it points at the first box's header. The value is boxed once here,
    // from the field's own offset, as the getter of a plain struct field does.
    private static string? ReadPath(GenericVisualArg<BindingPath> argument)
    {
        if (s_pathOffset < 0)
        {
            return null;
        }

        IntPtr boxed = IL2CPP.il2cpp_value_box(Il2CppClassPointerStore<BindingPath>.NativeClassPtr, argument.Pointer + s_pathOffset);
        return boxed == IntPtr.Zero ? null : new BindingPath(boxed).m_path;
    }

    private static string? ResolvePathOffset()
    {
        IntPtr field = IL2CPP.GetIl2CppField(Il2CppClassPointerStore<VisualArg<BindingPath>>.NativeClassPtr, "m_value");
        if (field == IntPtr.Zero)
        {
            return "SI.VisualScripting.VisualArg<BindingPath>.m_value field not found";
        }

        s_pathOffset = checked((int)IL2CPP.il2cpp_field_get_offset(field));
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
