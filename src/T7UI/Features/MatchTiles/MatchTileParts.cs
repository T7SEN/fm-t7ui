// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.MatchTiles;

using UnityEngine.UIElements;

namespace T7UI.Features.MatchTiles;

/// <summary>
/// Finds the parts of a squad bar tile, and makes, places and takes away the text T7UI adds
/// (REQ-MATCH-01). Parts are found by their template names and types, never by their text, so
/// every game language works (REQ-CORE-06). The text is the game's own SIText with the rating
/// text's classes, placed right after the condition switch in both tiles, never inside the switch,
/// which manages its children by index; so the number takes the icon's place and nothing else in
/// the tile moves (decision D-056). Every style change is an inline style T7UI clears again.
/// </summary>
internal static class MatchTileParts
{
    // The row element the list hands over is the tile's TemplateContainer; its binding root is
    // its child (dumps 180310 and 180316). One more level covers a wrapper the game may add.
    private const int MaxRootDepth = 2;

    /// <summary>The tile's binding root (BindingRoot#BindingRoot_SquadOverviewPlayerBlock) at or just under the row, or null.</summary>
    internal static VisualElement? FindRowRoot(VisualElement row)
    {
        return IsRowRoot(row) ? row : FindNamed(row, MatchTileNames.RowRoot, 0, MaxRootDepth, rootOnly: true);
    }

    /// <summary>True when the element is a tile's binding root.</summary>
    internal static bool IsRowRoot(VisualElement element)
    {
        return string.Equals(element.name, MatchTileNames.RowRoot, StringComparison.Ordinal) && element.TryCast<BindingRoot>() is not null;
    }

    /// <summary>The tile's condition switch, BindableSwitchElement#ConditioninjurySwitch, or null when the tile has none (yet).</summary>
    internal static VisualElement? FindSwitch(VisualElement root)
    {
        return FindNamed(root, MatchTileNames.ConditionSwitch, 0, MatchTileRules.MaxTileDepth, rootOnly: false);
    }

    /// <summary>The condition icon, SIImage#Conditionicon, among the switch's own children, or null.</summary>
    internal static SIImage? FindIcon(VisualElement conditionSwitch)
    {
        return ChildNamed(conditionSwitch, MatchTileNames.ConditionIcon)?.TryCast<SIImage>();
    }

    /// <summary>A direct child with this name, or null.</summary>
    internal static VisualElement? ChildNamed(VisualElement parent, string name)
    {
        VisualElement.Hierarchy hierarchy = parent.hierarchy;
        int count = hierarchy.childCount;
        for (int i = 0; i < count; i++)
        {
            VisualElement? child = hierarchy[i];
            if (child is not null && string.Equals(child.name, name, StringComparison.Ordinal))
            {
                return child;
            }
        }

        return null;
    }

    /// <summary>
    /// The tile's shape from the switch's surroundings (MatchTileRules.KindOf), with the switch's
    /// parent (the expanded tile's line, or the collapsed tile's small container). In both shapes
    /// T7UI's text goes right after the switch, so the number sits where the icon was (D-056).
    /// </summary>
    internal static MatchTileKind Shape(VisualElement conditionSwitch, out VisualElement? line)
    {
        line = conditionSwitch.hierarchy.parent;
        if (line is null)
        {
            return MatchTileKind.None;
        }

        VisualElement? background = ChildNamed(line, MatchTileNames.RatingBackground);
        bool ratingIsSibling = background is not null && background.TryCast<SIStyleSetter>() is not null;
        bool isClassOnChange = line.TryCast<SITemporaryClassOnChange>() is not null;
        return MatchTileRules.KindOf(isClassOnChange, ratingIsSibling);
    }

    /// <summary>The text T7UI added right after the anchor, or null.</summary>
    internal static SIText? FindText(VisualElement anchor)
    {
        VisualElement? parent = anchor.hierarchy.parent;
        if (parent is null)
        {
            return null;
        }

        VisualElement.Hierarchy hierarchy = parent.hierarchy;
        int index = hierarchy.IndexOf(anchor);
        if (index < 0 || index + 1 >= hierarchy.childCount)
        {
            return null;
        }

        VisualElement? next = hierarchy[index + 1];
        return next is not null && string.Equals(next.name, MatchTileNames.TextName, StringComparison.Ordinal) ? next.TryCast<SIText>() : null;
    }

