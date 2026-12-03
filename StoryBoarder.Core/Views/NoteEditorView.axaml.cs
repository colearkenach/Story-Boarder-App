using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using StoryBoarder.Controls;
using StoryBoarder.Models;
using StoryBoarder.ViewModels;

namespace StoryBoarder.Views;

/// <summary>
/// The full-screen editor for phones. <see cref="Open"/> it with a note, text or frame; Done, Android's back button, Esc
/// (or Enter in a frame title) raise <see cref="Finished"/>, and the board applies <see cref="Text"/> and
/// <see cref="NoteColor"/> to <see cref="Item"/> as one undo step.
/// </summary>
public partial class NoteEditorView : UserControl
{
    private IReadOnlyList<PaletteColor> _swatches = [];
    private TopLevel? _top;

    public NoteEditorView()
    {
        InitializeComponent();
        // Painted with the theme's colors, so repainted if the theme changes while it's open.
        ActualThemeVariantChanged += (_, _) =>
        {
            if (!IsVisible) return;
            Paint();
            BuildSwatches();
        };
        IsVisible = false;
    }

    /// <summary>The note, text or frame being edited, while the editor is open.</summary>
    public BoardItemViewModel? Item { get; private set; }

    /// <summary>The note's color as picked here ("#RRGGBB"); null for text and frames.</summary>
    public string? NoteColor { get; private set; }

    public string Text => Box.Text ?? "";

    /// <summary>A swatch was tapped: a color (see <see cref="SetColor"/>), or "+" for the color picker.</summary>
    public event Action<PaletteColor>? SwatchClicked;

    /// <summary>Editing is done. Raised once per <see cref="Open"/>, while <see cref="Item"/> is still set.</summary>
    public event Action? Finished;

    /// <summary>The swatches to offer (the board's: defaults, recent picks, then "+"). Kept up to date as they change.</summary>
    public void SetSwatches(ObservableCollection<PaletteColor> swatches)
    {
        _swatches = swatches;
        swatches.CollectionChanged += (_, _) =>
        {
            if (IsVisible) BuildSwatches();
        };
    }

    public void Open(BoardItemViewModel item)
    {
        Item = item;
        var (title, placeholder) = item switch
        {
            NoteViewModel => ("Sticky note", "Write your idea…"),
            FrameViewModel => ("Frame title", "Name this frame"),
            _ => ("Text", "Type here…"),
        };
        Title.Text = title;
        Box.PlaceholderText = placeholder;
        // A frame title is one line, so Enter finishes it; notes and text take new lines.
        var isFrame = item is FrameViewModel;
        Box.AcceptsReturn = !isFrame;
        Box.TextWrapping = isFrame ? TextWrapping.NoWrap : TextWrapping.Wrap;
        Paper.VerticalAlignment = isFrame ? VerticalAlignment.Top : VerticalAlignment.Stretch;
        NoteColor = item is NoteViewModel ? item.Color : null;
        Swatches.IsVisible = item is NoteViewModel;
        Box.Text = item.Text;
        Paint();
        BuildSwatches();
        IsVisible = true;
        WatchKeyboard();
        FocusText();
    }

    /// <summary>Puts the caret back in the text (after the color picker, say), at the end.</summary>
    public void FocusText() => Dispatcher.UIThread.Post(() =>
    {
        if (!IsVisible) return;
        Box.Focus();
        Box.CaretIndex = Box.Text?.Length ?? 0;
    }, DispatcherPriority.Loaded);

    public void SetColor(string hex)
    {
        if (Item is not NoteViewModel) return;
        NoteColor = hex;
        Paint();
        BuildSwatches();
    }

    /// <summary>Closes the editor and raises <see cref="Finished"/>. Does nothing if it isn't open.</summary>
    public void Finish()
    {
        if (!IsVisible) return;
        IsVisible = false;
        StopWatchingKeyboard();
        Finished?.Invoke();
        Item = null;
        NoteColor = null;
    }

    private void Done_Click(object? sender, RoutedEventArgs e) => Finish();

    // The note's own color behind the text (and text that reads on it); text and frames get the plain page.
    private void Paint()
    {
        if (Item is NoteViewModel)
        {
            Paper.Background = Converters.BrushFor(NoteColor);
            Paper.BorderBrush = new SolidColorBrush(Color.Parse("#14000000"));
            Box.Foreground = Box.CaretBrush = Converters.TextBrushFor(NoteColor);
        }
        else
        {
            Paper.Background = Brush("ChromeBrush");
            Paper.BorderBrush = Brush("ChromeBorderBrush");
            Box.Foreground = Box.CaretBrush = Brush("TextBrush");
        }
    }

    private void BuildSwatches()
    {
        Swatches.Children.Clear();
        if (Item is not NoteViewModel) return;
        foreach (var swatch in _swatches)
        {
            Control face = swatch.IsPicker
                ? new Border
                {
                    CornerRadius = new CornerRadius(16), Background = this.FindResource("RainbowBrush") as IBrush,
                    Child = new Icon
                    {
                        Data = this.FindResource("Icon.Plus") as Geometry, Foreground = Brushes.White, StrokeWidth = 3,
                        Width = 14, Height = 14,
                    },
                }
                : new Border
                {
                    CornerRadius = new CornerRadius(16), Background = Converters.BrushFor(swatch.Hex),
                    BorderBrush = new SolidColorBrush(Color.Parse("#26000000")), BorderThickness = new Thickness(1),
                };
            var button = new Button { Classes = { "swatch" }, Content = face, Margin = new Thickness(2) };
            // A ring around the note's current color.
            if (!swatch.IsPicker && string.Equals(swatch.Hex, NoteColor, StringComparison.OrdinalIgnoreCase))
                button.BorderBrush = Brush("AccentTextBrush");
            ToolTip.SetTip(button, swatch.Name);
            AutomationProperties.SetName(button, swatch.Name);
            button.Click += (_, _) => SwatchClicked?.Invoke(swatch);
            Swatches.Children.Add(button);
        }
    }

    // ---------- Staying above the on-screen keyboard ----------

    private void WatchKeyboard()
    {
        _top = TopLevel.GetTopLevel(this);
        if (_top?.InputPane is { } pane) pane.StateChanged += OnInputPaneChanged;
        FitAboveKeyboard();
    }

    private void StopWatchingKeyboard()
    {
        if (_top?.InputPane is { } pane) pane.StateChanged -= OnInputPaneChanged;
        _top = null;
        Body.Margin = default;
    }

    private void OnInputPaneChanged(object? sender, InputPaneStateEventArgs e) =>
        Dispatcher.UIThread.Post(FitAboveKeyboard, DispatcherPriority.Background);

    // Shrinks the page to the part the keyboard doesn't cover, so the text and caret stay in sight while typing.
    private void FitAboveKeyboard()
    {
        if (_top?.InputPane is not { } pane || this.TranslatePoint(default, _top) is not { } origin) return;
        var covered = pane.State == InputPaneState.Open && pane.OccludedRect.Height > 0
            ? Math.Max(0, origin.Y + Bounds.Height - pane.OccludedRect.Top)
            : 0;
        Body.Margin = new Thickness(0, 0, 0, covered);
    }

    private IBrush Brush(string key) => ThemeResources.Find(this, key) as IBrush ?? Brushes.Gray;
}
