// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Badge;
using T7UI.Core.Health;

using UnityEngine;
using UnityEngine.UIElements;

namespace T7UI.Badge;

/// <summary>
/// The health panel (REQ-HEALTH-05): one row per feature, then the issue-form block as
/// selectable text with Copy and Close buttons. It is a child of the game's UI root with
/// absolute position, so it never moves the game's layout, and sits below (or above) the badge
/// that opened it. It goes just before the game's Overlay layer, so the game's menus, dialogs
/// and loading screens draw over it (decision D-030). The clipboard is written only when Copy
/// is clicked. Main thread only.
/// </summary>
internal sealed class HealthPanel
{
    private const float Width = 440f;
    private const float Spacing = 8f;
    private const float BlockPadding = 6f;
    private const float RowIconGap = 4f;
    private const float MovedEnough = 0.5f;

    private readonly Action _onCopy;
    private readonly Action _onClose;

    private Il2CppSystem.Action? _copyClicked;
    private Il2CppSystem.Action? _closeClicked;
    private VisualElement? _frame;
    private VisualElement? _rows;
    private Label? _issue;
    private Button? _copy;
    private string _issueText = string.Empty;
    private float _left = float.NaN;
    private float _edge = float.NaN;
    private float _maxHeight = float.NaN;
    private float _width = float.NaN;
    private bool _above;

    internal HealthPanel(Action onCopy, Action onClose)
    {
        _onCopy = onCopy;
        _onClose = onClose;
    }

    /// <summary>The badge the open panel belongs to; null while closed.</summary>
    internal BadgeView? Anchor { get; private set; }

    internal bool IsOpen => Anchor is not null && _frame?.panel is not null;

    /// <summary>Adds the panel to the UI root under the badge; the caller fills it next with <see cref="Fill"/>.</summary>
    internal void Open(VisualElement root, BadgeView anchor)
    {
        VisualElement frame = _frame ?? Build();
        if (frame.parent is not null)
        {
            frame.RemoveFromHierarchy();
        }

        InsertBelowGameOverlays(root, frame);
        Anchor = anchor;
        _left = float.NaN;
        if (_copy is not null)
        {
            _copy.text = BadgeText.Copy;
        }
    }

    /// <summary>Takes the panel off the screen and keeps it for the next open.</summary>
    internal void Close()
    {
        Anchor = null;
        VisualElement? frame = _frame;
        if (frame is not null && frame.parent is not null)
        {
            frame.RemoveFromHierarchy();
        }
    }

    /// <summary>Writes the rows and the issue block; called when the panel opens and when the health changes.</summary>
    internal void Fill(IReadOnlyList<FeatureRow> rows, string issueText)
    {
        if (_rows is null || _issue is null)
        {
            return;
        }

        _rows.Clear();
        for (int i = 0; i < rows.Count; i++)
        {
            _rows.Add(NewRow(rows[i]));
        }

        _issueText = issueText;
        _issue.text = issueText;
        if (_copy is not null)
        {
            _copy.text = BadgeText.Copy;
        }
    }

    /// <summary>
    /// Keeps the panel next to its badge. Sets styles only when the place moved, so a still
    /// screen costs nothing but the check.
    /// </summary>
    internal void Follow(VisualElement root)
    {
        VisualElement? frame = _frame;
        VisualElement? badge = Anchor?.Element;
        if (frame is null || badge is null)
        {
            return;
        }

        Rect area = root.worldBound;
        Rect anchor = badge.worldBound;
        if (!PanelPlacement.TryPlace(
            anchor.m_XMin - area.m_XMin,
            anchor.m_YMin - area.m_YMin,
            anchor.m_Width,
            anchor.m_Height,
            area.m_Width,
            area.m_Height,
            Width,
            out PanelPlacement place))
        {
            return;
        }

        if (Near(place.Left, _left) && Near(place.Edge, _edge) && Near(place.MaxHeight, _maxHeight)
            && Near(place.Width, _width) && place.Above == _above)
        {
            return;
        }

        _left = place.Left;
        _edge = place.Edge;
        _maxHeight = place.MaxHeight;
        _width = place.Width;
        _above = place.Above;

        IStyle style = frame.style;
        style.left = place.Left;
        style.width = place.Width;
        style.maxHeight = place.MaxHeight;
        if (place.Above)
        {
            style.top = new StyleLength(StyleKeyword.Null);
            style.bottom = place.Edge;
        }
        else
        {
            style.bottom = new StyleLength(StyleKeyword.Null);
            style.top = place.Edge;
        }
    }

    /// <summary>Puts the issue block on the Windows clipboard; only ever called from the Copy click.</summary>
    internal void CopyToClipboard()
    {
        GUIUtility.systemCopyBuffer = _issueText;
        if (_copy is not null)
        {
            _copy.text = BadgeText.Copied;
        }
    }

