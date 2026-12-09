// SPDX-License-Identifier: GPL-3.0-only
using System.Runtime.CompilerServices;

using Il2CppInterop.Runtime.InteropTypes;

using SI.Bindable;

using T7UI.Core.Squad;

using UnityEngine.UIElements;

namespace T7UI.Features.SquadCells;

/// <summary>
/// Finds the game's element in a squad cell, and makes, places and takes away the text T7UI adds
/// next to it (REQ-SQUAD-01 to REQ-SQUAD-04, REQ-SQUAD-06). The text is the game's own SIText
/// with the game's table text classes and a direct binding to the value the game's element in
/// that cell binds, so the game binds, updates and recycles it with the row. The bindings are
/// built once per kind into fresh boxes kept for the session, and reach a text only through the
/// game's TextBinding setter (D-016, D-038). The game's element is found by its template name and
/// place, never by its text, so every game language works.
/// </summary>
internal static class SquadTexts
{
    // The game's element sits at most this deep inside a cell (cell, template container,
    // component, visible switch, container, element).
    private const int MaxCellDepth = 8;

    private static readonly List<Il2CppObjectBase> Kept = new();
    private static readonly BindingMethod<SIText>?[] Bindings = new BindingMethod<SIText>?[(int)SquadCellKind.MoraleIcon + 1];

    private static StyleEnum<DisplayStyle>? s_hidden;
    private static StyleEnum<DisplayStyle>? s_cleared;
    private static StyleEnum<Visibility>? s_invisible;
    private static StyleEnum<Visibility>? s_visibilityCleared;

    /// <summary>The inline display that hides an element; made once, the setter copies it.</summary>
    internal static StyleEnum<DisplayStyle> HiddenDisplay => s_hidden ??= new StyleEnum<DisplayStyle>(DisplayStyle.None);

    /// <summary>No inline display: the element takes its display from the game's classes again.</summary>
    internal static StyleEnum<DisplayStyle> ClearedDisplay => s_cleared ??= new StyleEnum<DisplayStyle>(StyleKeyword.Null);

    /// <summary>
    /// An inline hidden visibility for a Morale icon T7UI always hides: the game's icon code sets
    /// the icon's display again when its value arrives, and in the icon-plus-word column a minimum
    /// width from the icon's own class keeps it drawn at its size despite the zero maximum width
    /// (final in-game round, 2026-11-29). Made once; the setter copies it.
    /// </summary>
    internal static StyleEnum<Visibility> HiddenVisibility => s_invisible ??= new StyleEnum<Visibility>(Visibility.Hidden);

    /// <summary>No inline visibility: the icon takes it from the game's classes again.</summary>
    internal static StyleEnum<Visibility> ClearedVisibility => s_visibilityCleared ??= new StyleEnum<Visibility>(StyleKeyword.Null);

    /// <summary>
    /// An inline maximum width of 0, which keeps a hidden icon at no width even when the game's
    /// icon code shows the icon again after its value arrives (a cell filled after it was made,
    /// P4 round 1). Made once in <see cref="Prepare"/>; the setter copies it.
    /// </summary>
    internal static StyleLength ZeroWidth { get; private set; }

    /// <summary>No inline maximum width: the icon takes its size from the game's classes again.</summary>
    internal static StyleLength ClearedWidth { get; private set; }

    /// <summary>
    /// True when the morale word place runs: its game element type was resolved at install. When
    /// false, the icon-only Morale column stays as the game shows it and everything else runs.
    /// </summary>
    internal static bool MoraleWordOn { get; set; }

    /// <summary>True when T7UI changes cells of this kind in this session: every kind but the morale word when its place is skipped.</summary>
    internal static bool IsKindOn(SquadCellKind kind)
    {
        return kind != SquadCellKind.MoraleWord || MoraleWordOn;
    }

    /// <summary>
    /// Builds the direct binding of every kind in use once. Called by Install; a failure here
    /// fails the install with its reason, before any table is changed.
    /// </summary>
    internal static void Prepare()
    {
        Prepare(SquadCellKind.Condition);
        Prepare(SquadCellKind.Sharpness);
        Prepare(SquadCellKind.Fatigue);
        if (MoraleWordOn)
        {
            Prepare(SquadCellKind.MoraleWord);
        }

        Prepare(SquadCellKind.MoraleIcon);
        _ = HiddenDisplay;
        _ = ClearedDisplay;
        _ = HiddenVisibility;
        _ = ClearedVisibility;
        ZeroWidth = new StyleLength(0f);
        ClearedWidth = new StyleLength(StyleKeyword.Null);
    }

