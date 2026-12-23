// SPDX-License-Identifier: GPL-3.0-only
using System.Runtime.CompilerServices;

using SI.Translation;

namespace T7UI.Features;

/// <summary>
/// The game's own language string, which changes without a restart when the player picks another
/// language. Main thread only.
/// </summary>
internal static class GameLanguage
{
    /// <summary>
    /// The language the game is in now; null when the game has not set it or it cannot be read.
    /// Never throws: a game patch that renames the field fails when ReadField is compiled, at the
    /// call here.
    /// </summary>
    internal static string? Read()
    {
        try
        {
            return ReadField();
        }
        catch (Exception)
        {
            return null;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static string? ReadField()
    {
        return TranslationManager._CurrentLanguage_k__BackingField;
    }
}
