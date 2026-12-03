using Android.Content;
using Android.Views;
using AndroidX.Core.Content;
using StoryBoarder.Services;

namespace StoryBoarder.Android;

/// <summary>The share sheet and vibration feedback, for the shared app code (MainView.Share and MainView.Haptic).</summary>
internal static class Sharing
{
    // Must match the provider's authorities in AndroidManifest.xml.
    private const string FileProviderSuffix = ".files";

    public static void Share(ShareContent content)
    {
        if (MainActivity.Current is not { } activity) return;
        var send = new Intent(Intent.ActionSend);
        send.PutExtra(Intent.ExtraSubject, content.Title);
        send.PutExtra(Intent.ExtraTitle, content.Title);
        if (content.Text is { } text) send.PutExtra(Intent.ExtraText, text);

        if (content is { FileName: { } name, FileData: { } data })
        {
            // Only the latest shared file is kept: the folder is emptied each time.
            var folder = new Java.IO.File(activity.CacheDir, "shared");
            foreach (var old in folder.ListFiles() ?? []) old.Delete();
            folder.Mkdirs();
            var file = new Java.IO.File(folder, name);
            System.IO.File.WriteAllBytes(file.AbsolutePath, data);
            var uri = FileProvider.GetUriForFile(activity, activity.PackageName + FileProviderSuffix, file);
            send.SetType(content.MimeType ?? "application/octet-stream");
            send.PutExtra(Intent.ExtraStream, uri);
            // ClipData lets the share sheet show a preview of the picture.
            send.ClipData = ClipData.NewRawUri(name, uri);
            send.AddFlags(ActivityFlags.GrantReadUriPermission);
        }
        else
        {
            send.SetType("text/plain");
        }
        activity.StartActivity(Intent.CreateChooser(send, content.Title));
    }

    public static void Vibrate(HapticKind kind)
    {
        var view = MainActivity.Current?.Window?.DecorView;
        view?.PerformHapticFeedback(kind switch
        {
            HapticKind.LongPress => FeedbackConstants.LongPress,
            HapticKind.Tick => FeedbackConstants.ClockTick,
            _ when OperatingSystem.IsAndroidVersionAtLeast(30) => FeedbackConstants.Confirm,
            _ => FeedbackConstants.VirtualKey,
        });
    }
}
