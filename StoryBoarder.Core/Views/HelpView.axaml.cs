using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using StoryBoarder.Controls;

namespace StoryBoarder.Views;

/// <summary>What the help screen should cover, depending on the device and the app's setup.</summary>
/// <param name="Touch">Explain touch gestures (otherwise mouse and keyboard).</param>
/// <param name="Compact">A phone: the tools are in the bar at the bottom, and the help fills the screen.</param>
/// <param name="Mobile">A phone or tablet: offer the quick tour, and explain the menu and ads.</param>
/// <param name="OffersPremium">"Remove ads" is in the menu.</param>
/// <param name="PrivacyPolicy">Link to the privacy policy, if there is one.</param>
public sealed record HelpOptions(bool Touch, bool Compact, bool Mobile, bool OffersPremium, Uri? PrivacyPolicy);

/// <summary>The help screen. Close it with its close button, Esc, Android's back button, or by tapping outside it.</summary>
public partial class HelpView : UserControl
{
    // Theme colors (App.axaml), looked up when the contents are built.
    private IBrush TextBrush => ThemeBrush("TextBrush");
    private IBrush MutedBrush => ThemeBrush("MutedTextBrush");
    private IBrush AccentBrush => ThemeBrush("AccentTextBrush");
    private IBrush BadgeBrush => ThemeBrush("SoftAccentBrush");
    private IBrush TourCardBrush => ThemeBrush("TintBrush");
    private IBrush RuleBrush => ThemeBrush("ChromeBorderBrush");

    private HelpOptions? _options;

    private sealed record Row(string Icon, string What, string How);
    private sealed record Section(string Title, Row[] Rows);

    public HelpView()
    {
        InitializeComponent();
        // A tap on the dimmed board around the sheet closes it.
        Backdrop.PointerPressed += (_, e) =>
        {
            if (ReferenceEquals(e.Source, Backdrop)) Close();
        };
        // Built with the theme's colors, so rebuilt if the theme changes while it's open.
        ActualThemeVariantChanged += (_, _) =>
        {
            if (!IsVisible || _options is null) return;
            var offset = Scroller.Offset;
            Build(_options);
            Scroller.Offset = offset;
        };
        IsVisible = false;
    }

    /// <summary>Raised when the help screen closes.</summary>
    public event Action? Closed;

    /// <summary>Raised by the help screen's "Take the tour" button.</summary>
    public event Action? TourRequested;

    public void Open(HelpOptions options)
    {
        _options = options;
        Build(options);
        Scroller.Offset = default;
        IsVisible = true;
    }

    private void Build(HelpOptions options)
    {
        // Phones: the whole screen. Bigger screens: a sheet over the dimmed board.
        Sheet.Margin = options.Compact ? new Thickness(0) : new Thickness(24);
        Sheet.CornerRadius = options.Compact ? new CornerRadius(0) : new CornerRadius(14);
        Sheet.MaxWidth = options.Compact ? double.PositiveInfinity : 600;
        Sheet.MaxHeight = options.Compact ? double.PositiveInfinity : 820;

        Contents.Children.Clear();
        if (options.Mobile) Contents.Children.Add(TourCard());
        foreach (var section in options.Touch ? TouchHelp(options) : MouseHelp())
        {
            Contents.Children.Add(new TextBlock
            {
                Text = section.Title, FontSize = 16, FontWeight = FontWeight.SemiBold, Foreground = TextBrush,
                Margin = new Thickness(0, 22, 0, 4),
            });
            foreach (var row in section.Rows) Contents.Children.Add(RowView(row));
        }
        Contents.Children.Add(Footer(options));
    }

    public void Close()
    {
        if (!IsVisible) return;
        IsVisible = false;
        Closed?.Invoke();
    }

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();

    // ---------- Contents ----------

