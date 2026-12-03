using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using StoryBoarder.Models;

namespace StoryBoarder.Controls;

/// <summary>
/// A small picture of a board: frames, notes, text (as lines) and arrows, scaled to fit. Used for the template
/// picker's cards. Follows light and dark mode.
/// </summary>
public sealed class BoardThumbnail : Control
{
    public static readonly StyledProperty<BoardData?> BoardProperty =
        AvaloniaProperty.Register<BoardThumbnail, BoardData?>(nameof(Board));

    static BoardThumbnail()
    {
        AffectsRender<BoardThumbnail>(BoardProperty);
    }

    public BoardThumbnail()
    {
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
    }

    public BoardData? Board
    {
        get => GetValue(BoardProperty);
        set => SetValue(BoardProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        var size = Bounds.Size;
        context.FillRectangle(Brush("BoardBrush", Brushes.WhiteSmoke), new Rect(size));
        if (Board is not { Items.Count: > 0 } board) return;

        var items = board.Items;
        var left = items.Min(i => i.X);
        var top = items.Min(i => i.Y);
        var extent = new Rect(left, top, items.Max(i => i.X + i.Width) - left, items.Max(i => i.Y + i.Height) - top);
        const double margin = 12;
        var scale = Math.Min((size.Width - 2 * margin) / extent.Width, (size.Height - 2 * margin) / extent.Height);
        if (scale <= 0) return;
        var offset = new Vector((size.Width - extent.Width * scale) / 2 - left * scale, (size.Height - extent.Height * scale) / 2 - top * scale);
        Rect Place(BoardItemData i) => new(i.X * scale + offset.X, i.Y * scale + offset.Y, i.Width * scale, i.Height * scale);

        var frameFill = Brush("FrameBrush", Brushes.White);
        var frameBorder = new Pen(Brush("FrameBorderBrush", Brushes.LightGray), 1);
        var textBrush = Brush("MutedTextBrush", Brushes.Gray);
        var arrowPen = new Pen(Brush("ArrowBrush", Brushes.DimGray), Math.Max(1, 3 * scale));
        var noteEdge = new ImmutablePen(new ImmutableSolidColorBrush(Color.FromArgb(40, 0, 0, 0)), 0.5);

        foreach (var frame in items.Where(i => i.Kind == ItemKind.Frame))
            context.DrawRectangle(frameFill, frameBorder, new RoundedRect(Place(frame), 2));

        var byId = items.Where(i => i.Id is not null).ToDictionary(i => i.Id!);
        foreach (var connector in board.Connectors)
        {
            if (!byId.TryGetValue(connector.From, out var from) || !byId.TryGetValue(connector.To, out var to)) continue;
            context.DrawLine(arrowPen, Place(from).Center, Place(to).Center);
        }

        foreach (var item in items.Where(i => i.Kind != ItemKind.Frame))
        {
            var rect = Place(item);
            if (item.Kind == ItemKind.Text)
            {
                // A line where the words go.
                var line = new Rect(rect.X + rect.Width * 0.1, rect.Center.Y - 1.5, rect.Width * 0.8, 3);
                context.DrawRectangle(textBrush, null, new RoundedRect(line, 1.5));
            }
            else
            {
                context.DrawRectangle(Converters.BrushFor(item.Color), noteEdge, new RoundedRect(rect, 1.5));
            }
        }
    }

    private IBrush Brush(string key, IBrush fallback) => ThemeResources.Find(this, key) as IBrush ?? fallback;
}
