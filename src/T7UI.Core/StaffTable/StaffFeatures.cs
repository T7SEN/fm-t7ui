// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffTable;

/// <summary>The feature ids of the two staff features, as the feature catalogue lists them.</summary>
public static class StaffFeatures
{
    /// <summary>The id of staff-numbers.</summary>
    public const string NumbersId = "staff-numbers";

    /// <summary>The id of staff-search.</summary>
    public const string SearchId = "staff-search";

    /// <summary>The feature id of a staff feature.</summary>
    public static string Id(StaffFeature feature)
    {
        return feature == StaffFeature.Search ? SearchId : NumbersId;
    }
}
