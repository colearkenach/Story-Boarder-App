using System.Text;
using StoryBoarder.ViewModels;

namespace StoryBoarder.Services;

/// <summary>One frame's contents in the outline, or the notes that aren't in any frame (<see cref="Frame"/> null).</summary>
public sealed record OutlineSection(FrameViewModel? Frame, string Title, IReadOnlyList<BoardItemViewModel> Items);

/// <summary>
/// The board as a list: each frame (in reading order) with the notes, text and pictures in it, then whatever isn't in a
/// frame. Within a section items go in reading order, except that arrows are followed: a chain of notes joined by
/// arrows reads in the order the arrows point.
/// </summary>
public static class Outline
{
    public static List<OutlineSection> Build(BoardViewModel board)
    {
        var frames = board.FramesInReadingOrder().ToList();
        var contents = frames.ToDictionary(f => f, _ => new List<BoardItemViewModel>());
        var loose = new List<BoardItemViewModel>();
        foreach (var item in board.Items.Where(i => i is not FrameViewModel))
        {
            // The smallest frame around the item, for frames inside frames.
            var frame = frames.Where(f => f.Contains(item)).MinBy(f => f.Width * f.Height);
            (frame is null ? loose : contents[frame]).Add(item);
        }

        var sections = frames
            .Select(f => new OutlineSection(f, string.IsNullOrWhiteSpace(f.Text) ? "Untitled frame" : f.Text.Trim(), Order(contents[f], board)))
            .ToList();
        if (loose.Count > 0)
            sections.Add(new OutlineSection(null, frames.Count > 0 ? "Not in a frame" : "Notes", Order(loose, board)));
        return sections;
    }

    /// <summary>Plain text, with "- " before each item, which reads well anywhere and is also Markdown.</summary>
    public static string ToText(string title, IEnumerable<OutlineSection> sections)
    {
        var text = new StringBuilder();
        text.Append(title).Append('\n').Append(new string('=', Math.Max(3, title.Length))).Append('\n');
        foreach (var section in sections)
        {
            text.Append('\n').Append(section.Title).Append('\n');
            foreach (var item in section.Items)
            {
                if (ItemText(item) is not { } line) continue;
                // Lines after the first are indented, so they stay with their item.
                text.Append("- ").Append(line.Replace("\n", "\n  ")).Append('\n');
            }
        }
        return text.ToString();
    }

    /// <summary>What an item says in the outline; null for an empty note or text.</summary>
    public static string? ItemText(BoardItemViewModel item) => item switch
    {
        ImageViewModel => "[Picture]",
        _ when string.IsNullOrWhiteSpace(item.Text) => null,
        _ => item.Text.Replace("\r\n", "\n").Trim(),
    };

    // Reading order (rows top to bottom, each left to right), then arrows followed from where chains start.
    private static List<BoardItemViewModel> Order(List<BoardItemViewModel> items, BoardViewModel board)
    {
        var reading = ReadingOrder(items);
        var inSection = items.ToHashSet();
        var arrows = board.Connectors.Where(c => inSection.Contains(c.From) && inSection.Contains(c.To)).ToList();
        if (arrows.Count == 0) return reading;

        var rank = reading.Select((item, i) => (item, i)).ToDictionary(p => p.item, p => p.i);
        var next = arrows.GroupBy(c => c.From).ToDictionary(g => g.Key, g => g.Select(c => c.To).OrderBy(t => rank[t]).ToList());
        var pointedAt = arrows.Select(c => c.To).ToHashSet();
        var result = new List<BoardItemViewModel>();
        var seen = new HashSet<BoardItemViewModel>();

        void Visit(BoardItemViewModel item)
        {
            if (!seen.Add(item)) return;
            result.Add(item);
            foreach (var target in next.GetValueOrDefault(item) ?? []) Visit(target);
        }

        // Chains from their starts first; then anything left (loops of arrows start from their first item in reading order).
        foreach (var item in reading.Where(i => !pointedAt.Contains(i))) Visit(item);
        foreach (var item in reading) Visit(item);
        return result;
    }

    private static List<BoardItemViewModel> ReadingOrder(IEnumerable<BoardItemViewModel> items) =>
        BoardViewModel.InRows(items).SelectMany(row => row).ToList();
}
