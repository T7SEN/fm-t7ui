// SPDX-License-Identifier: GPL-3.0-only
using System.Reflection;

using HarmonyLib;

using Il2CppInterop.Runtime;

using SI.Bindable;

using T7UI.Core;
using T7UI.Core.StaffNumbers;
using T7UI.Features;
using T7UI.Guard;

using UnityEngine;
using UnityEngine.UIElements;

namespace T7UI.Dev.Proofs;

/// <summary>
/// M0 proof A (REQ-STAFF-01): while Dev.ProofStaffProfile is on, every staff attribute word in the
/// staff profile shows its 1 to 20 number. Just before an <c>attribute-value</c> text binds, its
/// text binding is moved from <c>attributebind.DisplayString</c> (the word) to
/// <c>attributebind.PropertyValue</c> (the number the row's band colour is already chosen from).
/// The game then binds and refreshes the number itself, so a recycled row can never keep another
/// person's value (REQ-CORE-06), and the band colour class is left as it is.
/// </summary>
internal static class StaffProfileProof
{
    internal const string Feature = FeatureTable.ProofStaffProfile;

    // The guard id of the restore that runs after the fail-safe has switched the proof off, so the
    // screen goes back to the game's own words even then.
    private const string RestoreTool = "staff-profile-restore";
    private const string ReportTool = "staff-profile-report";

    // Frames without new activity before the checks run, so the bound values have arrived.
    private const int QuietFrames = 60;

    private const int SampleCount = 3;
    private const int MismatchLogLimit = 5;
    private const int CheckLimitPerPeriod = 256;

    // Cells tracked for the restore; a session past this stops retargeting instead of losing track.
    private const int TrackLimit = 4096;

    private const int LabelLength = 40;

    private static readonly Action<SIText> RetargetBody = static text => Retarget(text);
    private static readonly Action ReportBody = static () => Report();
    private static readonly Action RestoreOffBody = static () => RestoreAll("switched off");
    private static readonly Action RestoreDisabledBody = static () => RestoreAll("after disable");

    private static readonly List<SIText> Tracked = new();
    private static readonly HashSet<IntPtr> TrackedPointers = new();
    private static readonly List<Pending> Recent = new();

    // Kept for the whole session: the cells' bindings point at these paths, so holding the boxed
    // values here keeps their strings alive whatever the game's collector does.
    private static BindingPath? s_numberPath;
    private static BindingPath? s_wordPath;

    private static bool s_installed;
    private static bool s_hookSeen;
    private static bool s_trackLimitLogged;
    private static int s_samplesLeft = SampleCount;
    private static int s_mismatchesLogged;
    private static int s_sessionRetargeted;
    private static int s_lastActivityFrame;

    private static int s_periodActivity;
    private static int s_periodRetargeted;
    private static int s_periodNumberRebinds;
    private static int s_periodSkippedBound;
    private static int s_periodNoHandler;

    /// <summary>
    /// Resolves the anchors by name and patches SIText.BindToData. Never throws; on a missing
    /// anchor it logs one warning and returns false (REQ-CORE-05).
    /// </summary>
    internal static bool Install(Harmony harmony)
    {
        try
        {
            if (Il2CppClassPointerStore<BindingHandler<SIText>>.NativeClassPtr == IntPtr.Zero)
            {
                return NotAvailable("SI.Bindable.BindingHandler<SIText> not found");
            }

            if (Il2CppClassPointerStore<BindingMethod<SIText>>.NativeClassPtr == IntPtr.Zero)
            {
                return NotAvailable("SI.Bindable.BindingMethod<SIText> not found");
            }

            MethodInfo? bindToData = AccessTools.Method(typeof(SIText), nameof(SIText.BindToData), Type.EmptyTypes);
            if (bindToData is null)
            {
                return NotAvailable("SI.Bindable.SIText.BindToData not found");
            }

            _ = harmony.Patch(bindToData, prefix: new HarmonyMethod(typeof(StaffProfileProof), nameof(BindToDataPrefix)));
            s_installed = true;
            Plugin.L.LogInfo("T7UI staff-profile installed: prefix on SI.Bindable.SIText.BindToData");
            return true;
        }
        catch (Exception ex)
        {
            return NotAvailable(ex.GetType().Name + ": " + ex.Message);
        }
    }

    /// <summary>
    /// Called every frame on the main thread. Returns at once unless a cell was retargeted or a
    /// check is waiting; the work runs inside the guard.
    /// </summary>
    internal static void Tick()
    {
        if (!s_installed || (s_periodActivity == 0 && Tracked.Count == 0))
        {
            return;
        }

        if (SafeHook.IsDisabled(Feature))
        {
            // The fail-safe has switched the proof off: put the words back once, then let go.
            _ = SafeHook.RunTool(RestoreTool, RestoreDisabledBody);
            ClearAll();
            return;
        }

        if (!DevSettings.StaffProfileOn)
        {
            // Turning the switch off applies live: retargeted cells go back to the word. Restore
            // and reports run as tools, so the forced-error switch only throws inside the patch.
            _ = SafeHook.RunTool(RestoreTool, RestoreOffBody);
            return;
        }

        if (s_periodActivity > 0 && Time.frameCount - s_lastActivityFrame >= QuietFrames)
        {
            _ = SafeHook.RunTool(ReportTool, ReportBody);
        }
    }

