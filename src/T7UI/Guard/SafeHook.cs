// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core;
using T7UI.Dev;
using T7UI.Features;

namespace T7UI.Guard;

/// <summary>
/// The fail-safe every hook and callback body runs through (REQ-CORE-03). It catches every
/// exception, logs one line for a feature's first error, switches the feature off for the
/// session at the threshold (REQ-CORE-04, decision D-018) and never rethrows into game code.
/// </summary>
internal static class SafeHook
{
    private const string TestThrowMessage = "T7UI test throw";

    private static readonly FeatureGuard Guard = new(FeatureGuard.DefaultThreshold);

    /// <summary>True once the fail-safe has switched the feature off.</summary>
    internal static bool IsDisabled(string feature)
    {
        return Guard.IsDisabled(feature);
    }

    /// <summary>Switches the feature off without an error (a failed resolve). True when it was on.</summary>
    internal static bool Disable(string feature)
    {
        return Guard.Disable(feature);
    }

    /// <summary>
    /// Runs the body for a feature. Returns true when it completed, false when the feature is
    /// switched off or the body failed. Callers check their own switch first, so a feature that
    /// is not on never runs and never fails.
    /// </summary>
    internal static bool Run(string feature, Action body)
    {
        if (Guard.IsDisabled(feature))
        {
            return false;
        }

        try
        {
            ThrowIfTesting();
            body();
            return true;
        }
        catch (Exception ex)
        {
            Report(feature, ex);
            return false;
        }
    }

    /// <summary>
    /// The fail-safe for T7UI's own tools and for the badge: the same catch, count and
    /// switch-off, but the forced-error switch does not apply (decision D-017). Otherwise
    /// switching Dev.ThrowInHook on would also stop the reload that switches it off again, and
    /// the badge could not show the result of the test.
    /// </summary>
    internal static bool RunTool(string tool, Action body)
    {
        if (Guard.IsDisabled(tool))
        {
            return false;
        }

        try
        {
            body();
            return true;
        }
        catch (Exception ex)
        {
            Report(tool, ex);
            return false;
        }
    }

    /// <summary>
    /// The same as <see cref="Run(string, Action)"/> for hot paths: a static body with explicit
    /// state, so a row bind allocates no closure.
    /// </summary>
    internal static bool Run<TState>(string feature, TState state, Action<TState> body)
    {
        if (Guard.IsDisabled(feature))
        {
            return false;
        }

        try
        {
            ThrowIfTesting();
            body(state);
            return true;
        }
        catch (Exception ex)
        {
            Report(feature, ex);
            return false;
        }
    }

    // The forced-error test (Dev.ThrowInHook) throws before the body does anything.
    private static void ThrowIfTesting()
    {
        if (DevSettings.IsBound && DevSettings.ThrowInHook.Value)
        {
            throw new InvalidOperationException(TestThrowMessage);
        }
    }

    private static void Report(string feature, Exception ex)
    {
        try
        {
            GuardOutcome outcome = Guard.RecordFailure(feature, ex.GetType().Name, ex.Message);
            if (outcome.ErrorLine is not null)
            {
                Plugin.L.LogWarning(outcome.ErrorLine);
            }

            if (outcome.DisabledLine is not null)
            {
                Plugin.L.LogInfo(outcome.DisabledLine);
                FeatureTable.GuardDisabled(feature, outcome.Reason ?? string.Empty);
            }
        }
        catch (Exception)
        {
            // Logging must never turn a caught error into a new one inside game code.
        }
    }
}
