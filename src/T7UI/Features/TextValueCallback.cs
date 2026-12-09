// SPDX-License-Identifier: GPL-3.0-only
using System.Reflection;

using SI.Bindable;
using SI.Core;

namespace T7UI.Features;

/// <summary>
/// Finds the game's SIText value callback by name (REQ-CORE-05): the compiler-made lambda that
/// gives a direct-bound text its value. The squad cells and the match tiles each patch it, for
/// their own texts only. Moved here from the staff cell engine when the staff features were
/// removed in 1.0.0-beta.2 (decision D-076).
/// </summary>
internal static class TextValueCallback
{
    private const string ValueLambdaPrefix = "_set_TextBinding_b__";
    private const string LambdaClassName = "__c";

    /// <summary>
    /// The one value callback method, or null with the reason when the lambda class is missing,
    /// no method has the value parameters, or more than one has.
    /// </summary>
    internal static MethodInfo? Find(out string? reason)
    {
        reason = null;
        Type? lambdas = typeof(SIText).GetNestedType(LambdaClassName, BindingFlags.Public | BindingFlags.NonPublic);
        if (lambdas is null)
        {
            reason = "SI.Bindable.SIText lambda class not found";
            return null;
        }

        MethodInfo? found = null;
        foreach (MethodInfo method in lambdas.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
        {
            if (!method.Name.StartsWith(ValueLambdaPrefix, StringComparison.Ordinal) || !HasValueParameters(method))
            {
                continue;
            }

            if (found is not null)
            {
                reason = "SI.Bindable.SIText value callback is ambiguous";
                return null;
            }

            found = method;
        }

        if (found is null)
        {
            reason = "SI.Bindable.SIText value callback not found";
        }

        return found;
    }

    private static bool HasValueParameters(MethodInfo method)
    {
        ParameterInfo[] parameters = method.GetParameters();
        return parameters.Length == 3
            && parameters[0].ParameterType == typeof(IBindableComponent)
            && parameters[1].ParameterType == typeof(Bindings.Key)
            && parameters[2].ParameterType == typeof(TypedValue);
    }
}