    /// <summary>
    /// The game's element in a cell of this kind, or null when the cell does not have it:
    /// Condition SIImage#ConditionIcon in VisualElement#Content; Sharpness and Fatigue the SIImage
    /// directly in the icon container; MoraleWord SIStyleSetter#Image in VisualElement#Morale.
    /// </summary>
    internal static VisualElement? FindGameElement(VisualElement cell, SquadCellKind kind, out SIImage? image, out SIStyleSetter? setter)
    {
        return Find(cell, kind, 0, out image, out setter);
    }

    /// <summary>The text T7UI added next to the game's element, or null.</summary>
    internal static SIText? FindText(VisualElement element)
    {
        VisualElement? parent = element.hierarchy.parent;
        if (parent is null)
        {
            return null;
        }

        VisualElement.Hierarchy hierarchy = parent.hierarchy;
        int index = hierarchy.IndexOf(element);
        if (index < 0 || index + 1 >= hierarchy.childCount)
        {
            return null;
        }

        VisualElement? next = hierarchy[index + 1];
        return next is not null && string.Equals(next.name, SquadCellNames.TextName, StringComparison.Ordinal) ? next.TryCast<SIText>() : null;
    }

    /// <summary>
    /// A new text for a cell of this kind: the game's table text classes and the kind's direct
    /// binding. A value text starts hidden, so the game's element shows until a value arrives.
    /// </summary>
    internal static SIText Create(SquadCellKind kind)
    {
        BindingMethod<SIText> binding = Bindings[(int)kind] ?? throw new InvalidOperationException("no binding prepared for " + kind.ToString());
        SIText text = new();
        text.name = SquadCellNames.TextName;
        foreach (string styleClass in SquadCellNames.ClassesFor(kind))
        {
            text.AddToClassList(styleClass);
        }

        text.TextBinding = binding;

        // A value text shows once a value arrives; the marker of the icon-plus-word Morale column
        // never shows (the game's own word stays next to the hidden icon).
        if (SquadColumns.HasValueRule(kind) || kind == SquadCellKind.MoraleIcon)
        {
            text.style.display = HiddenDisplay;
        }

        return text;
    }

    /// <summary>Places the text right after the game's element, in the same parent.</summary>
    internal static void InsertAfter(VisualElement element, SIText text)
    {
        VisualElement parent = element.hierarchy.parent ?? throw new InvalidOperationException("the game element has no parent");
        VisualElement.Hierarchy hierarchy = parent.hierarchy;
        int index = hierarchy.IndexOf(element);
        if (index < 0)
        {
            throw new InvalidOperationException("the game element is not in its parent");
        }

        hierarchy.Insert(index + 1, text);
    }

    /// <summary>
    /// Takes a T7UI text out of its cell and gives the game's element its own display back, in
    /// three steps, each tried on its own: first the safe display (the text hidden and empty, the
    /// icon's inline display cleared when clearIcon is true), then the unbind, then the removal
    /// from the tree. A failure after the first step leaves the game's icon showing, never a
    /// number over a hidden icon. Frame step only: it unbinds and changes the tree. False when
    /// any step failed.
    /// </summary>
    internal static bool Remove(SIText text, VisualElement element, SquadCellKind kind, bool clearIcon)
    {
        bool ok = true;
        try
        {
            text.style.display = HiddenDisplay;
        }
        catch (Exception)
        {
            ok = false;
        }

        try
        {
            text.SetText(string.Empty);
        }
        catch (Exception)
        {
            ok = false;
        }

        try
        {
            if (clearIcon)
            {
                IStyle style = element.style;
                style.display = ClearedDisplay;
                style.maxWidth = ClearedWidth;
                if (SquadColumns.HidesIconAlways(kind))
                {
                    // Set only on the Morale icons T7UI always hides, so only cleared there.
                    style.minWidth = ClearedWidth;
                    style.visibility = ClearedVisibility;
                }
            }
        }
        catch (Exception)
        {
            ok = false;
        }

        try
        {
            if (IsTextBound(text))
            {
                text.UnbindFromData();
            }
        }
        catch (Exception)
        {
            ok = false;
        }

        try
        {
            text.RemoveFromHierarchy();
        }
        catch (Exception)
        {
            ok = false;
        }

        return ok;
    }

