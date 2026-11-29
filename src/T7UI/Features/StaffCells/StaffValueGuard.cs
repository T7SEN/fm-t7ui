// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;
using SI.Core;

using T7UI.Core;
using T7UI.Core.StaffNumbers;
using T7UI.Core.StaffTable;
using T7UI.Settings;

namespace T7UI.Features.StaffCells;

/// <summary>
/// The value rule at the point the game hands a direct-bound value to a T7UI cell (D-016,
/// D-032): a whole number from 1 to 20 stays, any other whole number gets the game's own word for
/// its band, and a fraction or non-number sends the cell back to the game's word binding at the
/// next frame, blank until then rather than the raw value. A shown number takes its preset
/// colour where one is in use; anything else clears it (REQ-COL-02). Never changes a binding
/// inside the game's value callback.
/// </summary>
internal static class StaffValueGuard
{
    // Cells waiting for the frame step to get their word binding back; more than this at once
    // means the word source is broken, and the rest keep the number binding until the next bind.
    private const int MaxPending = 512;

    private static readonly List<PendingCell> Pending = new();

    private static bool s_numbersOk;
    private static bool s_searchOk;
    private static bool s_kindLogged;
    private static bool s_pendingLogged;
    private static bool s_pendingFullLogged;

    /// <summary>True while cells wait for the frame step.</summary>
    internal static bool HasPending => Pending.Count > 0;

    /// <summary>How many cells wait for the frame step, for the debug counts.</summary>
    internal static int PendingCount => Pending.Count;

    /// <summary>
    /// The guarded body for one value of one T7UI cell. Reads the value first; the element is
    /// only checked again when something is about to be written.
    /// </summary>
    internal static void OnValue(ValueCall call)
    {
        StaffValueKind kind = Read(call.Value, out long signedWhole, out ulong unsignedWhole);
        LogKindOnce(kind);
        StaffValueAction action = StaffValueRule.Decide(kind, signedWhole, unsignedWhole, out int bandInput);
        if (StaffColourRule.TakesBandColour(action))
        {
            // The first number of a feature marks it OK, so it must come from a real T7UI number
            // text, not from a book entry whose address another text now uses. Checked only
            // until the feature is OK, never per value after that.
            if (!IsOk(call.Tag.Feature))
            {
                SIText? shown = call.Target.TryCast<SIText>();
                if (shown is null || !StaffTexts.IsNumberCell(shown, call.Tag.Shape))
                {
                    ForgetStale(call.Target.Pointer, call.Tag);
                    return;
                }

                MarkOk(call.Tag.Feature);
            }

            // Under the Game preset with no override this is two reads and nothing else.
            if (StaffColours.Active || StaffColourLinks.Count > 0)
            {
                StaffColourLinks.Show(call.Target, call.Tag, StaffColourRule.ShownValue(kind, signedWhole, unsignedWhole));
            }

            return;
        }

        // A band word, a missing or a pending value shows with the game's own colours.
        if (StaffColourLinks.Count > 0)
        {
            StaffColourLinks.Clear(call.Target.Pointer);
        }

        if (action == StaffValueAction.LeaveAsShown)
        {
            return;
        }

        SIText? text = call.Target.TryCast<SIText>();
        if (text is null || !StaffTexts.IsNumberCell(text, call.Tag.Shape))
        {
            ForgetStale(call.Target.Pointer, call.Tag);
            return;
        }

        if (action == StaffValueAction.ShowBandWord && StaffWordSource.TryWord(bandInput, out string word))
        {
            text.SetText(word);
            return;
        }

        // Blank until the frame step gives the word binding back, so no raw value such as "0" shows.
        if (Queue(text, call.Tag))
        {
            text.SetText(string.Empty);
        }
    }

    /// <summary>Main thread, from the frame step: gives every waiting cell its word binding back.</summary>
    internal static void RestorePending()
    {
        int restored = 0;
        for (int i = 0; i < Pending.Count; i++)
        {
            PendingCell pending = Pending[i];
            try
            {
                if (RestoreOne(pending.Text, pending.Tag))
                {
                    restored++;
                }
            }
            catch (Exception)
            {
                // A text from a closed screen cannot go back; the others still do.
            }
        }

        Pending.Clear();
        if (restored > 0 && !s_pendingLogged && T7UISettings.DebugLogOn)
        {
            s_pendingLogged = true;
            Plugin.L.LogInfo(StaffCellLines.Fact($"{LogText.Count(restored, "cell")} went back to the game's word binding: {LogText.OneOrMany(restored, "its value was not a whole number or its word", "their values were not whole numbers or their words")} could not be read"));
        }
    }

