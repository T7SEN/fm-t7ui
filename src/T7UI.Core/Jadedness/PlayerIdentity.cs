// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Jadedness;

/// <summary>
/// A 64-bit identity built from a game reference's id pairs, so the proof can tell players
/// apart without reading their displayed name. 0 always means "no identity".
/// </summary>
public static class PlayerIdentity
{
    /// <summary>The value to start mixing from (the FNV-1a 64-bit offset basis).</summary>
    public const long Seed = unchecked((long)14695981039346656037UL);

    private const ulong Prime = 1099511628211UL;

    /// <summary>Mixes one id pair into the identity; the order of pairs matters.</summary>
    public static long Add(long identity, uint id, int value)
    {
        ulong hash = unchecked((ulong)identity);
        hash = unchecked((hash ^ id) * Prime);
        hash = unchecked((hash ^ (uint)value) * Prime);
        return unchecked((long)hash);
    }

    /// <summary>Turns a mixed value into an identity that is never 0.</summary>
    public static long Finish(long identity)
    {
        return identity == 0 ? 1 : identity;
    }
}
