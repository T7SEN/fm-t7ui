// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Health;

/// <summary>
/// Decides when the badge pulses: once each time the level turns Bad, and never otherwise
/// (REQ-HEALTH-04). The badge calls <see cref="Observe"/> only when a visible badge shows a new
/// state, so a change that happens while no badge is on screen pulses when one next appears.
/// </summary>
public sealed class PulseGate
{
    // Only the badge calls this, on the main thread, so a plain field is enough. Starting as
    // "not Bad" makes a first observation of Bad pulse.
    private bool _wasBad;

    /// <summary>
    /// Records the level a visible badge now shows. Returns true exactly when the level is Bad
    /// and the previous observed level was not Bad, including the very first observation.
    /// </summary>
    public bool Observe(BadgeLevel level)
    {
        bool isBad = level == BadgeLevel.Bad;
        bool pulse = isBad && !_wasBad;
        _wasBad = isBad;
        return pulse;
    }
}
