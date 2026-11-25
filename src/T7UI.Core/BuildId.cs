// SPDX-License-Identifier: GPL-3.0-only
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace T7UI.Core;

/// <summary>
/// The game build T7UI runs on: the product version, the store it came from, and the
/// product version in a form that is safe inside a file name.
/// </summary>
public sealed record BuildId(string Product, string Store, string FileSafe)
{
    /// <summary>The value shown for anything that could not be read.</summary>
    public const string Unknown = "unknown";

    private const string SteamOrEpic = "Steam/Epic";
    private const string GamePassPrefix = "GamePass ";

    /// <summary>
    /// Builds the id from the game library's product version and, for Game Pass, the package
    /// version from appxmanifest.xml. Steam and Epic installs have no manifest.
    /// </summary>
    public static BuildId Create(string? productVersion, string? appxVersion)
    {
        string product = string.IsNullOrWhiteSpace(productVersion) ? Unknown : productVersion.Trim();
        string store = string.IsNullOrWhiteSpace(appxVersion) ? SteamOrEpic : GamePassPrefix + appxVersion.Trim();
        return new BuildId(product, store, ToFileSafe(product));
    }

    /// <summary>
    /// Builds the id from what the game folder holds. <paramref name="manifestXml"/> is null when
    /// the folder has no appxmanifest.xml (Steam, Epic) and the file's text otherwise, or an
    /// empty string when the file exists but could not be read. A manifest that exists but
    /// gives no version is still a Game Pass install, so the store reads "GamePass unknown"
    /// rather than a wrong store.
    /// </summary>
    public static BuildId FromGameFiles(string? productVersion, string? manifestXml)
    {
        if (manifestXml is null)
        {
            return Create(productVersion, null);
        }

        return Create(productVersion, ReadAppxVersion(manifestXml) ?? Unknown);
    }

    /// <summary>
    /// Reads the Identity Version from an appxmanifest.xml text. Returns null when the text is
    /// not valid XML or has no Identity version.
    /// </summary>
    public static string? ReadAppxVersion(string manifestXml)
    {
        ArgumentNullException.ThrowIfNull(manifestXml);

        // The manifest never needs a DTD; refusing one keeps entity expansion out.
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
        try
        {
            using var text = new StringReader(manifestXml);
            using var reader = XmlReader.Create(text, settings);
            XDocument document = XDocument.Load(reader);
            foreach (XElement element in document.Descendants())
            {
                // Matched by local name so any manifest schema version works.
                if (element.Name.LocalName == "Identity")
                {
                    string? version = (string?)element.Attribute("Version");
                    return string.IsNullOrWhiteSpace(version) ? null : version.Trim();
                }
            }

            return null;
        }
        catch (XmlException)
        {
            return null;
        }
    }

    private static string ToFileSafe(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (char c in value)
        {
            builder.Append(IsFileSafe(c) ? c : '-');
        }

        return builder.ToString();
    }

    private static bool IsFileSafe(char c)
    {
        return (c >= 'A' && c <= 'Z')
            || (c >= 'a' && c <= 'z')
            || (c >= '0' && c <= '9')
            || c == '.'
            || c == '_'
            || c == '-';
    }
}
