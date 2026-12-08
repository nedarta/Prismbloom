using System;
using System.Collections.Generic;
using Prismbloom.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Prismbloom
{
    /// <summary>
    /// 3D presentation of a level. Uses the same LevelData and BeamSolver as the 2D
    /// view and exposes the same IBoardView surface, so gameplay and save data are
    /// untouched. The board is a square grid in world space viewed isometrically.
    /// </summary>
    public sealed class BoardView3D : MonoBehaviour, IBoardView
    {
        public event Action<GridPos> TileTapped;
        public event Action Solved;

        public bool InputEnabled { get; set; } = true;
        public bool IsSolved => _result != null && _result.AllBudsLit;

        private LevelData _level;
        private ArtLibrary _art;
        private Camera _camera;
        private MaterialLibrary3D _materials;
        private Transform _beamsRoot;
        private Transform _fxRoot;

        private readonly Dictionary<GridPos, PieceView> _pieces = new Dictionary<GridPos, PieceView>();
        private readonly List<GameObject> _beamObjects = new List<GameObject>();

        private SolverResult _result;
        private bool _solvedRaised;
        private float _time;
        private bool _pointerTracking;
        private Vector2 _pointerDown;
        private int _lastScreenWidth;
        private int _lastScreenHeight;

        private sealed class PieceView
        {
            public Tile Tile;
            public Transform Glyph;
            public float GlyphYaw;
            public float GlyphTargetYaw;
            public Transform Crystal;
            public Transform PetalRing;
            public float BloomTime = -1f;
            public bool BloomTriggered;
        }

        // ------------------------------------------------------------ IBoardView

        public void Build(LevelData level, ArtLibrary art, Camera camera)
        {
            _level = level;
            _art = art;
            _camera = camera;
            _materials = new MaterialLibrary3D(art);

            _beamsRoot = new GameObject("Beams").transform;
            _beamsRoot.SetParent(transform, false);
            _fxRoot = new GameObject("Fx").transform;
            _fxRoot.SetParent(transform, false);

            BuildFloor();
            BuildPieces();
            FitCamera();
            Recompute();

            var ambient = Fx.CreateAmbient(_fxRoot, _art.ParticleMaterial, new Vector3(0f, 0.8f, 0f),
                new Vector3(_level.Width + 3f, 2.5f, _level.Height + 3f));
            ambient.transform.localPosition = new Vector3(0f, 0.8f, 0f);

            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
        }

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

        public void Celebrate()
        {
            if (_result == null) return;
            foreach (var bud in _result.Buds)
            {
                if (!bud.Lit) continue;
                Fx.Celebrate(_fxRoot, _art.ParticleMaterial, CellToWorld(bud.Pos) + Vector3.up * 0.4f,
                    Palette.Beam(bud.Required));
            }
        }

        // ------------------------------------------------------------ geometry

        private Vector3 CellToWorld(GridPos p)
        {
            return new Vector3(p.X - (_level.Width - 1) * 0.5f, 0f, p.Y - (_level.Height - 1) * 0.5f);
        }

        private void BuildFloor()
        {
            var mesh = VisualAssets3D.Floor;
            for (var y = 0; y < _level.Height; y++)
            {
                for (var x = 0; x < _level.Width; x++)
                {
                    var pos = new GridPos(x, y);
                    var go = new GameObject("Floor " + pos);
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = CellToWorld(pos) + new Vector3(0f, -0.08f, 0f);
                    var mf = go.AddComponent<MeshFilter>();
                    mf.sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = _materials.Floor((x + y) & 1);
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                }
            }
        }

        private void BuildPieces()
        {
            foreach (var tile in _level.Tiles)
            {
                var root = new GameObject(tile.Type + " " + tile.Pos).transform;
                root.SetParent(transform, false);
                root.localPosition = CellToWorld(tile.Pos);

                var view = new PieceView { Tile = tile };
                switch (tile.Type)
                {
                    case TileType.Mirror: BuildMirror(root, view); break;
                    case TileType.Prism: BuildPrism(root, view); break;
                    case TileType.Emitter: BuildEmitter(root, view); break;
                    case TileType.Bud: BuildBud(root, view); break;
                    case TileType.Filter: BuildFilter(root, view); break;
                    case TileType.Block: BuildBlock(root, view); break;
                    default: continue;
                }
                // Soft contact shadow under every piece (no real-time shadow maps).
                AddMesh(root, "Blob Shadow", VisualAssets3D.Quad, _materials.Shadow(),
                    new Vector3(0f, 0.004f, 0f), new Vector3(0.95f, 1f, 0.95f), false);

                _pieces[tile.Pos] = view;
            }
        }

        private void BuildMirror(Transform root, PieceView view)
        {
            AddMesh(root, "Base", VisualAssets3D.MirrorBase,
                _materials.Lit("MirrorBase", MaterialLibrary3D.MirrorBase, 0.3f), new Vector3(0f, 0.04f, 0f));
            var glyph = new GameObject("Glyph").transform;
            glyph.SetParent(root, false);
            glyph.localPosition = new Vector3(0f, 0.09f, 0f);
            AddMesh(glyph, "Bar", VisualAssets3D.MirrorBar, _materials.MirrorBar(), Vector3.zero);
            AddMesh(glyph, "Gem", VisualAssets3D.MirrorGem, _materials.Lit("MirrorGem", Palette.Pink, 0.7f, 0.2f, Palette.Pink * 0.6f),
                new Vector3(0f, 0.06f, 0f));
            view.Glyph = glyph;
            view.GlyphYaw = -view.Tile.Orientation * 90f;
            view.GlyphTargetYaw = view.GlyphYaw;
            glyph.localRotation = Quaternion.Euler(0f, view.GlyphYaw, 0f);
        }

        private void BuildPrism(Transform root, PieceView view)
        {
            AddMesh(root, "Base", VisualAssets3D.PrismBase,
                _materials.Lit("PrismBase", MaterialLibrary3D.MirrorBase, 0.3f), new Vector3(0f, 0.03f, 0f));
            var glyph = new GameObject("Glyph").transform;
            glyph.SetParent(root, false);
            glyph.localPosition = new Vector3(0f, 0.06f, 0f);
            AddMesh(glyph, "Glass", VisualAssets3D.Prism, _materials.Prism(), Vector3.zero);
            view.Glyph = glyph;
            view.GlyphYaw = -view.Tile.Orientation * 90f;
            view.GlyphTargetYaw = view.GlyphYaw;
            glyph.localRotation = Quaternion.Euler(0f, view.GlyphYaw, 0f);
        }

        private void BuildEmitter(Transform root, PieceView view)
        {
            AddMesh(root, "Base", VisualAssets3D.EmitterBase,
                _materials.Lit("EmitterBase", MaterialLibrary3D.EmitterBase, 0.25f), new Vector3(0f, 0.06f, 0f));
            AddMesh(root, "Core", VisualAssets3D.EmitterCrystal, _materials.Emitter(view.Tile.Color),
                new Vector3(0f, 0.12f, 0f));
            var cone = AddMesh(root, "Direction", VisualAssets3D.Cone, _materials.Emitter(view.Tile.Color),
                DirectionVector(view.Tile.Orientation) * 0.32f + new Vector3(0f, 0.02f, 0f), Vector3.one, false);
            cone.transform.localRotation = ConeRotation(view.Tile.Orientation);
        }

        private void BuildBud(Transform root, PieceView view)
        {
            AddMesh(root, "Base", VisualAssets3D.BudBase,
                _materials.Lit("BudBase", MaterialLibrary3D.BudBase, 0.2f), new Vector3(0f, 0.035f, 0f));

            var crystal = new GameObject("Crystal").transform;
            crystal.SetParent(root, false);
            crystal.localPosition = new Vector3(0f, 0.07f, 0f);
            AddMesh(crystal, "Gem", VisualAssets3D.BudCrystal, _materials.Crystal(view.Tile.Color, false), Vector3.zero);

            var petal = AddMesh(root, "Petals", VisualAssets3D.PetalRing,
                _materials.Lit("Petal." + view.Tile.Color, Palette.Beam(view.Tile.Color), 0.4f), new Vector3(0f, 0.26f, 0f));

            var glow = AddMesh(root, "Glow", VisualAssets3D.Quad, _materials.GlowPool(view.Tile.Color),
                new Vector3(0f, 0.015f, 0f), new Vector3(1.4f, 1f, 1.4f), false);

            view.Crystal = crystal;
            view.PetalRing = petal.transform;
        }

        private void BuildFilter(Transform root, PieceView view)
        {
            AddMesh(root, "Base", VisualAssets3D.FilterBase,
                _materials.Lit("FilterBase", MaterialLibrary3D.FilterBase, 0.2f), new Vector3(0f, 0.03f, 0f));
            AddMesh(root, "Ring", VisualAssets3D.FilterRing, _materials.Filter(view.Tile.Color),
                new Vector3(0f, 0.22f, 0f));
        }

        private void BuildBlock(Transform root, PieceView view)
        {
            AddMesh(root, "Block", VisualAssets3D.Block,
                _materials.Lit("Stone", MaterialLibrary3D.Stone, 0.18f), Vector3.zero);
        }

        private MeshRenderer AddMesh(Transform parent, string name, Mesh mesh, Material material, Vector3 localPos,
            Vector3? scale = null, bool castShadow = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale ?? Vector3.one;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return mr;
        }

        private static Vector3 DirectionVector(int orientation)
        {
            switch ((Direction)(orientation & 3))
            {
                case Direction.Up: return new Vector3(0f, 0f, 1f);
                case Direction.Right: return new Vector3(1f, 0f, 0f);
                case Direction.Down: return new Vector3(0f, 0f, -1f);
                default: return new Vector3(-1f, 0f, 0f);
            }
        }

        private static Quaternion ConeRotation(int orientation)
        {
            switch ((Direction)(orientation & 3))
            {
                case Direction.Up: return Quaternion.Euler(90f, 0f, 0f);
                case Direction.Right: return Quaternion.Euler(0f, 0f, -90f);
                case Direction.Down: return Quaternion.Euler(-90f, 0f, 0f);
                default: return Quaternion.Euler(0f, 0f, 90f);
            }
        }

        // ------------------------------------------------------------ camera

        public void FitCamera()
        {
            if (_camera == null || _level == null) return;
            _camera.orthographic = true;
            _camera.transform.rotation = Quaternion.Euler(32f, 45f, 0f);
            var center = new Vector3(0f, 0.25f, 0f);
            _camera.transform.position = center - _camera.transform.forward * 24f;

            var hx = _level.Width * 0.5f + 0.25f;
            var hz = _level.Height * 0.5f + 0.25f;
            float maxX = 0f, maxY = 0f;
            for (var xi = -1; xi <= 1; xi += 2)
            for (var zi = -1; zi <= 1; zi += 2)
            for (var yi = 0; yi <= 1; yi++)
            {
                var local = _camera.transform.InverseTransformPoint(new Vector3(xi * hx, yi * 1.1f, zi * hz));
                maxX = Mathf.Max(maxX, Mathf.Abs(local.x));
                maxY = Mathf.Max(maxY, Mathf.Abs(local.y));
            }
            var aspect = Mathf.Max(0.3f, _camera.aspect);
            _camera.orthographicSize = Mathf.Max(maxY, maxX / aspect) * 0.96f;
        }

        // ------------------------------------------------------------ beams and buds

        private void RebuildBeams()
        {
            foreach (var go in _beamObjects)
            {
                if (Application.isPlaying) Destroy(go);
                else DestroyImmediate(go);
            }
            _beamObjects.Clear();

            foreach (var segment in _result.Segments)
            {
                var from = CellToWorld(segment.From);
                var to = CellToWorld(segment.To);
                var delta = to - from;
                var length = delta.magnitude;
                if (length < 0.01f) continue;
                var rotation = Quaternion.LookRotation(delta / length, Vector3.up);
                AddBeamQuad(from, to, rotation, length, segment.Color, true);
                AddBeamQuad(from, to, rotation, length, segment.Color, false);
            }
        }

        private void AddBeamQuad(Vector3 from, Vector3 to, Quaternion rotation, float length, BeamColor color, bool glow)
        {
            var go = new GameObject(glow ? "Beam Glow" : "Beam Core");
            go.transform.SetParent(_beamsRoot, false);
            go.transform.localPosition = (from + to) * 0.5f + new Vector3(0f, glow ? 0.035f : 0.045f, 0f);
            go.transform.localRotation = rotation;
            go.transform.localScale = new Vector3(glow ? 0.34f : 0.10f, 1f, length);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = VisualAssets3D.Quad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _materials.BeamMaterial(color, glow);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _beamObjects.Add(go);
        }

        private void UpdateBuds()
        {
            foreach (var pair in _pieces)
            {
                var view = pair.Value;
                if (view.Tile.Type != TileType.Bud) continue;
                var status = _result.BudAt(pair.Key);
                if (!status.HasValue) continue;
                var s = status.Value;
                if (view.Crystal != null)
                {
                    var mat = _materials.Crystal(s.Required, s.Lit);
                    foreach (var r in view.Crystal.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = mat;
                }
                var shown = s.Received != BeamColor.None ? s.Received : s.Required;
                if (view.PetalRing != null)
                {
                    var c = Palette.Beam(shown);
                    view.PetalRing.GetComponent<MeshRenderer>().sharedMaterial = _materials.Lit(
                        "Petal." + shown + (s.Lit ? ".lit" : ".dim"), c, 0.4f, 0f, s.Lit ? c * 0.8f : c * 0.15f);
                }
                if (s.Lit && !view.BloomTriggered)
                {
                    view.BloomTriggered = true;
                    view.BloomTime = 0f;
                }
            }
        }

        // ------------------------------------------------------------ frame

        private void Update()
        {
            _time += Time.deltaTime;

            foreach (var view in _pieces.Values)
            {
                if (view.Glyph != null && !Mathf.Approximately(view.GlyphYaw, view.GlyphTargetYaw))
                {
                    view.GlyphYaw = Mathf.MoveTowards(view.GlyphYaw, view.GlyphTargetYaw, 540f * Time.deltaTime);
                    view.Glyph.localRotation = Quaternion.Euler(0f, view.GlyphYaw, 0f);
                }

                if (view.BloomTime >= 0f && view.BloomTime < 1.2f)
                {
                    view.BloomTime += Time.deltaTime;
                    var t = Mathf.Clamp01(view.BloomTime / 0.6f);
                    var pop = Mathf.Sin(t * Mathf.PI);
                    if (view.Crystal != null) view.Crystal.localScale = Vector3.one * (1f + 0.35f * pop);
                    if (view.PetalRing != null) view.PetalRing.localScale = Vector3.one * (1f + 0.9f * pop);
                }
                else if (view.BloomTime >= 1.2f)
                {
                    view.BloomTime = -1f;
                    if (view.Crystal != null) view.Crystal.localScale = Vector3.one;
                    if (view.PetalRing != null) view.PetalRing.localScale = Vector3.one;
                }
            }

            if (Screen.width != _lastScreenWidth || Screen.height != _lastScreenHeight)
            {
                _lastScreenWidth = Screen.width;
                _lastScreenHeight = Screen.height;
                FitCamera();
            }

            if (InputEnabled) HandlePointer();
        }

        private void HandlePointer()
        {
            Vector2 position;
            bool pressed, released;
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
            var ray = _camera.ScreenPointToRay(screenPosition);
            var plane = new Plane(Vector3.up, Vector3.zero);
            float distance;
            if (!plane.Raycast(ray, out distance)) return;
            var world = ray.GetPoint(distance);
            var cell = new GridPos(
                Mathf.RoundToInt(world.x + (_level.Width - 1) * 0.5f),
                Mathf.RoundToInt(world.z + (_level.Height - 1) * 0.5f));
            if (!_level.InBounds(cell)) return;
            var tile = _level.TileAt(cell);
            if (tile == null || !tile.IsRotatable) return;

            _level.RotateTile(cell);
            PieceView view;
            if (_pieces.TryGetValue(cell, out view)) view.GlyphTargetYaw -= 90f;
            Recompute();
            TileTapped?.Invoke(cell);
        }

        private void OnDestroy()
        {
            if (_materials != null) _materials.Dispose();
        }
    }
}
