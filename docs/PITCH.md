# WinIsland: one-page pitch

## The problem
Hybrid workers live in meetings, and Windows doesn't help them get through the day:
- They miss the start of meetings, then hunt through Outlook for the Teams link.
- They talk while muted, or join with the camera on without noticing.
- Media, battery, camera/mic use and focus tools are scattered across flyouts, the tray and Settings.

## The product
**WinIsland** is a small, animated "live activity" pill at the top of the screen. It stays quiet until something matters, shows it, then gets out of the way.

| | |
|---|---|
| **Meeting companion** | Next meeting from Outlook with a countdown, alerts at 5 minutes and at the start, one-click **Join** for Teams, Zoom, Meet and Webex |
| **Calls** | Call timer, system-wide mic mute (`Ctrl+Alt+M`, works in every app), "You're muted" when you talk muted |
| **Privacy indicator** | Green/orange dots and an alert naming the app whenever the camera or microphone turns on |
| **Now playing** | Album art, title, progress and controls for Spotify, YouTube, VLC and more, via the official Windows media API |
| **Power and focus** | Charger and low-battery alerts, one-click focus timer |
| **Polish** | 14 themes + time-of-day Auto, light mode, Windows accent colour, spring animations, crisp at any DPI |

## Why it can win
- **Solves a daily, measurable pain:** late joins, "you're on mute", camera surprises. Each saves minutes and embarrassment, every day.
- **Trust:** 100% offline, no telemetry, read-only access to Outlook and Windows, auditable source. Easy for an IT or security review.
- **IT-ready:** silent per-user install and uninstall, settings enforced by Group Policy/Intune, no admin rights. See [ADMIN.md](ADMIN.md).
- **Tiny footprint:** about 260 KB, no runtime to install. Self-test on Windows: **0.0% CPU idle (peak about 1%), about 32 MB memory**.
- **Quality you can show:** every change is built and tested automatically on Windows (129 unit tests plus an end-to-end window test).

## Demo script (90 seconds)
1. The pill shows the time and *"Design review · in 4 min"*.
2. The 5-minute alert slides in; click it and Teams opens the meeting.
3. In the call, the pill shows *"On call 0:12 · Teams"*. Press `Ctrl+Alt+M`: *"Microphone muted"*. Talk: *"You're muted"*.
4. Click the pill: the card shows the meeting, Join, mic, media controls and stats.
5. Open the Camera app: *"Camera is on · Camera"* with a green dot.
6. Unplug the charger: *"On battery · 78%"*.
7. Open Settings: switch themes live, show the shortcut picker and the managed (policy) lock.

## Paths to market
- **Business (lead):** per-seat licence for the meeting companion and privacy indicator, deployed by IT. Next: IT announcements in the island and usage reports for pilots.
- **Consumer:** free core plus a paid "Pro" pack via the Microsoft Store.

## What's needed next
1. Code-signing certificate, so SmartScreen and antivirus don't warn
2. MSIX package with auto-update (also enables mirroring Windows notifications)
3. Microsoft Graph sign-in for the new Outlook and Google Calendar
4. Pilot with 10–20 users to measure late joins avoided and collect feedback
5. A product name cleared by a trademark search

## Known limits (be upfront)
- Meeting reminders need classic Outlook running; the new Outlook has no local interface yet (Graph planned).
- Mic mute is the Windows system switch: it mutes every app, but Teams' own mute button is a separate switch.
- "You're muted" depends on the microphone driver still reporting a level while muted.
- Camera/mic detection uses Windows' per-user usage records: reliable for normal apps, but some system services may not appear.
- One island on one monitor; English only.
- Don't market it with Apple's "Dynamic Island" term.
