# OneShot-iOS: PocketXNA, an iOS launcher for OneShot: World Machine Edition (your own copy)

PocketXNA is an iOS app that ships **without any game content**. Each player imports the folder
of **their own purchased copy** of OneShot: World Machine Edition, and the app runs it with
MonoGame for iOS. The app name is deliberately neutral: no "OneShot" name or logo in the app,
its icon or its distribution page (trademarks of Future Cat / Degica).

## Ground rules
- No game files (DLLs, `Content/`, `.xnb`, `.bank`, music) in this repository, the IPA or any release.
- The app never downloads anything: the only source is a folder the player picks.
- Not on the App Store (Apple rejects apps that load code they don't ship). Install with SideStore, AltStore or Xcode.
- FMOD iOS libraries are not redistributed here: download them yourself from fmod.com.

## Engine
World Machine Edition does **not** use ModShot/mkxp (that is the 2016 OneShot, made with RPG Maker XP).
WME is a **.NET game on MonoGame**, with FMOD, SDL and Steamworks.NET. The port therefore:
1. bundles MonoGame.Framework.iOS in the launcher;
2. loads the game's .NET assembly at runtime with the .NET for iOS **interpreter** (iOS forbids JIT);
3. redirects its dependencies: desktop MonoGame → MonoGame iOS, Steamworks.NET → stub, FMOD → static libraries.

## Step 0 (blocking): inspect your copy
```
python3 -I tools/inspect_game.py "/path/to/OneShot World Machine Edition"
```
Run it on the **Windows** game folder (Steam → right-click the game → Manage → Browse local files).
- "OK: .NET IL assemblies found" → the port is doable. Put the real DLL name in `profiles/oneshot-wme.json` (`gameAssemblyCandidates`).
- "BLOCKING: no .NET IL" → the game is compiled to native code (NativeAOT) and this launcher cannot load it.

The JSON report only contains file names and sizes.

## Install the IPA (SideStore / AltStore)
1. Download `PocketXNA-unsigned.ipa` from the [Releases](../../releases) page.
2. Open it with SideStore or AltStore on your iPhone. They sign it with your Apple ID
   (free Apple ID: the app must be refreshed every 7 days).

## Import the game on the iPhone
Copy the game folder (Windows version) to Files → On My iPhone → PocketXNA (AirDrop, Finder or iCloud Drive),
then in the app tap "OneShot: World Machine Edition" and pick the folder.

## Layout
| Path | Purpose |
|---|---|
| `src/PocketXNA.Core` | Profiles, import/validation into the app sandbox, assembly loading, redirects, native mapping. Cross-platform. |
| `src/PocketXNA.iOS` | UIKit app: game list, import from Files, MonoGame launch. `UseInterpreter=true`. |
| `src/Stubs/Steamworks.NET` | Fake Steamworks.NET (same assembly name): achievements, cloud and overlay disabled. |
| `profiles/oneshot-wme.json` | How to detect and launch WME. |
| `tools/inspect_game.py` | Checks IL vs native code on your copy. |
| `.github/workflows/build-ipa.yml` | Builds the unsigned IPA on a GitHub macOS runner and publishes it from `main`. |

## Build it yourself (Mac)
1. Xcode 26.3 (Intel Macs cannot go past Xcode 26), then `sudo xcode-select -s /Applications/Xcode.app`.
2. .NET SDK 10 (pinned by `global.json`) and the iOS workload made for Xcode 26
   (the latest workloads require Xcode 27, which only runs on Apple silicon):
   `dotnet workload install ios --from-rollback-file workload-rollback.json`
3. FMOD: download the "FMOD Engine" for iOS from fmod.com and copy `libfmod_iphoneos.a` and `libfmodstudio_iphoneos.a` into `native/fmod/`.
4. `dotnet build src/PocketXNA.iOS -c Release -r ios-arm64`, then install with SideStore or a paid developer account.

## Known risks (to check in order)
1. **NativeAOT**: if there is no IL DLL, stop here (see step 0).
2. **MonoGame version**: the bundled iOS version must match the game's (shown in the report). Adjust `MonoGame.Framework.iOS` in the csproj.
3. **Desktop-only APIs** used by the game (SDL window, mouse, resolution): to be filled in case by case.
4. **Content**: `TitleContainer` is redirected by reflection to the imported folder (`GameHost.RedirectTitleContainer`). If that MonoGame version doesn't allow it, a small patch in a MonoGame fork.
5. **Shaders / textures**: desktop OpenGL effects should be GLES-compatible; MonoGame decompresses DXT textures in software.
6. **Touch controls**: Bluetooth controller first (MonoGame supports it); a touch overlay comes later.
7. **Interpreter performance**: should be fine for a 2D game, to be measured.
8. **Steamworks stub**: extend its API surface from the `MissingMethodException` errors on first launch.
9. **No FMOD in the CI IPA**: the release IPA is built without FMOD (it can't be redistributed), so the game will crash when it plays sound until you build with your own FMOD libraries.

## Status (0.1)
Launcher skeleton: game list and import work in principle; launching the game is untested on a device.
