// SPDX-License-Identifier: GPL-3.0-only
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

using SI.Bindable;

using UnityEngine;
using UnityEngine.UIElements;

namespace T7UI.Features.MatchTiles;

/// <summary>
/// One walk over every live UI panel, the same two routes the squad cells' walk uses, that finds
/// the squad bar lists on screen (REQ-SET-02). It runs on a live switch-on (the first one follows
/// the install), never per frame (REQ-PERF-01). It does not go below a squad bar list it found,
/// and it keeps no element after it returns. Main thread only.
/// </summary>
internal static class MatchTilePanels
{
    private static readonly List<VisualElement> Stack = new();
    private static readonly List<MatchListState> Found = new();
    private static readonly HashSet<IntPtr> Seen = new();

    /// <summary>Object lists the walk checked.</summary>
    internal static int Checked { get; private set; }

    /// <summary>Elements the walk could not check; one element that fails never stops the others.</summary>
    internal static int Failed { get; private set; }

    /// <summary>The squad bar lists on screen now, each recognised and followed. The list is the caller's until the next walk.</summary>
    internal static IReadOnlyList<MatchListState> FindLists()
    {
        Seen.Clear();
        Found.Clear();
        Checked = 0;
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

    /// <summary>Lets go of the last walk's lists.</summary>
    internal static void Release()
    {
        Found.Clear();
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
                StreamedObjectList? list = element.TryCast<StreamedObjectList>();
                if (list is not null && Seen.Add(list.Pointer))
                {
                    Checked++;
                    MatchListState? state = MatchTileLists.Classify(list);
                    if (state is not null)
                    {
                        Found.Add(state);
                        continue;
                    }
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
