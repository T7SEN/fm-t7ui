// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;
using System.Text;

namespace T7UI.Core.Health;

/// <summary>
/// The English text of the badge, the health panel and the issue-form block (REQ-HEALTH-02,
/// REQ-HEALTH-05, REQ-HEALTH-07, REQ-REL-06). The icon and the words carry the state, so the
/// text reads the same without colour.
/// </summary>
public static class HealthText
{
    /// <summary>The product name every badge text starts with.</summary>
    public const string Product = "T7UI";

    private const string Tick = "\u2713";
    private const string Warning = "\u26A0";
    private const string Cross = "\u2717";
    private const string Question = "?";
    private const string Circle = "\u25CB";
    private const string DevMark = " (dev)";
    private const int HashLength = 7;

    /// <summary>The badge icon: "✓" (U+2713) Good, "⚠" (U+26A0) Warn, "✗" (U+2717) Bad.</summary>
    public static string Icon(BadgeLevel level)
    {
        return level switch
        {
            BadgeLevel.Good => Tick,
            BadgeLevel.Warn => Warning,
            BadgeLevel.Bad => Cross,
            _ => throw new ArgumentOutOfRangeException(nameof(level), level, null),
        };
    }

    /// <summary>The badge count, "Working/SwitchedOn", for example "8/9".</summary>
    public static string Count(HealthSummary summary)
    {
        return summary.Working.ToString(CultureInfo.InvariantCulture) + "/" + summary.SwitchedOn.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The whole badge text: "T7UI ✓ 9/9", "T7UI ⚠ 8/9", "T7UI ✗ 0/9".</summary>
    public static string Badge(HealthSummary summary)
    {
        return Product + " " + Icon(summary.Level) + " " + Count(summary);
    }

    /// <summary>The row icon: "✓" Ok, "✗" Disabled, "?" Unverified, "○" (U+25CB) Off.</summary>
    public static string KindIcon(HealthKind kind)
    {
        return kind switch
        {
            HealthKind.Ok => Tick,
            HealthKind.Disabled => Cross,
            HealthKind.Unverified => Question,
            HealthKind.Off => Circle,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
    }

    /// <summary>The state word: "OK", "not checked yet", "off", "disabled".</summary>
    public static string KindWord(HealthKind kind)
    {
        return kind switch
        {
            HealthKind.Ok => "OK",
            HealthKind.Unverified => "not checked yet",
            HealthKind.Off => "off",
            HealthKind.Disabled => "disabled",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
    }

    /// <summary>
    /// The panel line for one feature: icon, name (with " (dev)" added for a Dev feature),
    /// state word and, when disabled, the reason. For example "✓ Health badge: OK" or
    /// "✗ Staff table proof (dev): disabled: InvalidOperationException: T7UI test throw".
    /// </summary>
    public static string Row(FeatureRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return KindIcon(row.Health.Kind) + " " + RowText(row);
    }

    /// <summary>
    /// The panel line without its icon, for a panel that draws the icon on its own in the
    /// state colour: for example "Health badge: OK".
    /// </summary>
    public static string RowText(FeatureRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return DisplayName(row.Info) + ": " + KindWord(row.Health.Kind) + ReasonPart(row.Health);
    }

    /// <summary>
    /// Shortens an informational version such as "6.0.0-be.755+3fab71a1914132a1..." to at most
    /// seven characters after the "+" ("6.0.0-be.755+3fab71a"). Null or blank reads "unknown".
    /// </summary>
    public static string ShortVersion(string? informationalVersion)
    {
        if (string.IsNullOrWhiteSpace(informationalVersion))
        {
            return BuildId.Unknown;
        }

        string version = informationalVersion.Trim();
        int plus = version.IndexOf('+', StringComparison.Ordinal);
        if (plus < 0 || version.Length - plus - 1 <= HashLength)
        {
            return version;
        }

        return version[..(plus + 1 + HashLength)];
    }

    /// <summary>
    /// The block a user copies into the issue form, lines joined with "\n" and no trailing line
    /// break: "T7UI 0.0.1", "Game 27.1.1+2511875 (GamePass 0.9.2562.0)",
    /// "BepInEx 6.0.0-be.755+3fab71a", then one line per row: "id: word", plus ": reason" when
    /// disabled. A null build reads "Game unknown".
    /// </summary>
    public static string IssueText(string t7uiVersion, BuildId? build, string bepInExVersion, IReadOnlyList<FeatureRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        StringBuilder text = new();
        _ = text.Append(Product).Append(' ').Append(t7uiVersion);
        _ = text.Append("\nGame ");
        if (build is null)
        {
            _ = text.Append(BuildId.Unknown);
        }
        else
        {
            _ = text.Append(build.Product).Append(" (").Append(build.Store).Append(')');
        }

        _ = text.Append("\nBepInEx ").Append(bepInExVersion);
        foreach (FeatureRow row in rows)
        {
            _ = text.Append('\n').Append(row.Info.Id).Append(": ").Append(KindWord(row.Health.Kind)).Append(ReasonPart(row.Health));
        }

        return text.ToString();
    }

    // The name with the Dev mark, as the panel lists it.
    private static string DisplayName(FeatureInfo info)
    {
        return info.IsDev ? info.Name + DevMark : info.Name;
    }

    // ": reason" for a disabled feature; empty otherwise, and empty for a blank reason so no
    // line ends in a bare colon.
    private static string ReasonPart(FeatureHealth health)
    {
        return health.Kind == HealthKind.Disabled && !string.IsNullOrEmpty(health.Reason) ? ": " + health.Reason : string.Empty;
    }
}
