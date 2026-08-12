# PortSentinel

[![GitHub Stars](https://img.shields.io/github/stars/Ander507/PortSentinel?style=flat-square)](https://github.com/Ander507/PortSentinel/stargazers)
[![License](https://img.shields.io/github/license/Ander507/PortSentinel?style=flat-square)](LICENSE)
[![Ko-fi](https://img.shields.io/badge/Ko--fi-Donate-FF5E5B?style=flat-square&logo=ko-fi&logoColor=white)](https://ko-fi.com/ander507)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-blue?style=flat-square)](#requirements)
[![.NET](https://img.shields.io/badge/.NET-8-512BD4?style=flat-square&logo=dotnet&logoColor=white)](#stack)

Lightweight Windows tray app that watches local TCP listeners (and LAN ARP devices), diffs them against a saved baseline, and notifies you when something new shows up.

Built for developers who want to know the moment a forgotten `0.0.0.0` binding, Docker container, or database quietly starts listening.

![PortSentinel screenshot](docs/screenshot.png)

| Signed binaries | Unsigned / unknown |
|-----------------|--------------------|
| ![Signed shield](docs/screenshot-signed.png) | ![Unsigned shield](docs/screenshot-unsigned.png) |

## Features

- Starts in the **system tray** (no window flash on launch)
- Scans local **TCP listeners** (IPv4 + IPv6) with process name + PID
- Saves a **baseline** and tags each port as Unchanged / New / Closed
- **Batched toast notifications** when new ports (or LAN devices) appear
- **Pause / Resume** background monitoring from the toolbar or tray
- **Process inspection** — command line, executable path, digital signature shields
- **Row context menu** — open file location, copy connection string / cmdline, open in browser, kill
- Optional **LAN device** discovery via `arp -a`
- **Kill process** from a row (with confirmation + protected-process blocklist)
- Settings: scan interval, start with Windows, notify toggles
- Glass UI with Acrylic backdrop on Windows 11 (solid fallback elsewhere)
- Runs **without admin** elevation

## Requirements

- Windows 10 / 11
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (for framework-dependent builds)

## Quick start

### Download

Grab the latest build from the [Releases](https://github.com/Ander507/PortSentinel/releases) page:

| Asset | Notes |
|-------|--------|
| `PortSentinel-*-win-x64.zip` | Smaller; needs .NET 8 Desktop Runtime |
| `PortSentinel-*-win-x64-portable.zip` | Self-contained; no separate runtime |

### Run from source

```powershell
cd PortSentinel
dotnet run -c Release
```

### Publish a Release build

```powershell
dotnet publish PortSentinel\PortSentinel.csproj -c Release -r win-x64 --self-contained false -o publish\PortSentinel
```

Then run `publish\PortSentinel\PortSentinel.exe`.

For a fully portable self-contained build (no separate runtime install):

```powershell
dotnet publish PortSentinel\PortSentinel.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish\PortSentinel-portable
```

## Usage

1. Launch PortSentinel — it appears in the tray.
2. Double-click the tray icon (or **Open**) for the port grid.
3. First scan auto-creates a baseline (no toast).
4. Later scans toast when new ports appear; use **Set as New Baseline** to accept the current state.
5. Use **Pause Monitoring** to stop timed scans (manual **Rescan** still works).
6. Hover a non-protected row and click **×**, or use **Kill Selected**, to stop a process (confirm dialog required).

### Tray menu

| Action | Description |
|--------|-------------|
| Open | Show main window |
| Rescan Now | Scan immediately |
| Pause / Resume Monitoring | Toggle background timer scans |
| Set Current as Baseline | Snapshot current ports/devices |
| Settings | Interval, startup, notify options |
| Exit | Quit |

### Data location

```
%AppData%\PortSentinel\
  baseline.json
  settings.json
  logs\
```

## Stack

- .NET 8 / WPF / C# 12
- CommunityToolkit.Mvvm
- WPF-UI (Acrylic / Fluent chrome)
- Hardcodet.NotifyIcon.Wpf
- CommunityToolkit.WinUI.Notifications
- `GetExtendedTcpTable` (iphlpapi) for PID resolution

## Features roadmap

Planned power-user upgrades (star / feedback welcome):

- **Quick filter / search** (`Ctrl+F`) by process name or port
- ~~**Right-click actions** — open executable folder, copy `localhost:port`~~ ✅ (v1.2)
- ~~Process command line + digital signature shield~~ ✅ (v1.2)
- **Export** current listeners or baseline to JSON / CSV
- **Process rules** — always-kill / block when a known rogue listener reappears
- **Common-dev-port tags** for `3000`, `5173`, `8080`, `5432`, `27017`, etc.
- Animated demo GIF in this README

## Out of scope (v1)

- CVE / vulnerability lookups
- Remote / multi-machine monitoring
- Service banner fingerprinting
- Cloud sync / accounts
- Linux / macOS

## Sponsor / Support

If PortSentinel saves you a few `netstat` rabbit holes, a coffee helps keep it maintained:

[![ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/ander507)

You can also use the **Sponsor** button on the repository page.

## License

MIT
