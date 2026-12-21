// SPDX-License-Identifier: GPL-3.0-only
using System.Reflection;

using HarmonyLib;

using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

using SI.Bindable;
using SI.VisualScripting;

using ImageFunction = SI.VisualScripting.DataDrivenVisualRunnerConfig<SI.VisualScripting.VisualArgs<SI.Bindable.BindingBag, SI.Bindable.SIImage>, SI.VisualScripting.VisualArgs>;

namespace T7UI.Features.MatchTiles;

/// <summary>
/// Reads the path the game's condition icon really binds, at runtime, and builds T7UI's text
/// binding to that same path (REQ-CORE-05, REQ-CORE-06). The icon is drawn by a visual function
/// (BindAndMapToIcon in the templates); its binding path is the function's BindingPath argument.
/// A direct icon binding is read directly. The path is never assumed: a tile whose icon path
/// cannot be read, or does not end with Condition, keeps the game's look. Bindings are built once
/// per path into fresh boxes kept for the session and reach a text only through the game's
/// TextBinding setter (D-016, D-038). Main thread only.
/// </summary>
internal static class MatchTileIconPath
{
    private static readonly List<Il2CppObjectBase> Kept = new();
    private static readonly Dictionary<string, BindingMethod<SIText>> Bindings = new(StringComparer.Ordinal);

    // Where VisualArg<BindingPath> keeps its value inside the object; -1 until resolved.
    private static int s_pathOffset = -1;

    /// <summary>
    /// Checks every type and member the reads and bindings use, by name. Null when all are
    /// there, else a short reason; the install then fails with it.
    /// </summary>
    internal static string? Resolve()
    {
        try
        {
            return NeedClass<SIImage>("SI.Bindable.SIImage")
                ?? NeedClass<BindingMethod<SIImage>>("SI.Bindable.BindingMethod<SIImage>")
                ?? NeedClass<BindingMethod<SIText>>("SI.Bindable.BindingMethod<SIText>")
                ?? NeedClass<DirectBinding>("SI.Bindable.DirectBinding")
                ?? NeedClass<BindingPath>("SI.Bindable.BindingPath")
                ?? NeedClass<ImageFunction>("SI.VisualScripting.DataDrivenVisualRunnerConfig<SIImage>")
                ?? NeedClass<VariableVisualArgs>("SI.VisualScripting.VariableVisualArgs")
                ?? NeedClass<GenericVisualArg<BindingPath>>("SI.VisualScripting.GenericVisualArg<BindingPath>")
                ?? NeedClass<VisualArg<BindingPath>>("SI.VisualScripting.VisualArg<BindingPath>")
                ?? Need(AccessTools.Property(typeof(SIImage), nameof(SIImage.m_binding)), "SIImage.m_binding")
                ?? Need(AccessTools.Property(typeof(BindingMethod<SIImage>), nameof(BindingMethod<SIImage>.m_kind)), "BindingMethod<SIImage>.m_kind")
                ?? Need(AccessTools.Property(typeof(BindingMethod<SIImage>), nameof(BindingMethod<SIImage>.m_direct)), "BindingMethod<SIImage>.m_direct")
                ?? Need(AccessTools.Property(typeof(BindingMethod<SIImage>), nameof(BindingMethod<SIImage>.m_visualFunction)), "BindingMethod<SIImage>.m_visualFunction")
                ?? Need(AccessTools.Property(typeof(BindingMethod<SIText>), nameof(BindingMethod<SIText>.m_kind)), "BindingMethod<SIText>.m_kind")
                ?? Need(AccessTools.Property(typeof(BindingMethod<SIText>), nameof(BindingMethod<SIText>.m_direct)), "BindingMethod<SIText>.m_direct")
                ?? Need(AccessTools.Property(typeof(DirectBinding), nameof(DirectBinding.Path)), "DirectBinding.Path")
                ?? Need(AccessTools.Property(typeof(BindingPath), nameof(BindingPath.m_path)), "BindingPath.m_path")
                ?? Need(AccessTools.Method(typeof(BindingPath), nameof(BindingPath.Create), new[] { typeof(string) }), "BindingPath.Create")
                ?? Need(AccessTools.Property(typeof(ImageFunction), nameof(ImageFunction.m_inputs)), "DataDrivenVisualRunnerConfig.m_inputs")
                ?? Need(AccessTools.Property(typeof(DataDrivenVisualArgs<VisualArgs<BindingBag, SIImage>>), "m_variable"), "DataDrivenVisualArgs.m_variable")
                ?? Need(AccessTools.Property(typeof(VariableVisualArgs), nameof(VariableVisualArgs.m_arguments)), "VariableVisualArgs.m_arguments")
                ?? ResolvePathOffset();
        }
        catch (Exception ex)
        {
            return ex.GetType().Name + ": " + ex.Message;
        }
    }

