// SPDX-License-Identifier: GPL-3.0-only
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

using SI.Bindable;
using SI.VisualScripting;

using T7UI.Core.TeamFixtures;

using AssetGUID = SI.Core.AssetGUID;
using TextFunction = SI.VisualScripting.DataDrivenVisualRunnerConfig<SI.VisualScripting.VisualArgs<SI.Bindable.BindingBag, SI.Bindable.SIText>, SI.VisualScripting.VisualArgs>;
using TranslationID = SI.Translation.TranslationID;

namespace T7UI.Features.TeamFixtures;

/// <summary>
/// The game's own text for a team with no match ahead (REQ-FIX-03), in the game's language:
/// T7UI's own call to the game's fixed-text function with the number of that text. Built once and
/// shared by every row; T7UI keeps every object of it for the session, as TeamFixtureDate does.
/// Without it such a row has a dash, so a failure here never switches anything off. Main thread
/// only.
/// </summary>
internal static class TeamFixtureNoMatch
{
    private static readonly List<Il2CppObjectBase> Kept = new();

    private static BindingMethod<SIText>? s_binding;

    /// <summary>Why the text could not be made; null while it has not failed.</summary>
    internal static string? Failure { get; private set; }

    /// <summary>The text's binding, or null when it could not be made. Tried once a session.</summary>
    internal static BindingMethod<SIText>? Binding()
    {
        if (s_binding is not null || Failure is not null)
        {
            return s_binding;
        }

        try
        {
            s_binding = Build();
        }
        catch (Exception ex)
        {
            Failure = ex.GetType().Name + ": " + ex.Message;
        }

        return s_binding;
    }

    private static BindingMethod<SIText> Build()
    {
        AssetGUID target = new(TeamFixturePaths.NoMatchFunctionGuid);
        TextFunction function = new();
        function.m_target = target;

        TranslationID id = default;
        id.GameID = TeamFixturePaths.NoMatchTextId;
        GenericVisualArg<TranslationID> translation = new();
        translation.m_value = id;

        VariableVisualArgs variable = function.m_inputs?.m_variable
            ?? throw new InvalidOperationException("a new text function has no inputs");
        Il2CppReferenceArray<IVisualArg> arguments = new(1);
        arguments[0] = translation.Cast<IVisualArg>();
        variable.m_arguments = arguments;

        BindingMethod<SIText> method = new(function);
        if (!function.IsValid || method.m_kind != BindingMethodKind.VisualFunction)
        {
            throw new InvalidOperationException("the game does not take T7UI's text function as valid");
        }

        Kept.Add(target);
        Kept.Add(function);
        Kept.Add(translation);
        Kept.Add(arguments);
        Kept.Add(variable);
        Kept.Add(method);
        return method;
    }
}
