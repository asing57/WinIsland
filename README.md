<p align="center">
  <img src="assets/winisland.png" width="96" alt="WinIsland icon">
</p>

<h1 align="center">WinIsland</h1>

<p align="center">
  <b>A live-activity island for Windows 10 &amp; 11.</b><br>
  Your next meeting with one-click Join, mic mute, now playing, camera &amp; mic privacy alerts, battery and focus timer in one small pill at the top of your screen.<br>
  100% offline · no admin rights · about 260 KB
</p>

<p align="center">
  <a href="https://github.com/asing57/WinIsland/actions/workflows/windows.yml"><img src="https://github.com/asing57/WinIsland/actions/workflows/windows.yml/badge.svg" alt="Windows build and test"></a>
</p>

<p align="center">
  <img src="docs/expanded.png" width="640" alt="WinIsland expanded card: album art, track progress, media controls and live system stats">
</p>

---

## Why WinIsland

Windows spreads the things you glance at all day across the taskbar, the tray, the volume flyout and Settings. WinIsland puts them into **one calm, animated pill** that stays out of the way until something happens:

- **Meeting in 5 minutes?** The island counts down and gives you a **Join** button for Teams, Zoom, Meet or Webex.
- **On a call?** A call timer shows, and one click (or `Ctrl+Alt+M`) mutes your microphone for every app. Talk while muted and it tells you.
- **Your camera or microphone turns on?** The island tells you which app, right away.
- **Charger unplugged, battery low?** You see it before it's a problem.
- **Song changes?** Album art and title appear for a moment, then fade away.
- **Deep work?** Start a focus timer with one click; a ring counts down in the pill.

## Features

### Meeting companion
WinIsland reads today's meetings from **Outlook** (read-only) and keeps the next one in view:

- From 15 minutes before, the pill shows *"Design review · in 4 min"*.
- At 5 minutes before and at the start, an alert slides in. **Click it to join.**
- The expanded card shows the meeting time and a **Join** button for Teams, Zoom, Google Meet and Webex links found in the invite.

<img src="docs/expanded-meeting.png" width="560" alt="Expanded card with the next meeting, countdown and Join button">

Works with classic Outlook for Windows while it is running. WinIsland never starts Outlook, never changes your calendar and only opens https links to those four meeting services. The new Outlook app has no interface for this yet.

### Calls and microphone
- **Call timer:** while an app uses your microphone, the pill shows *"On call 12:34 · Teams"*.
- **Mute for every app:** the mic button in the expanded card, the menu, or `Ctrl+Alt+M` mutes the default microphone system-wide. It's the same switch as in Windows Sound settings, so it works in any meeting app.
- **"You're muted":** if you start talking while muted, the island reminds you.

<img src="docs/meetings.png" width="560" alt="Meeting countdown, meeting alert, muted call timer and a You're muted alert">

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
| Meeting | 5 minutes before and when it starts (click to join) |
| You're muted | You talk while your microphone is muted on a call |
| Copied (optional) | You copy text, files or a screenshot. Off by default; the clipboard content is never read, and password managers are ignored. |
| Good morning / evening | The Auto theme switches with the time of day |

### Privacy indicator
Green and orange dots in the pill show **camera** and **microphone** use, like a phone's privacy dots. The expanded card names the app (for example "Cam · Zoom"). Windows itself has no always-visible indicator like this.

<img src="docs/expanded-privacy.png" width="560" alt="Expanded card with camera and microphone in use by Zoom">

### Now playing, done properly
WinIsland reads the official **Windows media session**, the same one behind the volume flyout, so it shows the real **title, artist, album art, progress bar and play state** for Spotify, YouTube in any browser, Apple Music, VLC, Media Player and more. Previous / Play-Pause / Next control the right app directly. On older Windows versions it falls back to reading window titles.

### At-a-glance system stats
Download and upload speed, PC CPU, PC RAM and battery in the expanded card ("Idle" when the network is quiet). Network speed ignores virtual and VPN adapters, so traffic isn't counted twice.

### Focus timer
15, 25, 45 or 60 minutes from the right-click menu, or one click on the timer button (25 min). The pill shows a countdown ring, and a gentle chime plays at the end.

### 14 themes + Auto
Auto follows your clock (Morning, Day, Afternoon, Evening, Night). There are also four seasons, three dark classics, **Paper** (light mode) and **Accent**, which follows your Windows accent colour. With Windows high contrast on, a high-contrast theme is used automatically.

<img src="docs/themes.png" width="420" alt="All fourteen themes">

