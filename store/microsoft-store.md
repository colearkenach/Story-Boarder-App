# Launching on the Microsoft Store

Getting the Windows app into the Microsoft Store fixes the two problems with the MSI from GitHub:

- **No SmartScreen warning.** Microsoft signs the package when it publishes it, so Windows trusts it. There's no
  code-signing certificate to buy.
- **Automatic updates.** People install once from the Store. Each new version you publish reaches them on its own,
  replacing only the files that changed.

Publishing is free for individual developers: there's no registration fee, and Microsoft takes nothing from a free
app.

## What's ready

| What | Where |
| --- | --- |
| The package (MSIX): manifest, tile and taskbar icons, `.storyboard` file association | `StoryBoarder.Desktop/Package/` |
| The build script | `build-store.ps1` (repository root) |
| Listing text (description, features, keywords…) | below |
| Screenshots (4, 2560×1440) | `graphics/screenshots/desktop-*.png` |
| Store logos and art: app tile icons, poster art, box art, super hero art | `graphics/windows/` (see "Images" below) |

## 1. Create the developer account (once)

1. Sign up as an **individual developer** at <https://storedeveloper.microsoft.com> with your Microsoft account.
   Microsoft checks your identity with a photo ID and a selfie, usually within minutes, sometimes a day or two.
   The **publisher display name** you pick there is shown on the Store page as the developer, for example
   "Black Flame Studios". It can't easily be changed later.
