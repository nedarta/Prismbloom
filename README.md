# Prismbloom

A minimal isometric pixel-art light puzzle for Android, made with Unity 6 (2D URP)
and the new Input System. Rotate mirrors and prisms to bend coloured beams into
crystal buds and make every bud bloom.

![Unity](https://img.shields.io/badge/Unity-6000.0.43f1-222?logo=unity)
![Platform](https://img.shields.io/badge/platform-Android-3ddc84?logo=android)
![Tests](https://img.shields.io/badge/tests-25%20passing-7dffb2)

## Rules

| Piece | Behaviour |
| --- | --- |
| **Emitter** | Fixed; fires one coloured beam in its facing direction. |
| **Mirror** | Tap to rotate 90°. Reflects the beam. |
| **Prism** | Tap to rotate 90°. Splits the beam into the two perpendicular directions and divides its colour channels between them. |
| **Filter** | Keeps only the colour channels it shares with the beam; other light is absorbed. |
| **Bud** | Collects every beam that reaches it (colours add). It blooms when the collected colour exactly matches its required colour. |
| **Block** | Stops the beam. |

Colours are additive channels: R, G, B and the mixes Y, C, M, W. A bud that wants
yellow is satisfied by a red beam and a green beam crossing it. Blocks and emitters
stop light; buds let it pass through.

Each level defines a **par** move count. Finishing at par earns three stars, up to
par+2 earns two, anything else earns one. Stars unlock the next level and are stored
in `PlayerPrefs`.

## Requirements

- **Unity 6000.0.43f1** (Unity 6 LTS) with **Android Build Support** (includes the
  Android SDK, NDK and OpenJDK).
- For the standalone test runner: **.NET 8 SDK**.
- Only for regenerating art: **Python 3** and **Pillow**.

## Open and play

1. Add this folder as a project in Unity Hub and open it with 6000.0.43f1.
2. Let Unity import; if the scene or URP settings are ever missing, run
   **Prismbloom → Setup Project** from the menu bar.
3. Open `Assets/Scenes/Main.unity` and press Play. Play also works from any other
   scene: `Bootstrap` creates the game automatically when the loaded scene has none.

The scene contains a single `GameApp` object. The camera, board, UI and audio are
built at runtime, so there are no prefabs to keep in sync.

## Build the Android APK

From the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File Tools/build_android.ps1
```

or directly:

```powershell
Unity.exe -batchmode -quit -projectPath . `
  -executeMethod Prismbloom.EditorTools.BuildScript.Build `
  -logFile Builds/build.log
```

The APK is written to `Builds/Android/Prismbloom.apk`. The build script configures
the project first (portrait, IL2CPP, ARM64, min API 24, package id
`com.prismbloom.game`) and then builds with Unity's debug keystore.

A built copy is checked in at `Release/Prismbloom.apk` (~31 MB, arm64-v8a) for
convenience; `Builds/` itself is git-ignored. On a machine where the Android
toolchain lives outside the Unity install, set `PRISMBLOOM_JDK`, `PRISMBLOOM_SDK`
and `PRISMBLOOM_NDK` before building.

## Tests

```powershell
dotnet test Tools/Tests/Prismbloom.Tests.csproj
```

runs the same NUnit sources Unity uses, without needing the editor:

- beam travel, edge stopping and blocks
- mirror reflection and rotation
- filters, prism splits and channel partitioning
- additive bud mixing and exact-colour requirements
- loop termination
- multiple emitters, beams passing through buds
- JSON parsing
- **every bundled level is proven solvable** and fits its par
- auto-solver finds a one-mirror solution

Inside Unity use **Window → General → Test Runner → EditMode** (or
`Tools/run_unity_tests.ps1`).

## Art

All sprites are generated from a fixed palette by
`Tools/ArtGen/generate_art.py` (Python/Pillow) into `Assets/Resources/Art`:

```powershell
python Tools/ArtGen/generate_art.py
```

Textures import with point filtering, no compression and no mipmaps (see
`Assets/Editor/TextureImportSettings.cs`). The sky is a posterized 6-band dithered
ramp; beams are additive sprites with a soft cross-section and pulsing alpha.

## Project structure

```
Assets/
  Editor/            Project setup, texture import rules, batch build
  Resources/
    Art/             Generated PNGs
    Levels/          level_01.json .. level_10.json
    Shaders/         Additive beam shader (URP Universal2D pass)
  Scenes/Main.unity  One scene with GameApp
  Scripts/
    Core/            Pure C# rules: BeamSolver, LevelData, JSON, BFS solver
    Runtime/         Board view, isometric projection, UI, audio, saving
  Tests/EditMode/    NUnit tests (also run under dotnet)
Packages/            Unity package manifest
ProjectSettings/     Unity version
Tools/
  ArtGen/            Python/Pillow art generator
  Tests/             Standalone NUnit project linking the same sources
  LevelCheck/        Level authoring + solvability CLI
  build_android.ps1
  run_unity_tests.ps1
  run_tests.ps1
```

## Level format

`Assets/Resources/Levels/level_01.json`:

```json
{
  "name": "First Light",
  "width": 5,
  "height": 5,
  "parMoves": 1,
  "tiles": [
    { "x": 0, "y": 2, "type": "Emitter", "dir": "Right", "color": "R" },
    { "x": 2, "y": 2, "type": "Mirror", "orientation": 0 },
    { "x": 2, "y": 0, "type": "Bud", "color": "R" }
  ]
}
```

Coordinates start at the bottom-left. `dir` is `Up`, `Right`, `Down` or `Left`;
colours are `R G B Y C M W`. Check a new level with:

```powershell
dotnet run --project Tools/LevelCheck/LevelCheck.csproj
```

It prints the board, the optimal solution and whether par matches.

## Performance

The game is designed for a stable 60 FPS on mid-range Android hardware:

- a level is at most ~64 floor sprites plus a handful of pieces and beam segments;
- all sprites share two materials, and beam glow is a single additive draw each;
- no real-time lights, no post-processing, no per-frame allocations in the board
  logic (beams are rebuilt only after a rotation);
- `Application.targetFrameRate = 60`, vSync off, portrait only.

On-device profiling was not possible in the build environment used to create this
project (no Android device/emulator attached), so the 60 FPS claim is based on the
design above rather than a captured profile. Use the Unity Profiler on a device to
verify before shipping.

## Known limitations

- Grid cells on the largest 8x8 levels are smaller than the recommended 48dp touch
  target (an isometric 8x8 board is 16 cells wide). All UI buttons are at least
  ~50dp. Only mirrors and prisms are tappable.
- The APK is signed with Unity's debug keystore; configure a release keystore before
  publishing.
- No undo, hints or level editor yet.
- UI text uses Unity's built-in font rather than a custom pixel font.
- The "bloom" is additive sprite glow plus particles, not a post-processing pass.
- No localization.

## Future

- Undo and a hint button powered by the BFS solver.
- More mechanics: one-way gates, colour-sensitive mirrors, moving emitters.
- A daily puzzle seeded from the date.
- Custom pixel font and a post-process bloom toggle.
- In-game level editor sharing the JSON format.
- Gamepad/desktop input and localization.

## Credits

Design, code, generated art and sound: built for this project. Unity and the
Universal Render Pipeline are © Unity Technologies.
