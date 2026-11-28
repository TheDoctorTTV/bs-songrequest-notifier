# Song Request Notifier — plan

A Beat Saber PC mod that plays a sound in-game whenever BeatSaberPlus Chat Request
successfully adds a song to the queue (`!bsr` that results in "added to queue").

Target: **Beat Saber 1.44.1**, BSIPA, BeatSaberPlus (ChatRequest module) 1.44.0 build.

---

## 1. How we detect a successful request

BeatSaberPlus has no public event or API for "song added", so we hook its code with
**Harmony** (`0Harmony.dll` is already in `Libs/`).

From the BeatSaberPlus source (`Modules/BeatSaberPlus_ChatRequest/ChatRequest_Logic.cs`):

- Every add (`!bsr`, `!att`, `!modadd`, adds from the in-game manager) ends in
  `private void BeatSaberPlus_ChatRequest.ChatRequest.AddToQueueFinal(..., Action<AddToQueueResult> callback)`.
- Its `callback` is invoked with `AddToQueueResult.Result == EAddToQueueResult.OK` only
  after the song is actually inserted into the queue. Every failure (not found, banned,
  filter, already queued, request limit, ...) calls it with a different code.

**Plan:** a Harmony **prefix** on `AddToQueueFinal` that replaces `ref callback` with a
wrapper: call the original callback, then if `Result == OK`, raise our own
`SongRequestAdded(SongEntry, requester, asModAdd)` event.

- Earlier checks (queue closed, banned user, ...) return before `AddToQueueFinal`, so they
  never reach our hook; that's fine, they're failures.
- The callback runs from a BeatSaver web-request callback, possibly **off the Unity main
  thread**, so we queue the event and play audio from the main thread.
- The method is private and BS+ updates could rename it. We look it up by name with
  `AccessTools`, and if it's missing we log a clear warning and disable ourselves instead
  of crashing.
- Must verify against the **installed** DLL (not just GitHub main) before coding.

Every successful add plays the sound: viewer `!bsr`, moderator adds (`!modadd`, `!att`)
and manual adds from the in-game manager. No filtering by source.

## 2. Sounds

- Folder: `Beat Saber/UserData/SongRequestNotifier/Sounds/`, created on first launch.
- Supported: `.mp3`, `.ogg`, `.wav`. Loaded with Unity's
  `UnityWebRequestMultimedia.GetAudioClip` (`AudioType.MPEG / OGGVORBIS / WAV`), the same
  API BeatSaberPlus uses for its own sounds, so MP3 should work.
- Clips are loaded once (on start / when the folder is rescanned) and cached.
- Played through a dedicated 2D `AudioSource` on a `DontDestroyOnLoad` object, so it works
  in menus and during a map.
- Ship one default sound in the mod (embedded resource) so it works out of the box; the
  user's `BSR-New-Song-Request.mp3` goes in the folder.

## 3. Settings

Stored by BSIPA config at `UserData/SongRequestNotifier.json`:

| Setting | Type | Default |
|---|---|---|
| Sound | dropdown: Off, Built-in chime, then the files in the Sounds folder; Off turns the mod off | Built-in chime |
| Randomize | toggle; when on, the Sound dropdown is grayed out and a random file from the folder plays each time | off |
| Play mode | "Always" or "Menus only" | Always |
| Volume | slider 0–100% | 80% |

"Menus only": a request that arrives during a map is held and the sound plays once you
are back in the menu. Several requests during one map play one sound, not a burst.

No Enabled toggle (Off in the Sound list does that) and no cooldown setting. Instead every
request gets its own sound, queued with a fixed gap: the next one starts at least 2.5 s after
the previous one, or 0.25 s after it ends if the sound is longer. At most 10 are queued.

Plus buttons: **Test sound** and **Rescan folder**.

Every change applies on the page right away (`apply-on-change`) and is written to the config
0.5 s after the last change, so dragging the volume slider saves once. Each page reloads from
the saved config whenever it opens (BSML `cancel` event), first saving anything still
waiting, so the two pages never disagree. A pending save is also flushed when the game closes.

## 4. In-game UI (BSML)

One BSML view (`Settings.bsml`) shown in two places, each with its own page state:

1. **Main menu → left "Mods" panel**: a "Song Request Notifier" button (BSML `MenuButtons`)
   that opens the settings screen.
2. **Song list → left panel "Mods" tab**: a tab (BSML `GameplaySetup.AddTab`) with the same
   controls.

Not in Mod Settings (removed to keep it to two pages).

## 5. Project setup

- `SongRequestNotifier.csproj`, .NET Framework 4.7.2 class library, using
  `BeatSaberModdingTools.Tasks` to reference the game install and copy the DLL to `Plugins/`.
- `manifest.json`: id `SongRequestNotifier`, gameVersion `1.44.1`, dependsOn `BSIPA`,
  `BeatSaberMarkupLanguage`, `SiraUtil`, `BeatSaberPlus_ChatRequest`.
- References: game assemblies (`Main`, `HMUI`, `UnityEngine.*`), `0Harmony`, `BSML`,
  `SiraUtil`, `BeatSaberPlus_ChatRequest.dll`, `ChatPlexSDK_BS.dll`.
- Game path set in a git-ignored `SongRequestNotifier/LocalBuild.props` (your path is
  `/mnt/games/BSManager/BSInstances/1.44.1/`).
- Build with the installed .NET 10 SDK (targeting net472 needs the reference assemblies
  package, `Microsoft.NETFramework.ReferenceAssemblies`).

Rough layout:

```
src/
  Plugin.cs                  BSIPA entry, Harmony patch, Zenject installers
  Configuration/PluginConfig.cs
  Patches/AddToQueueFinalPatch.cs
  Services/SoundLibrary.cs   scans folder, loads/caches AudioClips
  Services/NotifierPlayer.cs main-thread sound queue with fixed gap, AudioSource
  UI/SettingsView.cs + Settings.bsml
  UI/MenuButton / tab / settings registration
  Resources/default.ogg
manifest.json
```

## 6. Testing

- Open the queue, `!bsr` a valid key from Twitch → sound plays once.
- Invalid key, duplicate, blocklisted, queue closed → no sound.
- YouTube chat `!bsr` (BeatSaberPlusYoutube) → should also play, since it goes through the
  same method.
- MP3, OGG and WAV each load; a broken file is skipped with a log line.
- Moderator add and manual add from the in-game manager → sound plays.
- "Menus only" → no sound mid-song, one sound on return to menu; "Always" → sound mid-song.
- Randomize on → dropdown grayed out, different files play.
- Settings survive a restart.

## Decisions

1. Sound dropdown picks the file that plays; a Randomize toggle grays it out and picks a
   random file each time.
2. All successful adds play the sound (viewer, moderator, manual).
3. Setting for "Always" vs "Menus only".
4. Personal use first, published on GitHub later (MIT license).

5. "Menus only" holds mid-song requests and plays the sound when you return to the menu.