    private static IEnumerable<Section> TouchHelp(HelpOptions o)
    {
        // Phones have the add buttons, palette and zoom to fit in a bar at the bottom; tablets in the toolbar.
        var addPlace = o.Compact ? "in the bar at the bottom" : "in the toolbar";
        yield return new Section("Getting around",
        [
            new("Icon.Move", "Move around the board", "Drag empty space with one finger."),
            new("Icon.Zoom", "Zoom", "Pinch with two fingers. Moving them together pans the board too."),
            new("Icon.Fit", "See everything", o.Compact
                ? "Tap the fit button in the bar at the bottom."
                : "Tap the fit button in the zoom controls, at the bottom right."),
            new("Icon.Frames", "Jump to a frame", "Tap the frames button at the top and pick one."),
            new("Icon.Search", "Find something", "Tap search and type: everything that matches gets selected. Press Enter on the keyboard to jump from one match to the next."),
        ]);
        yield return new Section("Adding things",
        [
            new("Icon.Note", "Sticky note", $"Double-tap an empty spot on the board, or tap the sticky-note button {addPlace}."),
            new("Icon.Text", "Text", $"For titles and headings: tap the text button {addPlace}."),
            new("Icon.Frame", "Frame", $"A box that groups notes into an act, a chapter, a character or a place. Tap the frame button {addPlace}."),
            new("Icon.Image", "Pictures", $"Tap the picture button {addPlace} and choose one or more from your device."),
            new("Icon.Color", "Color of new notes", $"Tap the palette button {addPlace} and pick a color, or + for any color you like."),
            new("Icon.Frames", "Start from a template", "Menu → New from template… gives you a storyboard, three acts, a hero's journey, a character profile, a mind map or a to-do board to fill in."),
        ]);
        yield return new Section("Changing things",
        [
            new("Icon.Edit", "Write in a note", o.Compact
                ? "Double-tap a note, text or frame title: it opens full screen, with the note colors at the top. Tap Done or press Back when you're done."
                : "Double-tap a note, text or frame title. Tap the board or press Back when you're done."),
            new("Icon.Move", "Move", "Drag it. A frame takes everything inside it along."),
            new("Icon.Resize", "Resize", "Tap it, then drag the square at its bottom-right corner. Pictures keep their shape."),
            new("Icon.Color", "Recolor", "Tap a note, then tap the palette in the bar that appears. + opens a picker for any color."),
            new("Icon.Undo", "Undo and redo", "Use the curved arrows at the top."),
            new("Icon.More", "Everything else", "Long-press a note, frame, arrow or the board: copy and paste, bring to front, send to back, export and more."),
        ]);
        yield return new Section("Arrows",
        [
            new("Icon.Connect", "Draw an arrow", "Tap a note, then drag one of the dots on its edges onto another note."),
            new("Icon.Note", "Add a connected note", "Drop the dot on empty space instead: a new note appears there, already connected and ready to write in."),
            new("Icon.More", "Reverse or delete an arrow", "Long-press the arrow."),
        ]);
        yield return new Section("Selecting several things",
        [
            new("Icon.SelectArea", "Select an area", "Turn on the select-area button, then drag across the board."),
            new("Icon.Duplicate", "Change them together", "Use the bar that appears to recolor, duplicate or delete them all. Drag any of them to move them all."),
            new("Icon.Frames", "Tidy up", "Select two or more notes, or a frame, then tap ⋮ → Tidy up: they line up in a neat grid."),
        ]);
        yield return new Section("Saving and sharing",
        [
            new("Icon.Save", "Your work is kept", "The open board stays on this device, even if you close the app. Menu → Save stores it as a .storyboard file you can back up, share, or open in Story Boarder for Windows."),
            new("Icon.Open", "Open or start over", "Menu → Open… opens a saved board. Menu → New board starts a fresh one."),
            new("Icon.Export", "Share", o.Mobile
                ? "Menu → Share sends the board as a picture, a board file or text, to any app on your phone. Menu → Export as PNG… saves a picture instead."
                : "Menu → Export as PNG… saves the board as a picture. With things selected, just those."),
            new("Icon.Import", "Send ideas in", o.Mobile
                ? "Share text or pictures from another app and pick Story Boarder. Each line of a list becomes its own sticky note."
                : "Menu → Import CSV… turns a whiteboard exported as CSV into frames and sticky notes."),
        ]);
        yield return new Section("Reading your board",
        [
            new("Icon.Text", "See it as a list", "Menu → Outline lists the board frame by frame. Tap a line to go to it, or copy or share the list as text."),
            new("Icon.Lock", "View only", "Menu → View only locks the board, so you can read it and show it without moving anything by accident. Tap Edit at the bottom to make changes again."),
            new("Icon.Color", "Light or dark", "Menu → Appearance: follow your phone's setting, or always light or dark."),
        ]);
        foreach (var section in CommonHelp(o)) yield return section;
    }