    /// <summary>
    /// A new text for a tile of this kind: the game's rating text classes and the direct binding
    /// to the icon's own path. It starts hidden, so the game's icon shows until a value arrives.
    /// </summary>
    internal static SIText Create(MatchTileKind kind, BindingMethod<SIText> binding)
    {
        SIText text = new();
        text.name = MatchTileNames.TextName;
        IReadOnlyList<string> classes = MatchTileNames.ClassesFor(kind);
        int count = classes.Count;
        for (int i = 0; i < count; i++)
        {
            text.AddToClassList(classes[i]);
        }

        text.TextBinding = binding;
        text.style.display = MatchTileStyles.Hidden;
        return text;
    }

    /// <summary>Places the text right after the anchor, in the anchor's parent (never inside the switch).</summary>
    internal static void InsertAfter(VisualElement anchor, SIText text)
    {
        VisualElement parent = anchor.hierarchy.parent ?? throw new InvalidOperationException("the anchor has no parent");
        VisualElement.Hierarchy hierarchy = parent.hierarchy;
        int index = hierarchy.IndexOf(anchor);
        if (index < 0)
        {
            throw new InvalidOperationException("the anchor is not in its parent");
        }

        hierarchy.Insert(index + 1, text);
    }

    /// <summary>
    /// Takes the text out of its tile and gives the tile back its own look, each step tried on its
    /// own, so a failure leaves the game's icon showing, never a number over a hidden icon: the
    /// text hidden and empty, the icon's inline size and visibility cleared (when T7UI set them),
    /// the unbind, then the removal from the tree. Frame step only: it unbinds and changes the
    /// tree. Returns how many steps failed.
    /// </summary>
    internal static int Remove(MatchTileLink link)
    {
        return Restore(link.Text, link.Icon, link.IconHidden);
    }

    /// <summary>The same steps as <see cref="Remove"/> for a text found in a tile without a link (its state unknown, so the icon is cleared too).</summary>
    internal static int Restore(SIText text, VisualElement icon, bool clearIcon)
    {
        int failed = 0;
        failed += Try(static t => t.style.display = MatchTileStyles.Hidden, text);
        failed += Try(static t => t.SetText(string.Empty), text);
        if (clearIcon)
        {
            failed += Try(static i => ShowIcon(i.style), icon);
        }

        failed += Try(static t =>
        {
            if (IsBound(t.m_bindingHandler))
            {
                t.UnbindFromData();
            }
        }, text);
        failed += Try(static t => t.RemoveFromHierarchy(), text);
        return failed;
    }

    /// <summary>
    /// Hides the game's icon without touching its display, which the game's switch owns (D-055):
    /// no width, no height and invisible. The height matters in the collapsed tile, whose icon
    /// container stacks its children, so a hidden icon with its height pushed the number below it
    /// (P5 round 1, D-056).
    /// </summary>
    internal static void HideIcon(IStyle iconStyle)
    {
        iconStyle.maxWidth = MatchTileStyles.ZeroLength;
        iconStyle.maxHeight = MatchTileStyles.ZeroLength;
        iconStyle.visibility = MatchTileStyles.Invisible;
    }

    /// <summary>Clears T7UI's inline size and visibility from the game's icon.</summary>
    internal static void ShowIcon(IStyle iconStyle)
    {
        iconStyle.maxWidth = MatchTileStyles.ClearedLength;
        iconStyle.maxHeight = MatchTileStyles.ClearedLength;
        iconStyle.visibility = MatchTileStyles.ClearedVisibility;
    }

    /// <summary>True while the text is bound to data.</summary>
    internal static bool IsTextBound(SIText text)
    {
        return IsBound(text.m_bindingHandler);
    }

    /// <summary>True while the game's icon is bound to data, so its tile is bound.</summary>
    internal static bool IsIconBound(SIImage icon)
    {
        return IsBound(icon.m_bindingHandler);
    }

    private static bool IsBound(IBindingHandler? handler)
    {
        return handler is not null && handler.IsBound;
    }


    private static int Try<T>(Action<T> step, T target)
    {
        try
        {
            step(target);
            return 0;
        }
        catch (Exception)
        {
            return 1;
        }
    }

    private static VisualElement? FindNamed(VisualElement parent, string name, int depth, int maxDepth, bool rootOnly)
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

            if (string.Equals(child.name, name, StringComparison.Ordinal))
            {
                bool typed = rootOnly ? child.TryCast<BindingRoot>() is not null : child.TryCast<BindableSwitchElement>() is not null;
                if (typed)
                {
                    return child;
                }
            }

            if (depth + 1 < maxDepth)
            {
                VisualElement? found = FindNamed(child, name, depth + 1, maxDepth, rootOnly);
                if (found is not null)
                {
                    return found;
                }
            }
        }

        return null;
    }
}
