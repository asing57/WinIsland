<p align="center">
  <img src="assets/winisland.png" width="96" alt="WinIsland icon">
</p>

<h1 align="center">WinIsland</h1>

<p align="center">
  <b>A live-activity island for Windows 10 &amp; 11.</b><br>
  Now playing, camera &amp; mic privacy alerts, battery, network and focus timer in one small pill at the top of your screen.<br>
  100% offline · no installer · no admin rights · about 200 KB
</p>

<p align="center">
  <img src="docs/expanded.png" width="640" alt="WinIsland expanded card: album art, track progress, media controls and live system stats">
</p>

---

## Why WinIsland

Windows spreads the things you glance at all day across the taskbar, the tray, the volume flyout and Settings. WinIsland puts them into **one calm, animated pill** that stays out of the way until something happens:

- **Your camera or microphone turns on?** The island tells you which app, right away.
- **Charger unplugged, battery low?** You see it before it's a problem.
- **Song changes?** Album art and title appear for a moment, then fade away.
- **Deep work?** Start a focus timer with one click; a ring counts down in the pill.

## Features

### Live activities
The island morphs smoothly (with a slight spring bounce) to show short alerts, then shrinks back.

<img src="docs/toasts.png" width="560" alt="Live activity alerts: camera on, charging, now playing, battery low">

| Alert | When |
|---|---|
| Camera is on / Microphone is on | An app starts using the camera or mic (shows the app name) |
| Charging / On battery | Power is connected or disconnected (with battery %) |
| Battery low | At 20% and 10% while on battery |
| Now playing | A new track starts (album art, title, artist) |
| Focus | A focus session starts or ends |
| Good morning / evening | The Auto theme switches with the time of day |

### Privacy indicator
Green and orange dots in the pill show **camera** and **microphone** use, like a phone's privacy dots. The expanded card names the app (for example "Cam · Zoom"). Windows itself has no always-visible indicator like this.

<img src="docs/expanded-privacy.png" width="560" alt="Expanded card with camera and microphone in use by Zoom">

### Now playing, done properly
WinIsland reads the official **Windows media session**, the same one behind the volume flyout, so it shows the real **title, artist, album art, progress bar and play state** for Spotify, YouTube in any browser, Apple Music, VLC, Media Player and more. Previous / Play-Pause / Next control the right app directly. On older Windows versions it falls back to reading window titles.

### At-a-glance system stats
Download and upload speed, CPU, RAM and battery in the expanded card. Network speed ignores virtual and VPN adapters, so traffic isn't counted twice.

### Focus timer
15, 25, 45 or 60 minutes from the right-click menu, or one click on the timer button (25 min). The pill shows a countdown ring, and a gentle chime plays at the end.

### 12 themes + Auto
Auto follows your clock (Morning, Day, Afternoon, Evening, Night). There are also four seasons and three classics, each with its own small vector motif.

<img src="docs/themes.png" width="420" alt="All twelve themes">

