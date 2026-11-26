// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Badge;

/// <summary>
/// The one pulse the badge makes when it turns red (REQ-HEALTH-04): it grows by about 15% and
/// back in a smooth half sine over 0.6 seconds. Nothing else about the badge moves.
/// </summary>
public static class PulseCurve
{
    /// <summary>How long the pulse lasts.</summary>
    public const double DurationSeconds = 0.6;

    /// <summary>The scale at the middle of the pulse.</summary>
    public const double PeakScale = 1.15;

    /// <summary>The scale at a time after the pulse started: 1 before it starts and after it ends.</summary>
    public static float ScaleAt(double elapsedSeconds)
    {
        if (double.IsNaN(elapsedSeconds) || elapsedSeconds <= 0 || elapsedSeconds >= DurationSeconds)
        {
            return 1f;
        }

        double grow = (PeakScale - 1) * Math.Sin(Math.PI * elapsedSeconds / DurationSeconds);
        return (float)(1 + grow);
    }

    /// <summary>True once the pulse has run its full time.</summary>
    public static bool IsOver(double elapsedSeconds)
    {
        return !double.IsNaN(elapsedSeconds) && elapsedSeconds >= DurationSeconds;
    }
}
