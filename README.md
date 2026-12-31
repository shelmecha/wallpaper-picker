<p align="center">
  <img src="assets/banner.svg" alt="Wallpaper Picker: sort your wallpaper downloads and change your background in one click" width="100%">
</p>

<p align="center">
  <b>Download wallpapers. It names them, sorts them and puts them one click away.</b><br>
  made by <a href="https://github.com/shelmecha">shelmecha</a> · open for collaborations: <a href="https://shelvialferez.com">shelvialferez.com</a>
</p>

<p align="center">
  <a href="https://github.com/shelmecha/wallpaper-picker/releases/latest"><img alt="Latest version" src="https://img.shields.io/github/v/release/shelmecha/wallpaper-picker?style=for-the-badge&labelColor=26213f&color=7ee0b5&label=download"></a>
  <a href="LICENSE"><img alt="MIT license" src="https://img.shields.io/badge/license-MIT-c7bcff?style=for-the-badge&labelColor=26213f"></a>
  <img alt="Windows 11" src="https://img.shields.io/badge/windows-11-ffb3d1?style=for-the-badge&labelColor=26213f">
  <a href="https://github.com/shelmecha/wallpaper-picker/actions/workflows/check.yml"><img alt="Tests" src="https://img.shields.io/github/actions/workflow/status/shelmecha/wallpaper-picker/check.yml?style=for-the-badge&labelColor=26213f&label=tests"></a>
</p>

<p align="center">
  <a href="#install">Install</a> ·
  <a href="#browser-button">Browser button</a> ·
  <a href="#what-it-does">What it does</a> ·
  <a href="#use">Use</a> ·
  <a href="#privacy">Privacy</a> ·
  <a href="#uninstall">Uninstall</a>
</p>

![Right-click the desktop to sync three new downloads, open the picker, filter to dark wallpapers, and click one to change the background](assets/demo.gif)

<p align="center"><sub>Animated demo. Your desktop menu can look different. <a href="#wallpapers-shown">Wallpaper credits</a></sub></p>

