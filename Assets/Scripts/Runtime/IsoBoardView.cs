using System;
using System.Collections.Generic;
using Prismbloom.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Prismbloom
{
    /// <summary>
    /// Draws one level as isometric sprites, animates piece rotations and beams,
    /// and turns taps into rotations. Game rules stay in Prismbloom.Core.
    /// </summary>
    public sealed class IsoBoardView : MonoBehaviour, IBoardView
    {
        public event Action<GridPos> TileTapped;
        public event Action Solved;

        public bool InputEnabled { get; set; } = true;

        private LevelData _level;
        private ArtLibrary _art;
        private Camera _camera;
        private Transform _tilesRoot;
        private Transform _beamsRoot;
        private Transform _fxRoot;

        private readonly Dictionary<GridPos, TileView> _views = new Dictionary<GridPos, TileView>();
        private readonly List<BeamPiece> _beams = new List<BeamPiece>();
        private readonly List<GameObject> _beamObjects = new List<GameObject>();

        private SolverResult _result;
        private float _time;
        private bool _solvedRaised;
        private bool _pointerTracking;
        private Vector2 _pointerDown;
        private int _lastScreenWidth;
        private int _lastScreenHeight;

        private sealed class TileView
        {
            public Tile Tile;
            public SpriteRenderer Base;
            public SpriteRenderer Glyph;
            public SpriteRenderer Accent;
            public SpriteRenderer Glow;
            public float GlyphAngle;
            public float GlyphTarget;
        }

        private sealed class BeamPiece
        {
            public SpriteRenderer Glow;
            public SpriteRenderer Core;
            public Color Color;
            public float Phase;
        }

        public void Build(LevelData level, ArtLibrary art, Camera camera)
        {
            _level = level;
            _art = art;
            _camera = camera;

            var tiles = new GameObject("Tiles");
            tiles.transform.SetParent(transform, false);
            _tilesRoot = tiles.transform;

            var beams = new GameObject("Beams");
            beams.transform.SetParent(transform, false);
            _beamsRoot = beams.transform;

            var fx = new GameObject("Fx");
            fx.transform.SetParent(transform, false);
            _fxRoot = fx.transform;

            Layout();
            BuildFloor();
            BuildTiles();
            Recompute();

            var ambient = Fx.CreateAmbient(_fxRoot, _art.ParticleMaterial, Vector3.zero,
                new Vector3(IsoUtil.BoardWidth(level) + 4f, IsoUtil.BoardHeight(level) + 2f, 0.2f));
            ambient.transform.localPosition = new Vector3(0, 1f, 0);

            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
        }

        private void Layout()
        {
            var pp = _camera.GetComponent<PixelPerfectCamera2D>();
            if (pp == null) pp = _camera.gameObject.AddComponent<PixelPerfectCamera2D>();
            var maxScale = Mathf.FloorToInt((Screen.width * 0.92f) / (IsoUtil.BoardWidth(_level) * ArtLibrary.PixelsPerUnit));
            pp.SetArtScale(Mathf.Clamp(maxScale, 1, 8));

            var center = IsoUtil.BoardCenter(_level);
            transform.position = IsoUtil.Snap(new Vector3(-center.x, -center.y + 1.2f, 0f));
        }

        private void BuildFloor()
        {
            for (var y = 0; y < _level.Height; y++)
            {
                for (var x = 0; x < _level.Width; x++)
                {
                    var pos = new GridPos(x, y);
                    var sr = _art.NewSprite(_tilesRoot, "Floor " + pos, "tile_floor", Depth(pos), Color.white);
                    sr.transform.localPosition = IsoUtil.ToWorld(pos);
                }
            }
        }

        private void BuildTiles()
        {
            foreach (var tile in _level.Tiles)
            {
                var view = new TileView { Tile = tile };
                var depth = Depth(tile.Pos);
                var local = IsoUtil.ToWorld(tile.Pos);

                switch (tile.Type)
                {
                    case TileType.Mirror:
                        view.Base = _art.NewSprite(_tilesRoot, "Mirror Base", "tile_mirror_base", depth + 1, Color.white);
                        view.Glyph = _art.NewSprite(_tilesRoot, "Mirror Glyph", "mirror_glyph", depth + 3, Color.white);
                        break;
                    case TileType.Prism:
                        view.Base = _art.NewSprite(_tilesRoot, "Prism Base", "tile_prism_base", depth + 1, Color.white);
                        view.Glyph = _art.NewSprite(_tilesRoot, "Prism Glyph", "prism_glyph", depth + 3, Color.white);
                        break;
                    case TileType.Emitter:
                        view.Base = _art.NewSprite(_tilesRoot, "Emitter Base", "emitter_base", depth + 1, Color.white);
                        view.Accent = _art.NewSprite(_tilesRoot, "Emitter Core", "emitter_core", depth + 3, Palette.Beam(tile.Color));
                        var arrow = _art.NewSprite(_tilesRoot, "Emitter Arrow", "emitter_arrow_" + ArrowSuffix(tile.Orientation), depth + 4, Palette.Beam(tile.Color));
                        arrow.transform.localPosition = local;
                        view.Accent.transform.localPosition = local;
                        break;
                    case TileType.Bud:
                        view.Base = _art.NewSprite(_tilesRoot, "Bud Base", "bud_base", depth + 1, Color.white);
                        view.Accent = _art.NewSprite(_tilesRoot, "Bud Crystal", "bud_crystal", depth + 3, Palette.Dim(Palette.Beam(tile.Color), 0.8f));
                        view.Glow = _art.NewSprite(_tilesRoot, "Bud Glow", "glow_soft", depth + 2, Palette.Alpha(Palette.Beam(tile.Color), 0.35f));
                        view.Glow.transform.localScale = new Vector3(2.6f, 2.6f, 1f);
                        view.Glow.transform.localPosition = local + new Vector3(0f, 0.15f, 0f);
                        view.Accent.transform.localPosition = local;
                        break;
                    case TileType.Filter:
                        view.Base = _art.NewSprite(_tilesRoot, "Filter Base", "filter_base", depth + 1, Color.white);
                        view.Accent = _art.NewSprite(_tilesRoot, "Filter Ring", "filter_ring", depth + 3, Palette.Beam(tile.Color));
                        view.Accent.transform.localPosition = local;
                        break;
                    case TileType.Block:
                        view.Base = _art.NewSprite(_tilesRoot, "Block", "tile_block", depth + 2, Color.white);
                        break;
                    default:
                        continue;
                }

                if (view.Base != null) view.Base.transform.localPosition = local;
                if (view.Glyph != null)
                {
                    view.Glyph.transform.localPosition = local;
                    view.GlyphAngle = tile.Orientation * 90f;
                    view.GlyphTarget = view.GlyphAngle;
                    view.Glyph.transform.localRotation = Quaternion.Euler(0f, 0f, -view.GlyphAngle);
                }

                _views[tile.Pos] = view;
            }
        }

        private static string ArrowSuffix(int orientation)
        {
            switch ((Direction)(orientation & 3))
            {
                case Direction.Up: return "u";
                case Direction.Right: return "r";
                case Direction.Down: return "d";
                default: return "l";
            }
        }

        private static int Depth(GridPos p) => (p.X + p.Y) * 20;

        public bool IsSolved => _result != null && _result.AllBudsLit;

        public void Recompute()
        {
            if (_level == null) return;
            _result = BeamSolver.Solve(_level);
            RebuildBeams();
            UpdateBuds();

            if (_result.AllBudsLit && !_solvedRaised)
            {
                _solvedRaised = true;
                Solved?.Invoke();
            }
            else if (!_result.AllBudsLit)
            {
                _solvedRaised = false;
            }
        }

        private void RebuildBeams()
        {
            foreach (var go in _beamObjects)
            {
                if (Application.isPlaying) Destroy(go);
                else DestroyImmediate(go);
            }
            _beamObjects.Clear();
            _beams.Clear();

            var coreSprite = _art.Get("beam_core");
            var glowSprite = _art.Get("beam_glow");
            var coreWidth = coreSprite.bounds.size.x;
            var glowWidth = glowSprite.bounds.size.x;

            var index = 0;
            foreach (var segment in _result.Segments)
            {
                var from = IsoUtil.ToWorld(segment.From);
                var to = IsoUtil.ToWorld(segment.To);
                var delta = to - from;
                var length = delta.magnitude;
                if (length < 0.001f) continue;

                var go = new GameObject("Beam " + index);
                go.transform.SetParent(_beamsRoot, false);
                go.transform.localPosition = (from + to) * 0.5f;
                go.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);

                var color = Palette.Beam(segment.Color);

                var glowGo = new GameObject("Glow");
                glowGo.transform.SetParent(go.transform, false);
                var glow = glowGo.AddComponent<SpriteRenderer>();
                glow.sprite = glowSprite;
                glow.sharedMaterial = _art.AdditiveMaterial;
                glow.color = Palette.Alpha(color, 0.5f);
                glow.sortingOrder = BeamDepth(segment) + 1;
                glow.transform.localScale = new Vector3(length / glowWidth, 0.55f, 1f);

                var coreGo = new GameObject("Core");
                coreGo.transform.SetParent(go.transform, false);
                var core = coreGo.AddComponent<SpriteRenderer>();
                core.sprite = coreSprite;
                core.sharedMaterial = _art.AdditiveMaterial;
                core.color = Palette.Alpha(color, 0.95f);
                core.sortingOrder = BeamDepth(segment) + 2;
                core.transform.localScale = new Vector3(length / coreWidth, 0.4f, 1f);

                _beamObjects.Add(go);
                _beams.Add(new BeamPiece { Glow = glow, Core = core, Color = color, Phase = index * 0.7f });
                index++;
            }
        }

        private static int BeamDepth(BeamSegment segment)
        {
            return ((segment.From.X + segment.From.Y + segment.To.X + segment.To.Y) / 2) * 20 + 6;
        }

        private void UpdateBuds()
        {
            foreach (var pair in _views)
            {
                var view = pair.Value;
                if (view.Tile.Type != TileType.Bud) continue;
                var status = _result.BudAt(pair.Key);
                if (!status.HasValue) continue;
                var s = status.Value;
                var color = Palette.Beam(s.Received != BeamColor.None ? s.Received : s.Required);
                if (view.Accent != null) view.Accent.color = s.Lit ? color : Palette.Dim(color, 0.55f);
                if (view.Glow != null) view.Glow.color = Palette.Alpha(color, s.Lit ? 0.85f : 0.28f);
            }
        }

        public void Celebrate()
        {
            if (_result == null) return;
            foreach (var bud in _result.Buds)
            {
                if (!bud.Lit) continue;
                Fx.Celebrate(_fxRoot, _art.ParticleMaterial, IsoUtil.ToWorld(bud.Pos) + new Vector3(0f, 0.3f, 0f),
                    Palette.Beam(bud.Required));
            }
        }

        private void Update()
        {
            _time += Time.deltaTime;

            foreach (var view in _views.Values)
            {
                if (view.Glyph == null) continue;
                if (!Mathf.Approximately(view.GlyphAngle, view.GlyphTarget))
                {
                    view.GlyphAngle = Mathf.MoveTowards(view.GlyphAngle, view.GlyphTarget, 720f * Time.deltaTime);
                    view.Glyph.transform.localRotation = Quaternion.Euler(0f, 0f, -view.GlyphAngle);
                }
            }

            foreach (var beam in _beams)
            {
                var pulse = 0.5f + 0.5f * Mathf.Sin(_time * 3.2f + beam.Phase);
                if (beam.Glow != null) beam.Glow.color = Palette.Alpha(beam.Color, 0.35f + 0.2f * pulse);
                if (beam.Core != null) beam.Core.color = Palette.Alpha(beam.Color, 0.8f + 0.2f * pulse);
            }

            if (Screen.width != _lastScreenWidth || Screen.height != _lastScreenHeight)
            {
                _lastScreenWidth = Screen.width;
                _lastScreenHeight = Screen.height;
                if (_level != null) Layout();
            }

            if (InputEnabled) HandlePointer();
        }

        private void HandlePointer()
        {
            Vector2 position;
            bool pressed;
            bool released;
            if (!ReadPointer(out position, out pressed, out released)) return;

            if (pressed)
            {
                _pointerDown = position;
                _pointerTracking = true;
            }
            else if (released && _pointerTracking)
            {
                _pointerTracking = false;
                var threshold = 40f * Screen.width / 1080f;
                if ((position - _pointerDown).sqrMagnitude > threshold * threshold) return;
                if (OverUi(position)) return;
                Tap(position);
            }
        }

        private static bool ReadPointer(out Vector2 position, out bool pressed, out bool released)
        {
            position = default;
            pressed = false;
            released = false;
            var touch = Touchscreen.current;
            if (touch != null && (touch.primaryTouch.press.isPressed || touch.primaryTouch.press.wasReleasedThisFrame))
            {
                position = touch.primaryTouch.position.ReadValue();
                pressed = touch.primaryTouch.press.wasPressedThisFrame;
                released = touch.primaryTouch.press.wasReleasedThisFrame;
                return true;
            }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                position = mouse.position.ReadValue();
                pressed = mouse.leftButton.wasPressedThisFrame;
                released = mouse.leftButton.wasReleasedThisFrame;
                return pressed || released;
            }
            return false;
        }

        private static bool OverUi(Vector2 screenPosition)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null) return false;
            var data = new PointerEventData(eventSystem) { position = screenPosition };
            var results = new List<RaycastResult>();
            eventSystem.RaycastAll(data, results);
            return results.Count > 0;
        }

        private void Tap(Vector2 screenPosition)
        {
            if (_camera == null || _level == null) return;
            var world = _camera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, -_camera.transform.position.z));
            var local = world - transform.position;
            var cell = IsoUtil.ToCell(local);
            if (!_level.InBounds(cell)) return;
            var tile = _level.TileAt(cell);
            if (tile == null || !tile.IsRotatable) return;

            _level.RotateTile(cell);
            TileView view;
            if (_views.TryGetValue(cell, out view) && view.Glyph != null) view.GlyphTarget += 90f;
            Recompute();
            TileTapped?.Invoke(cell);
        }
    }
}
