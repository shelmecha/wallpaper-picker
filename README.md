# Wallpaper Picker

[![Check](https://github.com/shelmecha/wallpaper-picker/actions/workflows/check.yml/badge.svg)](https://github.com/shelmecha/wallpaper-picker/actions/workflows/check.yml)

A small Windows 11 app that takes the [Wallhaven](https://wallhaven.cc) wallpapers you download, gives them readable names, sorts them into light and dark, and lets you change your background with one click.

![The gallery, with Light and Dark filters and the current wallpaper marked](docs/gallery.png)

*The pictures shown are generated samples.*

## What it does

- Finds Wallhaven pictures in Downloads and copies them to your library.
- Names them from their Wallhaven tags: `wallhaven-abc123.png` becomes `Night sky - Mountains [wh-abc123].png`.
- Labels each one Light or Dark. Click the label to correct it.
- Moves the original to the Recycle Bin, once the library copy is confirmed identical. Originals on network or removable drives stay, because those have no Recycle Bin.
- Adds optional desktop right-click entries to change wallpaper or sync new downloads.

It leaves other pictures in Downloads alone. Nothing runs in the background or at sign-in.

## Install

You need Windows 11. There is nothing else to download: the build uses the compiler that comes with Windows.

1. Download this repository (**Code > Download ZIP**) and extract it, or clone it.
2. Open a terminal in that folder and run:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
powershell -ExecutionPolicy Bypass -File install.ps1
```

3. Open **Wallpaper Picker** from Start.

It installs for your account only and does not need administrator rights.

### Options

| Option | What it does |
|---|---|
| `-Library "D:\Wallpapers"` | Keeps pictures in that folder instead of `Pictures\Wallpapers`. A synced folder such as Google Drive works too. Existing pictures are not moved. |
| `-DesktopMenu` | Adds **Change wallpaper** and **Sync new wallpaper downloads** to the desktop right-click menu. |

> [!IMPORTANT]
> `-DesktopMenu` replaces **Display settings** in that menu, and the Windows Spotlight "next picture" entry. Windows 11 only shows its own entries there, so the app borrows those two for your account. Display settings stays in the Settings app, and uninstalling brings both back. A Windows update could change how this works. If an entry disappears, run the installer again with `-DesktopMenu`.

## Use

- **Click a picture** to set it as your background.
- **Shuffle** picks another from the current filter.
- **Add images** brings in pictures from anywhere. The originals stay where they are, except Wallhaven pictures in Downloads, which are cleared as usual.
- **Sync new wallpaper downloads** checks Downloads without opening the app, shows a short message, then exits.

Downloads is checked when the app opens and watched while it stays open. A picture you deleted from the library is not imported again unless you use **Add images**.

If Wallhaven cannot be reached, a picture gets a temporary name such as "Dark wallpaper". It gets its real name later, once it is not the active wallpaper. Pictures without a public Wallhaven page or useful tags keep the temporary name.

## Privacy

The app has no account, telemetry or ads. Its only network request goes to the Wallhaven API, with the public ID of a wallpaper, to look up tags for its name.

Names, thumbnails and settings are kept in `%LOCALAPPDATA%\Wallpaper Picker`. The app itself is in `%LOCALAPPDATA%\Programs\Wallpaper Picker`.

## Uninstall

```powershell
powershell -ExecutionPolicy Bypass -File uninstall.ps1
```

Your pictures and settings are kept. Delete the folders yourself if you no longer want them.

## Development

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Test
```

The tests use their own folders under `bin` and never contact Wallhaven. The code is C# 5 and WPF on .NET Framework 4.x. `make-icon.ps1` redraws the icon.

## License

[MIT](LICENSE). The license covers this code, not the wallpapers you download, which belong to their artists.

This is an unofficial project and is not affiliated with Wallhaven.
