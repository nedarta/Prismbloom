using System.Collections;
using Prismbloom.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Prismbloom
{
    /// <summary>Application flow: menu, level select, play, pause, win and saving.</summary>
    public sealed class GameApp : MonoBehaviour
    {
        private const int LevelCount = 10;

        private ArtLibrary _art;
        private SynthAudio _audio;
        private GameUi _ui;
        private IBoardView _board;
        private GameObject _boardObject;
        private Camera _camera;

        private readonly LevelData[] _levels = new LevelData[LevelCount];
        private int _levelIndex;
        private int _moves;
        private bool _won;
        private bool _paused;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            _art = ArtLibrary.Load();
            _audio = gameObject.AddComponent<SynthAudio>();
            _audio.Init();
            SetupCamera();

            _ui = gameObject.AddComponent<GameUi>();
            _ui.Build(_art);
            HookUi();
            LoadLevels();

            _ui.SetSound(_audio.Muted);
            _ui.ShowMainMenu();
        }

        private void SetupCamera()
        {
            _camera = Camera.main;
            if (_camera == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                _camera = go.AddComponent<Camera>();
            }

            _camera.orthographic = true;
            _camera.transform.rotation = Quaternion.Euler(32f, 45f, 0f);
            _camera.transform.position = new Vector3(0f, 0.25f, 0f) - _camera.transform.forward * 24f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Palette.Hex("#2A1B3D");
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 100f;
            _camera.allowHDR = false;
            _camera.allowMSAA = false;

            try
            {
                var data = _camera.GetUniversalAdditionalCameraData();
                data.antialiasing = AntialiasingMode.None;
                data.renderPostProcessing = false;
                data.renderShadows = true;
            }
            catch
            {
                // Built-in pipeline fallback: nothing else is required.
            }

            if (Object.FindFirstObjectByType<AudioListener>() == null)
                _camera.gameObject.AddComponent<AudioListener>();

            SetupLighting();

            var skyMaterial = new Material(Resources.Load<Shader>("Shaders/GradientSky")) { name = "Gradient Sky" };
            skyMaterial.SetColor("_TopColor", Palette.Hex("#15102B"));
            skyMaterial.SetColor("_MidColor", Palette.Hex("#3E2859"));
            skyMaterial.SetColor("_BottomColor", Palette.Hex("#A9666E"));
            skyMaterial.SetFloat("_Stars", 0.55f);
            var sky = new GameObject("Sky").AddComponent<SkyView>();
            sky.Init(skyMaterial);
        }

        /// <summary>
        /// Directional "lighting" is computed by Prismbloom/SoftLit from these globals;
        /// no real-time Light objects or shadow maps are used on mobile.
        /// </summary>
        public static void SetupLighting()
        {
            var keyDir = new Vector3(0.42f, -0.82f, 0.48f).normalized; // direction the light travels
            Shader.SetGlobalVector("_PBKeyDir", keyDir);
            // Deliberately mid-tones: full-strength values blew the pastel board out to white.
            Shader.SetGlobalVector("_PBKeyColor", new Color(1f, 0.92f, 0.82f) * 0.78f);
            Shader.SetGlobalVector("_PBAmbientSky", new Color(0.72f, 0.66f, 0.86f) * 0.6f);
            Shader.SetGlobalVector("_PBAmbientGround", new Color(0.28f, 0.19f, 0.36f) * 0.6f);
            Shader.SetGlobalVector("_PBRimColor", new Color(1f, 0.85f, 0.95f, 0.28f));
        }

        private void HookUi()
        {
            _ui.PlayPressed += () =>
            {
                _audio.PlayClick();
                _ui.ShowLevelSelect(SaveData.Stars, SaveData.IsUnlocked);
            };
            _ui.BackPressed += () =>
            {
                _audio.PlayClick();
                _ui.ShowMainMenu();
            };
            _ui.LevelSelected += levelId =>
            {
                _audio.PlayClick();
                PlayLevel(levelId);
            };
            _ui.ResumePressed += TogglePause;
            _ui.RestartPressed += () =>
            {
                _audio.PlayClick();
                SetPaused(false);
                StartLevel();
            };
            _ui.MenuPressed += () =>
            {
                _audio.PlayClick();
                SetPaused(false);
                _ui.HideWin();
                DestroyBoard();
                _ui.ShowLevelSelect(SaveData.Stars, SaveData.IsUnlocked);
            };
            _ui.ReplayPressed += () =>
            {
                _audio.PlayClick();
                _ui.HideWin();
                StartLevel();
            };
            _ui.NextPressed += () =>
            {
                _audio.PlayClick();
                _ui.HideWin();
                if (_levelIndex < LevelCount - 1) PlayLevel(_levelIndex + 2);
                else _ui.ShowLevelSelect(SaveData.Stars, SaveData.IsUnlocked);
            };
            _ui.SoundPressed += () =>
            {
                _audio.ToggleMute();
                _ui.SetSound(_audio.Muted);
                _audio.PlayClick();
            };
        }

        private void LoadLevels()
        {
            var loaded = LevelCatalog.LoadAll();
            for (var i = 0; i < loaded.Count && i < LevelCount; i++) _levels[i] = loaded[i];
            for (var i = 0; i < LevelCount; i++)
                if (_levels[i] == null) Debug.LogError("Missing level " + (i + 1) + " in Resources/Levels");
        }

        private void PlayLevel(int levelId)
        {
            if (levelId < 1 || levelId > LevelCount || _levels[levelId - 1] == null) return;
            _levelIndex = levelId - 1;
            SetPaused(false);
            _ui.HideWin();
            StartLevel();
        }

        private void StartLevel()
        {
            DestroyBoard();
            _won = false;
            _moves = 0;
            var level = _levels[_levelIndex];
            if (level == null) return;

            _boardObject = new GameObject("Board");
            var view = _boardObject.AddComponent<BoardView3D>();
            _board = view;
            _board.TileTapped += OnTileTapped;
            _board.Solved += OnSolved;
            _board.Build(level.Clone(), _art, _camera);

            _ui.ShowHud(level.Name, _moves, level.ParMoves);
        }

        private void OnTileTapped(GridPos pos)
        {
            if (_won || _paused) return;
            _moves++;
            _audio.PlayRotate();
            _ui.SetMoves(_moves, _levels[_levelIndex].ParMoves);
        }

        private void OnSolved()
        {
            if (_won) return;
            _won = true;
            _audio.PlayWin();

            var level = _levels[_levelIndex];
            var stars = _moves <= level.ParMoves ? 3 : _moves <= level.ParMoves + 2 ? 2 : 1;
            SaveData.SetStars(level.Id, stars);

            if (_board != null)
            {
                _board.InputEnabled = false;
                _board.Celebrate();
            }

            StartCoroutine(WinRoutine(stars));
        }

        private IEnumerator WinRoutine(int stars)
        {
            yield return new WaitForSeconds(0.9f);
            if (_levels[_levelIndex] == null) yield break;
            _ui.ShowWin(stars, _moves, _levels[_levelIndex].ParMoves, _levelIndex < LevelCount - 1);
        }

        private void TogglePause()
        {
            if (_won) return;
            SetPaused(!_paused);
        }

        private void SetPaused(bool paused)
        {
            _paused = paused;
            _ui.ShowPause(paused);
            if (_board != null) _board.InputEnabled = !paused;
        }

        private void DestroyBoard()
        {
            if (_boardObject == null) return;
            Destroy(_boardObject);
            _boardObject = null;
            _board = null;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && !_won && _board != null) SetPaused(true);
        }
    }
}
