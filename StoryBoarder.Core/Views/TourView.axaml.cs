using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace StoryBoarder.Views;

/// <summary>
/// The quick tour over the board: a few cards, stepped through with Next and Back or by swiping. Closing it (Skip,
/// the last card's button, or Android's back button) raises <see cref="Closed"/>.
/// </summary>
public partial class TourView : UserControl
{
    private const double SwipeDistance = 50;

    private int _step;
    private Point? _swipeStart;

    public TourView()
    {
        InitializeComponent();
        for (var i = 0; i < Pages.Children.Count; i++)
            Dots.Children.Add(new Border { Classes = { "dot" } });
        // Tunneling, and handled events too, so a swipe that starts on a button still counts.
        Card.AddHandler(PointerPressedEvent, OnSwipeStart, RoutingStrategies.Tunnel, handledEventsToo: true);
        Card.AddHandler(PointerReleasedEvent, OnSwipeEnd, RoutingStrategies.Tunnel, handledEventsToo: true);
        SizeChanged += (_, e) => FitArt(e.NewSize.Height);
        IsVisible = false;
    }

    /// <summary>Raised when the tour is closed, by finishing or skipping it.</summary>
    public event Action? Closed;

    /// <summary>Opens the tour at its first card. <paramref name="compact"/>: a phone, with the tools at the bottom.</summary>
    public void Open(bool compact)
    {
        AddBody.Text = compact
            ? "Use the bar at the bottom of the screen to add a sticky note, text, a frame or pictures. Quicker still: double-tap any empty spot for a new note."
            : "Use the buttons in the toolbar to add a sticky note, text, a frame or pictures. Quicker still: double-tap any empty spot for a new note.";
        ShowStep(0);
        IsVisible = true;
    }

    public void Close()
    {
        if (!IsVisible) return;
        IsVisible = false;
        Closed?.Invoke();
    }

    /// <summary>Keyboard control (a tablet with a keyboard): arrows step through, Enter goes on, Esc closes.</summary>
    public void HandleKey(Key key)
    {
        switch (key)
        {
            case Key.Escape: Close(); break;
            case Key.Left: ShowStep(_step - 1); break;
            case Key.Right: ShowStep(_step + 1); break;
            case Key.Enter: Next(); break;
        }
    }

    private bool IsLast => _step == Pages.Children.Count - 1;

    private void Next()
    {
        if (IsLast) Close();
        else ShowStep(_step + 1);
    }

    private void ShowStep(int step)
    {
        _step = Math.Clamp(step, 0, Pages.Children.Count - 1);
        for (var i = 0; i < Pages.Children.Count; i++)
        {
            Pages.Children[i].Classes.Set("current", i == _step);
            Dots.Children[i].Classes.Set("current", i == _step);
        }
        BackButton.IsVisible = _step > 0;
        SkipButton.IsVisible = !IsLast;
        NextButton.Content = IsLast ? "Start planning" : "Next";
    }

    // On short screens (a phone on its side) the pictures shrink so the text and buttons still fit.
    private void FitArt(double height)
    {
        var art = Math.Clamp(height - 330, 90, 170);
        foreach (var page in Pages.Children.OfType<StackPanel>())
            if (page.Children.FirstOrDefault() is Border border) border.Height = art;
    }

    private void OnSwipeStart(object? sender, PointerPressedEventArgs e) => _swipeStart = e.GetPosition(Card);

    private void OnSwipeEnd(object? sender, PointerReleasedEventArgs e)
    {
        if (_swipeStart is not { } start) return;
        _swipeStart = null;
        var delta = e.GetPosition(Card) - start;
        if (Math.Abs(delta.X) < SwipeDistance || Math.Abs(delta.X) < 1.5 * Math.Abs(delta.Y)) return;
        // Swiping left brings in the next card, right the previous one. Swiping past the last card doesn't close the tour.
        if (delta.X < 0) ShowStep(_step + 1);
        else ShowStep(_step - 1);
        e.Handled = true;
    }

    private void Skip_Click(object? sender, RoutedEventArgs e) => Close();
    private void Back_Click(object? sender, RoutedEventArgs e) => ShowStep(_step - 1);
    private void Next_Click(object? sender, RoutedEventArgs e) => Next();
}
