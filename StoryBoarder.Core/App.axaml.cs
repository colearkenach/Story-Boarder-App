using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using StoryBoarder.Services;
using StoryBoarder.Views;

namespace StoryBoarder;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <summary>Switches the app to light, dark, or whatever the system uses.</summary>
    public static void ApplyTheme(AppTheme theme)
    {
        if (Current is null) return;
        Current.RequestedThemeVariant = theme switch
        {
            AppTheme.Light => ThemeVariant.Light,
            AppTheme.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
    }

    public override void OnFrameworkInitializationCompleted()
    {
        ApplyTheme(AppSettings.Current.Theme);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow(desktop.Args ?? []);
        else if (ApplicationLifetime is IActivityApplicationLifetime activity)
            activity.MainViewFactory = () => new MainView();
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
            singleView.MainView = new MainView();

        // Show unexpected errors instead of letting the app vanish with unsaved work.
        Dispatcher.UIThread.UnhandledException += (_, args) =>
        {
            Console.Error.WriteLine($"Story Boarder: unhandled error: {args.Exception}");
            if (MainView.Current is not { } view) return;
            args.Handled = true;
            _ = view.ShowMessageAsync($"Something went wrong.\n\n{args.Exception.Message}");
        };

        base.OnFrameworkInitializationCompleted();
    }
}
