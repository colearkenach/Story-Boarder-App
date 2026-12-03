using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using StoryBoarder.Controls;
using StoryBoarder.Models;

namespace StoryBoarder.Views;

/// <summary>
/// The template picker. Tapping a card raises <see cref="Picked"/>; the close button, a tap outside, Esc or Android's
/// back button close it without one.
/// </summary>
public partial class TemplatesView : UserControl
{
    public TemplatesView()
    {
        InitializeComponent();
        foreach (var template in Templates.All) Cards.Children.Add(Card(template));
        Backdrop.PointerPressed += (_, e) =>
        {
            if (ReferenceEquals(e.Source, Backdrop)) Close();
        };
        // Two cards across on a phone, three on anything wider.
        Scroller.SizeChanged += (_, e) => Cards.Columns = e.NewSize.Width < 560 ? 2 : 3;
        IsVisible = false;
    }

    /// <summary>Raised with the template the user chose.</summary>
    public event Action<BoardTemplate>? Picked;

    /// <summary>Raised whenever the picker closes, with a template or not.</summary>
    public event Action? Closed;

    /// <param name="compact">A phone: the picker fills the screen.</param>
    /// <param name="replacesBoard">Something is on the board, which the template will replace.</param>
    public void Open(bool compact, bool replacesBoard)
    {
        Sheet.Margin = compact ? new Thickness(0) : new Thickness(24);
        Sheet.CornerRadius = compact ? new CornerRadius(0) : new CornerRadius(14);
        Sheet.MaxHeight = compact ? double.PositiveInfinity : 760;
        Intro.Text = replacesBoard
            ? "Pick a board to start a new one from. You'll be asked to save this one first if it has changes."
            : "Pick a board to start from. Everything on it can be changed, moved or deleted.";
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

    private Button Card(BoardTemplate template)
    {
        var card = new Button
        {
            Classes = { "card" },
            Content = new StackPanel
            {
                Children =
                {
                    new Border
                    {
                        Height = 110,
                        CornerRadius = new CornerRadius(11, 11, 0, 0),
                        ClipToBounds = true,
                        Child = new BoardThumbnail { Board = template.Build() },
                    },
                    new TextBlock
                    {
                        Text = template.Name, FontWeight = FontWeight.SemiBold, FontSize = 15,
                        Margin = new Thickness(12, 10, 12, 2),
                    },
                    new TextBlock
                    {
                        Text = template.Description, TextWrapping = TextWrapping.Wrap, FontSize = 13,
                        Margin = new Thickness(12, 0, 12, 12), VerticalAlignment = VerticalAlignment.Top,
                        [!TextBlock.ForegroundProperty] = this.GetResourceObservable("MutedTextBrush").ToBinding(),
                    },
                },
            },
        };
        AutomationProperties.SetName(card, template.Name);
        card.Click += (_, _) =>
        {
            Close();
            Picked?.Invoke(template);
        };
        return card;
    }
}