    // Harmony prefix: returns void, so the game's BindToData always runs.
    private static void BindToDataPrefix(SIText __instance)
    {
        if (!DevSettings.StaffProfileOn)
        {
            return;
        }

        _ = SafeHook.Run(Feature, __instance, RetargetBody);
    }

    private static void Retarget(SIText text)
    {
        if (!s_hookSeen)
        {
            // Proves in one run that the patch fires, even when no attribute cell ever matches.
            s_hookSeen = true;
            Plugin.L.LogInfo("T7UI staff-profile hook active: first text bind seen");
        }

        // Every text element in the game binds through here: the element name is the cheap first
        // test, and nothing else is read unless it matches.
        string? name = text.name;
        if (!string.Equals(name, StaffAttributeBinding.ValueElementName, StringComparison.Ordinal))
        {
            return;
        }

        BindingMethod<SIText> method = text.m_textBinding;
        if (method.m_kind != BindingMethodKind.Direct)
        {
            return;
        }

        DirectBinding direct = method.m_direct;
        string? path = direct.Path.m_path;
        if (StaffAttributeBinding.IsNumberCell(name, path))
        {
            // Already the number: shows whether recycled rows bind again through BindToData.
            s_periodNumberRebinds++;
            MarkActivity();
            return;
        }

        if (!StaffAttributeBinding.IsWordCell(name, path))
        {
            return;
        }

        // The handler keeps its own copy of the binding. Changing it while bound would leave the
        // word's subscription live, so a bound cell is left alone and counted instead.
        BindingHandler<SIText>? handler = text.m_bindingHandler?.TryCast<BindingHandler<SIText>>();
        if (handler is not null && handler.m_isBound)
        {
            s_periodSkippedBound++;
            MarkActivity();
            return;
        }

        if (Tracked.Count >= TrackLimit)
        {
            if (!s_trackLimitLogged)
            {
                s_trackLimitLogged = true;
                Plugin.L.LogWarning($"T7UI staff-profile limit reached: {TrackLimit} cells, no more retargets this session");
            }

            return;
        }

        string? oldText = s_samplesLeft > 0 ? text.text : null;

        s_numberPath ??= new BindingPath(StaffAttributeBinding.NumberPath);
        direct.Path = s_numberPath;
        method.m_direct = direct;
        text.m_textBinding = method;
        if (handler is not null)
        {
            handler.m_binding = method;
        }
        else
        {
            // With no handler yet, BindToData builds one from m_textBinding, which now holds the number.
            s_periodNoHandler++;
        }

        if (TrackedPointers.Add(text.Pointer))
        {
            Tracked.Add(text);
        }

        if (Recent.Count < CheckLimitPerPeriod)
        {
            Recent.Add(new Pending(text, oldText));
            if (oldText is not null)
            {
                s_samplesLeft--;
            }
        }

        s_periodRetargeted++;
        s_sessionRetargeted++;
        MarkActivity();

        // The proof applied: the health panel shows it as OK until it is switched off again.
        FeatureTable.MarkOk(Feature);
    }

    private static void MarkActivity()
    {
        s_periodActivity++;
        s_lastActivityFrame = Time.frameCount;
    }

    // Runs once the cells have had time to receive their values: logs the first samples, any band
    // mismatch and one summary for the period.
    private static void Report()
    {
        int fits = 0;
        int mismatches = 0;
        int notNumbers = 0;
        int noBand = 0;
        int zeros = 0;

        foreach (Pending pending in Recent)
        {
            SIText text = pending.Text;
            string shown = text.text ?? string.Empty;

            // The game's lowest band has its own word; a 0 shown here is a case P3 must keep as the word.
            if (string.Equals(shown.Trim(), "0", StringComparison.Ordinal))
            {
                zeros++;
            }

            string? band = BandClass(text);
            BandCheck check = CoachingRatingBands.Check(shown, band);
            switch (check)
            {
                case BandCheck.Fits:
                    fits++;
                    break;
                case BandCheck.Mismatch:
                    mismatches++;
                    break;
                case BandCheck.NotANumber:
                    notNumbers++;
                    break;
                default:
                    noBand++;
                    break;
            }

            if (pending.OldText is not null)
            {
                Plugin.L.LogInfo($"T7UI staff-profile sample: {Label(text)} \"{LogText.OneLine(pending.OldText, LabelLength)}\" -> \"{LogText.OneLine(shown, LabelLength)}\" ({band ?? "no band class"}, {check})");
            }

            if (check == BandCheck.Mismatch && s_mismatchesLogged < MismatchLogLimit)
            {
                s_mismatchesLogged++;
                Plugin.L.LogWarning($"T7UI staff-profile band mismatch: {Label(text)} shows \"{LogText.OneLine(shown, LabelLength)}\" with class {band}");
            }
        }

        Plugin.L.LogInfo(
            $"T7UI staff-profile summary: retargeted {s_periodRetargeted} ({s_sessionRetargeted} this session), " +
            $"checked {Recent.Count}: {fits} fit band, {mismatches} mismatch, {notNumbers} not a number, {noBand} no band class, {zeros} showing 0; " +
            $"number cells bound again {s_periodNumberRebinds}, skipped while bound {s_periodSkippedBound}, without handler {s_periodNoHandler}");

        ResetPeriod();
    }