### Designed for real desktops
- **Sharp on every display:** per-monitor DPI aware, crisp at 100–200% scaling, with real anti-aliased edges and a soft shadow.
- **Multi-monitor:** choose the display, or drag the pill anywhere (it remembers where you left it).
- **Steps aside for full-screen apps:** hides automatically for games, full-screen video and slideshows.
- **Light on your laptop:** see [Performance](#performance) below.

<img src="docs/settings.png" width="420" alt="Settings window with live preview, theme grid and options">

<sub>Images on this page are rendered from WinIsland's own drawing code. The Settings screenshot was rendered off-Windows, so checkboxes and dropdowns look native on a real PC.</sub>

## Quick start (no installs)

1. Download this repository (**Code → Download ZIP**) and unzip it, or `git clone` it.
2. Double-click **`build.bat`**. It compiles `WinIsland.exe` in a few seconds with the C# compiler that is already part of Windows.
3. Double-click **`start.bat`**.
4. To quit: right-click the pill → **Quit**, or run **`stop.bat`**.

Optional: tick **Settings → Start with Windows**.

## Controls

| Action | How |
|---|---|
| Expand / collapse | Click the pill · `Ctrl + Alt + E` |
| Play / pause, previous, next | Buttons in the expanded card |
| Focus timer | Timer button (25 min) · right-click → Focus timer · `Ctrl + Alt + F` |
| Hide / show the title (privacy) | Eye button · `Ctrl + Alt + T` |
| Hide / show WinIsland | Click the tray icon · `Ctrl + Alt + I` |
| Move | Drag the pill anywhere (remembered) |
| Settings & themes | Gear button · right-click the pill or tray icon |
| Reset position | Right-click → Reset position |

## Privacy & security

| | |
|---|---|
| **Network** | None. WinIsland makes no internet connections and has no telemetry or update check. |
| **Files written** | `%AppData%\WinIsland\settings.ini` (your preferences) and, only if something goes wrong, a small local `error.log`. |
| **Registry** | Read-only. It reads Windows' own per-user camera/microphone usage records to power the privacy indicator, and never writes to the registry. |
| **Startup** | Nothing, unless you tick *Start with Windows*. That creates a normal shortcut in your Startup folder, and unticking removes it. |
| **Permissions** | Runs as your normal user. No admin rights, no drivers, no DLL injection, no keyboard hooks (just four `Ctrl+Alt` hotkeys). |
| **Window titles** | Only on older Windows versions, as a fallback, to detect what's playing. Kept in memory, shown on screen, never stored. |
| **Source** | All code is in [`src/`](src). The build uses only the compiler included with Windows, so what you read is what runs. |

To uninstall, quit WinIsland, untick *Start with Windows* if you enabled it, then delete the folder and `%AppData%\WinIsland`.

## Performance

WinIsland is built to stay in the background:

- **Draws only what changes.** The pill is drawn once and kept as an image. Each animation frame copies that image and redraws only the moving audio bars. A frame that hasn't changed is not sent to the screen.
- **Idle means idle.** With nothing playing, the island updates once a second (the clock, network and battery figures).
- **Stops completely** while the island is hidden, a full-screen app is in front, or the PC is locked. Animation and background polling both stop.
- **Battery aware.** On battery the animation runs at half rate (*Save power on battery*, on by default). With Windows *Battery saver* on, it doesn't animate at all.
- **Event driven.** Camera and microphone changes come from Windows notifications, not constant scanning. The network adapter list is cached and refreshed only when adapters change. Media polling slows down when nothing plays.
- **Small and offline.** One small .exe with no services, drivers, network connections or telemetry. Error logging is capped at one entry per problem every 10 minutes.

Measured off-Windows with the same drawing code at 150% scaling:

| | Before | Now |
|---|---|---|
| Animation frame, collapsed pill | 2.2 ms | 0.03 ms |
| Animation frame, expanded card | 4.5–6.8 ms | 0.13 ms |

Windows numbers will differ. To check on your own PC, right-click the island and choose **About**. It shows the app's CPU (same scale as Task Manager), memory, screen updates per second and time per update.

## Requirements

- Windows 10 or 11 (64- or 32-bit), with the built-in .NET Framework 4.x (present by default).
- Album art, progress and direct media controls need Windows 10 version 1809 or later. Older versions use the window-title fallback.

## How it works

```
src/
  Program.cs          entry point, single-instance guard, crash log, optional Startup shortcut
  IslandForm.cs       the island window: placement, spring animation, input, alerts, tray, hotkeys
  IslandRenderer.cs   draws the pill, live activities and expanded card (pure drawing code)
  SettingsForm.cs     settings window with live preview
  MediaSession.cs     Windows media session (title, artist, art, progress, controls)
  MediaMonitor.cs     background thread: now playing + camera/mic detection, window-title fallback
  SystemMonitor.cs    network, CPU, RAM, battery, speaker level, full-screen detection
  PerfStats.cs        self-measurement shown in About (CPU, memory, updates/s)
  Native.cs           Win32 interop + per-pixel-alpha layered window surface
  Gfx.cs, Theme.cs, Models.cs, Prefs.cs
tools/
  preview/            renders the UI to PNG (used for these docs)
  tests/              logic tests (title parsing, formatting, settings, themes)
```

## Roadmap ideas

- Calendar: "next meeting in 5 min" with one-click join
- Teams / Zoom mute indicator and toggle
- Notification mirroring and a "do not disturb" mode
- Signed installer (MSIX / Microsoft Store) with auto-update
- Admin policy (Intune / Group Policy) for company-wide rollout

## Credits & license

Originally created by [Ramakant Kushwaha](https://github.com/Ramakant-Kushwaha/WinIsland). Version 2.0 redesign and features by the WinIsland contributors.
Released under the [MIT License](LICENSE).

*WinIsland is an independent project and is not affiliated with Apple or Microsoft.*
