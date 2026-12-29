# Wallpaper Picker

Open it from Start, or right-click the desktop and choose **Change wallpaper**. Click a picture to use it. Click Light or Dark under a picture to fix a wrong label. Shuffle picks from the current filter. Closing the window, or pressing Escape, closes the app. Nothing runs in the background or at sign-in.

## Where things live

- Pictures: `G:\My Drive\Wallpapers`. Google Drive for desktop must mount My Drive at `G:`.
- App: `%LOCALAPPDATA%\Programs\Wallpaper Picker`. The checkout can move once it is installed.
- Import records, titles, thumbnails and label corrections: `%LOCALAPPDATA%\Wallpaper Picker`.

Downloads is checked when the app opens and watched while it stays open. To check it without opening the app, right-click the desktop and choose **Sync new wallpaper downloads**. A short message shows the result, then it exits. If the app is already open, it comes to the front and checks there. JPG, JPEG, PNG and BMP pictures from Wallhaven are recognized by filename or browser source information and copied to the library. Once the library copy is confirmed identical, the original goes to the Recycle Bin. Other pictures in Downloads are never moved, including ones you bring in with Add images. A deleted picture is not imported again unless you use Add images.

The app sends only the public wallpaper ID to Wallhaven, to get descriptive words for the name. If Wallhaven cannot be reached, the picture gets a temporary name such as "Dark wallpaper". The real name is applied the next time the app can get it, except while that picture is the active wallpaper.

## Build and install

```powershell
pwsh -NoProfile -File build.ps1 -Test
pwsh -NoProfile -File build.ps1
pwsh -NoProfile -File install.ps1
```

This needs the Windows .NET Framework 4.x compiler. Installing closes a running copy.

**Change wallpaper** sits beside Personalize because it takes over the Display settings entry for your account. Windows 11 does not accept new entries in that section. Display settings is still in the Settings app, and `uninstall.ps1` puts its entry back. A Windows update could change how this slot behaves. **Sync new wallpaper downloads** reuses the slot of Windows Spotlight's next picture entry in the same way. If an entry disappears or opens Display settings, run `install.ps1` again.

Run `make-icon.ps1` to redraw the icon. `uninstall.ps1` keeps your pictures and records.