    private static void RestoreAll(string reason)
    {
        int restored = 0;
        int failed = 0;
        foreach (SIText text in Tracked)
        {
            try
            {
                if (RestoreOne(text))
                {
                    restored++;
                }
            }
            catch (Exception)
            {
                // One cell that cannot go back (for example from a closed screen) must not stop the others.
                failed++;
            }
        }

        Plugin.L.LogInfo($"T7UI staff-profile {reason}: restored {restored} of {Tracked.Count} cells ({failed} failed)");
        ClearAll();
    }

    // Moves one cell back to the word, only if it still holds the number this proof set.
    private static bool RestoreOne(SIText text)
    {
        BindingMethod<SIText> method = text.m_textBinding;
        if (method.m_kind != BindingMethodKind.Direct)
        {
            return false;
        }

        DirectBinding direct = method.m_direct;
        if (!StaffAttributeBinding.IsNumberCell(text.name, direct.Path.m_path))
        {
            return false;
        }

        BindingHandler<SIText>? handler = text.m_bindingHandler?.TryCast<BindingHandler<SIText>>();

        // A cell from a closed screen only gets its path back; it is not bound again.
        bool wasBound = handler is not null && handler.m_isBound && text.panel is not null;
        if (wasBound)
        {
            handler!.Unbind();
        }

        s_wordPath ??= new BindingPath(StaffAttributeBinding.WordPath);
        direct.Path = s_wordPath;
        method.m_direct = direct;
        text.m_textBinding = method;
        if (handler is not null)
        {
            handler.m_binding = method;
        }

        if (wasBound)
        {
            handler!.Bind();
        }

        return true;
    }

    private static string? BandClass(VisualElement element)
    {
        Il2CppSystem.Collections.Generic.List<string>? classes = element.GetClassesForIteration();
        if (classes is null)
        {
            return null;
        }

        for (int i = 0; i < classes.Count; i++)
        {
            string name = classes[i];
            if (CoachingRatingBands.IsBandClass(name))
            {
                return name;
            }
        }

        return null;
    }

    // The attribute's label in the same row (attribute-name), for the log only; the cell's own
    // name when the row does not have the expected shape.
    private static string Label(VisualElement element)
    {
        VisualElement? row = element.parent?.parent;
        TextElement? label = row is null ? null : FindNamed(row, StaffAttributeBinding.NameElementName, 2);
        string? text = label?.text;
        return string.IsNullOrEmpty(text) ? element.name ?? "?" : LogText.OneLine(text, LabelLength);
    }

    private static TextElement? FindNamed(VisualElement root, string name, int depth)
    {
        VisualElement.Hierarchy hierarchy = root.hierarchy;
        int count = hierarchy.childCount;
        for (int i = 0; i < count; i++)
        {
            VisualElement? child = hierarchy[i];
            if (child is null)
            {
                continue;
            }

            if (string.Equals(child.name, name, StringComparison.Ordinal))
            {
                return child.TryCast<TextElement>();
            }

            if (depth > 1)
            {
                TextElement? found = FindNamed(child, name, depth - 1);
                if (found is not null)
                {
                    return found;
                }
            }
        }

        return null;
    }

    private static void ResetPeriod()
    {
        Recent.Clear();
        s_periodActivity = 0;
        s_periodRetargeted = 0;
        s_periodNumberRebinds = 0;
        s_periodSkippedBound = 0;
        s_periodNoHandler = 0;
    }

    private static void ClearAll()
    {
        Tracked.Clear();
        TrackedPointers.Clear();
        ResetPeriod();
    }

    private static bool NotAvailable(string reason)
    {
        Plugin.L.LogWarning("T7UI staff-profile not available: " + LogText.OneLine(reason));
        return false;
    }

    // A retargeted cell waiting for the period's check; OldText is set for the first samples only.
    private readonly struct Pending
    {
        internal Pending(SIText text, string? oldText)
        {
            Text = text;
            OldText = oldText;
        }

        internal SIText Text { get; }

        internal string? OldText { get; }
    }
}
