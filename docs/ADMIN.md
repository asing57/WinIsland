# WinIsland for IT departments

## Deploy

| | |
|---|---|
| Install (per user, no admin) | `install.bat /quiet`: copies `WinIsland.exe` to `%LOCALAPPDATA%\Programs\WinIsland`, adds a Start menu shortcut and an *Apps & features* entry, then starts it |
| Remove | `uninstall.bat /quiet` (also deletes the user's settings), or *Settings → Apps → WinIsland → Uninstall* |
| Start with Windows | Users tick it in Settings (a normal shortcut in their Startup folder) |
| Requirements | Windows 10/11 with the built-in .NET Framework 4.x. Meeting reminders need classic Outlook. |
| Network | None. No telemetry, no update check, no listening ports. |
| Rights | Standard user. No services, drivers, hooks or elevation. |

Build `WinIsland.exe` once with `build.bat` (or take it from a [GitHub Actions run](https://github.com/asing57/winisland/actions/workflows/windows.yml)) and ship it with `install.bat`, `uninstall.bat` and `LICENSE`.

> The executable is not code-signed yet. If your policies require signed binaries, sign `WinIsland.exe` with your organization's certificate (`signtool sign /fd SHA256 ...`) before distributing it.

## Enforce settings

WinIsland reads policies from:

- `HKEY_LOCAL_MACHINE\SOFTWARE\Policies\WinIsland` (machine, wins), then
- `HKEY_CURRENT_USER\SOFTWARE\Policies\WinIsland` (user).

A value that is present overrides the user's choice, and the matching option in Settings is locked and marked *(managed)*. Policies are read when WinIsland starts.

| Value | Type | Meaning |
|---|---|---|
| `LiveAlerts` | DWORD 0/1 | Charging, battery, camera/mic and music alerts |
| `PrivacyIndicator` | DWORD 0/1 | Camera and microphone indicator (also the call timer) |
| `MeetingReminders` | DWORD 0/1 | Read the user's Outlook calendar for reminders and Join buttons |
| `ClipboardAlerts` | DWORD 0/1 | "Copied" alerts (the clipboard content is never read) |
| `HideInFullscreen` | DWORD 0/1 | Hide over full-screen apps |
| `PowerSaver` | DWORD 0/1 | Fewer animation frames on battery |
| `ShowTitle` | DWORD 0/1 | Show song and video titles (0 = privacy mode) |
| `AutoCollapse` | DWORD 0/1 | Close the expanded card automatically |
| `Theme` | String | Theme id: `auto`, `morning`, `day`, `afternoon`, `evening`, `night`, `summer`, `winter`, `spring`, `autumn`, `obsidian`, `ocean`, `neon`, `paper`, `accent` |
| `Hotkeys` | String | `ctrl+alt`, `ctrl+alt+shift`, `ctrl+shift`, `alt+shift` or `off` |

Example (`winisland-policy.reg`):

```reg
Windows Registry Editor Version 5.00

[HKEY_LOCAL_MACHINE\SOFTWARE\Policies\WinIsland]
"ClipboardAlerts"=dword:00000000
"MeetingReminders"=dword:00000001
"Hotkeys"="ctrl+alt+shift"
"Theme"="accent"
```

With Intune, deploy the same values through a PowerShell script or the *Settings catalog → Administrative Templates* custom OMA-URI for registry keys.

## What it touches

| Area | Access |
|---|---|
| `%AppData%\WinIsland` | Settings file and a small error log (rate-limited, max 256 KB) |
| `HKCU\...\CapabilityAccessManager\ConsentStore` | Read: which app uses the camera/microphone |
| `HKCU\...\Uninstall\WinIsland` | Written by `install.bat`, removed by `uninstall.bat` |
| Outlook (classic) | Read-only COM access while Outlook is already running: today's meetings |
| Microphone | Mute switch and input level only; audio is never recorded |
| Clipboard | Data format check only, when the user turns on "Copied" alerts |

## Verify on a machine

Run `test.bat` (or `WinIsland.exe --selftest <folder>`). It writes `selftest-report.txt` with the result of every check and screenshots of the island, and returns exit code 0 when everything passed.
