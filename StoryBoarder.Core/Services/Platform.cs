namespace StoryBoarder.Services;

/// <summary>The kinds of vibration feedback the app asks for (on phones and tablets).</summary>
public enum HapticKind
{
    /// <summary>A long press opened a menu.</summary>
    LongPress,

    /// <summary>A small step: an arrow found an item to point at.</summary>
    Tick,

    /// <summary>Something was done: an arrow was connected.</summary>
    Confirm,
}

/// <summary>
/// Something to hand to another app through the system's share sheet: some text, a file, or both.
/// <paramref name="FileName"/> and <paramref name="FileData"/> go together; <paramref name="MimeType"/> describes them.
/// </summary>
public sealed record ShareContent(
    string Title,
    string? Text = null,
    string? FileName = null,
    byte[]? FileData = null,
    string? MimeType = null);

/// <summary>
/// Text and pictures another app shared to Story Boarder. <paramref name="Subject"/> is the title some apps send
/// along (a web page's, with its link as <paramref name="Text"/>).
/// </summary>
public sealed record IncomingShare(string? Subject, string? Text, IReadOnlyList<byte[]> Pictures);
