using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using StoryBoarder.Controls;
using StoryBoarder.Models;

namespace StoryBoarder.Views;

/// <summary>
/// The color picker sheet. <see cref="Open"/> it with the current color; "Use this color" raises
/// <see cref="Picked"/>. Cancel, the close button, a tap outside, Esc or Android's back button close it without one.
/// </summary>
public partial class ColorPickerView : UserControl
{
    private string _hex = Palette.DefaultNote;
    private bool _updatingHex;

    public ColorPickerView()
    {
        InitializeComponent();
        Spectrum.ColorChanged += color => SetColor(Hex(color), fromSpectrum: true);
        HexBox.TextChanged += (_, _) =>
        {
            if (_updatingHex || Normalize(HexBox.Text) is not { } hex) return;
            SetColor(hex, fromHexBox: true);
        };
        Backdrop.PointerPressed += (_, e) =>
        {
            if (ReferenceEquals(e.Source, Backdrop)) Close();
        };
        IsVisible = false;
    }

    /// <summary>Raised with the chosen color ("#RRGGBB") when the user taps "Use this color".</summary>
    public event Action<string>? Picked;

    /// <summary>Raised whenever the sheet closes, picked or not.</summary>
    public event Action? Closed;

    /// <param name="current">The color to start from.</param>
    /// <param name="onBoard">Colors already used on the board (other than the defaults).</param>
    /// <param name="recent">Colors picked recently, newest first.</param>
    public void Open(string current, IReadOnlyList<string> onBoard, IReadOnlyList<string> recent)
    {
        Fill(BoardSwatches, BoardLabel, onBoard);
        Fill(RecentSwatches, RecentLabel, recent);
        Fill(DefaultSwatches, null, Palette.Notes.Select(c => c.Hex).ToList());
        SetColor(Normalize(current) ?? Palette.DefaultNote);
        IsVisible = true;
    }

    public void Close()
    {
        if (!IsVisible) return;
        IsVisible = false;
        Closed?.Invoke();
    }

    private void Use_Click(object? sender, RoutedEventArgs e)
    {
        var hex = _hex;
        Close();
        Picked?.Invoke(hex);
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();

    private void SetColor(string hex, bool fromSpectrum = false, bool fromHexBox = false)
    {
        _hex = hex;
        Preview.Background = Converters.BrushFor(hex);
        PreviewText.Foreground = Converters.TextBrushFor(hex);
        if (!fromSpectrum) Spectrum.Color = Color.Parse(hex);
        if (fromHexBox) return;
        _updatingHex = true;
        HexBox.Text = hex;
        _updatingHex = false;
    }

    // A row of swatches; the row and its label hide when there's nothing in it.
    private void Fill(WrapPanel panel, TextBlock? label, IReadOnlyList<string> colors)
    {
        panel.Children.Clear();
        foreach (var hex in colors)
        {
            var swatch = new Button
            {
                Classes = { "swatch" },
                Margin = new Thickness(0, 0, 6, 6),
                Content = new Border
                {
                    CornerRadius = new CornerRadius(9),
                    Background = Converters.BrushFor(hex),
                    BorderBrush = Converters.BrushFor("#26000000"),
                    BorderThickness = new Thickness(1),
                },
            };
            ToolTip.SetTip(swatch, hex);
            swatch.Click += (_, _) => SetColor(hex);
            panel.Children.Add(swatch);
        }
        panel.IsVisible = colors.Count > 0;
        if (label is not null) label.IsVisible = colors.Count > 0;
    }

    /// <summary>"#RRGGBB" in capitals for a color typed as "#rrggbb", "rrggbb", "#rgb" or "rgb"; null if it isn't one.</summary>
    public static string? Normalize(string? text)
    {
        var hex = text?.Trim().TrimStart('#') ?? "";
        if (hex.Length == 3) hex = string.Concat(hex.Select(ch => $"{ch}{ch}"));
        if (hex.Length != 6 || !hex.All(Uri.IsHexDigit)) return null;
        return "#" + hex.ToUpperInvariant();
    }

    private static string Hex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";
}
