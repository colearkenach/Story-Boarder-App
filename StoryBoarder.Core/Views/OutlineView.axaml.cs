using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using StoryBoarder.Controls;
using StoryBoarder.Services;
using StoryBoarder.ViewModels;

namespace StoryBoarder.Views;

/// <summary>
/// The outline sheet. Raises <see cref="Picked"/> for an item or frame tapped in it, and <see cref="Copy"/>,
/// <see cref="Save"/> or <see cref="Share"/> for its buttons. The close button, a tap outside, Esc or Android's back
/// button close it.
/// </summary>
public partial class OutlineView : UserControl
{
    private IReadOnlyList<OutlineSection> _sections = [];

    public OutlineView()
    {
        InitializeComponent();
        Backdrop.PointerPressed += (_, e) =>
        {
            if (ReferenceEquals(e.Source, Backdrop)) Close();
        };
        // Built with the theme's colors, so rebuilt if the theme changes while it's open.
        ActualThemeVariantChanged += (_, _) =>
        {
            if (IsVisible) Build();
        };
        IsVisible = false;
    }

    /// <summary>An item or frame was tapped: show it on the board.</summary>
    public event Action<BoardItemViewModel>? Picked;

    public event Action? Copy;
    public event Action? Save;
    public event Action? Share;

    /// <summary>Raised whenever the outline closes.</summary>
    public event Action? Closed;

    /// <param name="sections">The board's outline.</param>
    /// <param name="compact">A phone: the outline fills the screen.</param>
    /// <param name="canShare">The share sheet is available (phones and tablets).</param>
    public void Open(IReadOnlyList<OutlineSection> sections, bool compact, bool canShare)
    {
        _sections = sections;
        Sheet.Margin = compact ? new Thickness(0) : new Thickness(24);
        Sheet.CornerRadius = compact ? new CornerRadius(0) : new CornerRadius(14);
        Sheet.MaxHeight = compact ? double.PositiveInfinity : 820;
        ShareButton.IsVisible = canShare;
        // The share sheet can save to files too, so phones get Share in its place.
        SaveButton.IsVisible = !canShare;
        Build();
        Scroller.Offset = default;
        IsVisible = true;
    }

    public void Close()
    {
        if (!IsVisible) return;
        IsVisible = false;
        Closed?.Invoke();
    }

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();
    private void Copy_Click(object? sender, RoutedEventArgs e) => Copy?.Invoke();
    private void Save_Click(object? sender, RoutedEventArgs e) => Save?.Invoke();
    private void Share_Click(object? sender, RoutedEventArgs e) => Share?.Invoke();

    private void Build()
    {
        Contents.Children.Clear();
        if (_sections.Count == 0)
        {
            Contents.Children.Add(new TextBlock
            {
                Text = "Nothing on the board yet. Notes, text and pictures show up here, frame by frame.",
                TextWrapping = TextWrapping.Wrap, Foreground = Brush("MutedTextBrush"), Margin = new Thickness(8, 12),
            });
            return;
        }
        foreach (var section in _sections)
        {
            var heading = new TextBlock
            {
                Text = section.Title, FontSize = 16, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap,
                Foreground = Brush(section.Frame is null ? "MutedTextBrush" : "TextBrush"),
            };
            if (section.Frame is { } frame)
            {
                var button = Entry(heading, frame);
                button.Margin = new Thickness(0, 14, 0, 2);
                Contents.Children.Add(button);
            }
            else
            {
                heading.Margin = new Thickness(8, 22, 8, 6);
                Contents.Children.Add(heading);
            }

            var any = false;
            foreach (var item in section.Items)
            {
                if (Outline.ItemText(item) is not { } text) continue;
                any = true;
                Contents.Children.Add(Entry(ItemRow(item, text), item));
            }
            if (!any)
                Contents.Children.Add(new TextBlock
                {
                    Text = "Empty", FontStyle = FontStyle.Italic, Foreground = Brush("MutedTextBrush"),
                    Margin = new Thickness(36, 2, 8, 6),
                });
        }
    }

    // A swatch of the note's color (or a picture or text mark) and its words.
    private Control ItemRow(BoardItemViewModel item, string text)
    {
        Control mark = item switch
        {
            NoteViewModel => new Border
            {
                Width = 14, Height = 14, CornerRadius = new CornerRadius(3), Background = Converters.BrushFor(item.Color),
                BorderBrush = Brush("SubtleBorderBrush"), BorderThickness = new Thickness(1),
            },
            _ => new Icon
            {
                Data = this.FindResource(item is ImageViewModel ? "Icon.Image" : "Icon.Text") as Geometry,
                Width = 14, Height = 14, Foreground = Brush("MutedTextBrush"),
            },
        };
        mark.VerticalAlignment = VerticalAlignment.Top;
        mark.Margin = new Thickness(14, 3, 12, 0);
        var row = new DockPanel();
        DockPanel.SetDock(mark, Dock.Left);
        row.Children.Add(mark);
        row.Children.Add(new TextBlock
        {
            Text = text, TextWrapping = TextWrapping.Wrap,
            Foreground = Brush(item is ImageViewModel ? "MutedTextBrush" : "BodyTextBrush"),
        });
        return row;
    }

    private Button Entry(Control content, BoardItemViewModel target)
    {
        var button = new Button { Classes = { "entry" }, Content = content };
        button.Click += (_, _) =>
        {
            Close();
            Picked?.Invoke(target);
        };
        return button;
    }

    private IBrush Brush(string key) => ThemeResources.Find(this, key) as IBrush ?? Brushes.Gray;
}
