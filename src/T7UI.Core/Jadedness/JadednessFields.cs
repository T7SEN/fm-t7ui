// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Jadedness;

/// <summary>
/// The player values the jadedness proof reads (REQ-SQUAD-06). No property is named jaded, so
/// the proof reads every candidate and T7SEN compares them with an editor's jadedness column.
/// Property names are the game's own binding names (in-game property dump, 2026-11-26), never
/// displayed words, so the proof works in any game language (REQ-CORE-06).
/// </summary>
public static class JadednessFields
{
    public const int Name = 0;
    public const int Fatigue = 1;
    public const int MatchLoad = 2;
    public const int Workload = 3;
    public const int Condition = 4;
    public const int Sharpness = 5;

    /// <summary>How many values one reading holds.</summary>
    public const int Count = 6;

    /// <summary>The bound property name for a field, as the game registers it.</summary>
    public static string PropertyName(int field)
    {
        return field switch
        {
            Name => "Name",
            Fatigue => "Fatigue",
            MatchLoad => "MatchLoad",
            Workload => "MatchWorkload",
            Condition => "Condition",
            Sharpness => "Sharpness",
            _ => throw new ArgumentOutOfRangeException(nameof(field), field, "Unknown jadedness field."),
        };
    }

    /// <summary>The short label a field has in the log line.</summary>
    public static string Label(int field)
    {
        return field switch
        {
            Name => "name",
            Fatigue => "fatigue",
            MatchLoad => "matchload",
            Workload => "workload",
            Condition => "condition",
            Sharpness => "sharpness",
            _ => throw new ArgumentOutOfRangeException(nameof(field), field, "Unknown jadedness field."),
        };
    }
}
