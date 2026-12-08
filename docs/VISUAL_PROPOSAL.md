# Prismbloom - Visual Modernization Proposal

Phase 2-6 plan following `docs/VISUAL_AUDIT.md`. Nothing here changes gameplay; the
first implementation step after approval is a single vertical slice.

## 1. Art direction

**Mood:** a quiet, magical garden of light. Minimal geometry, generous negative
space, soft materials, and colour that feels hand-mixed rather than lit by a game
engine.

**Shape language**
- Rounded low-poly masses: bevelled slabs, cylinders, triangular prisms, faceted
  crystals. No texture detail; silhouette and colour do the work.
- Every piece sits on a thin floating islet of tiles, with visible thickness and a
  soft shadow underneath - the board reads as an object, not a plane.

**Palette** (pastel, complementary, 4 families)
- Ground: warm ivory `#F4EBDD`, blush `#F2D7D5`, dusty mint `#CFE8DD`.
- Accents: coral `#F28B82`, mint `#8FD9C4`, periwinkle `#9DB4F2`, butter `#F5D98B`.
- Light accents reuse the existing beam palette (rose, mint, blue, gold, cyan,
  magenta, cream) so the established colour language survives.
- Background: deep plum-to-dusk gradient with a warm horizon band (posterized sky is
  replaced by a smooth but band-limited gradient; see section 4).

**Lighting**
- One warm key light with soft shadows, cool lavender ambient, no black shadows
  (shadow tint toward the ambient colour).
- Emissive crystals plus additive glow sprites; bloom only if the slice can afford it.
- Gradients are subtle: every material is flat or has a mild vertical ramp.

**Motion**
- Everything eases (smooth-step / cubic). Rotations overshoot slightly and settle.
- Buds breathe while unlit and bloom open with a scale + petal spread + particle pop.
- Beams flow along their length; screen transitions cross-fade and slide.

**UI language**
- Soft rounded cards, 1px inner highlight, translucent plum glass, cream type.
- One type scale, generous padding, large touch targets.
- Icons are simple line glyphs generated from the same palette.

## 2. Proposed visual architecture

```
Prismbloom.Core            (unchanged, pure C#)
        |
        v
IBoardView (new interface) <-- IsoBoardView (2D, kept for reference)
        ^
        |
BoardView3D  (Unity meshes, materials, lights, beams, input)
        ^
        |
GameApp -----> GameUi (uGUI, restyled) -----> SynthAudio / SaveData
```

- Introduce a small `IBoardView` interface matching today's public surface
  (`Build`, `Recompute`, `Celebrate`, `InputEnabled`, `IsSolved`, `TileTapped`,
  `Solved`). `IsoBoardView` already satisfies it; `GameApp` depends on the
  interface. This is a pure refactor of the view boundary, not a gameplay change.
- `BoardView3D` renders the same `LevelData` and calls the same `BeamSolver`.
  Gameplay rules, level files, save keys and UI events stay untouched.
- The old 2D view stays in the project behind the same interface until the slice is
  approved; removal (or a "classic" toggle) is a later decision.

### Camera and coordinates
- Orthographic 3D camera at the classic isometric orientation (pitch 35.264°, yaw
  45°) - or a slightly softer 30° for a friendlier look - fitted to the board bounds
  with HUD safe margins.
- The board is a **square grid in 3D** (`cell (x,y) -> world (x, 0, y)`); the diamond
  silhouette emerges from the camera angle. This is simpler and more robust than
  faking a diamond in 2D.
- Pointer input: ray from the camera through the touch point, intersect the floor
  plane, round to the nearest cell. Round-trip unit tests (`cell -> world -> cell`)
  guard this.
- Pieces sit on the floor with real height and cast real shadows; depth sorting is
  handled by the 3D renderer.

## 3. 3D asset pipeline (Blender evaluation)

Blender 4.4 is installed on the build machine.

| Approach | Pros | Cons |
| --- | --- | --- |
| Blender-authored FBX/GLB | Best for organic/hero shapes, artist-friendly | Binary assets, import/material duplication, extra pipeline, harder to review in git |
| Unity primitives + procedural meshes | Reproducible, source-controlled, shared materials, trivial to iterate | Code must define shapes |

**Recommendation:** procedural C# meshes plus Unity primitives for the whole piece
set (floor slabs, mirror, prism, emitter, filter, bud, block). They are simple
extrusions and solids, and keeping them in code preserves this project's biggest
strength: everything is generated and reviewable.

