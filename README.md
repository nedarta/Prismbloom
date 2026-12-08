# Prismbloom

A minimal isometric light puzzle for Android, made with Unity 6 (URP) and the new
Input System. Rotate mirrors and prisms to bend coloured beams into crystal buds and
make every bud bloom.

The presentation is now a stylized 3D board - soft pastel low-poly pieces, one warm
key light with shadows, additive beam ribbons and a gradient sky - while the rules
remain the pure-C# solver from the original 2D game. The legacy pixel-art 2D view is
kept in the project for reference.

![Unity](https://img.shields.io/badge/Unity-6000.0.43f1-222?logo=unity)
![Platform](https://img.shields.io/badge/platform-Android-3ddc84?logo=android)
![Tests](https://img.shields.io/badge/tests-30%20EditMode%20%C2%B7%205%20PlayMode%20%C2%B7%2025%20dotnet-7dffb2)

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

Nothing is downloaded. All assets are generated from code:

```powershell
python Tools/ArtGen/generate_art.py   # legacy pixel-art tiles, sky, FX
python Tools/ArtGen/generate_ui3.py   # modern 9-slice UI kit, icons, stars
```

The 3D pieces are procedural meshes built at runtime by
`Assets/Scripts/Runtime/MeshFactory.cs` (bevelled slabs, cylinders, prisms,
crystals, tori, cones) with URP Lit materials from
`MaterialLibrary3D.cs`. Blender 4.4 is available on the build machine but is not
needed: primitives and procedural geometry are more reproducible for this shape
set. Textures import with point filtering, no compression and no mipmaps (see
`Assets/Editor/TextureImportSettings.cs`).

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
    Runtime/         3D board (BoardView3D, MeshFactory, MaterialLibrary3D),
                     legacy 2D view, UI, audio, saving
  Tests/EditMode/    NUnit tests (logic + UI/board smoke tests)
  Tests/PlayMode/    Runs the real game, captures screenshots and metrics
Packages/            Unity package manifest
ProjectSettings/     Unity settings (URP Forward renderer configured by ProjectSetup)
docs/                Visual audit, proposal, screenshots, performance metrics
Tools/
  ArtGen/            Python/Pillow art and UI generators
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

Designed for a stable 60 FPS on mid-range Android hardware. Measured in the Unity
Editor on the largest level (8x8, `docs/performance/editor-metrics.md`):

| Metric | Value |
| --- | --- |
| Frame time (median) | 16.67 ms (editor frame cap) |
| Triangles | 4,730 |
| Mesh renderers | 116 |
| Unique shared materials | 26 |
| Real-time lights / shadow maps | 0 (custom SoftLit shader + blob shadows) |
| MSAA / HDR / post-processing | Off |

No per-frame allocations in the board logic (beams are rebuilt only after a
rotation), `Application.targetFrameRate = 60`, vSync off, portrait only.

**On-device profiling was not possible in this environment** (no Android device or
emulator attached), so these are Editor metrics plus resolution-independent
geometry counts. The APK builds and targets ARM64; use the Unity Profiler on a
device to confirm GPU cost before shipping.

## Known limitations

- Grid cells on the largest 8x8 levels are smaller than the recommended 48dp touch
  target (an isometric 8x8 board is 16 cells wide). All UI buttons are at least
  ~50dp. Only mirrors and prisms are tappable.
- The 3D interface has been verified by automated tests and code review, but not
  visually on a physical Android device; UI screenshots in batch mode are limited
  by the editor's fixed 640x480 game view.
- The APK is signed with Unity's debug keystore; configure a release keystore before
  publishing.
- No undo, hints or level editor yet.
- The "bloom" is additive sprite glow plus particles, not a post-processing pass.
- No localization.

## Future

- Undo and a hint button powered by the BFS solver.
- More mechanics: one-way gates, colour-sensitive mirrors, moving emitters.
- A daily puzzle seeded from the date.
- Post-process bloom toggle and a custom typeface.
- In-game level editor sharing the JSON format.
- Gamepad/desktop input and localization.
- Remove the legacy 2D view once the 3D presentation is approved on device.

## Credits

Design, code, generated art and sound: built for this project. Unity and the
Universal Render Pipeline are © Unity Technologies.
