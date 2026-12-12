# Warzone Camo Studio

A Windows desktop companion for organising your own camo artwork and previewing it on a generic 3D weapon model.

## Features

- Import local PNG, JPG, JPEG, BMP, GIF and TIFF artwork.
- Browse an image-card gallery and preview selected artwork.
- Apply an imported image as a material texture on a rotatable 3D rifle preview.
- Drag to rotate the model, scroll to zoom, and reset the camera.
- Search names and notes.
- Mark images as favourites.
- Create collections and organise artwork.
- Add private notes to each image.
- Export an original image or a JSON catalog.
- Keep the library locally in `%LOCALAPPDATA%\MW4CamoStudio`.

## Warzone compatibility and safety

The 3D preview is a local visualisation only. It uses a generic model created by the app; it is not an extracted Warzone weapon asset and does not install or activate a camo in Warzone.

This app does **not** inject DLLs, use BepInEx, alter game files, access game memory, or interact with RICOCHET Anti-Cheat. Activision's Security and Enforcement Policy identifies unauthorised texture hacks, injectors and tools that modify game data as prohibited software. Do not use unofficial camo injectors with Warzone.

## Build

Requirements: Windows 10/11 and .NET 8 SDK.

```powershell
dotnet publish src/MW4CamoStudio/MW4CamoStudio.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

The executable is written to `publish\MW4CamoStudio.exe`.

## GitHub Actions

Every push to `main` builds a self-contained Windows x64 executable and uploads it as the `MW4-Camo-Studio-Windows-x64` workflow artifact. Creating a tag such as `v0.2.0` also publishes the executable to a GitHub Release.

## Project

- UI: WPF / .NET 8
- 3D renderer: built-in WPF `Viewport3D`
- Language: C#
- Storage: local JSON catalog and copied preview images
- License: to be decided
