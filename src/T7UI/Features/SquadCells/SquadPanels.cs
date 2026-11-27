// SPDX-License-Identifier: GPL-3.0-only
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

using SI.Bindable;

using UnityEngine;
using UnityEngine.UIElements;

namespace T7UI.Features.SquadCells;

/// <summary>
/// One walk over every live UI panel, the same two routes the staff features' switch walks use,
/// that finds the tables on screen for the squad cells and the full headers. It runs after an
/// install and on a live switch-on, never per frame (REQ-SET-02, REQ-PERF-01). It does not go
/// below a table it found. Both callers in one frame share one walk; the list is let go at the
/// first frame step after it. Main thread only.
/// </summary>
internal static class SquadPanels
{
    private static readonly List<VisualElement> Stack = new();
    private static readonly List<StreamedTable> Found = new();
    private static readonly HashSet<IntPtr> Seen = new();

    private static int s_frame = -1;

    /// <summary>Elements the last walk could not check; one element that fails never stops the others.</summary>
    internal static int Failed { get; private set; }

    /// <summary>
    /// The tables on screen now: walked once per frame, the same list for every caller in that
    /// frame. Read it before the next frame step.
    /// </summary>
    internal static IReadOnlyList<StreamedTable> FindTables()
    {
        int frame = Time.frameCount;
        if (frame == s_frame)
        {
            return Found;
        }

        s_frame = frame;
        Seen.Clear();
        Found.Clear();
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

        // Route 2: Unity's own list of runtime panels, which also holds panels with no UIDocument.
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

        Seen.Clear();
        Stack.Clear();
        return Found;
    }

    /// <summary>Frame step: lets go of the tables a walk of an earlier frame found, so no screen's elements are kept.</summary>
    internal static void ReleaseOld()
    {
        if (Found.Count > 0 && Time.frameCount != s_frame)
        {
            Found.Clear();
        }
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
                StreamedTable? table = element.TryCast<StreamedTable>();
                if (table is not null)
                {
                    if (Seen.Add(table.Pointer))
                    {
                        Found.Add(table);
                    }

                    continue;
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
    }
}
