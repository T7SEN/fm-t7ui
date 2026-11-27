// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Badge;
using T7UI.Core.Health;
using T7UI.Core.Settings;

using UnityEngine;
using UnityEngine.UIElements;

namespace T7UI.Badge;

/// <summary>
/// One badge (REQ-HEALTH-02, REQ-HEALTH-03, REQ-HEALTH-07): "T7UI", the level icon and the
/// count. It takes the look of the game's own buttons next to it (decision D-029): in the top
/// bar a bar button like Search, whose text follows the bar's light or dark club colours; on
/// the main menu a header button like Quit. Only the icon has a colour of its own, and in the
/// top bar only where that colour stands out from the bar; otherwise the icon takes the bar's
/// text colour (decision D-041). In the top bar it goes first in the game's own row of bar
/// buttons, before Search (D-041); on the main menu it floats just right of the header row
/// with absolute position, so it takes no space from the game's buttons (decision D-028). The
/// element is built once and moved to a new host when the game rebuilds its screen. Main
/// thread only.
/// </summary>
internal sealed class BadgeView
{
    private const float IconGap = 4f;

    // The game's regular gap (--global-gap-regular), between the header row and the badge.
    private const float MainMenuGap = 8f;

    private readonly Action _onClick;

    private Il2CppSystem.Action? _clicked;
    private Button? _button;
    private Label? _icon;
    private Label? _count;
    private VisualElement? _host;
    private float _pulseStart;
    private bool _pulsing;
    private BadgeLevel? _level;
    private RgbaColour? _backdropStart;
    private RgbaColour? _backdropEnd;
    private bool _backdropRead;

    internal BadgeView(BadgePlace place, Action onClick)
    {
        Place = place;
        _onClick = onClick;
    }

    internal BadgePlace Place { get; }

    /// <summary>The pill element while it is attached; the panel anchors to it.</summary>
    internal VisualElement? Element => IsAttached ? _button : null;

    /// <summary>True while the pill is in its host and the host is on screen.</summary>
    internal bool IsAttached
    {
        get
        {
            if (_button is null || _host is null || !HostFinder.IsShown(_host) || _button.panel is null)
            {
                return false;
            }

            VisualElement? parent = _button.parent;
            return parent is not null && parent.Pointer == _host.Pointer;
        }
    }

    internal bool IsPulsing => _pulsing;

    /// <summary>The element the badge was last attached to; null after a detach.</summary>
    internal VisualElement? Host => _host;

    /// <summary>Builds the pill if needed and inserts it into the host at the index.</summary>
    internal void AttachTo(VisualElement host, int index)
    {
        Button button = _button ?? Build();
        Detach();
        VisualElement.Hierarchy children = host.hierarchy;
        int count = children.childCount;
        children.Insert(Math.Clamp(index, 0, count), button);
        _host = host;

        // In the game's own row of bar buttons the spacing is the row's; the fallback row
        // before the anchor group needs the game's regular gap.
        button.EnableInClassList(BadgeStyle.GapRightClass, Place == BadgePlace.TopBar && !HostFinder.IsTopBarGroup(host));
    }

    /// <summary>Shows a health summary: text and icon colour only, set when the state changed.</summary>
    internal void Show(HealthSummary summary)
    {
        if (_icon is null || _count is null)
        {
            return;
        }

        _icon.text = BadgeGlyphs.ForGameFont(HealthText.Icon(summary.Level));
        _count.text = HealthText.Count(summary);
        _level = summary.Level;
        ApplyIconColour();
    }

    /// <summary>
    /// Top bar only: reads the bar's colour behind the badge at both ends of the game's gradient
    /// and colours the icon again when it changed (decision D-041). Called every half second
    /// while the badge is attached, so a bar coloured after the badge arrived is still seen. True
    /// when the colour was read for the first time or changed; a colour is null when not readable.
    /// </summary>
    internal bool RefreshBackdrop(out RgbaColour? start, out RgbaColour? end)
    {
        start = _backdropStart;
        end = _backdropEnd;
        VisualElement? host = _host;
        if (Place != BadgePlace.TopBar || host is null)
        {
            return false;
        }

        BarBackdrop.Read(host, out RgbaColour? nowStart, out RgbaColour? nowEnd);
        if (_backdropRead && Nullable.Equals(nowStart, _backdropStart) && Nullable.Equals(nowEnd, _backdropEnd))
        {
            return false;
        }

        _backdropRead = true;
        _backdropStart = nowStart;
        _backdropEnd = nowEnd;
        start = nowStart;
        end = nowEnd;
        ApplyIconColour();
        return true;
    }

    internal void StartPulse(float now)
    {
        if (_button is null)
        {
            return;
        }

        _pulseStart = now;
        _pulsing = true;
    }