    /// <summary>True while the game's element of the link is bound to data, so its row is bound.</summary>
    internal static bool IsElementBound(SquadCellLink link)
    {
        if (link.IconImage is not null)
        {
            return IsBound(link.IconImage.m_bindingHandler);
        }

        return link.IconSetter is not null && IsSetterBound(link.IconSetter);
    }

    // On its own and never inlined: the setter's handler is the morale word's own anchor. If a
    // game patch moves it, only a call with a setter fails, and every other squad cell still
    // binds (seen on 27.2.0, where the handler moved into SIStyleSetterCore).
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsSetterBound(SIStyleSetter setter)
    {
        SIStyleSetterCore? core = setter.m_core;
        return core is not null && IsBound(core.m_bindingHandler);
    }

    /// <summary>True while the text is bound to data.</summary>
    internal static bool IsTextBound(SIText text)
    {
        return IsBound(text.m_bindingHandler);
    }

    private static bool IsBound(IBindingHandler? handler)
    {
        return handler is not null && handler.IsBound;
    }

    private static void Prepare(SquadCellKind kind)
    {
        Bindings[(int)kind] ??= BuildDirect(SquadColumns.TextPath(kind));
    }

    // A direct binding of the path in a fresh box, written once and kept for the session; texts
    // only ever receive it through the game's TextBinding setter, which copies it with the game's
    // own write barriers.
    private static BindingMethod<SIText> BuildDirect(string path)
    {
        BindingMethod<SIText> method = new();
        DirectBinding direct = method.m_direct;
        BindingPath bindingPath = BindingPath.Create(path);
        direct.Path = bindingPath;
        method.m_kind = BindingMethodKind.Direct;
        method.m_direct = direct;
        Kept.Add(bindingPath);
        Kept.Add(direct);
        Kept.Add(method);
        return method;
    }

    private static VisualElement? Find(VisualElement parent, SquadCellKind kind, int depth, out SIImage? image, out SIStyleSetter? setter)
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

            if (Matches(parent, child, kind, out image, out setter))
            {
                return child;
            }

            if (depth < MaxCellDepth)
            {
                VisualElement? found = Find(child, kind, depth + 1, out image, out setter);
                if (found is not null)
                {
                    return found;
                }
            }
        }

        image = null;
        setter = null;
        return null;
    }

    private static bool Matches(VisualElement parent, VisualElement child, SquadCellKind kind, out SIImage? image, out SIStyleSetter? setter)
    {
        image = null;
        setter = null;
        switch (kind)
        {
            case SquadCellKind.Condition:
                image = child.TryCast<SIImage>();
                return image is not null
                    && string.Equals(child.name, SquadCellNames.ConditionIcon, StringComparison.Ordinal)
                    && string.Equals(parent.name, SquadCellNames.ConditionContainer, StringComparison.Ordinal);
            case SquadCellKind.Sharpness:
            case SquadCellKind.Fatigue:
                image = child.TryCast<SIImage>();
                return image is not null && parent.ClassListContains(SquadCellNames.IconContainerClass);
            case SquadCellKind.MoraleWord when MoraleWordOn:
                setter = child.TryCast<SIStyleSetter>();
                return setter is not null
                    && string.Equals(child.name, SquadCellNames.MoraleIcon, StringComparison.Ordinal)
                    && string.Equals(parent.name, SquadCellNames.MoraleContainer, StringComparison.Ordinal);
            case SquadCellKind.MoraleIcon:
                // PlayerMoraleCell: VisualElement#Morale holds the game's SIImage icon, then its word.
                image = child.TryCast<SIImage>();
                return image is not null && string.Equals(parent.name, SquadCellNames.MoraleContainer, StringComparison.Ordinal);
            default:
                return false;
        }
    }
}
