// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core;

/// <summary>
/// What one recorded error means: the line to log for the first error, the line to log when
/// the feature is switched off, and the one-line reason for the health panel. Each is null when
/// it does not apply.
/// </summary>
public readonly record struct GuardOutcome(string? ErrorLine, string? DisabledLine, string? Reason)
{
    /// <summary>True when this error switched the feature off.</summary>
    public bool JustDisabled => DisabledLine is not null;
}
