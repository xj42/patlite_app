# Patlite

This app was built to control a single LA6-POE patlite.

You will need to setup the Patlite to accept UDP.

## Projects

- `Patlite`: WPF desktop app (`net11.0-windows`).
- `Patlite.Avalonia`: Cross-platform Avalonia desktop app (`net11.0`) for Windows/macOS/Linux.
- `Patlite.lib`: Shared controller, presets, Teams presence sync, and UDP protocol for Avalonia and WPF.
- `Patlite.Swift`: Native macOS SwiftUI app (macOS 13+, Swift 6), with the
  Avalonia controller's protocol, presets, and selected/last-sent state behavior.
  See [build, run, and test instructions](Patlite.Swift/README.md).

The WPF and Avalonia apps open in the 286-pixel Tower Editor. Select a lens to
focus its colour selector. The preview follows edits immediately, and the Last
sent column shows the applied pattern. Flash and buzzer controls sit side by
side above the quick presets. The 275-pixel Preset Console offers the same
five one-click presets and a Custom key to return to the editor. Both screens
include Teams status, sign-in, Off, Send, and an expandable activity log.

If a preset send reports that the host or network is unreachable, the app
retries every two seconds. Selecting another preset replaces the pending one.
Send, Off, an accepted Teams presence update, an endpoint edit, or closing the
window cancels the pending retry.

Both .NET apps use `ControllerViewModel` for controller state and commands,
and `TeamsViewModel` for Teams sync. `IUiDispatcher` lets each app use its own
UI dispatcher. Avalonia uses an attached behavior for log scrolling.

Run the Avalonia app with the .NET 11 SDK:

```sh
dotnet run --project Patlite.Avalonia/Patlite.Avalonia.csproj
```

## Microsoft Teams status

The Avalonia and WPF apps can follow your Teams work or school account while
the controller is open. In the Microsoft Entra admin center, register a
single-tenant app, or ask your administrator to register it. Under
**Authentication**, add the **Mobile and desktop applications** platform with
the redirect URI `http://localhost`. Under **API permissions**, add Microsoft
Graph's delegated **Presence.Read** permission. Your tenant's consent policy
may require an administrator to approve it. Use the
[desktop app registration guide](https://learn.microsoft.com/en-us/entra/identity-platform/scenario-desktop-app-configuration)
for the Entra screens.

Open **Settings** in either app for the Patlite IP, UDP port, and the
registration’s **Application (client) ID** and **Directory (tenant)
ID**. Patlite saves each valid ID locally as you enter it, even if you skip
sign-in. Select **Sign in** and choose the same work or school
account you use in Teams. Patlite checks your presence through Microsoft Graph
every 15 seconds and sends a new pattern when the status changes.

| Teams status | Tier 1 |
| --- | --- |
| Available | Green |
| Busy, in a call, in a meeting | Red |
| Away, be right back | Amber |
| Do not disturb, presenting, focusing | Purple |
| Offline, out of office | Off |

Automatic patterns turn off the other tiers, flash, and buzzer. If presence is
unknown or Teams is temporarily unreachable, the last pattern stays in place.
Manual commands still work and remain applied until the next Teams status
change. Use **Disconnect** on either controller screen to stop syncing. The app restores the
connection on launch when the operating system's secure token cache is
available. Otherwise, sign in again after restarting the app.

## Packaging Avalonia

The app icons come from `Patlite.Avalonia/Assets/icon.png`. The original PNG is embedded
as the window icon, `Assets/patlite.ico` supplies the Windows executable icon, and
`Assets/patlite.icns` supplies the macOS bundle icon. Linux launcher icons are
provided in `Assets/Linux/hicolor` at sizes from 16 to 512 pixels.

Publish the Avalonia project for the required platform:

```sh
dotnet publish Patlite.Avalonia/Patlite.Avalonia.csproj -c Release -r win-x64 --self-contained true
dotnet publish Patlite.Avalonia/Patlite.Avalonia.csproj -c Release -r osx-arm64 --self-contained true
dotnet publish Patlite.Avalonia/Patlite.Avalonia.csproj -c Release -r linux-x64 --self-contained true
```

Use `osx-x64` for an Intel Mac. macOS publishing automatically creates
`Patlite.app` inside the publish directory, with its icon and `Info.plist`.
Windows publishing embeds the icon in `Patlite.Avalonia.exe`.

Linux publishing includes `patlite.desktop` and `icons/hicolor`. To register the
launcher, install the published app under `/opt/patlite`, copy `patlite.desktop`
to `/usr/share/applications`, and copy the contents of `icons/hicolor` into
`/usr/share/icons/hicolor`. The launcher and window both use the `patlite` identity.

After changing the source logo, regenerate the platform files with
`python3 Patlite.Avalonia/Packaging/generate-icons.py` (requires Pillow).
Normal builds use the generated files and do not require Python or Pillow.

Application (client) ID
68c0aa07-0dfc-432a-9d4a-cb6f91445341

Directory (tenant) ID
1dec29b4-9a5d-41fc-9c75-cdb2cb9c7fe6
