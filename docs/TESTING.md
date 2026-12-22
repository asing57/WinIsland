# Pre-demo test checklist

Run through this on the laptop you'll demo on, about 20 minutes. Tick each line.

## Automatic check first (2 minutes)
- [ ] Quit WinIsland, then double-click `test.bat`
- [ ] It ends with **[OK] All tests passed** (unit tests + self-test). The island appears for about 30 seconds during the test; don't click it
- [ ] Look at the screenshots in `test-results` (`e2e-*.png`): they show the island on your screen

## Build & launch
- [ ] `build.bat` prints **[OK] WinIsland.exe built successfully**
- [ ] `start.bat` shows the pill at the top centre; the tray icon appears
- [ ] Running `start.bat` again does **not** open a second copy
- [ ] Right-click → **About** opens. Check the "Now-playing source" line:
      *Windows media session* means album art and progress will work

## Display
- [ ] Text and edges are sharp at your display scaling (Settings → Display → Scale: try 100%, 125% and 150%)
- [ ] Click the pill: it expands smoothly with a small bounce, and clicking again collapses it
- [ ] Drag the pill somewhere else, quit, restart: it comes back in the same place
- [ ] Right-click → **Reset position** puts it back at the top centre
- [ ] With a second monitor: Settings → **Display** moves it there
- [ ] Open a video full screen (YouTube **F**, or a game): the island hides, and returns when you exit
- [ ] A normal **maximized** window does *not* hide the island

## Now playing
- [ ] Play a song in Spotify or YouTube (Chrome/Edge): title, artist and **album art** appear
- [ ] Expanded card shows a progress bar that moves
- [ ] Previous / Play-Pause / Next work, and the play icon matches the real state
- [ ] Changing track shows a "now playing" alert in the collapsed pill
- [ ] Eye button (or `Ctrl+Alt+T`) hides and shows the title

## Live alerts
- [ ] Open the Windows **Camera** app: green dot + "Camera is on, Camera is using your camera"
- [ ] Join a Teams/Zoom test call with mic on: orange dot + app name
- [ ] Unplug / plug in the charger: "On battery" / "Charging" with %
- [ ] Settings → untick **Live alerts**: alerts stop (dots still show)
- [ ] Settings → untick **Camera & microphone indicator**: dots disappear

## Meetings and calls (needs classic Outlook)
- [ ] Open Outlook. Create a Teams (or Zoom) meeting starting in 10 minutes
- [ ] Within 2 minutes, right-click → **About** shows "Outlook calendar: N meeting(s) today"
- [ ] From 15 minutes before, the pill shows the meeting name and "in N min"
- [ ] At 5 minutes before, an alert slides in; clicking it opens the meeting in Teams/Zoom
- [ ] The expanded card shows the meeting row and a **Join** button
- [ ] Join a test call: the pill shows "On call 0:12 • Teams"
- [ ] Press `Ctrl+Alt+M` (or the mic button): "Microphone muted"; the other people can't hear you. Press again to unmute
- [ ] While muted, talk for a few seconds: "You're muted" appears (needs a microphone that still reports a level when muted)
- [ ] Settings → untick **Meeting reminders**: the meeting row and alerts disappear

## Focus timer
- [ ] Timer button (or `Ctrl+Alt+F`): "Focus started", ring appears in the pill
- [ ] Right-click → Focus timer → 15 minutes works; Stop focus ends it
- [ ] (Optional) let a short session finish: alert + chime

## Settings
- [ ] Every theme card changes the island and the live preview immediately
- [ ] Opacity slider fades the island; the setting survives a restart
- [ ] **Start with Windows** creates `WinIsland.lnk` in `shell:startup`; unticking removes it
- [ ] **Reset defaults** restores Auto theme, 100% opacity, top centre
- [ ] **Shortcuts** → Ctrl+Alt+Shift: `Ctrl+Alt+Shift+E` expands, `Ctrl+Alt+E` no longer does
- [ ] **"Copied" alerts** on: copy text → "Copied"; Win+Shift+S screenshot → "Image copied"; copying a password from a password manager shows nothing
- [ ] Expanded card closes by itself about 8 seconds after the mouse leaves (**Auto-close** on)
- [ ] **Paper** and **Accent** themes work; Windows high contrast (Left Alt+Left Shift+Print Screen) switches the island to high contrast

## Install
- [ ] `install.bat`: WinIsland starts, appears in the Start menu and in Settings → Apps
- [ ] Settings → Apps → WinIsland → **Uninstall** removes it (asks about settings)

## Performance (do this before relying on it daily)
Let it run 1–2 minutes in each state, then check right-click → **About** (or Task Manager → Details → WinIsland.exe).
Rough expectations on a typical laptop: CPU close to 0% when idle and around 1% or less while animating, with memory in the tens of MB. If you see much more, send the About line and `%AppData%\WinIsland\error.log`.

- [ ] Nothing playing, collapsed: 1 screen update/s or fewer
- [ ] Music playing, collapsed: about 15 updates/s on mains power, 8 on battery
- [ ] Music playing, expanded: about 30 on mains power, 15 on battery
- [ ] Windows Battery saver on: about 1 update/s (no animation)
- [ ] Full-screen video or game in front: 0 (island hidden, polling stopped)
- [ ] Hidden (Ctrl+Alt+I) or PC locked: 0
- [ ] Join a call with camera or mic: the indicator appears within about a second
- [ ] If anything misbehaves, check `%AppData%\WinIsland\error.log`
