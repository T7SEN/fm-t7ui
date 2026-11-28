// SPDX-License-Identifier: GPL-3.0-only
using System.Text;

namespace T7UI.Core.Settings;

/// <summary>
/// One snapshot of the Screens section (REQ-SET-04): which screens are switched on. An
/// immutable value over a bit mask, so every read is a few integer operations with no
/// allocation; the default value has every screen on. The settings make a new snapshot after
/// each check, and an engine compares it with the one it last applied to find the screens
/// that changed.
/// </summary>
public readonly struct ScreenSwitches : IEquatable<ScreenSwitches>
{
    private const string NoneText = "none";

    // A set bit means "off", so default(ScreenSwitches) is every screen on.
    private readonly int _offMask;

    private ScreenSwitches(int offMask)
    {
        _offMask = offMask;
    }

    /// <summary>Every screen on, the same value as default(ScreenSwitches).</summary>
    public static ScreenSwitches AllOn => default;


    public static bool operator ==(ScreenSwitches left, ScreenSwitches right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(ScreenSwitches left, ScreenSwitches right)
    {
        return !left.Equals(right);
    }

    /// <summary>True when the screen is switched on. A value that is not a defined screen reads as on.</summary>
    public bool IsOn(Screen screen)
    {
        return (_offMask & ScreenCatalogue.Bit(screen)) == 0;
    }

    /// <summary>A copy with one screen switched on or off. A value that is not a defined screen changes nothing.</summary>
    public ScreenSwitches With(Screen screen, bool on)
    {
        int bit = ScreenCatalogue.Bit(screen);
        return new ScreenSwitches(on ? _offMask & ~bit : _offMask | bit);
    }

    /// <summary>True when the screen is on in one snapshot and off in the other.</summary>
    public bool Changed(Screen screen, ScreenSwitches before)
    {
        return ((_offMask ^ before._offMask) & ScreenCatalogue.Bit(screen)) != 0;
    }


    /// <summary>True when any screen that gates the feature differs between the two snapshots.</summary>
    public bool ChangedFor(string featureId, ScreenSwitches before)
    {
        return ((_offMask ^ before._offMask) & ScreenCatalogue.MaskFor(featureId)) != 0;
    }

    /// <summary>
    /// True only when the feature has screens and every one of them is off, so the feature
    /// counts as switched off. False for the badge and any unknown id.
    /// </summary>
    public bool AllOffFor(string featureId)
    {
        int mask = ScreenCatalogue.MaskFor(featureId);
        return mask != 0 && (_offMask & mask) == mask;
    }

    /// <summary>The keys of the screens that are off, in key order, joined with ", "; "none" when every screen is on.</summary>
    public string OffList()
    {
        if (_offMask == 0)
        {
            return NoneText;
        }

        StringBuilder text = new();
        IReadOnlyList<Screen> all = ScreenCatalogue.All;
        for (int i = 0; i < all.Count; i++)
        {
            if (IsOn(all[i]))
            {
                continue;
            }

            if (text.Length > 0)
            {
                _ = text.Append(", ");
            }

            _ = text.Append(ScreenCatalogue.Key(all[i]));
        }

        return text.ToString();
    }

    public bool Equals(ScreenSwitches other)
    {
        return _offMask == other._offMask;
    }

    public override bool Equals(object? obj)
    {
        return obj is ScreenSwitches other && Equals(other);
    }

    public override int GetHashCode()
    {
        return _offMask;
    }

    /// <summary>The same text as <see cref="OffList"/>, for debugging.</summary>
    public override string ToString()
    {
        return OffList();
    }
}
