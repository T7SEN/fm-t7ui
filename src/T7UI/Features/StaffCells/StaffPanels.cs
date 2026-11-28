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
/// profile and scout cell to the current state of staff-numbers and of its screen switch
/// (profile cells StaffProfile, scout cells StaffRecruitment). It runs once per switch or screen
/// change, never per frame (REQ-SET-02, REQ-SET-04, REQ-PERF-01).
/// </summary>
internal static class StaffPanels
{
    private static readonly List<VisualElement> Stack = new();
    private static readonly HashSet<IntPtr> Seen = new();

    private static bool s_profileOn;
    private static bool s_scoutOn;
    private static bool s_visitProfile;
    private static bool s_visitScout;

    /// <summary>Elements the last walk could not set; one element that fails never stops the others.</summary>
    internal static int Failed { get; private set; }

    /// <summary>Profile texts the last walk visited.</summary>
    internal static int ProfileTexts { get; private set; }

    /// <summary>Scout texts the last walk visited.</summary>
    internal static int ScoutTexts { get; private set; }

    /// <summary>
    /// Main thread. Sets the profile cells (when <paramref name="visitProfile"/>) to the number
    /// when <paramref name="profileOn"/>, else the word, and the scout cells likewise. Returns how
    /// many texts were visited; <see cref="ProfileTexts"/> and <see cref="ScoutTexts"/> split it.
    /// </summary>
    internal static int Apply(bool profileOn, bool scoutOn, bool visitProfile = true, bool visitScout = true)
    {
        Seen.Clear();
        Failed = 0;
        ProfileTexts = 0;
        ScoutTexts = 0;
        s_profileOn = profileOn;
        s_scoutOn = scoutOn;
        s_visitProfile = visitProfile;
        s_visitScout = visitScout;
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
                visited += WalkPanel(root.panel?.visualTree ?? root);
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
                visited += WalkPanel(tree);
            }
        }

        Seen.Clear();
        return visited;
    }

    private static int WalkPanel(VisualElement top)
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
                if (Visit(element))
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
    private static bool Visit(VisualElement element)
    {
        string? name = element.name;
        bool profile = s_visitProfile && string.Equals(name, StaffAttributeBinding.ValueElementName, StringComparison.Ordinal);
        bool scout = !profile && s_visitScout && StaffLooseCells.ScoutCells && string.Equals(name, StaffCellNames.ValueTextName, StringComparison.Ordinal);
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
            StaffLooseCells.ApplyProfile(text, s_profileOn, inBind: false);
            ProfileTexts++;
        }
        else
        {
            StaffLooseCells.ApplyScout(text, s_scoutOn, inBind: false);
            ScoutTexts++;
        }

        return true;
    }
}
