using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using StoryBoarder.Models;

namespace StoryBoarder.Controls;

/// <summary>
/// Resources from the Light or Dark dictionary in App.axaml, for the theme an element shows now. (A plain
/// FindResource doesn't look in those dictionaries.)
/// </summary>
public static class ThemeResources
{
    public static object? Find(StyledElement element, string key, ThemeVariant? theme = null) =>
        element.TryFindResource(key, theme ?? element.ActualThemeVariant, out var value) ? value : null;
}

public static class Converters
{
    private static readonly Dictionary<string, IBrush> Brushes = new();
    private static readonly IBrush DarkText = new ImmutableSolidColorBrush(Color.Parse("#1F1F1F"));
    private static readonly IBrush LightText = new ImmutableSolidColorBrush(Color.Parse("#FFFFFF"));

    /// <summary>A "#RRGGBB" color (as stored on board items) as a brush.</summary>
    public static readonly IValueConverter HexBrush = new FuncValueConverter<string?, IBrush?>(BrushFor);

    /// <summary>Text for a sticky note of the given color: dark on light colors, white on dark ones.</summary>
    public static readonly IValueConverter TextOnColor = new FuncValueConverter<string?, IBrush>(TextBrushFor);

    /// <summary>
    /// A frame's own color, or none for plain white frames, which show the theme's frame color instead (so they
    /// turn dark in dark mode).
    /// </summary>
    public static readonly IValueConverter FrameTint = new FuncValueConverter<string?, IBrush?>(hex =>
        hex is null || hex.Equals(Palette.Frame, StringComparison.OrdinalIgnoreCase) ? null : BrushFor(hex));

    /// <summary>Divides the first bound number by the second; no limit if the second isn't positive.</summary>
    public static readonly IMultiValueConverter Divide = new FuncMultiValueConverter<double, double>(values =>
        values.ToList() is [var value, > 0 and var divisor] ? value / divisor : double.PositiveInfinity);

    public static IBrush? BrushFor(string? hex)
    {
        if (hex is null) return null;
        if (Brushes.TryGetValue(hex, out var brush)) return brush;
        if (!Color.TryParse(hex, out var color)) return null;
        return Brushes[hex] = new ImmutableSolidColorBrush(color);
    }

    public static IBrush TextBrushFor(string? hex) => IsDark(hex) ? LightText : DarkText;

    /// <summary>
    /// True if white text reads better than black on this color (WCAG relative luminance: white wins below about
    /// 0.18). All the default note colors are light.
    /// </summary>
    public static bool IsDark(string? hex)
    {
        if (!Color.TryParse(hex, out var c)) return false;
        static double Linear(byte channel)
        {
            var v = channel / 255.0;
            return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
        var luminance = 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B);
        return luminance < 0.179;
    }
}
