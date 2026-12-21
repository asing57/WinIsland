# WinIsland

A lightweight, **iOS-style Dynamic Island** for Windows 10/11 written in a single C# file — **no installs, no frameworks to download, no server, no browser, no internet, and no registry changes**.

Compiles directly on Windows using the built-in `.NET Framework` C# compiler (`csc.exe`).

## Features
- **13 Built-in Themes with Custom Vector Art:**
  - **Time of Day:** **Auto** *(switches live by PC clock)*, **Morning** *(sunrise, 5–11 AM)*, **Day** *(sun & cloud, frosted light, 11 AM–2 PM)*, **Afternoon** *(warm sky & sun, 2–5 PM)*, **Evening** *(sunset, 5–9 PM)*, and **Night** *(crescent moon & stars, 9 PM–5 AM)*.
  - **Seasons:** **Summer** *(glowing sun)*, **Winter** *(crisp snowflakes)*, **Spring** *(sakura blossoms)*, and **Autumn** *(maple leaves)*.
  - **Classic & Modern:** **Obsidian**, **Ocean** *(waves)*, and **Neon** *(cyber bolt)*.
- **Native Settings Dialog:** Click the **gear icon** inside the expanded card (or right-click pill/tray → **Settings & Themes...**) to switch themes, adjust opacity, choose position, toggle title visibility, or click **Reset Default** anytime.
- **Live Play/Pause Sync:** Uses the native Windows Core Audio peak meter so the Play/Pause icon and equalizer bars stay in sync with real audio output (zero PowerShell spawns).
- **Live Network Speed (`↓` / `↑`):** Accurate 64-bit download (green) and upload (amber) speeds directly inside the pill and expanded card (avoids 32-bit `4 GB` counter overflow).
- **Live Playing Video / Song Title:** Detects what's playing across YouTube, YouTube Music, Chrome, Brave, Edge, Firefox, Spotify, VLC, Twitch, Netflix, SoundCloud, Prime Video, Disney+, and Hotstar using zero-spawn Win32 window detection (prioritizes your active foreground tab).
- **Show / Hide Title (Privacy Mode):** Toggle the playing title on/off while keeping the pill, clock, and network speeds visible.
- **Live System Monitor:** Real-time CPU %, RAM %, clock, and date inside the expanded Live Activity card.
- **Vector Media Controls:** Prev, Play/Pause, and Next buttons using standard Windows media keys.
- **Draggable + System Tray Icon:** Drag the pill anywhere on screen; reset position anytime.

## Controls & Shortcuts
| Action | How |
| --- | --- |
| Expand / Collapse card | **Click** the pill |
| Move pill | **Drag** anywhere on screen |
| Open Settings & Themes | **Gear icon** (expanded card) · Right-click pill or tray icon → **Settings & Themes...** |
| Show / Hide **Title** | **Eye icon** (expanded card) · **`Ctrl + Alt + T`** · Right-click menu |
| Show / Hide **Entire Island** | **Left-click System Tray icon** · **`Ctrl + Alt + I`** · Right-click menu |
| Reset position | Right-click pill or tray icon → **Reset Position** |
| Quit | Right-click pill or tray icon → **Quit WinIsland** (or run `stop.bat`) |

## Quick Start (Zero Installs)
1. Download or clone this repository.
2. Double-click **`build.bat`** — compiles `DynamicIsland.exe` (~12 KB) in under a second using Windows' built-in `csc.exe`.
3. Double-click **`start.bat`** to launch it.
4. Double-click **`stop.bat`** (or right-click → **Quit Dynamic Island**) to stop it.

## Privacy & Safety
- **100% offline:** Zero outbound network calls, zero telemetry, zero external dependencies.
- **Preferences only:** Stores only your theme, opacity, position, and title toggle in `%AppData%\WinIsland\settings.ini` — zero media history, logs, or personal data.
- **Zero system edits:** No admin rights required, no registry edits, no startup entries, no DLL injection.
- **Single-file auditable source:** Everything runs from [`DynamicIsland.cs`](DynamicIsland.cs).
- To uninstall, quit the app and delete the folder.

- **Near 0% idle CPU:** Event-driven animation timer stops completely when settled; zero child processes spawned; skips all updates when hidden.

## Files
```text
DynamicIsland.cs   # Single-file C# source code
build.bat          # 1-click build using built-in Windows csc.exe
start.bat          # 1-click launch
stop.bat           # 1-click stop
LICENSE            # MIT License
```

## License
MIT
