using System.Text.Json;

namespace StoryBoarder.Services;

public enum AppTheme
{
    /// <summary>Light or dark, as the system is set.</summary>
    System,
    Light,
    Dark,
}

/// <summary>Small app preferences, kept in the app's private storage next to the phone session.</summary>
public sealed class AppSettings
{
    private const int MaxRecentColors = 6;
    private static AppSettings? _current;

    /// <summary>The quick tour has been closed once, so it doesn't open on its own again.</summary>
    public bool TourSeen { get; set; }

    public AppTheme Theme { get; set; }

    /// <summary>Colors picked with the color picker, newest first ("#RRGGBB").</summary>
    public List<string> RecentColors { get; set; } = new();

    /// <summary>The app's settings, read the first time they're needed.</summary>
    public static AppSettings Current => _current ??= Load();

    private static string FilePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StoryBoarder", "settings.json");

    /// <summary>Puts a picked color first in <see cref="RecentColors"/>, and saves.</summary>
    public void AddRecentColor(string hex)
    {
        RecentColors.RemoveAll(c => c.Equals(hex, StringComparison.OrdinalIgnoreCase));
        RecentColors.Insert(0, hex);
        if (RecentColors.Count > MaxRecentColors) RecentColors.RemoveRange(MaxRecentColors, RecentColors.Count - MaxRecentColors);
        Save();
    }

    private static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize(File.ReadAllText(FilePath), BoardJson.Default.AppSettings) ?? new();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Unreadable settings just mean the defaults.
        }
        return new();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, BoardJson.Default.AppSettings));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Not fatal: the settings just won't be remembered next time.
        }
    }
}