    /// <summary>One pulse step; runs only while a pulse is on, then clears the scale again.</summary>
    internal void StepPulse(float now)
    {
        if (!_pulsing || _button is null)
        {
            _pulsing = false;
            return;
        }

        double elapsed = now - _pulseStart;
        if (PulseCurve.IsOver(elapsed))
        {
            _pulsing = false;
            _button.style.scale = new StyleScale(StyleKeyword.Null);
            return;
        }

        float scale = PulseCurve.ScaleAt(elapsed);
        _button.style.scale = new StyleScale(new Vector2 { x = scale, y = scale });
    }

    /// <summary>Takes the pill out of its host and keeps it for the next host.</summary>
    internal void Detach()
    {
        _host = null;
        Button? button = _button;
        if (button is null)
        {
            return;
        }

        StopPulse(button);
        if (button.parent is not null)
        {
            button.RemoveFromHierarchy();
        }
    }

    /// <summary>Takes the pill out and forgets it (REQ-CORE-08). Never throws.</summary>
    internal void Drop()
    {
        try
        {
            Detach();
        }
        catch (Exception)
        {
            // The element may belong to a panel the game already destroyed; it is dropped anyway.
        }

        _button = null;
        _icon = null;
        _count = null;
        _host = null;
        _pulsing = false;
        _level = null;
        _backdropStart = null;
        _backdropEnd = null;
        _backdropRead = false;
    }

    // The state colour on the main menu, whose button surface every state colour reads on; in
    // the top bar the state colour only where it stands out from the bar, otherwise no inline
    // colour, so the icon takes the bar's text colour from its game class.
    private void ApplyIconColour()
    {
        if (_icon is null || _level is not { } level)
        {
            return;
        }

        RgbaColour? colour = Place == BadgePlace.TopBar
            ? BadgePalette.IconColourOn(level, _backdropStart, _backdropEnd)
            : BadgePalette.IconColour(level);
        _icon.style.color = colour is { } shade
            ? new StyleColor(BadgeStyle.ToUnityColour(shade))
            : new StyleColor(StyleKeyword.Null);
    }


    private void StopPulse(Button button)
    {
        if (_pulsing)
        {
            _pulsing = false;
            button.style.scale = new StyleScale(StyleKeyword.Null);
        }
    }

    private Button Build()
    {
        Button button = new();
        button.name = BadgeAnchors.BadgeName;

        // A focused button would react to Enter and arrow keys; T7UI takes no key from the game.
        button.focusable = false;
        button.RemoveFromClassList(BadgeStyle.UnityButtonClass);
        button.AddToClassList(BadgeStyle.ClickCursorClass);
        string textClass;
        if (Place == BadgePlace.TopBar)
        {
            button.AddToClassList(BadgeStyle.TopBarButtonClass);
            textClass = BadgeStyle.TopBarTextClass;
        }
        else
        {
            button.AddToClassList(BadgeStyle.GameButtonClass);
            button.AddToClassList(BadgeStyle.MediumHeightClass);
            textClass = BadgeStyle.PrimaryTextClass;
            FloatRightOfHost(button.style);
        }

        button.text = string.Empty;
        IStyle style = button.style;
        style.flexDirection = FlexDirection.Row;
        style.alignItems = Align.Center;
        style.alignSelf = Align.Center;
        style.flexShrink = 0f;
        style.flexGrow = 0f;
        style.minHeight = BadgeStyle.MinClickHeight;

        Label product = NewPart(HealthText.Product, textClass);
        Label icon = NewPart(string.Empty, textClass);
        icon.style.marginLeft = IconGap;
        icon.style.marginRight = IconGap;
        Label count = NewPart(string.Empty, textClass);
        button.Add(product);
        button.Add(icon);
        button.Add(count);

        // Converted once and kept, so the game holds a delegate that stays alive (coding patterns section 5).
        _clicked ??= (Il2CppSystem.Action)_onClick;
        button.add_clicked(_clicked);

        _button = button;
        _icon = icon;
        _count = count;
        return button;
    }

    // Out of the row's flow: placed just past the row's right edge, at the row's top, so the
    // row keeps all its width for the game's own buttons.
    private static void FloatRightOfHost(IStyle style)
    {
        style.position = Position.Absolute;
        style.left = Length.Percent(100f);
        style.top = 0f;
        style.marginLeft = MainMenuGap;
    }

    // The icon's own level colour, when it has one, is set inline in Show and wins over the class colour.
    private static Label NewPart(string text, string colourClass)
    {
        Label label = BadgeStyle.NewThemedLabel(text, colourClass);
        label.AddToClassList(BadgeStyle.NoWrapClass);
        label.style.whiteSpace = WhiteSpace.NoWrap;
        label.pickingMode = PickingMode.Ignore;
        return label;
    }
}
