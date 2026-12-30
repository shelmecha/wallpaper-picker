# Chrome Web Store listing

Live at https://chromewebstore.google.com/detail/wallpaper-picker-for-wall/neonmjkipmoahnibhajbmjfljkmnmfhf

To update the extension, raise `version` in `extension/manifest.json`, upload the new `BrowserExtension.zip`, and keep these answers current.

**Name** (comes from the ZIP): Wallpaper Picker for Wallhaven

**Description**

> Save a wallpaper from Wallhaven straight to the free Wallpaper Picker app on your Windows 11 PC.
>
> - A "Save to Wallpaper Picker" button on every wallpaper page.
> - A small corner button when you point at a picture in the lists.
> - The app names the picture from its tags, sorts it as light or dark, and keeps it one click away. Nothing lands in Downloads.
>
> You need the free, open-source Wallpaper Picker app for Windows 11. Get it first: https://github.com/shelmecha/wallpaper-picker
>
> Made by Shelvi Alferez. Open for collaborations: https://github.com/shelmecha and https://shelvialferez.com
>
> The extension collects no data. It is an unofficial project and is not affiliated with Wallhaven.

**Category:** Tools. **Language:** English

**Store icon:** `extension/icon128.png`. **Screenshots:** `store/screenshot-1.png`, `store/screenshot-2.png`

**Small promo tile:** `store/promo-small.png`. **Marquee promo tile:** `store/promo-marquee.png`

**Mature content:** No

**Homepage URL:** https://github.com/shelmecha/wallpaper-picker
**Support URL:** https://github.com/shelmecha/wallpaper-picker/issues

## Privacy tab

**Single purpose:** Adds buttons to wallhaven.cc that save a wallpaper to the Wallpaper Picker app on the user's computer.

**Host permission justification:** The extension runs only on wallhaven.cc. It reads each wallpaper's public ID from the page so it can add a save button for it.

**Remote code:** No, I am not using remote code.

**Data usage:** Tick no data types, then certify the three statements.

**Privacy policy URL:** https://github.com/shelmecha/wallpaper-picker/blob/main/PRIVACY.md

## Distribution tab

Free, public, all regions.

## Notes for the reviewer

> The button opens a `wallpaperpicker:` link handled by the free Windows app at https://github.com/shelmecha/wallpaper-picker/releases/latest. Without the app installed, the buttons still appear on wallhaven.cc, but clicking one does nothing.
