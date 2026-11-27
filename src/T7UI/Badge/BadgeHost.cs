// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Badge;
using T7UI.Core.Health;
using T7UI.Core.Settings;
using T7UI.Features;
using T7UI.Guard;
using T7UI.Settings;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace T7UI.Badge;

/// <summary>
/// The health badge and panel (REQ-HEALTH-02 to REQ-HEALTH-07, REQ-SET-07). The plugin's
/// behaviour calls <see cref="Tick"/> every frame through SafeHook.RunTool(FeatureTable.Badge,
/// ...), and the fail-safe calls <see cref="RemoveAll"/> to take everything back out.
/// </summary>
/// <remarks>
/// A frame with nothing new costs a switch check, a clock read and a health version read: no
/// allocation, no tree walk. Hosts are checked every half second; the UI is searched only when
/// a cached host is gone, at most once a second per place, and only inside that place's layer.
/// Text and colours change only when the health version changes or a badge is newly attached;
/// the top bar icon's colour also when the bar's colour behind it changes, read with the host
/// check (decision D-041).
/// Every click callback runs in the same tool guard. Main thread only.
/// </remarks>
internal static class BadgeHost
{
    private const double HostCheckSeconds = 0.5;
    private const double SearchSeconds = 1.0;
    private const int NoVersion = int.MinValue;

    // The top bar colour line is logged when the colour is first read and when it changes, at
    // most this often in a session, so a flickering read cannot fill the log.
    private const int MaxBackdropLines = 4;

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action ToggleMainMenu = ToggleMainMenuBody;
    private static readonly Action ToggleTopBar = ToggleTopBarBody;
    private static readonly Action ClosePanel = ClosePanelBody;
    private static readonly Action CopyIssue = CopyIssueBody;

    // The views call these from the game's click events; each runs inside the badge's tool guard.
    private static readonly BadgeView MainMenuBadge = new(BadgePlace.MainMenu, static () => Guarded(ToggleMainMenu));
    private static readonly BadgeView TopBarBadge = new(BadgePlace.TopBar, static () => Guarded(ToggleTopBar));
    private static readonly HealthPanel Panel = new(static () => Guarded(CopyIssue), static () => Guarded(ClosePanel));
    private static readonly PulseGate Pulse = new();
    private static readonly IntervalGate HostGate = new(HostCheckSeconds);
    private static readonly IntervalGate MainMenuSearch = new(SearchSeconds);
    private static readonly IntervalGate TopBarSearch = new(SearchSeconds);

    private static VisualElement? s_root;
    private static int s_shownVersion = NoVersion;
    private static int s_observedVersion = NoVersion;
    private static int s_panelVersion = NoVersion;
    private static bool s_built;
    private static bool s_loggedMainMenu;
    private static bool s_loggedTopBar;
    private static int s_backdropLines;

    /// <summary>Main thread, every frame, inside SafeHook.RunTool(FeatureTable.Badge, ...).</summary>
    internal static void Tick()
    {
        if (!FeatureTable.IsOn(FeatureTable.Badge))
        {
            if (s_built)
            {
                RemoveAll();
            }

            return;
        }

        float now = Time.unscaledTime;
        if (MainMenuBadge.IsPulsing)
        {
            MainMenuBadge.StepPulse(now);
        }

        if (TopBarBadge.IsPulsing)
        {
            TopBarBadge.StepPulse(now);
        }

        if (Panel.Anchor is not null)
        {
            CloseOnEscape();
        }

        if (HostGate.TryPass(now))
        {
            CheckHosts(now);
        }

        int version = FeatureTable.Health.Version;
        if (version != s_shownVersion)
        {
            Refresh(version, now);
        }
    }

    /// <summary>
    /// Takes the badge out of both places, closes the panel and clears every cache (REQ-CORE-08).
    /// Safe to call at any time and more than once; never throws.
    /// </summary>
    internal static void RemoveAll()
    {
        try
        {
            Panel.Drop();
        }
        catch (Exception)
        {
            // Each part is removed on its own, so one failure leaves the others to go.
        }

        try
        {
            MainMenuBadge.Drop();
        }
        catch (Exception)
        {
            // As above.
        }

        try
        {
            TopBarBadge.Drop();
        }
        catch (Exception)
        {
            // As above.
        }

        s_root = null;
        s_shownVersion = NoVersion;
        s_panelVersion = NoVersion;
        HostGate.Reset();
        MainMenuSearch.Reset();
        TopBarSearch.Reset();
        s_built = false;
    }

    private static void Guarded(Action body)
    {
        _ = SafeHook.RunTool(FeatureTable.Badge, body);
    }

    private static void ToggleMainMenuBody()
    {
        Toggle(MainMenuBadge);
    }

    private static void ToggleTopBarBody()
    {
        Toggle(TopBarBadge);
    }

    private static void ClosePanelBody()
    {
        Panel.Close();
    }

    private static void CopyIssueBody()
    {
        Panel.CopyToClipboard();
    }

    // Escape is only observed, never consumed, so the game still gets it. No other key is read.
    private static void CloseOnEscape()
    {
        Keyboard? keyboard = Keyboard.current;
        if (keyboard is not null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Panel.Close();
        }
    }

