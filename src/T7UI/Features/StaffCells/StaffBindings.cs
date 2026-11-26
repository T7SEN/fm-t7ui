// SPDX-License-Identifier: GPL-3.0-only
using Il2CppInterop.Runtime.InteropTypes;

using SI.Bindable;

using T7UI.Core.StaffNumbers;
using T7UI.Core.StaffTable;

namespace T7UI.Features.StaffCells;

/// <summary>
/// The bindings the engine gives cells, one saved copy per cell shape instead of one per cell
/// (REQ-SET-02): the game's own word binding, copied from the first unchanged cell of the shape,
/// and the number binding built once from it. Every cell of a shape shares the template's
/// binding, so one copy restores any of them (p3-binding recon 5a). Data-table and scout cells
/// keep one pair per binding path, because their function argument names the path, so each cell
/// gets back the word binding of its own place. Everything built here
/// stays referenced for the session, which keeps the game objects and strings inside alive.
/// </summary>
internal static class StaffBindings
{
    private static readonly Dictionary<string, BindingMethod<SIText>> DataNumbers = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, BindingMethod<SIText>> DataWords = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, BindingMethod<SIText>> ScoutNumbers = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, BindingMethod<SIText>> ScoutWords = new(StringComparer.Ordinal);
    private static readonly List<Il2CppObjectBase> Kept = new();

    private static BindingMethod<SIText>? s_profileWord;
    private static BindingMethod<SIText>? s_profileNumber;
    private static BindingMethod<SIText>? s_tableWord;
    private static BindingMethod<SIText>? s_tableNumber;

    /// <summary>True once the first table word binding is saved.</summary>
    internal static bool HasTableWord => s_tableWord is not null;

    /// <summary>True when the path is one the engine points cells of this shape at.</summary>
    internal static bool IsNumberPath(StaffCellShape shape, string path)
    {
        switch (shape)
        {
            case StaffCellShape.Profile:
                return string.Equals(path, StaffAttributeBinding.NumberPath, StringComparison.Ordinal);
            case StaffCellShape.Table:
                return string.Equals(path, StaffCellNames.TableValueParameter, StringComparison.Ordinal);
            case StaffCellShape.DataTable:
                return DataNumbers.ContainsKey(path);
            default:
                return ScoutNumbers.ContainsKey(path);
        }
    }

    /// <summary>The profile number binding; saves the word binding first. The argument is the cell's unchanged word binding.</summary>
    internal static BindingMethod<SIText> ProfileNumber(BindingMethod<SIText> word)
    {
        s_profileWord ??= Keep(CopyOf(word));
        return s_profileNumber ??= BuildDirect(word, StaffAttributeBinding.NumberPath);
    }

    /// <summary>The saved profile word binding, or null before any profile cell changed.</summary>
    internal static BindingMethod<SIText>? ProfileWord => s_profileWord;

    /// <summary>The table number binding; saves the word binding first. The argument is the cell's unchanged word binding.</summary>
    internal static BindingMethod<SIText> TableNumber(BindingMethod<SIText> word)
    {
        s_tableWord ??= Keep(CopyOf(word));
        return s_tableNumber ??= BuildDirect(word, StaffCellNames.TableValueParameter);
    }

    /// <summary>The saved table word binding, or null before any table cell changed.</summary>
    internal static BindingMethod<SIText>? TableWord => s_tableWord;

    /// <summary>The data-table number binding for a path; saves that path's word binding first.</summary>
    internal static BindingMethod<SIText> DataNumber(BindingMethod<SIText> word, string path)
    {
        if (!DataWords.ContainsKey(path))
        {
            DataWords.Add(path, Keep(CopyOf(word)));
        }

        if (!DataNumbers.TryGetValue(path, out BindingMethod<SIText>? number))
        {
            number = BuildDirect(word, path);
            DataNumbers.Add(path, number);
        }

        return number;
    }

    /// <summary>The saved data-table word binding for a path, or null.</summary>
    internal static BindingMethod<SIText>? DataWord(string path)
    {
        return DataWords.TryGetValue(path, out BindingMethod<SIText>? word) ? word : null;
    }

    /// <summary>The scout number binding for a path; saves that path's word binding first.</summary>
    internal static BindingMethod<SIText> ScoutNumber(BindingMethod<SIText> word, string path)
    {
        if (!ScoutWords.ContainsKey(path))
        {
            ScoutWords.Add(path, Keep(CopyOf(word)));
        }

        if (!ScoutNumbers.TryGetValue(path, out BindingMethod<SIText>? number))
        {
            number = BuildDirect(word, path);
            ScoutNumbers.Add(path, number);
        }

        return number;
    }

    /// <summary>The saved scout word binding for a path, or null.</summary>
    internal static BindingMethod<SIText>? ScoutWord(string path)
    {
        return ScoutWords.TryGetValue(path, out BindingMethod<SIText>? word) ? word : null;
    }

    /// <summary>The word binding that puts a number cell of this shape back, or null when none is saved.</summary>
    internal static BindingMethod<SIText>? WordFor(StaffCellShape shape, string? numberPath)
    {
        switch (shape)
        {
            case StaffCellShape.Profile:
                return s_profileWord;
            case StaffCellShape.Table:
                return s_tableWord;
            case StaffCellShape.DataTable:
                return numberPath is null ? null : DataWord(numberPath);
            default:
                return numberPath is null ? null : ScoutWord(numberPath);
        }
    }

    // The game's own copy where it works, else the boxed read, which is already a copy.
    private static BindingMethod<SIText> CopyOf(BindingMethod<SIText> method)
    {
        try
        {
            return method.Copy();
        }
        catch (Exception)
        {
            return method;
        }
    }

    // A direct binding of the path with the template's other settings. The pieces are written into
    // fresh boxes once and kept for the session; cells only ever receive them through the game's
    // TextBinding setter, which copies them with the game's own write barriers.
    private static BindingMethod<SIText> BuildDirect(BindingMethod<SIText> template, string path)
    {
        BindingMethod<SIText> number = CopyOf(template);
        DirectBinding direct = number.m_direct;
        BindingPath bindingPath = BindingPath.Create(path);
        direct.Path = bindingPath;
        number.m_kind = BindingMethodKind.Direct;
        number.m_direct = direct;
        Kept.Add(bindingPath);
        Kept.Add(direct);
        return Keep(number);
    }

    private static BindingMethod<SIText> Keep(BindingMethod<SIText> method)
    {
        Kept.Add(method);
        return method;
    }
}
