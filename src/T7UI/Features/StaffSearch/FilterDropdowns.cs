// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.StaffSearch;
using T7UI.Features.StaffCells;
using T7UI.Settings;

using UnityEngine.UIElements;

namespace T7UI.Features.StaffSearch;

/// <summary>
/// Tells the staff attribute level dropdowns of the staff search filter editor from every other
/// dropdown, and finds their level texts (REQ-STAFF-05). The gate is the data path the
/// dropdown's selection is bound to (SIDropdown.SelectionValueBinding), plus, for a rule row,
/// the list binding of the list it sits in, so the compare dropdown, Staff Role, Employed,
/// Reputation, the Conditions list and every other dropdown never match, whatever they show.
/// Runs at bind time only, never per frame.
/// </summary>
internal static class FilterDropdowns
{
    // The level text sits six levels below a dropdown or a list row on 27.1.1.
    private const int MaxTextDepth = 8;

    // A rule row's dropdown sits about fifteen levels below its list on 27.1.1.
    private const int MaxListDepth = 32;

    // Distinct selection paths logged for dropdowns inside the attribute rule list (a rule row
    // has a compare dropdown and one or two level dropdowns).
    private const int MaxRuleListLines = 4;

    private static readonly bool[] GateLogged = new bool[3];
    private static readonly bool[] ListLogged = new bool[3];
    private static readonly HashSet<string> RuleListSelections = new(StringComparer.Ordinal);
    private static bool s_rejectLogged;

    /// <summary>
    /// A dropdown bound: tracks it and its selected value text when it is a level dropdown.
    /// Returns the number of texts tracked (0 or 1).
    /// </summary>
    internal static int Consider(SIDropdown dropdown)
    {
        string? selection = dropdown.SelectionValueBinding.m_path;

        // With General.DebugLog on and until the rule list's dropdowns are logged, every
        // dropdown's list is read at bind time, so a debug round sees the rule rows' real
        // selection paths whether the gate matches them or not. Otherwise only a dropdown whose
        // selection path needs it pays for the walk up to its list (REQ-PERF-01).
        bool noteRuleList = T7UISettings.DebugLogOn && RuleListSelections.Count < MaxRuleListLines;
        string? listPath = FilterLevelGate.NeedsListPath(selection) || noteRuleList ? ListPathAbove(dropdown) : null;
        FilterPlace place = FilterLevelGate.PlaceOf(selection, listPath);
        if (noteRuleList)
        {
            NoteRuleList(dropdown, selection, listPath, place != FilterPlace.None);
        }

        if (place == FilterPlace.None)
        {
            if (FilterLevelGate.NeedsListPath(selection))
            {
                LogRejectedOnce(selection, listPath);
            }

            return 0;
        }

        LogGateOnce(place, dropdown, selection, listPath);
        FilterDropdown owner = FilterLevelTexts.AddDropdown(dropdown, place);
        SIText? text = FindLevelText(dropdown.m_previewContainer ?? dropdown);
        if (text is null)
        {
            return 0;
        }

        FilterLevelTexts.Track(text, owner);
        return 1;
    }

    /// <summary>The game made the selected value element of a tracked level dropdown.</summary>
    internal static void OnPreviewCreated(ElementCall call)
    {
        SIText? text = FindLevelText(call.Element);
        if (text is not null)
        {
            FilterLevelTexts.Track(text, call.Owner);
        }
    }

    /// <summary>The open list of a tracked level dropdown bound one row.</summary>
    internal static void OnRowBound(ElementCall call)
    {
        SIText? text = FindLevelText(call.Element);
        if (text is null)
        {
            return;
        }

        int index = (int)call.Owner.Place;
        if (index >= 0 && index < ListLogged.Length && !ListLogged[index])
        {
            ListLogged[index] = true;
            Plugin.L.LogInfo(StaffFilterLines.ListMatched(call.Owner.Place));
        }

        FilterLevelTexts.Track(text, call.Owner);
    }

    /// <summary>
    /// A list row of a dropdown that is not a tracked level dropdown bound: if its text was
    /// tracked as a level (a pooled row reused without an unbind), it is no longer one.
    /// </summary>
    internal static void OnForeignRowBound(VisualElement row)
    {
        SIText? text = FindLevelText(row);
        if (text is not null)
        {
            FilterLevelTexts.Untrack(text.Pointer);
        }
    }

    /// <summary>The open list of a tracked level dropdown unbound one row: its text is no longer a level.</summary>
    internal static void OnRowUnbound(ElementCall call)
    {
        SIText? text = FindLevelText(call.Element);
        if (text is not null)
        {
            FilterLevelTexts.Untrack(text.Pointer);
        }
    }

    /// <summary>
    /// The level text inside a selected value element, a list row or a dropdown: an SIText named
    /// "text" bound directly to row.Name. Nested dropdowns are not searched.
    /// </summary>
    internal static SIText? FindLevelText(VisualElement root)
    {
        return Find(root, 0);
    }

    private static SIText? Find(VisualElement parent, int depth)
    {
        VisualElement.Hierarchy hierarchy = parent.hierarchy;
        int count = hierarchy.childCount;
        for (int i = 0; i < count; i++)
        {
            VisualElement? child = hierarchy[i];
            if (child is null)
            {
                continue;
            }

            SIText? text = child.TryCast<SIText>();
            if (text is not null)
            {
                if (IsLevelText(text))
                {
                    return text;
                }

                continue;
            }

            if (depth >= MaxTextDepth || child.TryCast<SIDropdown>() is not null)
            {
                continue;
            }

            SIText? found = Find(child, depth + 1);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static bool IsLevelText(SIText text)
    {
        // The name first: it is the cheap test, and the binding read boxes a copy.
        string? name = text.name;
        if (!string.Equals(name, FilterLevelGate.LevelTextName, StringComparison.Ordinal))
        {
            return false;
        }

        return FilterLevelGate.IsLevelText(name, StaffTexts.DirectPath(text.m_textBinding));
    }

    // The list binding of the nearest list above the element, or null when there is none.
    private static string? ListPathAbove(VisualElement element)
    {
        VisualElement? current = element.parent;
        for (int depth = 0; current is not null && depth < MaxListDepth; depth++)
        {
            StreamedListView? list = current.TryCast<StreamedListView>();
            if (list is not null)
            {
                return list.m_binding.Direct.Path.Path;
            }

            current = current.parent;
        }

        return null;
    }

    private static void LogGateOnce(FilterPlace place, SIDropdown dropdown, string? selection, string? listPath)
    {
        int index = (int)place;
        if (index >= 0 && index < GateLogged.Length && !GateLogged[index])
        {
            GateLogged[index] = true;
            Plugin.L.LogInfo(StaffFilterLines.GateMatched(place, dropdown.name, selection, listPath));
        }
    }

    // While DebugLog is on, once per selection path, up to a few: a dropdown inside the attribute
    // rule list, matched or not.
    private static void NoteRuleList(SIDropdown dropdown, string? selection, string? listPath, bool matched)
    {
        if (!T7UISettings.DebugLogOn || !FilterLevelGate.IsRuleList(listPath) || !RuleListSelections.Add(selection ?? string.Empty))
        {
            return;
        }

        Plugin.L.LogInfo(StaffFilterLines.RuleListDropdown(dropdown.name, selection, listPath, matched));
    }

    private static void LogRejectedOnce(string? selection, string? listPath)
    {
        if (!s_rejectLogged)
        {
            s_rejectLogged = true;
            Plugin.L.LogInfo(StaffFilterLines.GateRejected(selection, listPath));
        }
    }
}
