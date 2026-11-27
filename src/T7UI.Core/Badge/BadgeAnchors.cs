// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Badge;

/// <summary>
/// The element names the badge finds its places by (pillar 3: anchors by name, never by index
/// or offset). They come from the game's own templates on 27.1.1: the main menu template
/// MainMenu and the top bar template PrimaryNavigationBar.
/// </summary>
public static class BadgeAnchors
{
    /// <summary>The root element of the document that holds the game's UI.</summary>
    public const string Root = "MainUIDocument-container";

    /// <summary>The layer under the root that holds the main menu.</summary>
    public const string MainMenuLayer = "Menu";

    /// <summary>The layer under the root that holds the in-game top bar.</summary>
    public const string TopBarLayer = "MenuTitle";

    /// <summary>The main menu's row of header buttons (What's New, Preferences, More, Quit).</summary>
    public const string MainMenuHost = "button_container";

    /// <summary>The header that owns the main menu row; the game shows one of two headers.</summary>
    public const string MainMenuHeader = "fm-header";

    /// <summary>The other main menu header, shown when the game uses its FMC header.</summary>
    public const string MainMenuHeaderAlternative = "fmc-header";

    /// <summary>The right-aligned row of the top bar.</summary>
    public const string TopBarHost = "RightAlignedContainer";

    /// <summary>
    /// The game's group of search and menu buttons inside the top bar row. The badge goes into
    /// its row of bar buttons (<see cref="TopBarGroup"/>), or just before it when that row is
    /// missing; a row without it is not the top bar (other screens reuse the row name).
    /// </summary>
    public const string TopBarAnchor = "NonDiegeticContainer";

    /// <summary>
    /// The game's own row of top bar buttons (Search, FMpedia, the world and FM menus) inside
    /// <see cref="TopBarAnchor"/>, spelt as in the game's template. The badge goes first in it,
    /// so it is spaced like the game's own bar buttons (decision D-041). If a patch renames it,
    /// the badge goes just before the anchor group instead, as before.
    /// </summary>
    public const string TopBarGroup = "NonDiageticMenu";

    /// <summary>
    /// The top bar's layer that paints the club colour with the game's gradient element. It sits
    /// behind the bar's rows, not above the badge, so the badge's colour check looks for it among
    /// the earlier children of the badge's ancestors (decision D-041).
    /// </summary>
    public const string TopBarGradients = "Gradients";

    /// <summary>The name of T7UI's badge element, so it can be told apart in a UI dump.</summary>
    public const string BadgeName = "t7ui-badge";

    /// <summary>The name of T7UI's health panel element.</summary>
    public const string PanelName = "t7ui-health-panel";

    /// <summary>
    /// The game's layer the health panel is inserted just before. The game's menus, dialogs
    /// and loading screens are in this layer and the ones after it, so they draw over the
    /// panel (decision D-030).
    /// </summary>
    public const string PanelLayerBefore = "Overlay";

    /// <summary>The deepest level a host search goes below its layer; the hosts sit at about 10.</summary>
    public const int MaxSearchDepth = 32;

    /// <summary>The layer a place's host is searched in.</summary>
    public static string LayerOf(BadgePlace place)
    {
        return place == BadgePlace.MainMenu ? MainMenuLayer : TopBarLayer;
    }

    /// <summary>True for the main menu's header button row: the right name under either header.</summary>
    public static bool IsMainMenuHost(string? name, string? parentName)
    {
        return string.Equals(name, MainMenuHost, StringComparison.Ordinal)
            && (string.Equals(parentName, MainMenuHeader, StringComparison.Ordinal)
                || string.Equals(parentName, MainMenuHeaderAlternative, StringComparison.Ordinal));
    }

    /// <summary>
    /// The child index the badge is inserted at. On the main menu it goes last in the row and
    /// floats just right of it with absolute position, so it takes no space from the game's
    /// buttons (decision D-028); int.MaxValue means "after every child". In the top bar this is
    /// the fallback place, used only when the game's row of bar buttons is missing: just before
    /// the anchor group (decision D-041). A negative anchor index means the anchor was not found
    /// and gives -1 (no host).
    /// </summary>
    public static int InsertIndex(BadgePlace place, int anchorIndex)
    {
        if (place == BadgePlace.MainMenu)
        {
            return int.MaxValue;
        }

        return anchorIndex < 0 ? -1 : anchorIndex;
    }
}
