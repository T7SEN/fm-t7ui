// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.StaffNumbers;
using T7UI.Core.StaffTable;
using T7UI.Settings;

namespace T7UI.Features.StaffCells;

/// <summary>
/// Staff cells outside tables, all in feature staff-numbers: the profile-style cells (place 1a,
/// proof A: SIText#attribute-value moved from attributebind.DisplayString to
/// attributebind.PropertyValue; REQ-STAFF-01, REQ-STAFF-02) and the recruitment scout assignment
/// cells (place 1d: SIText#value with the coloured word function on the staff collection). Both
/// are set at every bind, both ways, and by a walk of the live panels when the switch or their
/// screen switch changes (REQ-SET-04: profile cells StaffProfile, scout cells StaffRecruitment).
/// A rebind or a switch back to the word clears a profile cell's preset colour first (REQ-COL-02).
/// </summary>
internal static class StaffLooseCells
{
    // "value" is a common name, so texts already found not to be scout cells are remembered by
    // pointer. Past the limit the set starts again; a forgotten text is only checked once more.
    private const int MaxNotScout = 8192;

    private static readonly HashSet<IntPtr> NotScout = new();

    private static bool s_profileApplied;
    private static bool s_scoutApplied;
    private static bool s_boundSkipLogged;
    private static bool s_setterBindLogged;
    private static bool s_scoutArgsLogged;

    /// <summary>True when the scout cells (place 1d) are handled.</summary>
    internal static bool ScoutCells { get; set; }

    /// <summary>True once any profile or scout cell was switched this session, so the off state has work to check.</summary>
    internal static bool AnyChanged { get; private set; }

    /// <summary>True after the book forgot every loose cell to make room: the frame step walks the live panels once.</summary>
    internal static bool RewalkNeeded { get; set; }

    /// <summary>
    /// A profile cell. <paramref name="inBind"/> is true inside the game's own BindToData, where
    /// the binding is only set (the game binds right after); otherwise a bound cell is swapped.
    /// </summary>
    internal static void ApplyProfile(SIText text, bool on, bool inBind)
    {
        BindingMethod<SIText> method = text.m_textBinding;
        string? path = StaffTexts.DirectPath(method);
        if (path is null)
        {
            return;
        }

        IntPtr pointer = text.Pointer;
        StaffCellBook book = StaffCellEngine.Book;

        // A rebind may bring another person: no colour stays until this person's value arrives.
        if (inBind)
        {
            StaffColourLinks.Forget(pointer);
        }

        if (StaffTexts.IsProfileWordPath(path))
        {
            if (!on)
            {
                StaffColourLinks.Forget(pointer);
                _ = book.RemoveLoose(pointer);
                return;
            }

            BindingMethod<SIText> number = StaffBindings.ProfileNumber(method);

            // Known to the value guard before the number can arrive.
            AddLoose(book, pointer, StaffCellShape.Profile);
            if (!Set(text, number, inBind))
            {
                _ = book.RemoveLoose(pointer);
                return;
            }

            AnyChanged = true;
            if (!s_profileApplied)
            {
                s_profileApplied = true;
                Plugin.L.LogInfo(StaffCellLines.AppliedPlace(StaffFeatures.NumbersId, "profile cells"));
            }

            return;
        }

        if (!string.Equals(path, StaffAttributeBinding.NumberPath, StringComparison.Ordinal))
        {
            StaffColourLinks.Forget(pointer);
            _ = book.RemoveLoose(pointer);
            return;
        }

        if (on)
        {
            AddLoose(book, pointer, StaffCellShape.Profile);
            if (!inBind)
            {
                StaffColours.RebindIfWalking(text);
            }

            return;
        }

        StaffColourLinks.Forget(pointer);
        BindingMethod<SIText>? word = StaffBindings.ProfileWord;
        if (word is not null && Set(text, word, inBind))
        {
            _ = book.RemoveLoose(pointer);
        }
    }

