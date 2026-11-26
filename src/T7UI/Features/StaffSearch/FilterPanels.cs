// SPDX-License-Identifier: GPL-3.0-only
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

using SI.Bindable;

using UnityEngine;
using UnityEngine.UIElements;

namespace T7UI.Features.StaffSearch;

/// <summary>
/// One walk over every live UI panel, the same two routes the cell engine's switch walk uses,
/// that finds the level dropdowns of an open staff search filter editor and the rows of an open
/// level list. It runs once when staff-search is switched on live, never per frame
/// (REQ-SET-02, REQ-PERF-01).
/// </summary>
internal static class FilterPanels
{
    private static readonly List<VisualElement> Stack = new();
    private static readonly List<StreamedDropdownList> Lists = new();
    private static readonly HashSet<IntPtr> Seen = new();

    /// <summary>Elements the last walk could not check; one element that fails never stops the others.</summary>
    internal static int Failed { get; private set; }

    /// <summary>Main thread. Returns how many level texts are tracked after the walk.</summary>
    internal static int Apply()
    {
        Seen.Clear();
        Lists.Clear();
        Failed = 0;

        // Route 1: the UIDocument scan.
        Il2CppReferenceArray<UnityEngine.Object> documents =
            UnityEngine.Object.FindObjectsByType(Il2CppType.Of<UIDocument>(), FindObjectsSortMode.None);
        int documentCount = documents.Length;
        for (int i = 0; i < documentCount; i++)
        {
            VisualElement? root = documents[i]?.TryCast<UIDocument>()?.rootVisualElement;
            if (root is not null)
            {
                WalkPanel(root.panel?.visualTree ?? root);
            }
        }

        // Route 2: Unity's own list of runtime panels.
        Il2CppSystem.Collections.Generic.List<BaseRuntimePanel>? panels = UIElementsRuntimeUtility.GetSortedPlayerPanels();
        int panelCount = panels?.Count ?? 0;
        for (int i = 0; i < panelCount; i++)
        {
            VisualElement? tree = panels![i]?.visualTree;
            if (tree is not null)
            {
                WalkPanel(tree);
            }
        }

        // The lists after the walk: their dropdown is known by then, whatever the tree order.
        foreach (StreamedDropdownList list in Lists)
        {
            try
            {
                AddRows(list);
            }
            catch (Exception)
            {
                Failed++;
            }
        }

        Lists.Clear();
        Seen.Clear();
        return FilterLevelTexts.Count;
    }

    private static void WalkPanel(VisualElement top)
    {
        if (!Seen.Add(top.Pointer))
        {
            return;
        }

        Stack.Clear();
        Stack.Add(top);
        while (Stack.Count > 0)
        {
            int last = Stack.Count - 1;
            VisualElement element = Stack[last];
            Stack.RemoveAt(last);
            try
            {
                Visit(element);
            }
            catch (Exception)
            {
                Failed++;
            }

            VisualElement.Hierarchy hierarchy = element.hierarchy;
            int children = hierarchy.childCount;
            for (int i = 0; i < children; i++)
            {
                VisualElement? child = hierarchy[i];
                if (child is not null)
                {
                    Stack.Add(child);
                }
            }
        }

        Stack.Clear();
    }

    private static void Visit(VisualElement element)
    {
        SIDropdown? dropdown = element.TryCast<SIDropdown>();
        if (dropdown is not null)
        {
            _ = FilterDropdowns.Consider(dropdown);
            return;
        }

        StreamedDropdownList? list = element.TryCast<StreamedDropdownList>();
        if (list is not null)
        {
            Lists.Add(list);
        }
    }

    // The rows of an open level list: every DropdownRow below it.
    private static void AddRows(StreamedDropdownList list)
    {
        SIDropdown? parent = list.ParentDropdown;
        if (parent is null || !FilterLevelTexts.TryDropdown(parent.Pointer, out FilterDropdown owner))
        {
            return;
        }

        Stack.Clear();
        Stack.Add(list);
        while (Stack.Count > 0)
        {
            int last = Stack.Count - 1;
            VisualElement element = Stack[last];
            Stack.RemoveAt(last);
            if (element.TryCast<DropdownRow>() is not null)
            {
                FilterDropdowns.OnRowBound(new ElementCall(owner, element));
                continue;
            }

            VisualElement.Hierarchy hierarchy = element.hierarchy;
            int children = hierarchy.childCount;
            for (int i = 0; i < children; i++)
            {
                VisualElement? child = hierarchy[i];
                if (child is not null)
                {
                    Stack.Add(child);
                }
            }
        }

        Stack.Clear();
    }
}
