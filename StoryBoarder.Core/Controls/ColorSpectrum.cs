using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace StoryBoarder.Controls;

/// <summary>
/// Picks any color by dragging: a square for saturation (left to right) and brightness (bottom to top), and a hue
/// strip under it. Works with a finger or a mouse. <see cref="ColorChanged"/> fires as the color changes.
/// </summary>
public sealed class ColorSpectrum : Control
{
    private const double HueHeight = 28, Gap = 16, Corner = 10, ThumbRadius = 11;

    private static readonly IPen ThumbPen = new ImmutablePen(Brushes.White, 3);
    private static readonly IPen ThumbShadow = new ImmutablePen(new ImmutableSolidColorBrush(Color.FromArgb(70, 0, 0, 0)), 5);
    private static readonly IBrush HueBrush = new LinearGradientBrush
    {
        StartPoint = RelativePoint.TopLeft,
        EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(Color.Parse("#FF0000"), 0), new GradientStop(Color.Parse("#FFFF00"), 1 / 6.0),
            new GradientStop(Color.Parse("#00FF00"), 2 / 6.0), new GradientStop(Color.Parse("#00FFFF"), 3 / 6.0),
            new GradientStop(Color.Parse("#0000FF"), 4 / 6.0), new GradientStop(Color.Parse("#FF00FF"), 5 / 6.0),
            new GradientStop(Color.Parse("#FF0000"), 1),
        },
    };
    private static readonly IBrush WhiteToClear = new LinearGradientBrush
    {
        StartPoint = RelativePoint.TopLeft,
        EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
        GradientStops = { new GradientStop(Colors.White, 0), new GradientStop(Color.FromArgb(0, 255, 255, 255), 1) },
    };
    private static readonly IBrush ClearToBlack = new LinearGradientBrush
    {
        StartPoint = RelativePoint.TopLeft,
        EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        GradientStops = { new GradientStop(Color.FromArgb(0, 0, 0, 0), 0), new GradientStop(Colors.Black, 1) },
    };

    private double _hue, _saturation = 1, _value = 1;
    private enum Part { None, Square, Hue }
    private Part _dragging;

    static ColorSpectrum()
    {
        FocusableProperty.OverrideDefaultValue<ColorSpectrum>(false);
    }

    /// <summary>Raised while the user drags, with the new color.</summary>
    public event Action<Color>? ColorChanged;

    /// <summary>The color shown, without raising <see cref="ColorChanged"/>.</summary>
    public Color Color
    {
        get => HsvColor.FromHsv(_hue, _saturation, _value).ToRgb();
        set
        {
            var hsv = value.ToHsv();
            // Grays have no hue of their own; keep the strip where it was.
            if (hsv.S > 0.001 && hsv.V > 0.001) _hue = hsv.H;
            _saturation = hsv.S;
            _value = hsv.V;
            InvalidateVisual();
        }
    }

    // As wide as it's allowed, and up to 260 tall: shorter when the screen is (a phone on its side).
    protected override Size MeasureOverride(Size availableSize) => new(
        double.IsInfinity(availableSize.Width) ? 300 : availableSize.Width,
        double.IsInfinity(availableSize.Height) ? 260 : Math.Min(260, availableSize.Height));

    private Rect SquareRect => new(0, 0, Bounds.Width, Math.Max(0, Bounds.Height - HueHeight - Gap));
    private Rect HueRect => new(0, Bounds.Height - HueHeight, Bounds.Width, HueHeight);

    public override void Render(DrawingContext context)
    {
        var square = SquareRect;
        var hueRect = HueRect;
        if (square.Width < 1 || square.Height < 1) return;

        using (context.PushClip(new RoundedRect(square, Corner)))
        {
            context.FillRectangle(new ImmutableSolidColorBrush(HsvColor.FromHsv(_hue, 1, 1).ToRgb()), square);
            context.FillRectangle(WhiteToClear, square);
            context.FillRectangle(ClearToBlack, square);
        }
        context.DrawRectangle(HueBrush, null, new RoundedRect(hueRect, HueHeight / 2));

        var thumb = new Point(square.X + _saturation * square.Width, square.Y + (1 - _value) * square.Height);
        DrawThumb(context, thumb, new ImmutableSolidColorBrush(Color));
        var hueX = hueRect.X + HueHeight / 2 + _hue / 360 * (hueRect.Width - HueHeight);
        DrawThumb(context, new Point(hueX, hueRect.Center.Y), new ImmutableSolidColorBrush(HsvColor.FromHsv(_hue, 1, 1).ToRgb()));
    }

    private static void DrawThumb(DrawingContext context, Point center, IBrush fill)
    {
        context.DrawEllipse(null, ThumbShadow, center, ThumbRadius, ThumbRadius);
        context.DrawEllipse(fill, ThumbPen, center, ThumbRadius, ThumbRadius);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var point = e.GetPosition(this);
        // A little slack around the hue strip, so it's easy to hit with a finger.
        _dragging = point.Y >= HueRect.Y - Gap / 2 ? Part.Hue : Part.Square;
        e.Pointer.Capture(this);
        e.Handled = true;
        Pick(point);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_dragging == Part.None) return;
        Pick(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _dragging = Part.None;
        e.Pointer.Capture(null);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _dragging = Part.None;
    }

    private void Pick(Point point)
    {
        if (_dragging == Part.Hue)
        {
            var hue = HueRect;
            _hue = Math.Clamp((point.X - hue.X - HueHeight / 2) / Math.Max(1, hue.Width - HueHeight), 0, 1) * 359.9;
        }
        else
        {
            var square = SquareRect;
            _saturation = Math.Clamp((point.X - square.X) / Math.Max(1, square.Width), 0, 1);
            _value = 1 - Math.Clamp((point.Y - square.Y) / Math.Max(1, square.Height), 0, 1);
        }
        InvalidateVisual();
        ColorChanged?.Invoke(Color);
    }
}
