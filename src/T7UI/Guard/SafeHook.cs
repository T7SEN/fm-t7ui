// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core;
using T7UI.Dev;
using T7UI.Features;
using T7UI.Settings;

namespace T7UI.Guard;

/// <summary>
/// The fail-safe every hook and callback body runs through (REQ-CORE-03). It catches every
/// exception, logs one line for a feature's first error, switches the feature off for the
/// session at the threshold (REQ-CORE-04, decision D-018) and never rethrows into game code.
/// While General.DebugLog is on, every counted error also gets one entry with its full text.
/// </summary>
internal static class SafeHook
{
    private const string TestThrowMessage = "T7UI test throw";

    private static readonly FeatureGuard Guard = new(FeatureGuard.DefaultThreshold);

    // How many Run calls are on the stack. Patch bodies run through Run, so above 0 T7UI code is
    // taken to be inside a game method; a frame step that used Run would at worst move a removal
    // to the next frame step. Main thread only, like every patch.
    private static int s_gameDepth;

    /// <summary>
    /// True once the forced-error test (Dev.ThrowInHook) has thrown in this session. It stays
    /// true after the setting goes back to false, because the features the test switched off stay
    /// off until the game restarts. The self-check report reads it to add its "Dev: forced errors"
    /// line (decision D-078). Main thread only.
    /// </summary>
    internal static bool ForcedErrorThrown { get; private set; }

    /// <summary>True once the fail-safe has switched the feature off.</summary>
    internal static bool IsDisabled(string feature)
    {
        return Guard.IsDisabled(feature);
    }

    /// <summary>
    /// True while a feature body runs through <see cref="Run(string, Action)"/>, its catch and
    /// its report included: T7UI is inside a game method, so a remover the fail-safe calls from
    /// there must leave binding changes to the next frame step. <see cref="RunTool"/> does not
    /// count.
    /// </summary>
    internal static bool InGameMethod => s_gameDepth > 0;

    /// <summary>Switches the feature off without an error (a failed resolve). True when it was on.</summary>
    internal static bool Disable(string feature)
    {
        return Guard.Disable(feature);
    }

    /// <summary>
    /// Runs the body for a feature from a patch body inside a game method. Returns true when it
    /// completed, false when the feature is switched off or the body failed. Callers check their
    /// own switch first, so a feature that is not on never runs and never fails. While it runs,
    /// <see cref="InGameMethod"/> is true.
    /// </summary>
    internal static bool Run(string feature, Action body)
    {
        if (Guard.IsDisabled(feature))
        {
            return false;
        }

        s_gameDepth++;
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
        finally
        {
            s_gameDepth--;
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

        s_gameDepth++;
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
        finally
        {
            s_gameDepth--;
        }
    }

    // The forced-error test (Dev.ThrowInHook) throws before the body does anything.
    private static void ThrowIfTesting()
    {
        if (DevSettings.IsBound && DevSettings.ThrowInHook.Value)
        {
            ForcedErrorThrown = true;
            throw new InvalidOperationException(TestThrowMessage);
        }
    }

    private static void Report(string feature, Exception ex)
    {
        try
        {
            // Read before and after, so only a counted error gets its full text (General.DebugLog).
            bool debug = T7UISettings.DebugLogOn;
            int before = debug ? Guard.FailureCount(feature) : 0;
            GuardOutcome outcome = Guard.RecordFailure(feature, ex.GetType().Name, ex.Message);
            if (outcome.ErrorLine is not null)
            {
                Plugin.L.LogWarning(outcome.ErrorLine);
            }

            if (outcome.DisabledLine is not null)
            {
                Plugin.L.LogInfo(outcome.DisabledLine);
            }

            if (debug)
            {
                int count = Guard.FailureCount(feature);
                if (count > before)
                {
                    // One entry with the line breaks kept, after the usual lines.
                    Plugin.L.LogInfo(DebugLines.GuardDetail(feature, count, Guard.Threshold, ex.ToString()));
                }
            }

            if (outcome.DisabledLine is not null)
            {
                FeatureTable.GuardDisabled(feature, outcome.Reason ?? string.Empty);
            }
        }
        catch (Exception)
        {
            // Logging must never turn a caught error into a new one inside game code.
        }
    }
}