Wallpaper Picker is a small Windows 11 app for people who download from [Wallhaven](https://wallhaven.cc) and then lose track of the files.

## What it does

- Saves a wallpaper from Wallhaven straight to your library with one click, using the optional [browser button](#browser-button).
- Finds Wallhaven pictures in Downloads and copies them to your library.
- Names them from their Wallhaven tags: `wallhaven-abc123.png` becomes `Night sky - Mountains [wh-abc123].png`.
- Labels each one Light or Dark. Click the sun or moon under a picture to correct it.
- Moves the original to the Recycle Bin, once the library copy is confirmed identical. Originals on network or removable drives stay, because those have no Recycle Bin.
- Improves a wallpaper that is too small for your screen, with AI that runs on your own computer.
- Lets you rename or delete a wallpaper with a right-click, and sizes it for each screen without stretching.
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

The build uses the compiler that comes with Windows. The first one also downloads [Real-ESRGAN](https://github.com/xinntao/Real-ESRGAN) (45 MB), which improves pictures. Clone this repository, open a terminal in the folder and run:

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

## Browser button

![A Wallhaven page with a Save to Wallpaper Picker button in the sidebar](assets/extension.png)

Recommended if you browse Wallhaven in Chrome, Edge or Brave. A small extension adds a **Save to Wallpaper Picker** button to each wallpaper page, and a corner button when you point at a picture in the lists. The picture goes straight into your library and never lands in Downloads.

1. [Install the app](#install) first.
2. Add [**Wallpaper Picker for Wallhaven**](https://chromewebstore.google.com/detail/wallpaper-picker-for-wall/neonmjkipmoahnibhajbmjfljkmnmfhf) from the Chrome Web Store.
3. Refresh any open Wallhaven pages. On your first save, tick **Always allow** and open Wallpaper Picker.

If you added the extension by hand before, remove that copy from `chrome://extensions` so you don't have it twice.

<details>
<summary>Add it by hand instead</summary>

1. Download [**BrowserExtension.zip**](https://github.com/shelmecha/wallpaper-picker/releases/latest/download/BrowserExtension.zip) and extract it to a folder you will keep. The browser runs it from there.
2. Open `chrome://extensions` and turn on **Developer mode**.
3. Choose **Load unpacked** and select the extracted folder.

</details>

Pictures that need a Wallhaven login cannot be saved this way. Download those as usual, and the app will pick them up from Downloads.

## Use

![The gallery: six wallpapers, All, Light and Dark filters, and a ring around the one in use](assets/gallery.png)

- **Click a picture** to set it as your background.
- **Any screen size** works. The picture is sized for each screen without being stretched. The app tells you when a picture is small for your biggest screen.
- **Right-click a picture** to improve, rename or delete it.
- **Improve for my screen** makes a larger copy of a small picture. Compare **Before**, **AI** and **Sharp pixels**, then choose **Save and use**. The original stays in your library.
  - **AI** redraws it with cleaner lines. Best for drawings and paintings. It needs a graphics card that supports Vulkan, and usually takes a few seconds to a minute.
  - **Sharp pixels** enlarges it without smoothing. Best for pixel art, and works on any computer.
  - Both keep the picture's shape, so a wide screen still trims the top and bottom of a tall picture.
- **Shuffle** picks another from the current filter.
- **+** (Add images) brings in pictures from anywhere. The originals stay where they are, except Wallhaven pictures in Downloads, which are cleared as usual.
- **Sync new wallpaper downloads** checks Downloads without opening the app, shows a short message, then exits.

Downloads is checked when the app opens and watched while it stays open. A picture you deleted from the library is not imported again unless you use **+** or save it again with the browser button.

If Wallhaven cannot be reached, a picture gets a temporary name such as "Dark wallpaper". It gets its real name later, once it is not the active wallpaper. Pictures without a public Wallhaven page or useful tags keep the temporary name.

## Privacy

The app has no account, telemetry or ads. It only contacts Wallhaven: with the public ID of a wallpaper to look up tags for its name, and to download a picture when you use the browser button. Improving a picture happens on your computer, and nothing is uploaded.

The browser extension runs only on wallhaven.cc, asks for no extra permissions, and collects and sends nothing. The full [privacy policy](PRIVACY.md) is short.

Names, thumbnails and settings are kept in `%LOCALAPPDATA%\Wallpaper Picker`. The app itself is in `%LOCALAPPDATA%\Programs\Wallpaper Picker`.

## Uninstall

Open **Settings > Apps > Installed apps**, find **Wallpaper Picker** and choose **Uninstall**. Your pictures and settings are kept. Delete the folders yourself if you no longer want them. Remove the extension from `chrome://extensions`.

## Development

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Test
```

The tests use their own folders under `bin` and never contact Wallhaven. The code is C# 5 and WPF on .NET Framework 4.x. `make-icon.ps1` redraws the icon, and `package.ps1` makes the release files.

The extension is plain JavaScript in `extension`, and its Chrome Web Store text and pictures are in `store`.

To release, change the version in `Version.cs` and push a matching tag such as `v1.1.0`. GitHub tests, builds and publishes it.

## Wallpapers shown

The pictures on this page belong to their artists and are shown only to demonstrate the app. If one is yours and you want it removed, please [open an issue](https://github.com/shelmecha/wallpaper-picker/issues).

[Dog, Grass, Rocks](https://wallhaven.cc/w/ogyv8l) by [PixelMima](https://x.com/PixelMima/status/1938621255357211097) ·
[Grass, Field, Hills](https://wallhaven.cc/w/7pzyko) by [hexh__](https://x.com/hexh__/status/1683521121231196160) ·
[Panda, Samurai, Mount Fuji](https://wallhaven.cc/w/9mjoy1) ([source](https://www.artstation.com/artwork/EaDPkK)) ·
[Path, Town, Clouds](https://wallhaven.cc/w/w5w866) ([source](https://www.ggac.com/user/6607/)) ·
[Street light, Trees, City lights](https://wallhaven.cc/w/pomo69) by [Kldpxl](https://www.newgrounds.com/art/view/kldpxl/evening-lights) ·
[Sky, Clouds, Pink](https://wallhaven.cc/w/dpok23) ·
[Grass, Flowers, Sunlight](https://wallhaven.cc/w/l8ek1y)

## License

[MIT](LICENSE). The license covers this code, not the wallpapers you download, which belong to their artists. The app includes [Geist](https://github.com/vercel/geist-font) fonts, [Lucide](https://lucide.dev) icons and [Real-ESRGAN](https://github.com/xinntao/Real-ESRGAN) under [their own licenses](THIRD-PARTY.txt).

This is an unofficial project and is not affiliated with Wallhaven.