    /// <summary>A switch-on starts a new proof: the next number shown marks the feature OK again.</summary>
    internal static void ResetOk(StaffFeature feature)
    {
        if (feature == StaffFeature.Search)
        {
            s_searchOk = false;
        }
        else
        {
            s_numbersOk = false;
        }
    }

    /// <summary>Forgets waiting cells, for example when their feature is switched off.</summary>
    internal static void ClearPending()
    {
        Pending.Clear();
    }

    /// <summary>
    /// The pointer now belongs to another text: its colour link and its book entry go, and
    /// nothing is written to it. Style and dictionary work only, safe inside the value callback.
    /// </summary>
    internal static void ForgetStale(IntPtr pointer, StaffCellTag tag)
    {
        StaffColourLinks.Forget(pointer);
        _ = tag.IsLoose ? StaffCellEngine.Book.RemoveLoose(pointer) : StaffCellEngine.Book.Remove(pointer);
    }

    private static bool RestoreOne(SIText text, StaffCellTag tag)
    {
        if (!StaffTexts.IsNumberCell(text, tag.Shape))
        {
            return false;
        }

        BindingMethod<SIText>? word = StaffBindings.WordFor(tag.Shape, StaffTexts.DirectPath(text.m_textBinding));
        if (word is null)
        {
            return false;
        }

        StaffColourLinks.Forget(text.Pointer);
        StaffTexts.Swap(text, word);
        _ = StaffCellEngine.Book.Remove(text.Pointer);
        return true;
    }

    // True when the cell waits for the frame step; false past the cap, where it keeps what it shows.
    private static bool Queue(SIText text, StaffCellTag tag)
    {
        if (Pending.Count >= MaxPending)
        {
            if (!s_pendingFullLogged)
            {
                s_pendingFullLogged = true;
                Plugin.L.LogWarning($"T7UI {StaffFeatures.Id(tag.Feature)} could not show the game's word for {MaxPending} cells at once; the rest wait for their next bind");
            }

            return false;
        }

        Pending.Add(new PendingCell(text, tag));
        return true;
    }

    // The bound value as the rule sees it; numbers from the game's own numeric value.
    private static StaffValueKind Read(TypedValue? value, out long signedWhole, out ulong unsignedWhole)
    {
        signedWhole = 0;
        unsignedWhole = 0;
        if (value is null)
        {
            return StaffValueKind.Missing;
        }

        NumericTypedValue? number = value.TryCast<NumericTypedValue>();
        if (number is null)
        {
            return value.IsNull ? StaffValueKind.Missing : StaffValueKind.NotANumber;
        }

        DynamicNumber amount = number.Value;
        switch (amount.Kind)
        {
            case DynamicNumber.NumberKind.SignedWhole:
                signedWhole = amount.m_value.SignedWhole;
                return StaffValueKind.SignedWhole;
            case DynamicNumber.NumberKind.UnsignedWhole:
                unsignedWhole = amount.m_value.UnsignedWhole;
                return StaffValueKind.UnsignedWhole;
            case DynamicNumber.NumberKind.FloatingPoint:
                return StaffValueKind.Fraction;
            default:
                return StaffValueKind.NotANumber;
        }
    }

    private static bool IsOk(StaffFeature feature)
    {
        return feature == StaffFeature.Search ? s_searchOk : s_numbersOk;
    }

    // OK means a number really showed: the first value from 1 to 20 a T7UI number text of the feature received.
    private static void MarkOk(StaffFeature feature)
    {
        if (feature == StaffFeature.Search)
        {
            s_searchOk = true;
            FeatureTable.MarkOk(FeatureTable.StaffSearch);
            return;
        }

        s_numbersOk = true;
        FeatureTable.MarkOk(FeatureTable.StaffNumbers);
    }

    // Only while DebugLog is on, so the first value seen after it is switched on is the one logged.
    private static void LogKindOnce(StaffValueKind kind)
    {
        if (s_kindLogged || !T7UISettings.DebugLogOn)
        {
            return;
        }

        s_kindLogged = true;
        Plugin.L.LogInfo(StaffCellLines.Fact("the first value a T7UI cell received was " + kind.ToString()));
    }

    private readonly struct PendingCell
    {
        internal PendingCell(SIText text, StaffCellTag tag)
        {
            Text = text;
            Tag = tag;
        }

        internal SIText Text { get; }

        internal StaffCellTag Tag { get; }
    }
}
