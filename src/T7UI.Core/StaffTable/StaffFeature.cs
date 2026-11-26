// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffTable;

/// <summary>The two features that share the staff cell engine.</summary>
public enum StaffFeature
{
    /// <summary>Feature 1, staff-numbers: profiles, Coach Assignments and staff tables outside search (REQ-STAFF-01 to REQ-STAFF-03).</summary>
    Numbers,

    /// <summary>Feature 5, staff-search: the staff search result cells (REQ-STAFF-04).</summary>
    Search,
}
