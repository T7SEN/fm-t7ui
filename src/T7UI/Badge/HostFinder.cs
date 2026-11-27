// SPDX-License-Identifier: GPL-3.0-only
using Il2CppInterop.Runtime;

using T7UI.Core.Badge;

using UnityEngine;
using UnityEngine.UIElements;

namespace T7UI.Badge;

/// <summary>
/// Finds the game's UI root and the rows the badge goes into, by element name only (pillar 3).
/// A search walks one layer of the UI, not the whole tree, and the caller limits how often it
/// runs. Main thread only.
/// </summary>
internal static class HostFinder
{
    /// <summary>The root element of the game's main UI document, or null when it is not loaded.</summary>
    internal static VisualElement? FindRoot()
    {
        Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<UnityEngine.Object> documents =
            UnityEngine.Object.FindObjectsByType(Il2CppType.Of<UIDocument>(), FindObjectsSortMode.None);
        foreach (UnityEngine.Object item in documents)
        {
            VisualElement? root = item?.TryCast<UIDocument>()?.rootVisualElement;
            if (root is not null && root.panel is not null && string.Equals(root.name, BadgeAnchors.Root, StringComparison.Ordinal))
            {
                return root;
            }
        }

        return null;
    }

    /// <summary>
    /// The row a place's badge goes into and the child index to insert it at, or null when the
    /// place is not on screen (another screen, or the game changed the names).
    /// </summary>
    internal static VisualElement? FindHost(VisualElement root, BadgePlace place, out int insertIndex)
    {
        insertIndex = -1;

        // Only the place's own layer is searched. If a patch renamed the layer, the badge stays
        // off that place instead of walking the whole UI (about 10,000 elements) every second.
        VisualElement? start = FindChild(root, BadgeAnchors.LayerOf(place));
        if (start is null)
        {
            return null;
        }

        VisualElement? host = place == BadgePlace.MainMenu
            ? FindMainMenuHost(start, 0)
            : FindTopBarHost(start, 0);
        if (host is null)
        {
            return null;
        }

        if (place == BadgePlace.TopBar)
        {
            VisualElement? group = FindTopBarGroup(host);
            if (group is not null)
            {
                insertIndex = 0;
                return group;
            }
        }

        int anchorIndex = place == BadgePlace.TopBar ? IndexOfChild(host, BadgeAnchors.TopBarAnchor) : 0;
        insertIndex = BadgeAnchors.InsertIndex(place, anchorIndex);
        return insertIndex < 0 ? null : host;
    }

    /// <summary>True when the host is the game's own row of top bar buttons, not the fallback row.</summary>
    internal static bool IsTopBarGroup(VisualElement? host)
    {
        return host is not null && string.Equals(host.name, BadgeAnchors.TopBarGroup, StringComparison.Ordinal);
    }

    /// <summary>
    /// The game's own row of bar buttons inside the top bar row's anchor group, when it is there
    /// and shown; null when a patch renamed it or the game has not built it yet.
    /// </summary>
    internal static VisualElement? FindTopBarGroup(VisualElement row)
    {
        VisualElement? anchor = FindChild(row, BadgeAnchors.TopBarAnchor);
        VisualElement? group = anchor is null ? null : FindChild(anchor, BadgeAnchors.TopBarGroup);
        return IsShown(group) ? group : null;
    }

    /// <summary>True when the element is in a live panel and not hidden by display: none.</summary>
    internal static bool IsShown(VisualElement? element)
    {
        return element is not null
            && element.panel is not null
            && element.resolvedStyle.display != DisplayStyle.None;
    }

    private static VisualElement? FindMainMenuHost(VisualElement element, int depth)
    {
        VisualElement.Hierarchy children = element.hierarchy;
        int count = children.childCount;
        string? parentName = element.name;
        for (int i = 0; i < count; i++)
        {
            VisualElement? child = children[i];
            if (child is null)
            {
                continue;
            }

            if (BadgeAnchors.IsMainMenuHost(child.name, parentName) && IsShown(child))
            {
                return child;
            }

            if (depth < BadgeAnchors.MaxSearchDepth)
            {
                VisualElement? found = FindMainMenuHost(child, depth + 1);
                if (found is not null)
                {
                    return found;
                }
            }
        }

        return null;
    }

    private static VisualElement? FindTopBarHost(VisualElement element, int depth)
    {
        VisualElement.Hierarchy children = element.hierarchy;
        int count = children.childCount;
        for (int i = 0; i < count; i++)
        {
            VisualElement? child = children[i];
            if (child is null)
            {
                continue;
            }

            if (string.Equals(child.name, BadgeAnchors.TopBarHost, StringComparison.Ordinal)
                && IndexOfChild(child, BadgeAnchors.TopBarAnchor) >= 0
                && IsShown(child))
            {
                return child;
            }

            if (depth < BadgeAnchors.MaxSearchDepth)
            {
                VisualElement? found = FindTopBarHost(child, depth + 1);
                if (found is not null)
                {
                    return found;
                }
            }
        }

        return null;
    }

    private static VisualElement? FindChild(VisualElement parent, string name)
    {
        int index = IndexOfChild(parent, name);
        return index < 0 ? null : parent.hierarchy[index];
    }

    private static int IndexOfChild(VisualElement parent, string name)
    {
        VisualElement.Hierarchy children = parent.hierarchy;
        int count = children.childCount;
        for (int i = 0; i < count; i++)
        {
            VisualElement? child = children[i];
            if (child is not null && string.Equals(child.name, name, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }
}
