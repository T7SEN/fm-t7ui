// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Features.SquadHeaders;

/// <summary>A text the game just gave a tracked header, passed to the guard without a closure.</summary>
internal readonly struct HeaderTextCall
{
    internal HeaderTextCall(HeaderEntry entry, string? text)
    {
        Entry = entry;
        Text = text;
    }

    internal HeaderEntry Entry { get; }

    internal string? Text { get; }
}