Blender stays in the plan as the **hero-asset path**: if the procedural bud crystal
is not beautiful enough, generate it with
`blender --background --python Tools/ArtGen3D/bud.py` and export a single FBX,
documented like the Pillow art generator. No Blender assets are introduced where
primitives suffice.

## 4. Unity rendering plan

- **Pipeline:** keep URP 17.0.4 and switch the renderer from `Renderer2D` to
  `UniversalRendererData` (Forward). Documented as a renderer swap, not a pipeline
  migration. The 2D UI keeps using sprite-unlit materials under the Forward
  renderer.
- **Lighting:** one directional key light (soft shadows, 1024 map, distance-limited)
  + gradient ambient. A shadow-free fallback (blob shadows) is kept behind a setting
  for low-end devices.
- **Materials:** ~10 shared URP Lit materials (pastel opaque, emissive crystal,
  stone) + one additive unlit material for beams/glow. No per-object material
  instances; SRP batching and GPU instancing stay usable.
- **Post:** a single global Volume with Neutral tonemapping, mild colour
  adjustments and vignette. Bloom off by default; evaluated in the slice at low
  intensity because emitters already have additive glow sprites.
- **Beams:** floor-plane additive ribbons with a gradient along the segment and a
  scrolling flow; depth-sorted in 3D, no volumetric cost.
- **Sky/background:** a large gradient quad or camera background with a subtle
  vertical ramp; replaces the pixel sky.
- **Shadows/overdraw:** keep transparent beam quads thin and few; no full-screen
  transparent layers besides the UI.
- **Pixel-perfect camera:** retired for gameplay; UI stays resolution-independent.
  Camera fitting keeps the board fully visible from 16:9 to 20:9 and on tablets.

Android implications: Forward renderer, no HDR, no MSAA or 2x, no SSAO, one shadow
light, shared materials, under ~100 draw calls and ~100k triangles. The APK keeps
IL2CPP/ARM64/minSdk 24.

## 5. UI modernization

- Keep uGUI (no new UI framework/dependency). Add TextMeshPro, which ships with
  uGUI 2.0, for crisp scaling type; import TMP essentials from ProjectSetup.
- New generated 9-slice kit: glass cards, pill buttons, pressed/disabled states,
  toggles, star icons, thin dividers. Anti-aliased at 2x and downscaled in the
  generator for smooth edges.
- Layout: safe-area aware root, 12-column-ish margins in reference pixels, one type
  scale (display / title / body / caption), minimum 48dp touch targets.
- Motion: 0.2-0.3s cross-fades and slides between screens, button press scale,
  star pop-in, win panel overshoot. Implemented with coroutines, no tween library.
- Navigation and events stay exactly as they are (`PlayPressed`, `LevelSelected`,
  ...), so GameApp is untouched.

## 6. Vertical slice

**Level 6 "Prism Path"** (6x6: emitter, prism, mirror, R bud, C bud) plus the HUD and
win panel. It exercises every core visual: emitter, prism split, mirror, two
different bud colours, beams, floor, and rotation.

Slice contents:
1. `BoardView3D` for level 6 with all piece types present in the game (filter and
   block included as prefabs even if this level does not use them).
2. New camera, lighting, materials, gradient background.
3. Restyled HUD and win panel; menu/level select follow after approval.
4. Animations: piece rotation, bud bloom, beam flow.
5. FX: bloom particles, ambient motes.
6. Measurements: Editor frame time, draw calls, triangles, APK size, and an APK
   build; device/emulator run if hardware is available (none is attached today).
7. Before/after captures for review.

Approval gate: the slice is reviewed before any other level or screen is converted.

## 7. Rollout after approval

1. Generalize the 3D view to all 10 levels; run EditMode + PlayMode + dotnet tests.
2. Convert the remaining screens (menu, level select, pause) and transitions.
3. Polish pass: audio cues, particle tuning, shadow/quality fallbacks.
4. Final APK, performance report and updated documentation.

## 8. Decisions for approval

1. **Direction:** 3D stylized presentation on URP Forward, procedural/primitive
   meshes, Blender reserved for hero assets - versus a Blender-first asset pipeline.
2. **UI:** keep uGUI + TextMeshPro and restyle - versus moving to UI Toolkit.
3. **Performance evidence:** with no Android device attached, measure in the Editor
   and ship the APK plus a device profiling checklist (an emulator attempt can be
   included) - versus blocking the slice until hardware is available.
