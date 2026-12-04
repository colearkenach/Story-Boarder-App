# Story Boarder

A small whiteboard for planning stories on Windows and Android phones and tablets (C# / .NET 10 /
[Avalonia](https://avaloniaui.net/)): sticky notes, frames, text, pictures and arrows on an infinite, zoomable board,
with starter templates, an outline view, light and dark themes, and an importer for whiteboards exported as CSV. The
Android app shows a banner ad (AdMob); the Windows app has no ads.

**Get it:** [Google Play](https://play.google.com/store/apps/details?id=com.blackflamestudios.storyboarder) (Android
phones and tablets) · [Windows installer](https://github.com/colearkenach/Story-Boarder-App/releases) ·
[website](https://colearkenach.github.io/Story-Boarder-App/)

## Run it

Windows (also runs on macOS and Linux):

```bash
dotnet run --project StoryBoarder.Desktop
```

Or open `StoryBoarder.sln` in Visual Studio / Rider and run `StoryBoarder.Desktop`.

Android, on a running emulator or a phone connected with USB debugging:

```bash
dotnet build StoryBoarder.Android -t:Run
```

### What you need

- The [.NET 10 SDK](https://dotnet.microsoft.com/download).
- For Android: the .NET Android workload (`dotnet workload install android`, from an admin terminal), and an
  Android SDK with platform 36. If Android Studio is installed, the build uses its JDK and Android SDK on its own;
  `dotnet build StoryBoarder.Android -t:InstallAndroidDependencies -p:AcceptAndroidSdkLicenses=True` fetches
  anything missing.

## Importing a CSV export

Click **Import CSV** (Ctrl+I), or drop a `.csv` onto the window. The importer reads whiteboard exports that
have one text item per row with a blank row between frames, and:

- turns each block of rows into a **frame**, titled with the block's first row;
- lays the remaining rows out as **sticky notes** in a grid inside the frame, sized to their text;
- colors notes that share a label (e.g. every `Class: …`, `Power: …`, `Manifest: …`) so related notes stand out;
- restores bullet lists the export flattened (`- one - two` → one bullet per line) and fixes `&amp;`-style entities.

The CSV doesn't carry positions, colors or connectors, so the layout is generated. Rearrange things
and **Save** to keep your layout as a `.storyboard` file (plain JSON; pictures are stored inside it).
Boards saved as `.mlboard` (the app's older file extension) still open.

On Android, the open board is also kept in the app's private storage whenever the app goes into the background, so
nothing is lost if Android closes it; it reopens where you left off, still linked to the file it came from. If that
saved session ever can't be read, it's set aside as `session.unreadable-<date>.json` instead of being overwritten.

## Planning tools

- **Templates**: ☰ → **New from template…**, or **Start from a template** on an empty board. Storyboard, Three acts,
  Hero's journey, Character profile, Mind map and To-do board, each a new unsaved board named after the template
  (`Models/Templates.cs`).
- **Any color**: the swatches are the eight default colors, then up to four recently picked ones, then **+**, which
  opens a picker (color area, hue slider, hex code, and the colors already on the board). Note text turns white on dark
  colors so it stays readable. Recent colors are kept in `settings.json`.
- **Light and dark**: ☰ → **Appearance** → System, Light or Dark. Sticky notes keep their colors in both.
- **Outline**: ☰ → **Outline** (or **Frames ▾** → Outline of the board) lists the board as text, frame by frame in
  reading order, following arrows from note to note. Tap a line to go to it; copy the list, save it as a `.txt`
  (Windows) or share it (Android).
- **View only**: ☰ → **View only** locks the board: pan, zoom, search, read and share, but nothing can be moved or
  changed. A **View only · Edit** button at the bottom turns it off. On Android it's remembered with the open board.
- **Tidy up**: select two or more notes, texts or pictures (or one frame), then right-click (long-press, or ⋮ on the
  selection bar) → **Tidy up**. They line up in a grid in reading order; a frame's contents wrap to the frame's width
  and the frame fits around them. One undo step.
- **Phone editor**: on phones, editing a note, text or frame title opens a full-screen page with big text, the note's
  color and the swatches, kept above the keyboard. **Done** or Back saves it as one undo step.

## Sharing (Android)

- **Out**: ☰ → **Share** sends the board as a picture, as a `.storyboard` file, or as text (the outline) through
  Android's share sheet; a selection's menu has **Share as picture…**. Files go through a `FileProvider`
  (`Resources/xml/share_paths.xml`) from the app's cache, which is emptied before each share.
- **In**: Story Boarder appears in other apps' share sheets for text and pictures. Shared text becomes sticky notes
  (one per line for a list, with bullets and numbering removed) and shared pictures land on the board, selected and in
  view. It works when the app is already open, and when the share starts it.
- **Haptics**: on touch screens a light tap confirms long-presses and actions like Tidy up. It follows the system's
  touch-feedback setting, so it needs no vibrate permission.

## Controls

With a mouse and keyboard:

| Action | How |
| --- | --- |
| Pan | Drag empty space, Space+drag or middle-drag anywhere, or arrow keys with nothing selected |
| Zoom | Mouse wheel, Ctrl+= / Ctrl+-, Ctrl+0 to fit |
| Add | Sticky note: double-click the board or **N** · Text: **T** · Frame: **F** · Picture: toolbar **Image**, paste (Ctrl+V) or drop files |
| Move | Drag a note, picture or text, or a frame anywhere on its body or title (its contents come along); arrow keys nudge (Shift = further) |
| Resize | Drag the handle at the bottom-right of a selected item (pictures keep their shape) |
| Arrows | Select a note, then drag one of the dots on its sides onto another note, or onto empty space to create a new connected note. Click an arrow to select it; right-click to reverse or delete |
| Edit text | Double-click a note, text or frame title, or Enter; Esc / Ctrl+Enter to finish |
| Tidy up | Select two or more notes (or a frame), right-click → **Tidy up** |
| Select | Click; Ctrl+click to add; Shift+drag for a selection box; Ctrl+A for all |
| Color | Pick a swatch in the toolbar (applies to selected notes and to new notes); **+** for any color |
| Copy / cut / paste | Ctrl+C / Ctrl+X / Ctrl+V (pasting text from another app makes a sticky note) |
| Duplicate / delete | Ctrl+D / Delete |
| Undo / redo | Ctrl+Z / Ctrl+Y |
| Search | Ctrl+F, type to highlight matches, Enter / Shift+Enter to jump between them |
| Jump to a frame | **Frames ▾** in the toolbar |
| Export a picture | **Export** (Ctrl+E) saves the selection, or the whole board if nothing is selected, as a PNG |
| More | Right-click a note, frame, arrow or the board |
| Menu | ☰ at the top left: files, templates, share, outline, view only, appearance, help |

On a touch screen:

| Action | How |
| --- | --- |
| Pan / zoom | Drag empty space with one finger; pinch with two (they pan too) |
| Select / move | Tap an item; drag it to move it |
| Add / edit | Double-tap the board for a new note; double-tap a note, text or frame title to edit it (full screen on phones). Done or Back finishes editing |
| Resize / arrows | Drag the square at a selected item's corner, or one of the dots around a selected note |
| Select several | Turn on the select-area button in the toolbar, then drag across the board |
| Selection actions | The bar that appears over a selection: edit, color, duplicate, delete, and ⋮ for more (Tidy up, share, …) |
| More | Long-press a note, frame, arrow or the board |

New, Open, Save, Import, Export, Share, Outline, View only and Appearance are in the ☰ menu at the top left.

## Help and the quick tour

- **Quick tour**: six swipeable cards that show the basics on a touch screen. It opens by itself the first time the app
  starts on a phone or tablet, and again from ☰ → **Quick tour**, the help screen, or **How it works** on an empty
  board. Closing it once (finishing or skipping) is remembered in `settings.json` in the app's private storage; clear
  the app's data to see it open by itself again.
- **Help**: ☰ → **Help**, or F1 with a keyboard. It explains touch gestures on touch screens and mouse and keyboard
  controls otherwise, plus saving, sharing, the outline and view only, planning tips and (on Android) ads and privacy.

## Ads (Android)

The Android app shows an [AdMob](https://admob.google.com/) adaptive banner under the board. Before showing ads it
asks for consent where the law requires it (EEA, UK, Switzerland) with Google's consent form (UMP); those users can
change their choice later from ☰ → **Ad privacy choices**. The banner takes no space until an ad has loaded.

There are two IDs, and they go in different places:

| ID | Looks like | Where it goes |
| --- | --- | --- |
| App ID | `ca-app-pub-…~…` (with a `~`) | `StoryBoarder.Android/Properties/AndroidManifest.xml` (`com.google.android.gms.ads.APPLICATION_ID`) |
| Banner ad unit ID | `ca-app-pub-…/…` (with a `/`) | `StoryBoarder.Android/Ads.cs` (`BannerUnitId`, in the Release branch) |

Debug builds always use Google's sample banner unit, which only shows test ads, so testing on your own phone can't
load or click real ads (AdMob can suspend an account for that). Release builds, the ones uploaded to Google Play, use
your banner unit. Your app ID is used by both. Still to do in AdMob:

1. In AdMob, set up the GDPR message under **Privacy & messaging** (the consent form shows what you configure there).
2. Publish `store/app-ads.txt` at the root of your developer website (the one in your Play Store listing). See
   `store/README.md`.

To have one of your own devices always get test ads (even from Release builds), run the app on it, find
`setTestDeviceIds(Arrays.asList("…"))` in the device log, and add that ID to `TestDeviceIds` in `Ads.cs`.

## Premium (no ads)

A one-time purchase through Google Play Billing removes the ads for good: ☰ → **Remove ads ($1.99)**, with the price
shown in the user's own currency. Premium users also skip the consent form, since no ads load at all. The code is in
`StoryBoarder.Android/Billing.cs`.

- Ownership is checked with Google Play every time the app starts or comes back to the foreground. The purchase
  belongs to the Google account, so it carries over to reinstalls and new phones, and a refund brings the ads back.
- Each purchase is acknowledged straight away; Google refunds purchases that aren't acknowledged within 3 days.
- Debug builds add ☰ → **Debug: pretend to have Premium**, to try the ad-free app before the product exists (and
  for screenshots without ads). It stays on, even after the app restarts, until you turn it off.

To switch it on in Play Console (once a build with this code is on a testing track):

1. Set up a **payments profile** (Settings → Payments profile), if you haven't.
2. Create a one-time product (Monetize with Play → Products → One-time products) with the product ID **`remove_ads`**
   (it must match `ProductId` in `Billing.cs`), a name such as "Premium: no ads", and the price, then activate it.
3. Add yourself and your testers as **license testers** (Settings → License testing). Their purchases are free test
   transactions, so the whole flow can be tried without paying.

Until the product exists, "Remove ads" says Premium isn't available yet.

## Publishing on Google Play

The full launch checklist (account, testing requirements, AdMob, store listing) is in
[`store/README.md`](store/README.md), with the listing text, form answers and graphics next to it. Building and
uploading a version:

1. Bump `<Version>` in `Directory.Build.props` if you like, and **always** bump `ApplicationVersion` in
   `StoryBoarder.Android/StoryBoarder.Android.csproj` (every upload needs a higher number).
2. Build the signed app bundle:

   ```bash
   powershell -ExecutionPolicy Bypass -File build-release.ps1
   ```

   The first time, it creates the upload key in `Documents\StoryBoarderKeys\storyboarder-upload.keystore` (outside
   the repository). Back that file up and keep its password in a password manager: every update must be signed with
   the same key. The script asks for the password each time, checks it, builds, verifies the signature, and opens
   the folder with `com.blackflamestudios.storyboarder-Signed.aab`.
3. Upload that `.aab` in Play Console, with Play App Signing turned on (the default), and paste the release notes
   from [`store/release-notes.md`](store/release-notes.md) (add a section there for each new version).

Release builds run R8, which shrinks, optimizes and partly obfuscates the Java code (Google Play requires it from
February 2027; the settings are in `StoryBoarder.Android.csproj`). The bundle carries R8's mapping file, so crash reports
in Play Console still show the real names. If a Release build ever crashes with `ClassNotFoundException` or
`NoSuchMethodError` where a Debug build doesn't, R8 removed something that's only found by name: keep it with a
`-keep` rule in a `.cfg` file added to the project as a `ProguardConfiguration` item.

The Android app ID is `com.blackflamestudios.storyboarder` (`ApplicationId` in the Android project). It can't be
changed after the first upload.

## Building the Windows installer

```bash
dotnet build Installer -c Release
```

This publishes a single self-contained `StoryBoarder.exe` (no .NET install needed on the target PC) and
packages it with [WiX Toolset v5](https://wixtoolset.org/) into
`Installer/bin/Release/StoryBoarder-Setup.msi`. The installer:

- installs to `C:\Program Files\Story Boarder` (asks for admin once);
- adds Start Menu and desktop shortcuts;
- makes `.storyboard` files open in Story Boarder when double-clicked;
- shows up in Settings → Apps, where it can be uninstalled;
- replaces an earlier install, including one from before the app was renamed.

To ship an update, bump `<Version>` in `Directory.Build.props` and rebuild; installing the new MSI
replaces the old version. The MSI isn't code-signed, so Windows SmartScreen will warn on first run
("More info" → "Run anyway") until you sign it with a certificate.

## Building the Microsoft Store package

```powershell
powershell -ExecutionPolicy Bypass -File build-store.ps1
```

This builds `StoryBoarder.Desktop/bin/Store/StoryBoarder-<version>-x64.msix` to upload in Partner Center. The Store
signs it, so there's no SmartScreen warning, and installed copies update themselves. The package (manifest, tile and
taskbar icons, `.storyboard` file association) is in `StoryBoarder.Desktop/Package/`. It needs the app's identity from
Partner Center first, and `-LocalTest` installs a test copy on a PC with Developer Mode on. The whole launch checklist
and the listing text are in `store/microsoft-store.md`.

## Project layout

```
Directory.Build.props         version number and Avalonia version, shared by the projects
StoryBoarder.Core/            the whole app, shared by Windows and Android
  Views/MainView.axaml(.cs)   board UI: toolbar, canvas, pan/zoom, mouse and touch input, editing, menus, files
  Views/TourView.axaml(.cs)   the quick tour shown on first start on phones and tablets
  Views/HelpView.axaml(.cs)   the help screen (touch or mouse-and-keyboard instructions)
  Views/ColorPickerView.*     the any-color picker
  Views/TemplatesView.*       the template picker, with a thumbnail of each
  Views/OutlineView.*         the outline sheet
  Views/NoteEditorView.*      the full-screen note editor on phones
  Views/MainWindow.axaml      the desktop window around it
  Views/Icons.axaml           toolbar icons (drawn shapes, so they work on every platform)
  ViewModels/                 board state, selection, undo/redo (whole-board snapshots), arrows
  Services/MiroCsvImporter.cs CSV parsing and auto-layout
  Services/BoardFile.cs       .storyboard load/save (JSON)
  Services/ImageStore.cs      pictures, kept out of undo snapshots
  Services/AppSettings.cs     small preferences (tour seen, theme, recent colors)
  Services/Outline.cs         the board as a list (outline view and text export)
  Services/Platform.cs        what the Android app hooks in: sharing out and in, haptics
  Models/Templates.cs         the starter templates
  Controls/FitText.cs         sticky-note text that shrinks to fit
  Controls/ColorSpectrum.cs   the picker's color area and hue slider
  Controls/BoardThumbnail.cs  small previews of boards (templates)
  Controls/SelectionAdorner.cs selection outlines and handles, drawn at screen size
StoryBoarder.Desktop/         Windows (and macOS/Linux) app: Program.cs, icon, publish profile for the installer
  Package/                    the Microsoft Store package: AppxManifest.xml and its icons (build-store.ps1)
StoryBoarder.Android/         Android app: activity (and receiving shares), AdMob banner and consent (Ads.cs,
                              AdBanner.cs), Premium purchase (Billing.cs), share sheet and haptics (Sharing.cs), icons
Installer/
  Package.wxs                 what the MSI installs
docs/                         website and privacy policy, published with GitHub Pages
store/                        Google Play and Microsoft Store launch checklists, listing text, form answers,
                              graphics, app-ads.txt
```