    /// <summary>A text named "value": a scout cell only when its own function and collection say so.</summary>
    internal static void ApplyScout(SIText text, bool on, bool inBind)
    {
        IntPtr pointer = text.Pointer;
        if (NotScout.Contains(pointer))
        {
            return;
        }

        BindingMethod<SIText> method = text.m_textBinding;
        BindingMethodKind kind = method.m_kind;
        if (kind == BindingMethodKind.VisualFunction)
        {
            ApplyScoutWord(text, method, pointer, on, inBind);
            return;
        }

        string? path = kind == BindingMethodKind.Direct ? StaffTexts.DirectPath(method) : null;
        if (path is null || !StaffBindings.IsNumberPath(StaffCellShape.Scout, path))
        {
            RememberNotScout(pointer);
            return;
        }

        StaffCellBook book = StaffCellEngine.Book;
        if (on)
        {
            AddLoose(book, pointer, StaffCellShape.Scout);
            return;
        }

        BindingMethod<SIText>? word = StaffBindings.ScoutWord(path);
        if (word is not null && Set(text, word, inBind))
        {
            _ = book.RemoveLoose(pointer);
        }
    }

    /// <summary>Forgets the remembered non-scout texts (screens closed, pointers reused).</summary>
    internal static void ForgetChecks()
    {
        NotScout.Clear();
    }

    private static void ApplyScoutWord(SIText text, BindingMethod<SIText> method, IntPtr pointer, bool on, bool inBind)
    {
        StaffFunctionRead read = StaffFunctions.Read(method, withArguments: false);
        if (!StaffWordFunctions.IsScoutWordFunction(read.Guid))
        {
            RememberNotScout(pointer);
            return;
        }

        if (!on)
        {
            return;
        }

        read = StaffFunctions.Read(method, withArguments: true);
        if (!StaffWordFunctions.IsStaffCollection(read.CollectionGuid) || string.IsNullOrEmpty(read.BindingPath))
        {
            if (!s_scoutArgsLogged)
            {
                s_scoutArgsLogged = true;
                Plugin.L.LogWarning(StaffCellLines.PlaceSkipped(
                    StaffFeatures.NumbersId,
                    "a scout assignment cell",
                    $"collection {read.CollectionGuid ?? "not read"}, binding {read.BindingPath ?? "not read"}"));
            }

            return;
        }

        string path = read.BindingPath!;
        BindingMethod<SIText> number = StaffBindings.ScoutNumber(method, path);
        StaffCellBook book = StaffCellEngine.Book;
        AddLoose(book, pointer, StaffCellShape.Scout);
        if (!Set(text, number, inBind))
        {
            _ = book.RemoveLoose(pointer);
            return;
        }

        AnyChanged = true;
        if (!s_scoutApplied)
        {
            s_scoutApplied = true;
            Plugin.L.LogInfo(StaffCellLines.AppliedPlace(StaffFeatures.NumbersId, "scout assignment cells (" + path + ")"));
        }
    }

    // Inside the game's BindToData only the binding is set; the game binds right after. A text
    // that is already bound there is left alone, because unbinding and binding it again from
    // inside its own bind call is not safe. Outside, a bound text is swapped.
    private static bool Set(SIText text, BindingMethod<SIText> binding, bool inBind)
    {
        if (!inBind)
        {
            StaffTexts.Swap(text, binding);
            return true;
        }

        if (StaffTexts.IsBound(text))
        {
            if (!s_boundSkipLogged && T7UISettings.DebugLogOn)
            {
                s_boundSkipLogged = true;
                Plugin.L.LogInfo(StaffCellLines.Fact("a staff cell was already bound when it bound again; it keeps its binding until the next switch change"));
            }

            return false;
        }

        text.TextBinding = binding;
        if (!s_setterBindLogged && T7UISettings.DebugLogOn)
        {
            s_setterBindLogged = true;
            Plugin.L.LogInfo(StaffCellLines.Fact("inside BindToData the TextBinding setter left the text " + (StaffTexts.IsBound(text) ? "bound" : "unbound")));
        }

        return true;
    }

    // Known to the value guard; when the book had to forget every loose cell to make room, their
    // colours go too, or a painted cell the guard no longer sees would keep an old colour, and
    // the cells still on screen are found again at the next frame step.
    private static void AddLoose(StaffCellBook book, IntPtr pointer, StaffCellShape shape)
    {
        if (book.AddLoose(pointer, StaffFeature.Numbers, shape))
        {
            StaffColourLinks.ForgetLoose();
            RewalkNeeded = true;
        }
    }

    private static void RememberNotScout(IntPtr pointer)
    {
        if (NotScout.Count >= MaxNotScout)
        {
            NotScout.Clear();
        }

        _ = NotScout.Add(pointer);
    }
}