    private static IEnumerable<Section> MouseHelp()
    {
        yield return new Section("Getting around",
        [
            new("Icon.Move", "Pan", "Drag empty space, hold Space and drag, or drag with the middle button anywhere. Arrow keys pan when nothing is selected."),
            new("Icon.Zoom", "Zoom", "Mouse wheel, or Ctrl+= and Ctrl+-."),
            new("Icon.Fit", "See everything", "Ctrl+0, or the fit button at the bottom right."),
            new("Icon.Frames", "Jump to a frame", "Frames in the toolbar."),
            new("Icon.Search", "Find something", "Ctrl+F and type: matches get selected. Enter and Shift+Enter jump between them."),
        ]);
        yield return new Section("Adding things",
        [
            new("Icon.Note", "Sticky note", "Double-click the board, press N, or Sticky note in the toolbar."),
            new("Icon.Text", "Text", "Press T, or Text in the toolbar."),
            new("Icon.Frame", "Frame", "Press F, or Frame in the toolbar. Moving a frame moves everything inside it."),
            new("Icon.Image", "Pictures", "Image in the toolbar, paste one with Ctrl+V, or drop picture files on the board."),
            new("Icon.Color", "Colors", "Click a swatch in the toolbar: it colors the selected notes and the next new ones. + picks any color."),
        ]);
        yield return new Section("Changing things",
        [
            new("Icon.Edit", "Edit text", "Double-click a note, text or frame title, or press Enter. Esc or Ctrl+Enter finishes."),
            new("Icon.Move", "Move", "Drag it (a frame by its body or title). Arrow keys nudge the selection; hold Shift to go further."),
            new("Icon.Resize", "Resize", "Drag the handle at the bottom-right of a selected item."),
            new("Icon.Duplicate", "Copy, cut, paste", "Ctrl+C, Ctrl+X, Ctrl+V. Ctrl+D duplicates, Delete removes. Text pasted from another app becomes a sticky note."),
            new("Icon.Undo", "Undo and redo", "Ctrl+Z and Ctrl+Y."),
            new("Icon.More", "Everything else", "Right-click a note, frame, arrow or the board."),
        ]);
        yield return new Section("Arrows",
        [
            new("Icon.Connect", "Draw an arrow", "Select a note, then drag one of the dots on its sides onto another note."),
            new("Icon.Note", "Add a connected note", "Drop the dot on empty space instead: a new note appears there, already connected."),
            new("Icon.More", "Reverse or delete an arrow", "Click it to select it, then right-click it."),
        ]);
        yield return new Section("Selecting",
        [
            new("Icon.SelectArea", "Select", "Click to select; Ctrl+click to add. Shift+drag draws a selection box. Ctrl+A selects everything."),
            new("Icon.Frames", "Tidy up", "Select two or more notes, or a frame, then right-click → Tidy up: they line up in a neat grid."),
        ]);
        yield return new Section("Files",
        [
            new("Icon.Save", "Save", "Ctrl+S saves, Ctrl+Shift+S saves as. Boards are .storyboard files, with their pictures inside."),
            new("Icon.Open", "Open or start over", "Ctrl+O opens a board (or drop it on the window). Ctrl+N starts a new one."),
            new("Icon.Export", "Export a picture", "Ctrl+E saves the selection, or the whole board, as a PNG."),
            new("Icon.Import", "Import a CSV", "Ctrl+I, or drop a .csv on the window: a whiteboard exported as CSV becomes frames and sticky notes."),
        ]);
        yield return new Section("The ☰ menu",
        [
            new("Icon.Frames", "Start from a template", "New from template… gives you a storyboard, three acts, a hero's journey, a character profile, a mind map or a to-do board to fill in."),
            new("Icon.Text", "Outline", "The board as a list, frame by frame. Click a line to go to it, or copy it or save it as a text file."),
            new("Icon.Lock", "View only", "Locks the board, so you can read it and present it without moving anything by accident. Click Edit at the bottom to make changes again."),
            new("Icon.Color", "Light or dark", "Appearance: follow Windows, or always light or dark."),
        ]);
        foreach (var section in CommonHelp(null)) yield return section;
    }