    /// <summary>
    /// Checks only what <see cref="BindingFor"/> uses, for a feature that binds texts and reads
    /// no icon (team fixtures). Null when all are there, else a short reason.
    /// </summary>
    internal static string? ResolveTextBinding()
    {
        try
        {
            return NeedClass<BindingMethod<SIText>>("SI.Bindable.BindingMethod<SIText>")
                ?? NeedClass<DirectBinding>("SI.Bindable.DirectBinding")
                ?? NeedClass<BindingPath>("SI.Bindable.BindingPath")
                ?? Need(AccessTools.Property(typeof(BindingMethod<SIText>), nameof(BindingMethod<SIText>.m_kind)), "BindingMethod<SIText>.m_kind")
                ?? Need(AccessTools.Property(typeof(BindingMethod<SIText>), nameof(BindingMethod<SIText>.m_direct)), "BindingMethod<SIText>.m_direct")
                ?? Need(AccessTools.Property(typeof(DirectBinding), nameof(DirectBinding.Path)), "DirectBinding.Path")
                ?? Need(AccessTools.Method(typeof(BindingPath), nameof(BindingPath.Create), new[] { typeof(string) }), "BindingPath.Create");
        }
        catch (Exception ex)
        {
            return ex.GetType().Name + ": " + ex.Message;
        }
    }

    /// <summary>
    /// The path the icon binds, or null when it cannot be read; how says which route gave it
    /// ("direct" or "visual function"), for the log.
    /// </summary>
    internal static string? Read(SIImage icon, out string how)
    {
        BindingMethod<SIImage> method = icon.m_binding;
        if (method.m_kind == BindingMethodKind.Direct)
        {
            how = "direct";
            return method.m_direct?.Path?.m_path;
        }

        how = "visual function";
        ImageFunction? function = method.m_visualFunction;
        Il2CppReferenceArray<IVisualArg>? arguments = function?.m_inputs?.m_variable?.m_arguments;
        if (arguments is null || s_pathOffset < 0)
        {
            return null;
        }

        int count = arguments.Length;
        for (int i = 0; i < count; i++)
        {
            GenericVisualArg<BindingPath>? argument = arguments[i]?.TryCast<GenericVisualArg<BindingPath>>();
            if (argument is not null)
            {
                return ReadPath(argument);
            }
        }

        return null;
    }

    /// <summary>The direct text binding of a path, built once and kept for the session.</summary>
    internal static BindingMethod<SIText> BindingFor(string path)
    {
        if (!Bindings.TryGetValue(path, out BindingMethod<SIText>? binding))
        {
            binding = BuildDirect(path);
            Bindings.Add(path, binding);
        }

        return binding;
    }

    // A direct binding of the path in a fresh box, written once and kept for the session; texts
    // only ever receive it through the game's TextBinding setter, which copies it with the game's
    // own write barriers (as SquadTexts does).
    private static BindingMethod<SIText> BuildDirect(string path)
    {
        BindingMethod<SIText> method = new();
        DirectBinding direct = method.m_direct;
        BindingPath bindingPath = BindingPath.Create(path);
        direct.Path = bindingPath;
        method.m_kind = BindingMethodKind.Direct;
        method.m_direct = direct;
        Kept.Add(bindingPath);
        Kept.Add(direct);
        Kept.Add(method);
        return method;
    }

    // The generated getter of VisualArg<T>.m_value boxes a value type twice in the bundled
    // Il2CppInterop, so the BindingPath is boxed once here from the field's own offset (D-038).
    private static string? ReadPath(GenericVisualArg<BindingPath> argument)
    {
        IntPtr boxed = IL2CPP.il2cpp_value_box(Il2CppClassPointerStore<BindingPath>.NativeClassPtr, argument.Pointer + s_pathOffset);
        return boxed == IntPtr.Zero ? null : new BindingPath(boxed).m_path;
    }

    private static string? ResolvePathOffset()
    {
        if (s_pathOffset >= 0)
        {
            return null;
        }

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
