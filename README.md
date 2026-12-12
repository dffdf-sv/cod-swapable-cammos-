# MW4 Camo Studio

A Windows desktop companion for organising your own Call of Duty: Modern Warfare 4 camo artwork.

## Current features

- Import local PNG, JPG, JPEG, BMP, GIF and TIFF artwork.
- Browse an image-card gallery and preview selected artwork.
- Search names and notes.
- Mark images as favourites.
- Create collections and organise artwork.
- Add private notes to each image.
- Export an original image or a JSON catalog.
- Keep the library locally in `%LOCALAPPDATA%\MW4CamoStudio`.

## Important compatibility note

This is currently an **offline artwork library and preview app**. It does not install, replace, patch or activate camouflages in Modern Warfare 4. It does not read or write game files, inject into the game, inspect memory, or interact with anti-cheat software. The images shown in the app are previews only.

Do not use unofficial game-file modifications or tools that interfere with anti-cheat. Check Activision's current rules before using any third-party software with the game.

## Build

Requirements: Windows 10/11 and .NET 8 SDK.

```powershell
dotnet publish src/MW4CamoStudio/MW4CamoStudio.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

The executable is written to `publish\MW4CamoStudio.exe`.

## GitHub Actions

Every push to `main` builds a self-contained Windows x64 executable and uploads it as the `MW4-Camo-Studio-Windows-x64` workflow artifact. Creating a tag such as `v0.1.0` also publishes the executable to a GitHub Release.

## Project

- UI: WPF / .NET 8
- Language: C#
- Storage: local JSON catalog and copied preview images
- License: to be decided
