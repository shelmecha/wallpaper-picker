<p align="center">
  <img src="assets/banner.svg" alt="Wallpaper Picker: sort your wallpaper downloads and change your background in one click" width="100%">
</p>

<p align="center">
  <b>Download wallpapers. It names them, sorts them and puts them one click away.</b><br>
  made by <a href="https://github.com/shelmecha">shelmecha</a>
</p>

<p align="center">
  <a href="https://github.com/shelmecha/wallpaper-picker/releases/latest"><img alt="Latest version" src="https://img.shields.io/github/v/release/shelmecha/wallpaper-picker?style=for-the-badge&labelColor=26213f&color=7ee0b5&label=download"></a>
  <a href="LICENSE"><img alt="MIT license" src="https://img.shields.io/badge/license-MIT-c7bcff?style=for-the-badge&labelColor=26213f"></a>
  <img alt="Windows 11" src="https://img.shields.io/badge/windows-11-ffb3d1?style=for-the-badge&labelColor=26213f">
  <a href="https://github.com/shelmecha/wallpaper-picker/actions/workflows/check.yml"><img alt="Tests" src="https://img.shields.io/github/actions/workflow/status/shelmecha/wallpaper-picker/check.yml?style=for-the-badge&labelColor=26213f&label=tests"></a>
</p>

<p align="center">
  <a href="#install">Install</a> ·
  <a href="#what-it-does">What it does</a> ·
  <a href="#use">Use</a> ·
  <a href="#privacy">Privacy</a> ·
  <a href="#uninstall">Uninstall</a>
</p>

![Right-click the desktop to sync three new downloads, open the picker, filter to dark wallpapers, and click one to change the background](assets/demo.gif)

<p align="center"><sub>Demo with generated pictures. Menu icons can look different on your PC.</sub></p>

Wallpaper Picker is a small Windows 11 app for people who download from [Wallhaven](https://wallhaven.cc) and then lose track of the files.

## What it does

- Finds Wallhaven pictures in Downloads and copies them to your library.
- Names them from their Wallhaven tags: `wallhaven-abc123.png` becomes `Night sky - Mountains [wh-abc123].png`.
- Labels each one Light or Dark. Click the label to correct it.
- Moves the original to the Recycle Bin, once the library copy is confirmed identical. Originals on network or removable drives stay, because those have no Recycle Bin.
- Adds optional desktop right-click entries to change wallpaper or sync new downloads.

It leaves other pictures in Downloads alone. Nothing runs in the background or at sign-in.

## Install

**Quickest:** open Terminal from Start, paste this and press Enter.

```powershell
irm https://github.com/shelmecha/wallpaper-picker/releases/latest/download/get.ps1 | iex
```

It downloads the latest version, asks whether you want the right-click entries, and opens the app.

**Or download it:** get [**WallpaperPicker.zip**](https://github.com/shelmecha/wallpaper-picker/releases/latest/download/WallpaperPicker.zip), extract it and double-click **Install.cmd**. The app is not code-signed, so Windows may show "Windows protected your PC". Choose **More info**, then **Run anyway**. If Smart App Control is on, Windows may block it completely.

It installs for your account only and does not need administrator rights. Run either one again to update.

<details>
<summary>Build it yourself</summary>

There is nothing else to download: the build uses the compiler that comes with Windows. Clone this repository, open a terminal in the folder and run:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
powershell -ExecutionPolicy Bypass -File install.ps1
```

</details>

### Options

Pass these to `install.ps1`, from the extracted ZIP or your own build:

```powershell
powershell -ExecutionPolicy Bypass -File install.ps1 -Library "D:\Wallpapers" -DesktopMenu
```

| Option | What it does |
|---|---|
| `-Library "D:\Wallpapers"` | Keeps pictures in that folder instead of `Pictures\Wallpapers`. A synced folder such as Google Drive works too. Existing pictures are not moved. |
| `-DesktopMenu` | Adds **Change wallpaper** and **Sync new wallpaper downloads** to the desktop right-click menu. |

> [!IMPORTANT]
> `-DesktopMenu` replaces **Display settings** in that menu, and the Windows Spotlight "next picture" entry. Windows 11 only shows its own entries there, so the app borrows those two for your account. Display settings stays in the Settings app, and uninstalling brings both back. A Windows update could change how this works. If an entry disappears, run the installer again with `-DesktopMenu`.

## Use

![The gallery, with Light and Dark filters and the current wallpaper marked](assets/gallery.png)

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

Open **Settings > Apps > Installed apps**, find **Wallpaper Picker** and choose **Uninstall**. Your pictures and settings are kept. Delete the folders yourself if you no longer want them.

## Development

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Test
```

The tests use their own folders under `bin` and never contact Wallhaven. The code is C# 5 and WPF on .NET Framework 4.x. `make-icon.ps1` redraws the icon, and `package.ps1` makes the release files.

To release, change the version in `Version.cs` and push a matching tag such as `v1.0.1`. GitHub tests, builds and publishes it.

## License

[MIT](LICENSE). The license covers this code, not the wallpapers you download, which belong to their artists.

This is an unofficial project and is not affiliated with Wallhaven.
