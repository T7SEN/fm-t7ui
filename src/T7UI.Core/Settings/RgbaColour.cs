// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Settings;

/// <summary>A colour from the Colours section, written "#RRGGBBAA" (REQ-COL-03).</summary>
public readonly record struct RgbaColour(byte R, byte G, byte B, byte A)
{
    private const string HexDigits = "0123456789ABCDEF";

    /// <summary>
    /// Reads "#RRGGBBAA": a "#" and exactly eight hex digits, either case, surrounding spaces
    /// ignored. Anything else returns false and a default colour.
    /// </summary>
    public static bool TryParse(string? text, out RgbaColour colour)
    {
        colour = default;
        if (text is null)
        {
            return false;
        }

        ReadOnlySpan<char> value = text.AsSpan().Trim();
        if (value.Length != 9 || value[0] != '#')
        {
            return false;
        }

        // Read by hand: the number parsers would also take inner spaces or a sign.
        if (!TryReadByte(value, 1, out byte r)
            || !TryReadByte(value, 3, out byte g)
            || !TryReadByte(value, 5, out byte b)
            || !TryReadByte(value, 7, out byte a))
        {
            return false;
        }

        colour = new RgbaColour(r, g, b, a);
        return true;
    }

    /// <summary>"#RRGGBBAA" with upper-case hex digits.</summary>
    public override string ToString()
    {
        Span<char> text = stackalloc char[9];
        text[0] = '#';
        WriteByte(text, 1, R);
        WriteByte(text, 3, G);
        WriteByte(text, 5, B);
        WriteByte(text, 7, A);
        return new string(text);
    }

    private static bool TryReadByte(ReadOnlySpan<char> text, int start, out byte value)
    {
        int high = HexValue(text[start]);
        int low = HexValue(text[start + 1]);
        if (high < 0 || low < 0)
        {
            value = 0;
            return false;
        }

        value = (byte)((high << 4) | low);
        return true;
    }

    private static int HexValue(char c)
    {
        return c switch
        {
            >= '0' and <= '9' => c - '0',
            >= 'A' and <= 'F' => c - 'A' + 10,
            >= 'a' and <= 'f' => c - 'a' + 10,
            _ => -1,
        };
    }

    private static void WriteByte(Span<char> text, int start, byte value)
    {
        text[start] = HexDigits[value >> 4];
        text[start + 1] = HexDigits[value & 0xF];
    }
}