    private static void CheckHosts(float now)
    {
        bool attached = Keep(MainMenuBadge, T7UISettings.BadgeOnMainMenu.Value, MainMenuSearch, now);
        attached |= Keep(TopBarBadge, T7UISettings.BadgeInGame.Value, TopBarSearch, now);
        if (TopBarBadge.IsAttached && TopBarBadge.RefreshBackdrop(out RgbaColour? start, out RgbaColour? end))
        {
            LogBackdrop(start, end);
        }

        if (attached)
        {
            // A newly attached badge shows the current state at once.
            s_shownVersion = NoVersion;
        }

        if (Panel.Anchor is null)
        {
            return;
        }

        VisualElement? root = s_root;
        if (!Panel.Anchor.IsAttached || root is null || root.panel is null)
        {
            Panel.Close();
            return;
        }

        Panel.Follow(root);
    }

    // True when the badge was attached to a new host in this call.
    private static bool Keep(BadgeView view, bool wanted, IntervalGate search, float now)
    {
        if (!wanted)
        {
            view.Detach();
            return false;
        }

        if (view.IsAttached)
        {
            return MoveIntoTopBarGroup(view);
        }

        // The cached host is gone (another screen, or the game rebuilt it): drop it first.
        view.Detach();
        if (!search.TryPass(now))
        {
            return false;
        }

        VisualElement? root = Root();
        if (root is null)
        {
            return false;
        }

        VisualElement? host = HostFinder.FindHost(root, view.Place, out int index);
        if (host is null)
        {
            return false;
        }

        view.AttachTo(host, index);
        s_built = true;
        FeatureTable.MarkOk(FeatureTable.Badge);
        LogFirstShow(view.Place);
        return true;
    }

    // A top bar badge placed in the fallback row moves into the game's own row of bar buttons
    // once that row is there (decision D-041). True when it moved.
    private static bool MoveIntoTopBarGroup(BadgeView view)
    {
        VisualElement? host = view.Host;
        if (view.Place != BadgePlace.TopBar || host is null || HostFinder.IsTopBarGroup(host))
        {
            return false;
        }

        VisualElement? group = HostFinder.FindTopBarGroup(host);
        if (group is null)
        {
            return false;
        }

        view.AttachTo(group, 0);
        return true;
    }

    private static VisualElement? Root()
    {
        VisualElement? root = s_root;
        if (root is not null && root.panel is not null)
        {
            return root;
        }

        s_root = HostFinder.FindRoot();
        return s_root;
    }

    private static void Refresh(int version, float now)
    {
        s_shownVersion = version;
        bool menuShown = MainMenuBadge.IsAttached;
        bool topShown = TopBarBadge.IsAttached;
        bool panelOpen = Panel.IsOpen;
        if (!menuShown && !topShown && !panelOpen)
        {
            return;
        }

        if (menuShown || topShown)
        {
            // A settings reload in the same frame as an attach can clear the proof after it
            // was given; a shown badge gives it again. No change, no new version.
            FeatureTable.MarkOk(FeatureTable.Badge);
        }

        HealthSummary summary = FeatureTable.Health.Summary();
        if (menuShown)
        {
            MainMenuBadge.Show(summary);
        }

        if (topShown)
        {
            TopBarBadge.Show(summary);
        }

        // The pulse gate sees only states a visible badge shows (REQ-HEALTH-04).
        if ((menuShown || topShown) && version != s_observedVersion)
        {
            s_observedVersion = version;
            if (Pulse.Observe(summary.Level))
            {
                if (menuShown)
                {
                    MainMenuBadge.StartPulse(now);
                }

                if (topShown)
                {
                    TopBarBadge.StartPulse(now);
                }
            }
        }

        if (panelOpen && version != s_panelVersion)
        {
            FillPanel(version);
        }
    }

    private static void FillPanel(int version)
    {
        s_panelVersion = version;
        IReadOnlyList<FeatureRow> rows = FeatureTable.Health.Rows();
        string issue = HealthText.IssueText(Plugin.Version, Plugin.Build, Plugin.BepInExVersion, rows);
        Panel.Fill(rows, issue);
    }

    private static void Toggle(BadgeView view)
    {
        if (ReferenceEquals(Panel.Anchor, view) && Panel.IsOpen)
        {
            Panel.Close();
            return;
        }

        VisualElement? root = Root();
        if (root is null || !view.IsAttached)
        {
            return;
        }

        Panel.Open(root, view);
        s_built = true;
        FillPanel(FeatureTable.Health.Version);
        Panel.Follow(root);
    }

    private static void LogBackdrop(RgbaColour? start, RgbaColour? end)
    {
        if (s_backdropLines >= MaxBackdropLines)
        {
            return;
        }

        s_backdropLines++;
        Plugin.L.LogInfo(BadgeText.BackdropLine(start, end));
    }

    private static void LogFirstShow(BadgePlace place)
    {
        if (place == BadgePlace.MainMenu ? s_loggedMainMenu : s_loggedTopBar)
        {
            return;
        }

        if (place == BadgePlace.MainMenu)
        {
            s_loggedMainMenu = true;
        }
        else
        {
            s_loggedTopBar = true;
        }

        Plugin.L.LogInfo(BadgeText.ShownLine(place));
    }
}
