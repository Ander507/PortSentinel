# PortSentinel

Lightweight Windows tray app that watches local TCP listeners (and LAN ARP devices), diffs them against a saved baseline, and notifies you when something new shows up.

Built for developers who want to know the moment a forgotten `0.0.0.0` binding, Docker container, or database quietly starts listening.

![PortSentinel screenshot](docs/screenshot.png)

## Support

If PortSentinel is useful to you, you can support development on [Ko-fi](https://ko-fi.com/ander507).

## Features

- Starts in the **system tray** (no window flash on launch)
- Scans local **TCP listeners** (IPv4 + IPv6) with process name + PID
- Saves a **baseline** and tags each port as Unchanged / New / Closed
- **Batched toast notifications** when new ports (or LAN devices) appear
- Optional **LAN device** discovery via `arp -a`
- **Kill process** from a row (with confirmation + protected-process blocklist)
- Settings: scan interval, start with Windows, notify toggles
- Glass UI with Acrylic backdrop on Windows 11 (solid fallback elsewhere)
- Runs **without admin** elevation

## Requirements

- Windows 10 / 11
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (for framework-dependent builds)

## Quick start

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
5. Hover a non-protected row and click **×**, or use **Kill Selected**, to stop a process (confirm dialog required).

### Tray menu

| Action | Description |
|--------|-------------|
| Open | Show main window |
| Rescan Now | Scan immediately |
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

## Out of scope (v1)

- CVE / vulnerability lookups
- Remote / multi-machine monitoring
- Service banner fingerprinting
- Cloud sync / accounts
- Linux / macOS

## License

MIT
