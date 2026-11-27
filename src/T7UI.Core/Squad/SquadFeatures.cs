// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Squad;

/// <summary>The feature ids of the squad features, as in the feature catalogue.</summary>
public static class SquadFeatures
{
    /// <summary>The id of feature 3 (Features.SquadCondition).</summary>
    public const string ConditionId = "squad-condition";

    /// <summary>The id of feature 9 (Features.Jadedness).</summary>
    public const string JadednessId = "jadedness";

    /// <summary>The id of the feature: ConditionId or JadednessId.</summary>
    public static string Id(SquadFeature feature)
    {
        return feature switch
        {
            SquadFeature.Condition => ConditionId,
            SquadFeature.Jadedness => JadednessId,
            _ => throw new ArgumentOutOfRangeException(nameof(feature), feature, "Not a squad feature."),
        };
    }
}
