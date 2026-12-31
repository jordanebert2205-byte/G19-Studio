# G19 Studio by Weathered Orchid

Drive a Logitech G19 colour LCD and keyboard backlight on Windows x64 without Logitech Gaming Software. Studio uses Microsoft WinUSB for the LCD and the existing HID driver for lighting. Memory Integrity can stay on.

**[Download G19 Studio Setup](https://github.com/jordanebert2205-byte/G19-Studio/raw/refs/heads/main/G19Studio-Setup.exe)** · [SHA-256](SHA256SUMS.txt) · [Controls and settings](Guide.txt)

**Version 1.0.1 · Windows x64 · Unsigned** · [MIT licence](LICENSE) · [Code signing policy](SIGNING.md) · [Privacy](PRIVACY.md) · [Windows build](https://github.com/jordanebert2205-byte/G19-Studio/actions/workflows/windows.yml)

## Install or reinstall

1. Connect one powered G19. Exit any running copy of Studio from its tray menu.
2. Run G19Studio-Setup.exe normally. This is an unsigned community build. Review the source or build it yourself if you prefer. No downloads are required during setup.
3. If prompted, approve administrator access to bind the Windows inbox winusb.inf model to the LCD only (USB 046D:C229, interface 00). If WinUSB is already active, setup skips this step. Do not disable Windows security features.
4. Studio opens after installation. Setup creates desktop and Start menu shortcuts and enables tray launch at sign-in. Uncheck Start at sign-in in Studio to disable it.

Before wiping Windows, back up %LOCALAPPDATA%\G19Studio\settings.json and your photos separately. Exit Studio before restoring this file. It contains colours, dashboard preferences, city and local image paths. The installer contains no personal preferences.

## Features and requirements

- Dashboard, performance, clock, optional Open-Meteo weather, photos and animated GIFs.
- Windows media sessions for Spotify and other players. Metadata and art depend on the player.
- Keyboard RGB, brightness and LCD navigation. CPU load and memory use come from Windows. GPU telemetry uses AMD ADL when available. Unsupported readings show dashes.
- Designed for Windows 11 x64 with .NET Framework 4.8 and one G19. No macro support. No LGS installer or third-party kernel driver is included.
- Weather sends the city and coordinates to Open-Meteo only after configuration. Studio reads local Windows media information for Now Playing.

## Repair and removal

If a different port needs driver setup, exit Studio and rerun the installer. The --check argument performs detection without installing. In PowerShell run `.\G19Studio-Setup.exe --check | Out-String`. A successful check can still report LCD present as False before WinUSB is bound.

To remove Studio, turn off Start at sign-in, exit via the tray, remove its two shortcuts and delete the G19 Studio folder in %LOCALAPPDATA%\Programs. Preferences are separate. The Microsoft WinUSB device assignment remains. To revert it, use Device Manager on the G19 display interface only and select Roll Back Driver if available, or uninstall that device and reconnect for Windows detection. Leave the keyboard and composite parent alone. Legacy drivers may fail with Memory Integrity enabled.

## Build and verification

Run .\Build.ps1 in PowerShell from the source directory on x64 Windows with the .NET Framework compiler and Windows WinMetadata installed. The generated setup in bin embeds Studio, Guide.txt, LICENSE and PRIVACY.md. Build.ps1 verifies both executable versions and compares all embedded files with their inputs. Each rebuild can produce a new hash. GitHub Actions builds from source independently of the prebuilt download on main and uploads unsigned artifacts. The original 1.0.1 download was built locally.

Tested discovery, extraction, RGB interface detection and all six LCD modes on an existing WinUSB-equipped G19. The original binding method worked on that machine. A clean Windows installation has not been tested with this package.

## Code signing policy

See the [signing policy](SIGNING.md) for review responsibilities and the planned signing process. This release has no certificate. Weathered Orchid is the project name shown in file properties, not a verified Windows publisher.

Independent project, unaffiliated with Logitech. Protocol references include [G19 display research](https://github.com/endlessmind/Logitech-G19-display-reverse-engineering) and [G19USB](https://github.com/MagicMau/G19USB). Weather data from [Open-Meteo](https://open-meteo.com/) under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).


