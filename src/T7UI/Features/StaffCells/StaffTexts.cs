// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.StaffNumbers;
using T7UI.Core.StaffTable;

using UnityEngine.UIElements;

namespace T7UI.Features.StaffCells;

/// <summary>
/// Reads and changes one SIText's text binding (D-016). Reads go through the interop's boxed
/// copies; a binding is only ever written through the game's own TextBinding setter, never the
/// m_textBinding field, whose interop setter copies the struct without the collector's write
/// barrier.
/// </summary>
internal static class StaffTexts
{
    // The word texts sit at most this deep inside a table cell (cell, binding root, style setters).
    private const int MaxCellDepth = 6;

    /// <summary>The direct path of a direct binding, or null.</summary>
    internal static string? DirectPath(BindingMethod<SIText> method)
    {
        return method.m_kind == BindingMethodKind.Direct ? method.m_direct.Path.m_path : null;
    }

    /// <summary>True when the text's binding is a direct binding of one of the engine's number paths for the shape.</summary>
    internal static bool IsNumberCell(SIText text, StaffCellShape shape)
    {
        if (!StaffCellNames.IsTextName(text.name, shape))
        {
            return false;
        }

        string? path = DirectPath(text.m_textBinding);
        return path is not null && StaffBindings.IsNumberPath(shape, path);
    }

    /// <summary>True while the text's binding handler is bound to data.</summary>
    internal static bool IsBound(SIText text)
    {
        IBindingHandler? handler = text.m_bindingHandler;
        return handler is not null && handler.IsBound;
    }

    /// <summary>
    /// Gives a text a new binding outside the game's own bind call. The handler keeps its own
    /// copy of the old binding, so a bound text is unbound first (or the old binding would keep
    /// writing) and bound again after, as M0 proof B did.
    /// </summary>
    internal static void Swap(SIText text, BindingMethod<SIText> binding)
    {
        bool wasBound = IsBound(text);
        if (wasBound)
        {
            text.UnbindFromData();
        }

        text.TextBinding = binding;
        if (wasBound)
        {
            text.BindToData();
        }
    }

    /// <summary>
    /// The shape's word text inside a table cell: an SIText with the shape's name whose parent is
    /// an SIStyleSetter. The game's number cells have no style setter above their text, so they
    /// never match.
    /// </summary>
    internal static SIText? FindCellText(VisualElement cell, StaffCellShape shape)
    {
        return FindCellText(cell, StaffCellNames.TextName(shape), 0);
    }

    private static SIText? FindCellText(VisualElement parent, string name, int depth)
    {
        VisualElement.Hierarchy hierarchy = parent.hierarchy;
        int count = hierarchy.childCount;
        for (int i = 0; i < count; i++)
        {
            VisualElement? child = hierarchy[i];
            if (child is null)
            {
                continue;
            }

            SIText? text = child.TryCast<SIText>();
            if (text is not null)
            {
                if (string.Equals(text.name, name, StringComparison.Ordinal) && parent.TryCast<SIStyleSetter>() is not null)
                {
                    return text;
                }

                continue;
            }

            if (depth < MaxCellDepth)
            {
                SIText? found = FindCellText(child, name, depth + 1);
                if (found is not null)
                {
                    return found;
                }
            }
        }

        return null;
    }

    /// <summary>True when the path is the profile word path (proof A's rule; the name is tested where the cell is found).</summary>
    internal static bool IsProfileWordPath(string? path)
    {
        return string.Equals(path, StaffAttributeBinding.WordPath, StringComparison.Ordinal);
    }
}
