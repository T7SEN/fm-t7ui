// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Health;

/// <summary>The badge colour and icon: green tick, yellow warning or red cross (REQ-HEALTH-02).</summary>
public enum BadgeLevel
{
    /// <summary>Every switched-on feature works (or nothing is switched on).</summary>
    Good,

    /// <summary>Some switched-on features are disabled, at least one works.</summary>
    Warn,

    /// <summary>Every switched-on feature is disabled.</summary>
    Bad,
}
