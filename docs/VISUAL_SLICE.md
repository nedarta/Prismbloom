# Visual Modernization - Vertical Slice Report

Status: **implemented, automated tests green, awaiting on-device review.**
Phase 1 audit and proposal: `VISUAL_AUDIT.md`, `VISUAL_PROPOSAL.md`.

## What changed

| Layer | Before | After |
| --- | --- | --- |
| Board | 2:1 diamond sprites, pixel art | 3D square grid, orthographic isometric camera, procedural low-poly meshes |
| Pieces | flat PNGs | bevelled slabs, crystals, prisms, tori, cones with pastel materials |
| Lighting | none (unlit sprites) | custom SoftLit shader: key direction, gradient ambient, rim, emission |
| Shadows | none | soft blob contact shadows |
| Beams | additive sprite quads | additive 3D floor ribbons (glow + core) with pulse |
| UI | legacy uGUI Text, pixel panels | uGUI + TextMeshPro, smooth 9-slice kit, safe area, fade transitions |
| Camera | pixel-perfect 2D | 3D isometric fit-to-board, still integer-crisp sprites for UI |

Gameplay, rules, levels, save keys and navigation are unchanged. The boundary is
`IBoardView`: `IsoBoardView` (legacy 2D) and `BoardView3D` both implement it, and
`GameApp` only knows the interface.

## Rendering decision

A Forward `UniversalRendererData` pipeline was built and tested first. URP's Lit
shader produced **589,824 variants** for Android after stripping - shader
compilation alone was measured at ~11 variants/second, i.e. hours - for a board of
**4,730 triangles**. The Forward experiment was discarded and the board now renders
through `Renderer2D` with two small custom shaders:

- `Prismbloom/SoftLit` - half-Lambert key light, sky/ground ambient gradient, rim,
  emission; one `Universal2D` pass.
- `Prismbloom/BlobShadow` - alpha-blended radial contact shadow.
- `Prismbloom/AdditiveSprite` - existing additive pass, now with both a Forward and
  a Universal2D pass.

This keeps URP, keeps the build fast and the APK small, and gives full art control.
The trade-off is no real-time shadow maps or URP light components, which are not
needed for this flat-shaded style.

## UI

- TextMeshPro (bundled with uGUI 2.0; essentials unpacked from the package into
  `Assets/TextMesh Pro`).
- New generated kit in `Tools/ArtGen/generate_ui3.py`: glass panels, cards, coral /
  mint / ghost buttons, stars, line icons.
- `SafeAreaFitter` handles notches and gesture bars; CanvasScaler matches width.
- Screens fade in with `CanvasGroup`; navigation and events are unchanged.
- All controls are >= 150 reference px tall (~50dp at 3x).

## Verification

| Suite | Result |
| --- | --- |
| `dotnet test` (pure logic) | 25/25 |
| Unity EditMode | 30/30 |
| Unity PlayMode | 5/5 |

PlayMode tests load the real game, click PLAY, open level 1 and assert the HUD and
board appear; they also verify the PLAY button is the topmost raycast target, that
bootstrap is idempotent, that every level builds, and they render a 1080x1920 capture
of the solved level 6 board (`docs/screenshots/3d-slice-level6.png`).

## Device review pass

An Android 35 x86_64 Pixel emulator (1080x2400) was booted and the game installed.
The first on-device screenshots found three issues that the RenderTexture capture had
hidden:

1. The sky gradient was upside down on device (RenderTexture reads are vertically
   flipped); fixed in `GradientSky.shader`.
2. The floor tiles were chamfered octagons, leaving dark diamond gaps between cells;
   replaced with true rectangular `Box` meshes.
3. The UI kit's "sheen" was drawn with `ImageDraw` on an RGBA canvas, which replaces
   pixels instead of blending - buttons rendered half white/half coral. Sheen removed.

Device captures after the fixes: `docs/screenshots/android-menu-final.png` (clean
solid PLAY pill, crisp TMP type, smooth starry dusk gradient) and
`docs/screenshots/android-gameplay.png` (ivory checkerboard, pastel pieces, visible
beam ribbons). The first capture was made on the pre-fix build to diagnose the sky
and button issues; the final captures show the corrected UI.

The emulator is **x86_64 with SwiftShader software graphics**, so it verifies layout,
colours, input wiring and rendering correctness - not real GPU performance. The
shipping APK remains ARM64-only; an optional `PRISMBLOOM_EMULATOR=x86` build was used
for verification and is not part of the release.

## Performance (Editor)

See `docs/performance/editor-metrics.md`. Level 10 (largest board):
4,730 triangles, 116 mesh renderers, 26 shared materials, ~16.7 ms median frame time
(editor frame cap), no real-time lights or shadow maps.

**Not measured on Android hardware**: no device or emulator is attached in this
environment. The APK builds (ARM64, IL2CPP, minSdk 24); the report includes the
device profiling checklist for review on a phone.

## Known gaps

- UI layout has automated coverage but the final visual polish needs a human look
  on a device; batch mode cannot capture the overlay UI at phone resolution.
- The legacy 2D view and its pixel-art assets are still in the project; removal is
  a follow-up after approval.
- Post-process bloom, custom typeface and additional hero geometry are deliberately
  out of the slice.

## Next steps after approval

1. Review the slice on a device (or emulator) and tune colours, camera angle and
   piece proportions.
2. Decide on post-process bloom / colour grading with measured GPU cost.
3. Remove the legacy 2D view and dead art, or keep it behind a "classic" toggle.
4. Add a custom pixel-friendly typeface and extend the UI kit if needed.
