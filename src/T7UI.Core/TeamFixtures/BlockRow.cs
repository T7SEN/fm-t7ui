// SPDX-License-Identifier: GPL-3.0-only
using System.Runtime.InteropServices;

namespace T7UI.Core.TeamFixtures;

/// <summary>
/// The measured widths of one row, texts and dashes alike. In a row with no match,
/// <paramref name="Opponent"/> is the width of the text that says so, and
/// <paramref name="Date"/> and <paramref name="Days"/> do not count.
/// </summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct BlockRow(bool NoMatch, double Team, double Opponent, double Date, double Days);
