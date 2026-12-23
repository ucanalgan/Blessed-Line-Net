# BlessedLine

[Türkçe](../README.md) · [Release notes](https://github.com/ugrqn/Blessed-Line-Net/releases/tag/v0.8.0-preview)

## Download

| Windows 64-bit | Windows 32-bit | Linux |
| :--- | :--- | :--- |
| **[Download x64](https://github.com/ugrqn/Blessed-Line-Net/releases/download/v0.8.0-preview/BlessedLine-0.8.0-win-x64.7z)** | **[Download x86](https://github.com/ugrqn/Blessed-Line-Net/releases/download/v0.8.0-preview/BlessedLine-0.8.0-win-x86.7z)** | **[Download Linux preview](https://github.com/ugrqn/Blessed-Line-Net/releases/download/v0.6.1-preview/BlessedLine-0.6.1-linux.tar.gz)** |

On Windows, exit the previous version from the notification area, extract the archive and open `BlessedLine.exe`. After the first run, BlessedLine starts in the notification area when you sign in. Disable this from **Start with Windows** in **Settings**. On Debian or Ubuntu, the Linux preview uses Python 3 and Tk. [Linux instructions](../src/BlessedLine.Linux/README.md)

## Screenshots

| Windows 7 Aero | XP Classic |
| :---: | :---: |
| [![BlessedLine dashboard in Windows 7 Aero](gallery/aero-dashboard.png)](gallery/aero-dashboard.png) | [![BlessedLine dashboard in XP Classic](gallery/xp-dashboard.png)](gallery/xp-dashboard.png) |
| Quota, speeds and per-app traffic. | XP Classic with the Olive palette. |

| App details | Quota warning |
| :---: | :---: |
| [![BlessedLine app traffic chart and quota settings](gallery/application-details.png)](gallery/application-details.png) | [![BlessedLine quota warning and continuation options](gallery/quota-warning.png)](gallery/quota-warning.png) |
| Double-click an app for its traffic chart and limits. | See remaining data and extend the quota when it runs low. |

The **mini panel** keeps speeds and remaining quota visible in a corner of the screen.

[![BlessedLine mini panel](gallery/mini-panel.png)](gallery/mini-panel.png)

**Usage history** shows downloads and uploads separately. The same window includes application rankings, network settings and ping.

[![BlessedLine usage history](gallery/usage-history.png)](gallery/usage-history.png)

The gallery uses the Windows release with a sample counter and refreshes automatically when a new Windows release is published. [Screenshot version](gallery/version.txt) · [Gallery workflow](../.github/workflows/gallery.yml)

- Track total traffic and the remaining quota on the selected connection. Windows requests per-app measurement at startup. Approve the Windows administrator prompt when required. You can turn measurement off from Settings.
- On Windows, turn on **Turn off Wi-Fi at quota** and approve the administrator prompt. The topmost warning offers a configurable warning threshold, continued use and four quick quota extensions. If the app switched Wi-Fi off, continuing or adding enough quota restores the radio and tries the previous Windows Wi-Fi profile when it is available.
- Use the small window to see the total and remaining quota and edit the limit. Change your language or theme in **Settings**.

- Double-click an application for live traffic, a transfer quota and its Windows QoS upload cap. The row icon toggles Internet access. Right-click to pin favorites and use Settings to toggle traffic colors.
- Ping is the round trip to the Internet. It uses the faster of 1.1.1.1 and 8.8.8.8, times a connection to port 443 when the network blocks ping, and shows the median of the last five answers. Hover to see the target and the local network latency. The Wi-Fi panel shows connection and nearby network details when Windows supplies them.

## Usage and per-network quotas

- Windows switches to the matching quota when the active network changes. To share one counter between two Wi-Fi names, join the second network and link it to the existing profile under **Usage → Network**. Use **Edit quota → Delete** to remove a counter. You can create a new one from the dashboard after deleting them all.
- **Usage → History** shows download and upload separately. Select a day in the last 45 days to see its hourly traffic. **Export CSV** saves totals for the selected dates. The CSV excludes network names, IP addresses and full file paths.
- **Usage → Applications** ranks today’s uploads and downloads or the last hour’s busiest apps. Closed apps still appear. You can group related processes in the measurement view. App rules continue to apply to individual executables.
- **Usage → Ping** shows five minutes of Internet latency, loss and jitter. Compare idle latency with latency during normal use, or supply a different target IP.

## Appearance and notifications

- In **Settings**, XP Classic offers **Olive** and **Silver** and Windows 7 Aero offers **Midnight blue**. Each theme remembers its selected palette.
- Under **Usage → Network**, set the active network’s display name and color. Clear the display name to use the network’s own name again. The mini panel shows the display name.
- Choose **Settings → Minimized window → Island (Beta)** to replace the mini panel with a glass island at the top edge of the screen. Click it for the remaining quota, speeds, ping and the busiest applications of the last hour, drag it to the left, middle or right, and right-click it for its options. It leaves the screen during full-screen films, games and presentations. The classic bar stays the default.
- **Settings → Appearance and notifications** controls mini panel traffic arrows, taskbar quota progress and the notification area badge. Enable the optional alert for network profile changes and choose separate sounds for low quota, reached quota and a saved quota.
- The quota alert can show the top downloader in the last hour of measured application traffic when recent download data is available.

[Verification notes](dogrulama.md) · [Download page source](../site/)
