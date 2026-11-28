// SPDX-License-Identifier: GPL-3.0-only
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

using SI.Bindable;

using T7UI.Core.MergedTechnicals;

using UnityEngine;
using UnityEngine.UIElements;

namespace T7UI.Features.MergedTechnicals;

/// <summary>
/// One walk over every live UI panel, the same two routes the squad cells' walk uses, that
/// queues the Technical lists already on screen. It runs after the install and on a live
/// switch-on, never per frame (REQ-SET-02, REQ-PERF-01), and does not go below a list it found.
/// Keeps no element after the walk. Main thread only.
/// </summary>
internal static class MergedPanels
{
    private static readonly List<VisualElement> Stack = new();
    private static readonly HashSet<IntPtr> Seen = new();

    /// <summary>Elements the last walk could not check; one element that fails never stops the others.</summary>
    internal static int Failed { get; private set; }

    /// <summary>Walks the open screens and queues every Technical list; returns how many were queued.</summary>
    internal static int QueueOpenLists()
    {
        Failed = 0;
        Seen.Clear();
        int queued = 0;
        try
        {
            Il2CppReferenceArray<UnityEngine.Object> documents =
                UnityEngine.Object.FindObjectsByType(Il2CppType.Of<UIDocument>(), FindObjectsSortMode.None);
            int documentCount = documents.Length;
            for (int i = 0; i < documentCount; i++)
            {
                VisualElement? root = documents[i]?.TryCast<UIDocument>()?.rootVisualElement;
                if (root is not null)
                {
                    queued += WalkPanel(root.panel?.visualTree ?? root);
                }
            }

            Il2CppSystem.Collections.Generic.List<BaseRuntimePanel>? panels = UIElementsRuntimeUtility.GetSortedPlayerPanels();
            int panelCount = panels?.Count ?? 0;
            for (int i = 0; i < panelCount; i++)
            {
                VisualElement? tree = panels![i]?.visualTree;
                if (tree is not null)
                {
                    queued += WalkPanel(tree);
                }
            }
        }
        finally
        {
            Seen.Clear();
            Stack.Clear();
        }

        return queued;
    }

    private static int WalkPanel(VisualElement top)
    {
        if (!Seen.Add(top.Pointer))
        {
            return 0;
        }

        int queued = 0;
        Stack.Clear();
        Stack.Add(top);
        while (Stack.Count > 0)
        {
            int last = Stack.Count - 1;
            VisualElement element = Stack[last];
            Stack.RemoveAt(last);
            try
            {
                StreamedObjectList? list = element.TryCast<StreamedObjectList>();
                if (list is not null)
                {
                    if (Seen.Add(list.Pointer) && MergedPairs.RoleOf(list) == ListRole.Technical && MergedPairs.Enqueue(list))
                    {
                        queued++;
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
        return queued;
    }
}
