// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Health;

/// <summary>
/// The features Dev.SimulateMissingAnchors lists for a patch-day dry run (REQ-HEALTH-01,
/// REQ-CORE-05): each one switches itself off at start with <see cref="Reason"/>, through the
/// same path a real missing anchor takes. Only the user features of
/// <see cref="FeatureCatalogue"/> can be listed; the health badge cannot.
/// </summary>
public sealed class SimulatedAnchors
{
    /// <summary>
    /// The disabled reason of a listed feature. It says "simulated", so a dry run can never pass
    /// for a real failure on the badge, the panel, the report or in the log.
    /// </summary>
    public const string Reason = "anchors not found (simulated by Dev.SimulateMissingAnchors)";

    private const string UnknownLinePrefix = "T7UI dev: SimulateMissingAnchors ignores unknown feature ids: ";

    private SimulatedAnchors(string[] ids, string[] unknown)
    {
        // Read only, so a caller cannot change the lists through a cast.
        Ids = Array.AsReadOnly(ids);
        Unknown = Array.AsReadOnly(unknown);
    }

    /// <summary>The empty setting: no feature is listed.</summary>
    public static SimulatedAnchors None { get; } = new(Array.Empty<string>(), Array.Empty<string>());

    /// <summary>The listed features as catalogue ids, each once, in the order they were first named.</summary>
    public IReadOnlyList<string> Ids { get; }

    /// <summary>The names that are no user feature (the badge included), trimmed, each once, in order.</summary>
    public IReadOnlyList<string> Unknown { get; }

    /// <summary>True when at least one feature is listed.</summary>
    public bool Any => Ids.Count > 0;

    /// <summary>
    /// Reads the setting: names separated by commas, trimmed, empty names skipped, matched to the
    /// user feature ids without regard to case and written as the catalogue spells them.
    /// Repeated names count once. Null or blank text gives <see cref="None"/>.
    /// </summary>
    public static SimulatedAnchors Parse(string? setting)
    {
        if (string.IsNullOrWhiteSpace(setting))
        {
            return None;
        }

        List<string> ids = new();
        List<string> unknown = new();
        foreach (string part in setting.Split(','))
        {
            string name = part.Trim();
            if (name.Length == 0)
            {
                continue;
            }

            string? id = UserFeatureId(name);
            if (id is not null)
            {
                AddOnce(ids, id);
            }
            else
            {
                AddOnce(unknown, name);
            }
        }

        return ids.Count == 0 && unknown.Count == 0 ? None : new SimulatedAnchors(ids.ToArray(), unknown.ToArray());
    }

    /// <summary>
    /// The one warning line for names that are no user feature, for example
    /// "T7UI dev: SimulateMissingAnchors ignores unknown feature ids: x, y", with the names on one
    /// bounded line; null when every name is known.
    /// </summary>
    public string? UnknownLine()
    {
        return Unknown.Count == 0 ? null : UnknownLinePrefix + LogText.OneLine(string.Join(", ", Unknown));
    }

    // The catalogue's spelling of a user feature id, or null for the badge and any other name.
    private static string? UserFeatureId(string name)
    {
        IReadOnlyList<CatalogueEntry> entries = FeatureCatalogue.Switchable;
        for (int i = 0; i < entries.Count; i++)
        {
            string id = entries[i].Id;
            if (!string.Equals(id, FeatureCatalogue.Badge, StringComparison.Ordinal)
                && string.Equals(id, name, StringComparison.OrdinalIgnoreCase))
            {
                return id;
            }
        }

        return null;
    }

    private static void AddOnce(List<string> list, string name)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i], name, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }

        list.Add(name);
    }
}
