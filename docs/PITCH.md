# WinIsland: one-page pitch

## The problem
On Windows, the things people need at a glance are scattered: media is in a flyout, battery in the tray, camera/mic use buried in Settings, and focus tools are separate apps. People join calls with their camera on without noticing, run out of battery mid-meeting, and break focus hunting for controls.

## The product
**WinIsland** is a small, animated "live activity" pill at the top of the screen. It stays quiet until something matters, then shows it, then gets out of the way.

| | |
|---|---|
| **Privacy indicator** | Green/orange dots and an alert naming the app whenever the camera or microphone turns on |
| **Now playing** | Album art, title, progress and controls for Spotify, YouTube, Apple Music, VLC and more, via the official Windows media API |
| **Power alerts** | Charger connected/disconnected, battery low at 20% and 10% |
| **Focus timer** | One-click 25-minute sessions with a countdown ring |
| **System at a glance** | Network speed, CPU, RAM, battery |
| **Polish** | 12 themes + time-of-day Auto, spring animations, crisp at any DPI, hides for full-screen apps |

## Why it can win
- **Trust:** 100% offline, no telemetry, no admin rights, read-only system access, auditable source. Easy for an IT or security review.
- **Tiny footprint:** about 200 KB, no runtime to install (uses the .NET Framework already in Windows), idles when nothing changes.
- **Fills a real gap:** Windows has no always-visible camera/mic indicator.

## Demo script (60 seconds)
1. Pill at the top shows time, network speed and the playing song.
2. Click: it expands to album art, progress, controls and stats.
3. Open the Camera app: **"Camera is on · Camera"** slides in with a green dot.
4. Unplug the charger: **"On battery · 78%"**.
5. Press `Ctrl+Alt+F`: the focus ring starts counting down.
6. Open Settings: switch themes live.

## Paths to market
- **Consumer:** free core plus a paid "Pro" theme or feature pack, via the Microsoft Store.
- **Business:** company-wide privacy and focus tool. Add IT announcements in the island, admin policy (Intune / Group Policy), and an MSI installer.

## What's needed next
1. Code-signing certificate, so SmartScreen and antivirus don't warn
2. MSIX / MSI installer with auto-update
3. Pilot with 10–20 users to measure battery/CPU impact and collect feedback
4. Top roadmap features: calendar "next meeting", Teams/Zoom mute state

## Known limits (be upfront)
- Camera/mic detection uses Windows' per-user usage records: reliable for normal apps, but some system services may not appear.
- On Windows 10 before version 1809, now-playing falls back to window titles (no album art or progress).
- "WinIsland" name: do a trademark check before commercial launch. Don't market it with Apple's "Dynamic Island" term.
