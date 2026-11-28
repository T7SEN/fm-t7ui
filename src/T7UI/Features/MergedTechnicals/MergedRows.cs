// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;
using SI.UI;

using T7UI.Core.MergedTechnicals;

using UnityEngine.UIElements;

namespace T7UI.Features.MergedTechnicals;

/// <summary>
/// Reads the attribute names a list's rows show (REQ-PLAYER-03). Each realised row is the
/// virtualised list's element for one item index; its name is the SIText whose direct binding
/// path ends with ".AttributeTypeInfo.Name", read as text (rich text tags stripped) and only
/// ever compared, never parsed for a value. Runs only while a pair waits for its names or its
/// merged rows, never while idle. Main thread only.
/// </summary>
internal static class MergedRows
{
    // The name text sits about ten levels below the row (binding root, template, setters, button).
    private const int MaxDepth = 16;

    /// <summary>
    /// Fills names[offset + index] for each item index of the list. True only when every index
    /// 0 to <paramref name="count"/> - 1 is realised exactly once, each with a name (RowCover);
    /// active elements whose index is out of range (spare or extra elements) are ignored. The
    /// empty string marks a name not read.
    /// </summary>
    internal static bool Read(StreamedObjectList list, int count, string[] names, int offset)
    {
        for (int i = 0; i < count; i++)
        {
            names[offset + i] = string.Empty;
        }

        VirtualisedList? view = list.ListElement;
        Il2CppSystem.Collections.Generic.List<VirtualisedList.VirtualisedElement>? active = view?.ActiveElements;
        if (active is null || active.Count < count)
        {
            return false;
        }

        int elements = active.Count;
        int taken = 0;
        for (int i = 0; i < elements; i++)
        {
            VirtualisedList.VirtualisedElement? element = active[i];
            if (element is null)
            {
                continue;
            }

            int index = element.Index;
            bool seen = index >= 0 && index < count && names[offset + index].Length != 0;
            RowSlot slot = RowCover.Classify(index, count, seen);
            if (slot == RowSlot.Extra)
            {
                continue;
            }

            if (slot == RowSlot.Duplicate)
            {
                return false;
            }

            VisualElement? content = element.Content;
            string? key = content is null ? null : NameKey.Clean(FindName(content, 0));
            if (key is null)
            {
                return false;
            }

            names[offset + index] = key;
            taken++;
        }

        return RowCover.IsComplete(taken, count);
    }

    // The text of the row's name SIText, or null when the row has none (yet).
    private static string? FindName(VisualElement parent, int depth)
    {
        VisualElement.Hierarchy hierarchy = parent.hierarchy;
        int children = hierarchy.childCount;
        for (int i = 0; i < children; i++)
        {
            VisualElement? child = hierarchy[i];
            if (child is null)
            {
                continue;
            }

            SIText? text = child.TryCast<SIText>();
            if (text is not null)
            {
                if (MergePaths.IsNameTextPath(DirectPath(text)))
                {
                    return text.text;
                }

                continue;
            }

            if (depth < MaxDepth)
            {
                string? found = FindName(child, depth + 1);
                if (found is not null)
                {
                    return found;
                }
            }
        }

        return null;
    }

    // Read through the interop's boxed copy of the binding, as the staff cells do; never written.
    private static string? DirectPath(SIText text)
    {
        BindingMethod<SIText> method = text.m_textBinding;
        return method.m_kind == BindingMethodKind.Direct ? method.m_direct.Path.m_path : null;
    }
}