### Designed for real desktops
- **Sharp on every display:** per-monitor DPI aware, crisp at 100–200% scaling, with real anti-aliased edges and a soft shadow.
- **Multi-monitor:** choose the display, or drag the pill anywhere (it remembers where you left it).
- **Steps aside for full-screen apps:** hides automatically for games, full-screen video and slideshows.
- **Light on your laptop:** see [Performance](#performance) below.
- **Stays out of the way:** the expanded card closes itself after a few seconds; the island never takes keyboard focus.
- **Accessible:** screen readers can read what the island shows, Windows "Animation effects: off" removes all motion, and high contrast is respected.
- **Your shortcuts:** choose Ctrl+Alt, Ctrl+Alt+Shift, Ctrl+Shift or Alt+Shift (Ctrl+Alt types characters on some European keyboards), or turn them off. Clashes with other apps are reported.

<img src="docs/settings.png" width="420" alt="Settings window with live preview, theme grid and options">

<sub>Images on this page are rendered from WinIsland's own drawing code. The Settings screenshot was rendered off-Windows, so checkboxes and dropdowns look native on a real PC.</sub>

## Quick start

1. Download this repository (**Code → Download ZIP**) and unzip it, or `git clone` it.
2. Double-click **`build.bat`**. It compiles `WinIsland.exe` in a few seconds with the C# compiler that is already part of Windows.
3. Double-click **`start.bat`** to try it, or **`install.bat`** to install it for your user account (Start menu entry and an uninstall entry in **Settings → Apps**; no admin rights).
4. To quit: right-click the pill → **Quit**, or run **`stop.bat`**.

Optional: tick **Settings → Start with Windows**.

A ready-built `WinIsland.exe` from every change is also attached to the [Windows build & test runs](https://github.com/asing57/WinIsland/actions/workflows/windows.yml) (open a run, then *Artifacts*). Windows SmartScreen may warn because the file isn't code-signed yet: choose **More info → Run anyway**.

### Check it on your PC

Double-click **`test.bat`**. It builds the app, runs the unit tests, then runs WinIsland's built-in self-test: every component is checked and the island is driven on screen for about 30 seconds (expand, alerts, meeting, settings, idle cost). The report and screenshots are saved in `test-results`.

### For IT departments

Silent install: `install.bat /quiet`. Silent removal: `uninstall.bat /quiet`. Settings can be enforced for everyone through the registry (Group Policy or Intune). See [docs/ADMIN.md](docs/ADMIN.md).

## Controls

| Action | How |
|---|---|
| Expand / collapse | Click the pill · `Ctrl + Alt + E` |
| Join the next meeting | Click the meeting alert · Join button · right-click → Join |
| Mute / unmute the microphone | Mic button · right-click → Mute microphone · `Ctrl + Alt + M` |
| Lock the PC | Right-click → Lock PC |
| Play / pause, previous, next | Buttons in the expanded card |
| Focus timer | Timer button (25 min) · right-click → Focus timer · `Ctrl + Alt + F` |
| Hide / show the title (privacy) | Eye button · `Ctrl + Alt + T` |
| Hide / show WinIsland | Click the tray icon · `Ctrl + Alt + I` |
| Move | Drag the pill anywhere (remembered) |
| Settings & themes | Gear button · right-click the pill or tray icon |
| Reset position | Right-click → Reset position |

Shortcut modifiers can be changed in Settings (for example to `Ctrl + Alt + Shift`).

## Privacy & security

| | |
|---|---|
| **Network** | None. WinIsland makes no internet connections and has no telemetry or update check. |
| **Files written** | `%AppData%\WinIsland\settings.ini` (your preferences) and, only if something goes wrong, a small local `error.log`. |
| **Registry** | Reads Windows' own per-user camera/microphone usage records (privacy indicator), the accent colour and optional IT policies. Writes only when you run `install.bat` (the Apps & features entry), which `uninstall.bat` removes. |
| **Outlook** | Read-only, and only while classic Outlook is already running: today's meeting subjects, times, locations and join links. Nothing is stored or sent. Turn it off with *Meeting reminders*. |
| **Microphone** | Only the mute switch and an input level meter for "You're muted". Audio is never recorded. |
| **Clipboard** | Optional "Copied" alerts (off by default) check only *what kind* of data was copied; the content is never opened. Copies marked private by password managers are ignored. |
| **Links** | Only https links to Teams, Zoom, Google Meet and Webex meetings can be opened, and only when you click Join. |
| **Startup** | Nothing, unless you tick *Start with Windows*. That creates a normal shortcut in your Startup folder, and unticking removes it. |
| **Permissions** | Runs as your normal user. No admin rights, no drivers, no DLL injection, no keyboard hooks (just five global shortcuts you can change or turn off). |
| **Window titles** | Only on older Windows versions, as a fallback, to detect what's playing. Kept in memory, shown on screen, never stored. |
| **Source** | All code is in [`src/`](src). The build uses only the compiler included with Windows, so what you read is what runs. |

To uninstall an installed copy: **Settings → Apps → WinIsland → Uninstall** (or `uninstall.bat`). For a copy you only built: quit it, untick *Start with Windows* if you enabled it, then delete the folder and `%AppData%\WinIsland`.

## Performance

WinIsland is built to stay in the background:

- **Draws only what changes.** The pill is drawn once and kept as an image. Each animation frame copies that image and redraws only the moving audio bars. A frame that hasn't changed is not sent to the screen.
- **Idle means idle.** With nothing playing, the island updates once a second (the clock, network and battery figures).
- **Stops completely** while the island is hidden, a full-screen app is in front, or the PC is locked. Animation and background polling both stop.
- **Battery aware.** On battery the animation runs at half rate (*Save power on battery*, on by default). With Windows *Battery saver* on, it doesn't animate at all.
- **Event driven.** Camera and microphone changes come from Windows notifications, not constant scanning. The network adapter list is cached and refreshed only when adapters change. Media polling slows down when nothing plays.
- **Small and offline.** One small .exe with no services, drivers, network connections or telemetry. Error logging is capped at one entry per problem every 10 minutes.

Measured by the built-in self-test on Windows (GitHub's Windows Server 2025 machine, 4 CPUs), idle with nothing playing:

| | Result |
|---|---|
| CPU | 0.0% idle (peak 0.7–1.3% while the test drives the window) |
| Memory | 31–32 MB |
| Screen updates | 1–2 per second |

Animation frames, measured off-Windows with the same drawing code at 150% scaling: 0.03 ms (collapsed) and about 0.1 ms (expanded), down from 2.2 ms and 4.5–6.8 ms before the cache.

To check on your own PC, right-click the island and choose **About**. It shows the app's CPU (same scale as Task Manager), memory, screen updates per second and time per update. Or run `test.bat`.

## Requirements

- Windows 10 or 11 (64- or 32-bit), with the built-in .NET Framework 4.x (present by default).
- Album art, progress and direct media controls need Windows 10 version 1809 or later. Older versions use the window-title fallback.
- Meeting reminders need classic Outlook for Windows (Microsoft 365 / Office), running. Without it, everything else works.

## How it works

```
src/
  Program.cs          entry point, single-instance guard, crash log, optional Startup shortcut
  IslandForm.cs       the island window: placement, spring animation, input, alerts, tray, hotkeys
  IslandRenderer.cs   draws the pill, live activities and expanded card (pure drawing code)
  SettingsForm.cs     settings window with live preview
  MediaSession.cs     Windows media session (title, artist, art, progress, controls)
  MediaMonitor.cs     background thread: now playing + camera/mic detection, window-title fallback
  Meetings.cs         Outlook meetings (read-only), join-link allow-list, countdown logic
  MicControl.cs       system-wide microphone mute and input level (Core Audio)
  ClipboardAlerts.cs  optional "Copied" alerts (format check only)
  Hotkeys.cs          configurable global shortcuts
  Policy.cs           settings enforced by IT (registry policy)
  SelfTest.cs         WinIsland.exe --selftest: on-PC checks and end-to-end window test
  SystemMonitor.cs    network, CPU, RAM, battery, speaker level, full-screen detection
  PerfStats.cs        self-measurement shown in About (CPU, memory, updates/s)
  Native.cs           Win32 interop + per-pixel-alpha layered window surface
  Gfx.cs, Theme.cs, Models.cs, Prefs.cs
tools/
  preview/            renders the UI to PNG (used for these docs)
  tests/              unit tests (meetings, links, policy, shortcuts, settings, themes, formatting, ...)
.github/workflows/    builds and tests on Windows for every change
```

## Roadmap ideas

- Code signing and an MSIX / Microsoft Store package with auto-update
- Notification mirroring (needs the MSIX package identity) and a "do not disturb" mode
- Google Calendar and the new Outlook (needs Microsoft Graph sign-in)
- An island on every monitor
- Translations

## Credits & license

Originally created by [Ramakant Kushwaha](https://github.com/Ramakant-Kushwaha/WinIsland). Versions 2.0 and 2.1 (redesign, meeting companion and more) by the WinIsland contributors.
Released under the [MIT License](LICENSE).

*WinIsland is an independent project and is not affiliated with Apple or Microsoft.*
