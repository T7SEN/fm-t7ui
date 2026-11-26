// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffTable;

/// <summary>
/// The data-table word columns (REQ-STAFF-03): manager creation, the manager persona and the set
/// piece responsibilities show staff attribute words through NonPlayerAttributeStyledNotGenderedCell
/// in column "propertyvalue" of CoachingAttributesDataTableFactory and MentalAttributesDataTableFactory
/// and column "ability" of NonPlayerViewableAttributesDataTableFactory. The ids are generic
/// ("ability" also exists in agent and player tables), so a column id never matches alone.
/// </summary>
public static class StaffDataTableColumns
{
    /// <summary>The data-table cell's parameter that holds the level, from the template.</summary>
    public const string TemplateValueParameter = "PropertyValue";

    private const string PropertyValueColumn = "propertyvalue";
    private const string AbilityColumn = "ability";

    private const string CoachingFactory = "CoachingAttributesDataTableFactory";
    private const string MentalFactory = "MentalAttributesDataTableFactory";
    private const string ViewableFactory = "NonPlayerViewableAttributesDataTableFactory";

    /// <summary>True for a column id that may hold a data-table word cell; the cell itself decides.</summary>
    public static bool IsCandidate(string? columnId)
    {
        return string.Equals(columnId, PropertyValueColumn, StringComparison.OrdinalIgnoreCase)
            || string.Equals(columnId, AbilityColumn, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>True when the table factory owns this word column.</summary>
    public static bool FactoryMatches(string? factoryName, string? columnId)
    {
        if (string.Equals(columnId, PropertyValueColumn, StringComparison.OrdinalIgnoreCase))
        {
            return string.Equals(factoryName, CoachingFactory, StringComparison.Ordinal)
                || string.Equals(factoryName, MentalFactory, StringComparison.Ordinal);
        }

        return string.Equals(columnId, AbilityColumn, StringComparison.OrdinalIgnoreCase)
            && string.Equals(factoryName, ViewableFactory, StringComparison.Ordinal);
    }
}
