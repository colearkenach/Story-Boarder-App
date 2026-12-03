using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Avalonia.Android;
using StoryBoarder.Services;
using StoryBoarder.Views;

namespace StoryBoarder.Android;

[Activity(
    Label = "Story Boarder",
    Theme = "@style/StoryBoarderTheme",
    Icon = "@mipmap/ic_launcher",
    MainLauncher = true,
    // One board, one window: things shared from other apps land on the board that's open.
    LaunchMode = LaunchMode.SingleTask,
    // Rotating, resizing (split screen, foldables) and dark mode don't restart the app.
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout
        | ConfigChanges.SmallestScreenSize | ConfigChanges.Density | ConfigChanges.UiMode | ConfigChanges.Keyboard
        | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation)]
// Story Boarder in the share sheet: text (one sticky note, or one per item of a list) and pictures.
[IntentFilter([Intent.ActionSend], Categories = [Intent.CategoryDefault], DataMimeType = "text/plain")]
[IntentFilter([Intent.ActionSend, Intent.ActionSendMultiple], Categories = [Intent.CategoryDefault], DataMimeType = "image/*")]
public class MainActivity : AvaloniaMainActivity
{
    /// <summary>The activity on screen, which ads and the consent form are shown in.</summary>
    public static MainActivity? Current { get; private set; }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        Current = this;
        base.OnCreate(savedInstanceState);
        // Premium users get no ads, so no consent form either. If Premium goes away (a refund), ads start then.
        Billing.Instance.Changed += StartAdsUnlessPremium;
        StartAdsUnlessPremium();
        // Not when Android recreates the activity: the share it was started with was already added.
        if (savedInstanceState is null) ReceiveShare(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        ReceiveShare(intent);
    }

    // Hands text and pictures shared from another app to the board. Pictures are read in the background; the
    // permission to read them lasts while this activity is alive.
    private void ReceiveShare(Intent? intent)
    {
        if (intent?.Action is not (Intent.ActionSend or Intent.ActionSendMultiple)) return;
        var subject = intent.GetStringExtra(Intent.ExtraSubject);
        var text = intent.GetCharSequenceExtra(Intent.ExtraText)?.ToString();
        var uris = new List<global::Android.Net.Uri>();
        // Android copies shared files into ClipData, for single and multiple shares alike.
        for (var i = 0; i < (intent.ClipData?.ItemCount ?? 0); i++)
            if (intent.ClipData!.GetItemAt(i)?.Uri is { } uri) uris.Add(uri);
        if (uris.Count == 0) uris.AddRange(StreamExtras(intent));
        var resolver = ContentResolver;
        _ = Task.Run(() =>
        {
            var pictures = new List<byte[]>();
            foreach (var uri in uris)
            {
                try
                {
                    if (resolver?.GetType(uri) is { } type && !type.StartsWith("image/", StringComparison.Ordinal)) continue;
                    using var stream = resolver?.OpenInputStream(uri);
                    if (stream is null) continue;
                    using var memory = new MemoryStream();
                    stream.CopyTo(memory);
                    pictures.Add(memory.ToArray());
                }
                catch (Exception ex) when (ex is IOException or Java.Lang.SecurityException or Java.IO.FileNotFoundException)
                {
                    // Skip a picture that can't be read; the rest still arrive.
                }
            }
            if (pictures.Count > 0 || !string.IsNullOrWhiteSpace(text) || !string.IsNullOrWhiteSpace(subject))
                MainView.Receive(new IncomingShare(subject, text, pictures));
        });
    }

    private void StartAdsUnlessPremium()
    {
        if (!Billing.Instance.IsPremium && Current == this) Ads.Start(this);
    }

    // EXTRA_STREAM itself, for senders whose share didn't go through ClipData.
    private static IEnumerable<global::Android.Net.Uri> StreamExtras(Intent intent)
    {
        var type = Java.Lang.Class.FromType(typeof(global::Android.Net.Uri));
        if (intent.Action == Intent.ActionSendMultiple)
        {
            var list = OperatingSystem.IsAndroidVersionAtLeast(33)
                ? intent.GetParcelableArrayListExtra(Intent.ExtraStream, type)
#pragma warning disable CA1422 // the way before Android 13
                : intent.GetParcelableArrayListExtra(Intent.ExtraStream);
#pragma warning restore CA1422
            return list?.OfType<global::Android.Net.Uri>() ?? [];
        }
        var one = OperatingSystem.IsAndroidVersionAtLeast(33)
            ? intent.GetParcelableExtra(Intent.ExtraStream, type)
#pragma warning disable CA1422
            : intent.GetParcelableExtra(Intent.ExtraStream);
#pragma warning restore CA1422
        return one is global::Android.Net.Uri uri ? [uri] : [];
    }

    protected override void OnResume()
    {
        base.OnResume();
        Ads.Resume();
        // Picks up purchases finished elsewhere (e.g. a pending payment that went through) and refunds.
        _ = Billing.Instance.RefreshAsync();
    }

    protected override void OnPause()
    {
        Ads.Pause();
        base.OnPause();
    }

    protected override void OnDestroy()
    {
        Billing.Instance.Changed -= StartAdsUnlessPremium;
        if (Current == this) Current = null;
        base.OnDestroy();
    }
}
