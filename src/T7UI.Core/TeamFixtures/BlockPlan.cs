// SPDX-License-Identifier: GPL-3.0-only
using System.Runtime.InteropServices;

namespace T7UI.Core.TeamFixtures;

/// <summary>
/// How the box fits its room. <paramref name="Overlap"/> is how far each row after the first moves
/// up; <paramref name="OpponentMinimum"/> is the width the opponent column needs so a no match
/// text fits across it and the columns after it, or 0.
/// </summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct BlockPlan(BlockForm Form, int Rows, double Overlap, double OpponentMinimum);
