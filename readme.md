# <img src="CleverKeyboard/Icons/CleverKeyboard.png" width="42" align="left"/> Clever Keyboard

> **Maintained fork.** This is a security-focused fork of
> [flostellbrink/CleverKeyboard](https://github.com/flostellbrink/CleverKeyboard) (MIT, last updated 2020).
> It runs on a supported .NET LTS with no third-party packages, no network access and reproducible builds.
> Build from source or use the checksummed releases of this fork, not the upstream binary.
> The original licence and credits are kept.

This app is for everyone who uses keyboards with different layouts on windows.
As you'll know windows won't remember what layout belongs to which keyboard.

We can change that. This app will choose the correct keyboard every time you press a key.
All you have to do is choose which layout belongs to which keyboard.

The app runs in the background to keep your layout updated. You can always make it show up again by double clicking the notification icon.

![Themes](themes.png)

## What it does and does not do

- **It never reads what you type.** It asks Windows which *keyboard* a keypress came from (the raw input
  header only) and never requests the key codes. Nothing about keypresses is logged or stored.
- **No network access.** No update checks, telemetry or crash reporting. There is no networking code.
- **No administrator rights, no service.** It runs as you, in your session.
- **What it changes:** the active keyboard layout (a normal Windows request to switch layouts), and
  optionally one value under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` if you turn on
  "Run Clever Keyboard on startup". It reads the names of installed layouts from the registry.
- **What it stores:** `%LOCALAPPDATA%\CleverKeyboard\settings.json` holds each keyboard's device name and
  the layout you chose for it. Delete the file to start over.

## Known limits

- The first key pressed after you switch keyboards may still use the previous layout.
- Windows running as administrator may not switch layouts, because the app has no administrator rights.
- A keyboard that shows up as a different device when connected another way (for example by cable instead of
  wirelessly) appears as a new keyboard and needs its layout choosing again.
- Layouts you install while the app is running show up after you restart it.

## Getting started

Needs the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (Windows, x64).

Download `CleverKeyboard.exe` and `SHA256SUMS.txt` from the
[releases](https://github.com/jayc1299/CleverKeyboard/releases), then check the file:

```powershell
(Get-FileHash .\CleverKeyboard.exe -Algorithm SHA256).Hash   # must match SHA256SUMS.txt
gh attestation verify .\CleverKeyboard.exe --repo jayc1299/CleverKeyboard
```

The attestation proves the exe was built by this repository's release workflow from a specific commit.
The exe is not code-signed, so Windows SmartScreen may warn the first time you run it.

## Building

Needs the .NET 10 SDK (see `global.json`).

```powershell
dotnet build
dotnet test
dotnet publish CleverKeyboard/CleverKeyboard.csproj -c Release -o artifacts
```

Builds are deterministic: the same source and SDK give the same exe, byte for byte. Dependencies are limited
to the test packages; the app itself uses only what ships with .NET. CI builds with locked restores, fails on
known-vulnerable packages, and runs CodeQL. Actions are pinned to commit SHAs.

## Credits

Credit where credit is due. This is heavily inspired by [Right Keyboard](https://github.com/agabor/RightKeyboard),
and the original Clever Keyboard is by [flostellbrink](https://github.com/flostellbrink).

The screenshot background is a photo taken by [v2osk](https://unsplash.com/@v2osk) and made available via [Unsplash](https://unsplash.com/photos/Ovn1hyBge38).
(The screenshot shows the original interface, which has since moved to the built-in Windows theme.)
