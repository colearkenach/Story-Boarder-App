namespace StoryBoarder.Models;

/// <summary>A ready-made board to start from (☰ → New from template, or the empty board's button).</summary>
public sealed record BoardTemplate(string Name, string Description, Func<BoardData> Build);

/// <summary>The starter templates. Positions are in board units; a note is 200 square.</summary>
public static class Templates
{
    private const double Note = 200, Gap = 24, Padding = 48;
    private const string Yellow = "#FFF9B1", Blue = "#A6CCF5", Green = "#D5F692", Pink = "#FFCEE0", Gray = "#E6E6E6",
        Orange = "#FF9D48", Violet = "#C6A2D2", Gold = "#F5D128";

    public static readonly BoardTemplate[] All =
    {
        new("Storyboard", "Six shots in order, with a line under each for what happens.", Storyboard),
        new("Three acts", "Setup, conflict and resolution, with the turning points to fill in.", ThreeActs),
        new("Hero's journey", "The twelve stages of the classic adventure, in a loop.", HerosJourney),
        new("Character profile", "Who they are, what they want, and what stands in their way.", CharacterProfile),
        new("Mind map", "One idea in the middle, with branches to grow from it.", MindMap),
        new("To-do board", "To do, Doing and Done columns for the work ahead.", ToDoBoard),
    };

    private static BoardData Storyboard()
    {
        var b = new Builder();
        const double width = 480, height = 270; // 16:9
        for (var i = 0; i < 6; i++)
        {
            var (x, y) = (i % 3 * (width + 80), i / 3 * (height + 190));
            b.Frame($"Shot {i + 1}", x, y, width, height);
            b.Text("What happens, and what's said", x, y + height + 16, width, 64);
        }
        return b.Data;
    }

    private static BoardData ThreeActs()
    {
        var b = new Builder();
        var acts = new (string Title, string Color, string[] Beats)[]
        {
            ("Act 1: Setup", Yellow, ["Opening image", "The hook", "Inciting incident", "Turning point: the hero commits"]),
            ("Act 2: Conflict", Blue, ["Rising stakes", "Midpoint twist", "All seems lost", "Turning point: a new plan"]),
            ("Act 3: Resolution", Green, ["Climax", "The final choice", "Resolution", "Closing image"]),
        };
        var size = Padding * 2 + Note * 2 + Gap;
        for (var a = 0; a < acts.Length; a++)
        {
            var x = a * (size + 80);
            b.Frame(acts[a].Title, x, 0, size, size);
            for (var i = 0; i < 4; i++)
                b.Note(acts[a].Beats[i], x + Padding + i % 2 * (Note + Gap), Padding + i / 2 * (Note + Gap), acts[a].Color);
        }
        return b.Data;
    }

    private static BoardData HerosJourney()
    {
        var b = new Builder();
        string[] stages =
        [
            "The ordinary world", "The call to adventure", "Refusing the call", "Meeting the mentor",
            "Crossing the threshold", "Tests, allies and enemies", "Approaching the inmost cave", "The ordeal",
            "The reward", "The road back", "Resurrection", "Returning with the elixir",
        ];
        const double radius = 620;
        var ids = new List<string>();
        for (var i = 0; i < stages.Length; i++)
        {
            var angle = -Math.PI / 2 + i * 2 * Math.PI / stages.Length; // clockwise from the top
            var color = i < 4 ? Yellow : i < 8 ? Orange : Green;       // departure, ordeal, return
            ids.Add(b.Note(stages[i], radius * Math.Cos(angle) - Note / 2, radius * Math.Sin(angle) - Note / 2, color));
        }
        for (var i = 0; i < ids.Count; i++) b.Arrow(ids[i], ids[(i + 1) % ids.Count]);
        b.Text("The hero's journey", -200, -32, 400, 64);
        return b.Data;
    }

    private static BoardData CharacterProfile()
    {
        var b = new Builder();
        string[] prompts = ["Name and role", "What they want", "What they need", "Their flaw", "Their past", "How they change"];
        var (width, height) = (Padding * 2 + Note * 3 + Gap * 2, Padding * 2 + Note * 2 + Gap);
        b.Frame("Character", 0, 0, width, height);
        for (var i = 0; i < prompts.Length; i++)
            b.Note(prompts[i], Padding + i % 3 * (Note + Gap), Padding + i / 3 * (Note + Gap), Pink);
        return b.Data;
    }

    private static BoardData MindMap()
    {
        var b = new Builder();
        const double center = 260, radius = 440;
        var main = b.Note("The big idea", -center / 2, -center / 2, Gold, center);
        string[] branches = ["Theme", "Setting", "Characters", "Conflict", "Mood", "Questions"];
        string[] colors = [Blue, Green, Pink, Orange, Violet, Gray];
        for (var i = 0; i < branches.Length; i++)
        {
            var angle = -Math.PI / 2 + i * 2 * Math.PI / branches.Length;
            var id = b.Note(branches[i], radius * Math.Cos(angle) * 1.25 - Note / 2, radius * Math.Sin(angle) - Note / 2, colors[i]);
            b.Arrow(main, id);
        }
        return b.Data;
    }

    private static BoardData ToDoBoard()
    {
        var b = new Builder();
        var columns = new (string Title, string Color, string[] Notes)[]
        {
            ("To do", Yellow, ["Outline the first act", "Sketch the main character", "Find reference pictures"]),
            ("Doing", Blue, ["Write the opening scene"]),
            ("Done", Green, ["Pick a working title"]),
        };
        var (width, height) = (Padding * 2 + Note, Padding * 2 + Note * 3 + Gap * 2);
        for (var c = 0; c < columns.Length; c++)
        {
            var x = c * (width + 60);
            b.Frame(columns[c].Title, x, 0, width, height);
            for (var i = 0; i < columns[c].Notes.Length; i++)
                b.Note(columns[c].Notes[i], x + Padding, Padding + i * (Note + Gap), columns[c].Color);
        }
        return b.Data;
    }

    /// <summary>Adds items with top-left positions, and gives each an id for arrows.</summary>
    private sealed class Builder
    {
        public BoardData Data { get; } = new();

        public string Frame(string title, double x, double y, double width, double height) =>
            Add(ItemKind.Frame, title, x, y, width, height, Palette.Frame);

        public string Note(string text, double x, double y, string color, double size = Templates.Note) =>
            Add(ItemKind.Note, text, x, y, size, size, color);

        public string Text(string text, double x, double y, double width, double height) =>
            Add(ItemKind.Text, text, x, y, width, height, Palette.DefaultNote);

        public void Arrow(string from, string to) => Data.Connectors.Add(new ConnectorData { From = from, To = to });

        private string Add(ItemKind kind, string text, double x, double y, double width, double height, string color)
        {
            var id = $"t{Data.Items.Count + 1}";
            Data.Items.Add(new BoardItemData
            {
                Id = id, Kind = kind, Text = text, X = x, Y = y, Width = width, Height = height, Color = color,
            });
            return id;
        }
    }
}
