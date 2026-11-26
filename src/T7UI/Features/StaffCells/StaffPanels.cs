// SPDX-License-Identifier: GPL-3.0-only
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

using SI.Bindable;

using T7UI.Core.StaffNumbers;
using T7UI.Core.StaffTable;

using UnityEngine;
using UnityEngine.UIElements;

namespace T7UI.Features.StaffCells;

/// <summary>
/// One walk over every live UI panel, the same two routes the UI dumper uses, setting each
/// profile and scout cell to the current state of staff-numbers. It runs once per switch change,
/// never per frame (REQ-SET-02, REQ-PERF-01).
/// </summary>
internal static class StaffPanels
{
    private static readonly List<VisualElement> Stack = new();
    private static readonly HashSet<IntPtr> Seen = new();

    /// <summary>Elements the last walk could not set; one element that fails never stops the others.</summary>
    internal static int Failed { get; private set; }

    /// <summary>Main thread. Returns how many profile and scout texts were visited.</summary>
    internal static int Apply(bool on)
    {
        Seen.Clear();
        Failed = 0;
        int visited = 0;

        // Route 1: the UIDocument scan the other installed plugins use on this game.
        Il2CppReferenceArray<UnityEngine.Object> documents =
            UnityEngine.Object.FindObjectsByType(Il2CppType.Of<UIDocument>(), FindObjectsSortMode.None);
        int documentCount = documents.Length;
        for (int i = 0; i < documentCount; i++)
        {
            VisualElement? root = documents[i]?.TryCast<UIDocument>()?.rootVisualElement;
            if (root is not null)
            {
                visited += WalkPanel(root.panel?.visualTree ?? root, on);
            }
        }

        // Route 2: Unity's own list of runtime panels, which also holds panels with no UIDocument.
        Il2CppSystem.Collections.Generic.List<BaseRuntimePanel>? panels = UIElementsRuntimeUtility.GetSortedPlayerPanels();
        int panelCount = panels?.Count ?? 0;
        for (int i = 0; i < panelCount; i++)
        {
            VisualElement? tree = panels![i]?.visualTree;
            if (tree is not null)
            {
                visited += WalkPanel(tree, on);
            }
        }

        Seen.Clear();
        return visited;
    }

    private static int WalkPanel(VisualElement top, bool on)
    {
        if (!Seen.Add(top.Pointer))
        {
            return 0;
        }

        int visited = 0;
        Stack.Clear();
        Stack.Add(top);
        while (Stack.Count > 0)
        {
            int last = Stack.Count - 1;
            VisualElement element = Stack[last];
            Stack.RemoveAt(last);
            try
            {
                if (Visit(element, on))
                {
                    visited++;
                }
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
        return visited;
    }

    // One element: a cheap name test first, then the cell's own checks.
    private static bool Visit(VisualElement element, bool on)
    {
        string? name = element.name;
        bool profile = string.Equals(name, StaffAttributeBinding.ValueElementName, StringComparison.Ordinal);
        bool scout = !profile && StaffLooseCells.ScoutCells && string.Equals(name, StaffCellNames.ValueTextName, StringComparison.Ordinal);
        if (!profile && !scout)
        {
            return false;
        }

        SIText? text = element.TryCast<SIText>();
        if (text is null)
        {
            return false;
        }

        if (profile)
        {
            StaffLooseCells.ApplyProfile(text, on, inBind: false);
        }
        else
        {
            StaffLooseCells.ApplyScout(text, on, inBind: false);
        }

        return true;
    }
}