    /// <summary>Closes and forgets every element (REQ-CORE-08). Never throws.</summary>
    internal void Drop()
    {
        try
        {
            Close();
        }
        catch (Exception)
        {
            // The panel may belong to a UI the game already destroyed; it is dropped anyway.
        }

        _frame = null;
        _rows = null;
        _issue = null;
        _copy = null;
        _issueText = string.Empty;
        Anchor = null;
    }

    // Just before the game's Overlay layer, by name. If a patch renames it, the panel goes last
    // instead, which still works but draws over the game's menus.
    private static void InsertBelowGameOverlays(VisualElement root, VisualElement frame)
    {
        VisualElement.Hierarchy children = root.hierarchy;
        int count = children.childCount;
        for (int i = 0; i < count; i++)
        {
            VisualElement? child = children[i];
            if (child is not null && string.Equals(child.name, BadgeAnchors.PanelLayerBefore, StringComparison.Ordinal))
            {
                children.Insert(i, frame);
                return;
            }
        }

        root.Add(frame);
    }

    private static bool Near(float a, float b)
    {
        return !float.IsNaN(b) && Math.Abs(a - b) < MovedEnough;
    }

    // One feature line: the state icon in its state colour, then the text, which wraps beside
    // the icon (decision D-041). Built when the panel opens or the health changes, never per frame.
    private static VisualElement NewRow(FeatureRow featureRow)
    {
        HealthKind kind = featureRow.Health.Kind;
        VisualElement line = new();
        line.style.flexDirection = FlexDirection.Row;
        line.style.alignItems = Align.FlexStart;
        line.style.marginBottom = 2f;

        Label icon = BadgeStyle.NewLabel(BadgeGlyphs.ForGameFont(HealthText.KindIcon(kind)), BadgePalette.RowIconColour(kind));
        icon.style.flexShrink = 0f;
        icon.style.marginRight = RowIconGap;
        line.Add(icon);

        Label text = BadgeStyle.NewLabel(BadgeGlyphs.ForGameFont(HealthText.RowText(featureRow)), BadgePalette.Text);
        text.style.whiteSpace = WhiteSpace.Normal;
        text.style.flexShrink = 1f;
        text.style.flexGrow = 1f;
        line.Add(text);
        return line;
    }

    private VisualElement Build()
    {
        VisualElement frame = new();
        frame.name = BadgeAnchors.PanelName;
        IStyle style = frame.style;
        style.position = Position.Absolute;
        style.flexDirection = FlexDirection.Column;
        style.width = Width;
        style.backgroundColor = BadgeStyle.ToUnityColour(BadgePalette.PanelSurface);
        BadgeStyle.Border(frame, 1f, BadgePalette.Border);
        BadgeStyle.Radius(frame, 4f);
        BadgeStyle.Padding(frame, Spacing, Spacing);

        Label title = BadgeStyle.NewLabel(BadgeText.PanelTitle, BadgePalette.Text);
        title.RemoveFromClassList(BadgeStyle.TextClass);
        title.AddToClassList(BadgeStyle.HeadingClass);
        title.style.marginBottom = Spacing;
        title.style.flexShrink = 0f;
        frame.Add(title);

        ScrollView scroll = new(ScrollViewMode.Vertical);
        scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
        scroll.verticalScrollerVisibility = ScrollerVisibility.Auto;
        scroll.style.flexShrink = 1f;
        scroll.style.flexGrow = 0f;
        frame.Add(scroll);

        VisualElement rows = new();
        rows.style.marginBottom = Spacing;
        scroll.Add(rows);

        Label heading = BadgeStyle.NewLabel(BadgeText.IssueHeading, BadgePalette.TextSoft);
        heading.style.whiteSpace = WhiteSpace.Normal;
        heading.style.marginBottom = 4f;
        scroll.Add(heading);

        Label issue = BadgeStyle.NewLabel(string.Empty, BadgePalette.TextSoft);
        issue.style.whiteSpace = WhiteSpace.Normal;
        issue.style.backgroundColor = BadgeStyle.ToUnityColour(BadgePalette.BlockSurface);
        BadgeStyle.Padding(issue, BlockPadding, BlockPadding);
        BadgeStyle.Radius(issue, 4f);
        issue.isSelectable = true;
        scroll.Add(issue);

        VisualElement buttons = new();
        buttons.style.flexDirection = FlexDirection.Row;
        buttons.style.justifyContent = Justify.FlexEnd;
        buttons.style.marginTop = Spacing;
        buttons.style.flexShrink = 0f;
        frame.Add(buttons);

        // Converted once and kept, so the game holds delegates that stay alive.
        _copyClicked ??= (Il2CppSystem.Action)_onCopy;
        _closeClicked ??= (Il2CppSystem.Action)_onClose;

        Button copy = BadgeStyle.NewGameButton(BadgeText.Copy);
        copy.style.marginRight = Spacing;
        copy.add_clicked(_copyClicked);
        buttons.Add(copy);

        Button close = BadgeStyle.NewGameButton(BadgeText.Close);
        close.add_clicked(_closeClicked);
        buttons.Add(close);

        _frame = frame;
        _rows = rows;
        _issue = issue;
        _copy = copy;
        return frame;
    }
}