2. In Partner Center (<https://partner.microsoft.com/dashboard/apps-and-games>): **Apps and games → New product →
   MSIX or PWA app**, and reserve the name **Story Boarder**. If it's taken, try `Story Boarder: Story Planner`.

## 2. Put the app's identity into the package (once)

Partner Center → Story Boarder → **Product management → Product identity** shows three values. Copy each one exactly
into `StoryBoarder.Desktop/Package/AppxManifest.xml`, replacing the `REPLACE-WITH-…` placeholders:

| Partner Center | In `AppxManifest.xml` |
| --- | --- |
| Package/Identity/Name (e.g. `12345BlackFlameStudios.StoryBoarder`) | `Name="…"` in `<Identity>` |
| Package/Identity/Publisher (`CN=` and a long ID) | `Publisher="…"` in `<Identity>`, the whole value |
| Package/Properties/PublisherDisplayName | `<PublisherDisplayName>` |

They're not secret: they're in every copy of the installed app. Commit the change.

The same page shows the **Store ID** (12 characters, starting with 9). It goes into the Store link:
`https://apps.microsoft.com/detail/<Store ID>`.

## 3. Build the package

```powershell
powershell -ExecutionPolicy Bypass -File build-store.ps1
```

This makes `StoryBoarder.Desktop/bin/Store/StoryBoarder-2.1.0.0-x64.msix`, about 46 MB. The version comes from
`<Version>` in `Directory.Build.props`: `2.1.0` becomes `2.1.0.0`, since the Store keeps the fourth number for itself.

The package runs on Windows 10 (version 1809 and newer) and Windows 11. It's built for x64 PCs. Windows on Arm PCs
run it too, through emulation.

**To try it on this PC first:** turn on Developer Mode (Settings → System → Advanced → **Developer Mode**). Then run:

```powershell
powershell -ExecutionPolicy Bypass -File build-store.ps1 -LocalTest
```

It installs as **Story Boarder (test)** under a test identity, so it doesn't clash with the real Store install later.
Remove it in Settings → Apps when you're done. Without Developer Mode, Windows only installs packages signed with a
certificate it trusts, which the Store takes care of for the real thing.

## 4. The first submission

Partner Center → Story Boarder → **Start your submission**. Fill in each section:

**Pricing and availability**
- Markets: all. Visibility: Public. Pricing: **Free**.

**Properties**
- Category: **Productivity**.
- Privacy policy URL: `https://colearkenach.github.io/Story-Boarder-App/privacy-policy.html`. The Windows app
  collects nothing, but the page covers both apps.
- Website: `https://colearkenach.github.io/Story-Boarder-App/`.
- Support contact: your support email.
- Product declarations: leave all unchecked. That includes "depends on non-Microsoft drivers or NT services" and
  "accessing, collecting or transmitting personal information".
- System requirements: nothing to add.

**Age ratings:** the IARC questionnaire. Category **Productivity**, then answer **No** to every question:
- violence, fear, sexuality, language, drugs, gambling: none;
- users interact or share content with each other: no (boards are only shared as ordinary files, outside the app);
- shares the user's location, allows purchases, includes ads: no.

The result is IARC 3+ / Everyone.

**Packages:** drag in the `.msix`. Partner Center reads its identity and version. A mismatch with Product identity
means the values in step 2 weren't copied exactly.

**Store listings → English (United States):** the text below, the screenshots and the box art.

**Submission options → Restricted capabilities:** Partner Center asks why the app uses `runFullTrust`. Answer:

```
Story Boarder is a desktop (.NET / Win32) app packaged as MSIX. runFullTrust is required for every packaged desktop app to run; the app uses no other restricted capabilities.
```

Then **Submit to the Store**. Certification usually takes a few hours to 3 business days. When it passes, the app
goes live and Partner Center emails you.

## 5. Updates

1. Raise `<Version>` in `Directory.Build.props`. The Store needs a higher version every time; it's the same number
   the Android app shows.
2. `powershell -ExecutionPolicy Bypass -File build-store.ps1`
3. Partner Center → Story Boarder → **Update** (or Start update). Under **Packages**, remove the old package, add the
   new `.msix`, fill in **What's new in this version** in the listing, and submit.

Installed copies update themselves within a day or so of the new version going live.

## 6. After it's live

- Add the Store link to the website (`docs/index.html`, the "Download for Windows" button) and to `README.md`.
  Microsoft's official "Get it from Microsoft" badge is at <https://apps.microsoft.com/badge>.
- Decide what to do with the MSI on GitHub Releases. You can keep it for people who can't use the Store, as an
  "alternative download", or stop publishing it. Someone who switches should uninstall the MSI version first (Settings →
  Apps), so they don't end up with two copies.

---

## Store listing text

Copy into Partner Center → Store listings → English (United States).

### Product name

```
Story Boarder
```

### Short description

```
Plan your story on an infinite board of sticky notes, frames, arrows and pictures. Lay out your plot, characters and world, then move things around until the story clicks. Free, with no ads and no account.
```

### Description (Microsoft's limit is 10,000 characters)

```
Story Boarder is a whiteboard made for planning stories. Lay out your plot, characters and world on an infinite board, and move things around until the story clicks.

Start in seconds
• Templates to fill in: storyboard, three acts, hero's journey, character profile, mind map and to-do board

Put anything on the board
• Sticky notes in any color, with text that shrinks to fit
• Frames that group notes into acts, chapters, characters or places. Move a frame and everything in it comes along
• Arrows between notes, for cause and effect, timelines, or who knows whom
• Text for titles and headings
• Pictures from your PC: maps, mood boards, character art. Drag them straight onto the board

Made for mouse and keyboard
• Scroll to zoom; drag empty space, Space+drag or middle-drag to pan
• Double-click the board to add a note, or a note to edit it
• Drag the dots around a note to draw an arrow
• Shift+drag to select several items, then move, recolor, duplicate or delete them together
• Right-click anything for more options, and press F1 for every shortcut
• Tidy up: line messy notes up in a neat grid in one click

Read and share
• Outline: your board as a list, frame by frame, to copy or save as text
• View only: read and present your board without moving anything by accident
• Export the whole board, or just part of it, as a picture

And also
• Light and dark themes
• Undo and redo
• Search your board and jump from match to match
• Jump straight to any frame
• Import whiteboards exported as CSV, with frames and notes laid out for you

Your boards stay yours
No account, no sign-in, no cloud. Boards are saved as .storyboard files on your PC, where you can back them up, share them, or open them in Story Boarder for Android.

Free, with no ads.
```

### What's new in this version (for updates; leave empty on the first submission)

```
• Templates: start from a storyboard, three acts, hero's journey, character profile, mind map or to-do board
• Any color for your notes, and a dark theme
• Outline: see your board as a list, then copy or save it
• View only, so nothing moves by accident
• Tidy up messy notes in one click
• The toolbar fits smaller windows
• New help screen
```

### Product features (up to 20, one per box)

```
Infinite, zoomable board for planning stories
Sticky notes in any color, with text that fits itself
Frames for acts, chapters, characters and places
Arrows between notes
Pictures for places, faces and moods
Templates: storyboard, three acts, hero's journey and more
Outline view: your board as a list
Light and dark themes
Search, undo and redo
Export your board as a picture
Import whiteboards exported as CSV
No account, no cloud, no ads
```

### Search terms (up to 7)

```
story planner
storyboard
novel outline
plot
whiteboard
sticky notes
writing
```

### Other fields

| Field | Value |
| --- | --- |
| Screenshots (Desktop) | `graphics/screenshots/desktop-1-overview.png` … `desktop-4-dark.png`, in that order. Add a caption for each in Partner Center if you like: the same words as on the image. |
| Copyright and trademark info | `© 2026 Black Flame Studios` |
| Developed by | `Black Flame Studios` |

### Images

All in `graphics/windows/`, PNG. Where Partner Center offers two sizes, upload the larger one.

| Partner Center slot | File | Notes |
| --- | --- | --- |
| Store logos → 2:3 poster art (720×1080 or 1440×2160; Partner Center may label it 9:16) | `poster-art-1440.png` | The icon, the name and a board in the top two-thirds. The bottom third is kept clear, because the Store can put text there. |
| Store logos → 1:1 box art (1080×1080 or 2160×2160) | `box-art-2160.png` | |
| Store logos → 1:1 app tile icon (300×300) | `app-tile-icon-300.png` | Microsoft strongly recommends this one: the Store shows it on its pages instead of the package's icon. |
| Store logos → 1:1 (150×150) and 1:1 (71×71) | `app-tile-icon-150.png`, `app-tile-icon-71.png` | |
| Store logos → 16:9 super hero art (1920×1080 or 3840×2160) | `super-hero-art-3840.png` | Shown at the top of the listing. Microsoft's rules: no text at all (the Store writes the name over the bottom third), and no screenshots of the app. So it's an illustrated board in the top two-thirds. |
| Xbox images: branded key art, titled hero art, featured promotional square art | none | Only used when an app is offered on Xbox. Story Boarder's package is for Windows PCs only, so Xbox never lists it. Leave these empty. |

Microsoft says the poster and box art are mainly for games: for apps, the app tile icon is the main logo. Uploading
them does no harm, and some Store layouts use them.

### About the graphics

- The **screenshots** are real captures of the Windows app with the sample board (`graphics/source/sample.storyboard`)
  and two cut-down versions of it (`sample-acts.storyboard`, `sample-world.storyboard`).
- The raw captures (the window's inside at 1920×1080, without the title bar) are in `graphics/screenshots/raw/`.
  `python store/graphics/source/make_screenshots.py desktop` frames them.
- `graphics/source/capture_windows.ps1` takes new raw captures without anything showing on screen.
- The **box art**, the **app tile icons** and the package's tile and taskbar icons come from
  `python store/graphics/source/make_windows_images.py`.
- The **poster art** and **super hero art** are web pages, `graphics/source/poster-art.html` and `hero-art.html`.
  Edit a page, then render it with `powershell -File store/graphics/source/render.ps1 poster hero`.
