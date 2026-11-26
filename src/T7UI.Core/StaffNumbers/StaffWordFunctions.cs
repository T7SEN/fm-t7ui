// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffNumbers;

/// <summary>
/// The game's own anchors for staff attribute words on 27.1.1, by asset GUID and name: the visual
/// functions that turn a staff attribute level into a word, the data collection that holds the
/// bands and their words, and the column the word cells read (REQ-STAFF-03, REQ-CORE-06). GUIDs
/// are compared without regard to case.
/// </summary>
public static class StaffWordFunctions
{
    /// <summary>BindAndMapToText: the word function of the table and data-table word cells.</summary>
    public const string TableWordFunctionGuid = "e281793f1cc6505468b78ca3cc9222da";

    /// <summary>BindAndMapToTextWithColour: the word function of the scout assignment cells.</summary>
    public const string ScoutWordFunctionGuid = "7db0bcde6ef65b944b7da89aa864c4f9";

    /// <summary>NonPlayerAttributeDataCollection, the staff attribute bands and their words.</summary>
    public const string CollectionGuid = "6ca49d57d37736844bf51500ea465cca";

    /// <summary>The data collection's asset name.</summary>
    public const string CollectionName = "NonPlayerAttributeDataCollection";

    /// <summary>The translation column every staff word cell reads.</summary>
    public const string WordColumn = "TranslationNonGendered";

    // Unity names an instantiated copy of an asset this way.
    private const string CloneSuffix = "(Clone)";

    /// <summary>True for BindAndMapToText.</summary>
    public static bool IsTableWordFunction(string? assetGuid)
    {
        return string.Equals(assetGuid, TableWordFunctionGuid, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>True for BindAndMapToTextWithColour.</summary>
    public static bool IsScoutWordFunction(string? assetGuid)
    {
        return string.Equals(assetGuid, ScoutWordFunctionGuid, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>True for NonPlayerAttributeDataCollection.</summary>
    public static bool IsStaffCollection(string? assetGuid)
    {
        return string.Equals(assetGuid, CollectionGuid, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>True for the data collection's asset name, or an instantiated copy of it.</summary>
    public static bool IsCollectionName(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return false;
        }

        if (string.Equals(name, CollectionName, StringComparison.Ordinal))
        {
            return true;
        }

        return name.Length == CollectionName.Length + CloneSuffix.Length
            && name.StartsWith(CollectionName, StringComparison.Ordinal)
            && name.EndsWith(CloneSuffix, StringComparison.Ordinal);
    }
}