    private static IEnumerable<Section> CommonHelp(HelpOptions? mobile)
    {
        yield return new Section("Planning tips",
        [
            new("Icon.Frame", "A frame for each act or chapter", "Lay them out like a page, left to right and row by row: the frames list follows that order."),
            new("Icon.Color", "A color for each character or subplot", "Follow a thread across the whole board at a glance."),
            new("Icon.Connect", "Arrows for cause and effect", "Connect the events that lead to each other, and the gaps in your plot stand out."),
        ]);
        if (mobile is not { Mobile: true }) yield break;
        var rows = new List<Row>();
        if (mobile.OffersPremium)
            rows.Add(new("Icon.Star", "Remove ads", "A one-time purchase in the menu removes the ads for good. It belongs to your Google account, so it carries over to a new phone."));
        rows.Add(new("Icon.Lock", "Your boards stay yours", "No account, no sign-in, no cloud. Boards are files on your device."));
        yield return new Section(mobile.OffersPremium ? "Ads and privacy" : "Privacy", rows.ToArray());
    }

    // ---------- Building blocks ----------

    private Control RowView(Row row)
    {
        var badge = new Border
        {
            Width = 34, Height = 34, CornerRadius = new CornerRadius(9), Background = BadgeBrush,
            VerticalAlignment = VerticalAlignment.Top,
            // The "more" dots need a thicker line to be seen (as in the toolbar).
            Child = new Icon
            {
                Data = IconData(row.Icon), Width = 18, Height = 18, Foreground = AccentBrush,
                StrokeWidth = row.Icon == "Icon.More" ? 3 : 1.8,
            },
        };
        var text = new StackPanel
        {
            Margin = new Thickness(12, 0, 0, 0),
            Spacing = 2,
            Children =
            {
                new TextBlock { Text = row.What, FontSize = 14, FontWeight = FontWeight.SemiBold, Foreground = TextBrush, TextWrapping = TextWrapping.Wrap },
                new TextBlock { Text = row.How, FontSize = 14, LineHeight = 20, Foreground = MutedBrush, TextWrapping = TextWrapping.Wrap },
            },
        };
        Grid.SetColumn(text, 1);
        return new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            Margin = new Thickness(0, 7),
            Children = { badge, text },
        };
    }

    private Control TourCard()
    {
        var start = new Button { Content = "Take the tour", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        start.Classes.Add("primary");
        start.Click += (_, _) => TourRequested?.Invoke();
        DockPanel.SetDock(start, Dock.Right);
        var badge = new Border
        {
            Width = 34, Height = 34, CornerRadius = new CornerRadius(17), Background = ThemeBrush("ChromeBrush"),
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0),
            Child = new Icon { Data = IconData("Icon.Bulb"), Width = 18, Height = 18, Foreground = AccentBrush },
        };
        DockPanel.SetDock(badge, Dock.Left);
        return new Border
        {
            Background = TourCardBrush, CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 12),
            Margin = new Thickness(0, 16, 0, 0),
            Child = new DockPanel
            {
                Children =
                {
                    start,
                    badge,
                    new StackPanel
                    {
                        VerticalAlignment = VerticalAlignment.Center,
                        Children =
                        {
                            new TextBlock { Text = "New here?", FontSize = 14, FontWeight = FontWeight.SemiBold, Foreground = TextBrush },
                            new TextBlock { Text = "A one-minute tour of the basics.", FontSize = 13, Foreground = MutedBrush, TextWrapping = TextWrapping.Wrap },
                        },
                    },
                },
            },
        };
    }

    private Control Footer(HelpOptions options)
    {
        var footer = new StackPanel { Margin = new Thickness(0, 26, 0, 0), Spacing = 4 };
        footer.Children.Add(new Border { Height = 1, Background = RuleBrush, Margin = new Thickness(0, 0, 0, 12) });
        var version = typeof(HelpView).Assembly.GetName().Version;
        footer.Children.Add(new TextBlock
        {
            Text = version is null ? "Story Boarder" : $"Story Boarder {version.Major}.{version.Minor}.{version.Build}",
            FontSize = 12, Foreground = MutedBrush,
        });
        if (options.PrivacyPolicy is { } policy)
        {
            var link = new Button
            {
                Content = "Privacy policy", Foreground = AccentBrush, HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(-8, 0, 0, 0),
            };
            link.Classes.Add("tool");
            link.Click += (_, _) => _ = TopLevel.GetTopLevel(this)?.Launcher.LaunchUriAsync(policy);
            footer.Children.Add(link);
        }
        return footer;
    }

    private Geometry? IconData(string key) => this.FindResource(key) as Geometry;

    private IBrush ThemeBrush(string key) => ThemeResources.Find(this, key) as IBrush ?? Brushes.Gray;
}
