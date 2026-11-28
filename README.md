# Song Request Notifier

A Beat Saber (PC) mod that plays a sound in-game whenever a song is added to the
[BeatSaberPlus](https://github.com/hardcpp/BeatSaberPlus) Chat Request queue.

> **Status:** early development (0.1.0), not yet tested in-game. See [PLAN.md](PLAN.md) for the design.

## Features

- Plays a sound on every successful add to the queue: viewer `!bsr`, moderator adds and
  manual adds. Failed requests (not found, banned, queue closed, ...) stay silent.
- Use your own sounds: drop `.mp3`, `.ogg` or `.wav` files into
  `Beat Saber/UserData/SongRequestNotifier/Sounds/`. A built-in chime is used until you do.
- Pick which sound plays (or **Off**), or turn on **Randomize** to play a random file each
  time (the Sound dropdown is grayed out while Randomize is on).
- Several requests in a row each get their own sound, spaced about 2.5 seconds apart
  (longer if your sound is longer), so they never overlap.
- **Play: Always** or **Menus only**. In Menus only, requests that come in during a map
  play one sound once you're back in the menu.
- Volume, **Test sound** and **Rescan folder**.
- Settings are in two places: the main menu **Mods** list and the **Mods** tab next to the
  song list. Changes save automatically half a second after your last change, and each page
  reloads the saved settings when it opens. They're saved to `UserData/SongRequestNotifier.json`.

## Requirements

- Beat Saber 1.44.1
- BSIPA, BeatSaberMarkupLanguage, SiraUtil
- BeatSaberPlus with the Chat Request module enabled (tested against 6.4.5)

## Install

Download the zip from Releases and extract it into your Beat Saber folder, so that
`SongRequestNotifier.dll` ends up in `Beat Saber/Plugins/`.

## How it works

BeatSaberPlus has no public event for "song added", so the mod uses Harmony to wrap the
result callback of BeatSaberPlus' private `ChatRequest.AddToQueueFinal`, which every add goes
through. When the result is `OK`, the sound plays. If a BeatSaberPlus update changes that
method, the mod logs a warning and turns itself off instead of breaking the game.

## Building

Needs the .NET SDK (6 or newer) and a modded Beat Saber install, since the project
compiles against the game's own DLLs.

1. Copy `SongRequestNotifier/LocalBuild.props.example` to
   `SongRequestNotifier/LocalBuild.props` and set `BeatSaberDir` to your game folder.
2. Build:

   ```bash
   dotnet build SongRequestNotifier.sln
   ```

   A Debug build copies the DLL straight into your game's `Plugins` folder
   (add `-p:CopyToGame=false` to skip that). A Release build
   (`-c Release`) also makes `SongRequestNotifier/bin/Release/SongRequestNotifier-<version>.zip`
   for GitHub Releases.

## License

[MIT](LICENSE)
