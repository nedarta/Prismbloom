using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Prismbloom
{
    /// <summary>
    /// All screens are built in code with uGUI + TextMeshPro at a 1080x1920 reference.
    /// Navigation, events and touch targets are unchanged; the visual language is the
    /// smooth 3D-era kit (rounded glass panels, pastel accents, fade/slide transitions).
    /// </summary>
    public sealed class GameUi : MonoBehaviour
    {
        public event Action PlayPressed;
        public event Action BackPressed;
        public event Action ResumePressed;
        public event Action RestartPressed;
        public event Action MenuPressed;
        public event Action ReplayPressed;
        public event Action NextPressed;
        public event Action SoundPressed;
        public event Action<int> LevelSelected;

        private static readonly Color Cream = Palette.Hex("#FFF6E8");
        private static readonly Color Muted = Palette.Hex("#B9A6D0");
        private static readonly Color Coral = Palette.Hex("#F28B82");
        private static readonly Color Mint = Palette.Hex("#8FD9C4");
        private static readonly Color Gold = Palette.Hex("#F5D98B");
        private static readonly Color Pink = Palette.Hex("#FF79D0");
        private static readonly Color Plum = Palette.Hex("#2A1B3D");

        private ArtLibrary _art;
        private TMP_FontAsset _font;
        private Canvas _canvas;
        private RectTransform _root;
        private RectTransform _safeRoot;

        private GameObject _menuScreen;
        private GameObject _levelScreen;
        private GameObject _hudScreen;
        private GameObject _pauseScreen;
        private GameObject _winScreen;

        private TextMeshProUGUI _hudTitle;
        private TextMeshProUGUI _hudMoves;
        private TextMeshProUGUI _hudPar;
        private TextMeshProUGUI _winMoves;
        private Button _nextButton;
        private readonly Image[] _winStars = new Image[3];
        private readonly List<Image> _soundIcons = new List<Image>();

        private readonly List<Button> _levelButtons = new List<Button>();
        private readonly List<TextMeshProUGUI> _levelLabels = new List<TextMeshProUGUI>();
        private readonly List<Image[]> _levelStars = new List<Image[]>();

        public void Build(ArtLibrary art)
        {
            _art = art;
            _font = TMP_Settings.defaultFontAsset;
            if (_font == null)
                _font = TMP_FontAsset.CreateFontAsset(Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

            CreateCanvas();
            CreateEventSystem();
            BuildMenu();
            BuildLevelSelect();
            BuildHud();
            BuildPause();
            BuildWin();
        }

        // ------------------------------------------------------------ public API

        public void ShowMainMenu() => ShowScreen(_menuScreen);

        public void ShowLevelSelect(Func<int, int> starsOf, Func<int, bool> unlockedOf)
        {
            for (var i = 0; i < _levelButtons.Count; i++)
            {
                var id = i + 1;
                var unlocked = unlockedOf(id);
                var stars = starsOf(id);
                _levelButtons[i].interactable = unlocked;
                _levelLabels[i].text = unlocked ? id.ToString("00") : "LOCKED";
                _levelLabels[i].color = unlocked ? Cream : Palette.Alpha(Muted, 0.7f);
                var images = _levelStars[i];
                for (var s = 0; s < images.Length; s++)
                {
                    images[s].sprite = _art.Get(s < stars ? "ui3_star_full" : "ui3_star_empty");
                    images[s].color = unlocked ? Color.white : new Color(0.6f, 0.6f, 0.65f, 0.7f);
                }
                _levelButtons[i].image.color = unlocked ? Color.white : new Color(0.75f, 0.72f, 0.8f, 0.7f);
            }
            ShowScreen(_levelScreen);
        }

        public void ShowHud(string levelName, int moves, int par)
        {
            ShowScreen(_hudScreen);
            _pauseScreen.SetActive(false);
            _winScreen.SetActive(false);
            _hudTitle.text = levelName.ToUpperInvariant();
            SetMoves(moves, par);
        }

        public void SetMoves(int moves, int par)
        {
            _hudMoves.text = "MOVES " + moves;
            _hudPar.text = "PAR " + par;
        }

        public void ShowPause(bool show)
        {
            _pauseScreen.SetActive(show);
            if (show) FadeIn(_pauseScreen.GetComponent<CanvasGroup>());
        }

        public void ShowWin(int stars, int moves, int par, bool hasNext)
        {
            _winScreen.SetActive(true);
            _nextButton.gameObject.SetActive(hasNext);
            _winMoves.text = "MOVES " + moves + "   ·   PAR " + par;
            for (var i = 0; i < _winStars.Length; i++)
            {
                _winStars[i].sprite = _art.Get(i < stars ? "ui3_star_full" : "ui3_star_empty");
                _winStars[i].color = i < stars ? Color.white : new Color(0.6f, 0.55f, 0.65f, 0.6f);
            }
            FadeIn(_winScreen.GetComponent<CanvasGroup>());
        }

        public void HideWin() => _winScreen.SetActive(false);

        public void SetSound(bool muted)
        {
            foreach (var icon in _soundIcons)
                icon.sprite = _art.Get(muted ? "ui3_icon_sound_off" : "ui3_icon_sound_on");
        }

        // ------------------------------------------------------------ construction

        private void CreateCanvas()
        {
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            _canvas = go.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            _root = (RectTransform)go.transform;

            // Safe-area aware content root (notches, rounded corners, gesture bars).
            var safe = NewRect("Safe Area", _root);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            _safeRoot = safe;
        }

        private void CreateEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private void BuildMenu()
        {
            var screen = Screen("Main Menu", out _menuScreen);

            var glow = NewImage(screen, "ui3_glow", Palette.Alpha(Pink, 0.35f));
            Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(1200, 1200));

            var title = Label(screen, "PRISMBLOOM", 128, Cream, TextAlignmentOptions.Center);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -320), new Vector2(1040, 170));
            AddShadow(title, Palette.Alpha(Pink, 0.55f), new Vector2(4, -6));

            var subtitle = Label(screen, "A LIGHT-BENDING BLOOM", 36, Palette.Alpha(Mint, 0.95f));
            Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -470), new Vector2(900, 60));

            MakeButton(screen, "PLAY", "ui3_button", new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(620, 150),
                () => PlayPressed?.Invoke(), 52);

            var hint = Label(screen, "ROTATE MIRRORS AND PRISMS · LIGHT EVERY BUD", 26, Palette.Alpha(Muted, 0.9f));
            Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 130), new Vector2(1000, 50));

            SoundButton(screen, new Vector2(1f, 1f), new Vector2(-90, -90));
        }

        private void BuildLevelSelect()
        {
            var screen = Screen("Level Select", out _levelScreen);

            var header = Label(screen, "CHOOSE A BLOOM", 64, Cream);
            Place(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -190), new Vector2(900, 90));
            AddShadow(header, Palette.Alpha(Pink, 0.5f), new Vector2(3, -4));

            MakeIconButton(screen, "ui3_icon_back", new Vector2(0f, 1f), new Vector2(100, -110), new Vector2(130, 130),
                () => BackPressed?.Invoke());

            for (var i = 0; i < 10; i++)
            {
                var col = i % 2;
                var row = i / 2;
                var pos = new Vector2(col == 0 ? -245 : 245, -450 - row * 250);
                var card = Panel(screen, "Level " + (i + 1), "ui3_card", Color.white);
                Place(card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), pos, new Vector2(450, 215));
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = card.GetComponent<Image>();
                button.transition = Selectable.Transition.ColorTint;
                var id = i + 1;
                button.onClick.AddListener(() => LevelSelected?.Invoke(id));
                _levelButtons.Add(button);

                var label = Label(card, id.ToString("00"), 62, Cream);
                Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(300, 80));
                _levelLabels.Add(label);

                var stars = new Image[3];
                for (var s = 0; s < 3; s++)
                {
                    var star = NewImage(card, "ui3_star_empty", Color.white);
                    Place(star.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2((s - 1) * 56, 34), new Vector2(44, 44));
                    stars[s] = star;
                }
                _levelStars.Add(stars);
            }
        }

        private void BuildHud()
        {
            var screen = Screen("HUD", out _hudScreen);

            var top = Panel(screen, "Top Bar", "ui3_panel", Color.white);
            top.anchorMin = new Vector2(0f, 1f);
            top.anchorMax = new Vector2(1f, 1f);
            top.pivot = new Vector2(0.5f, 1f);
            top.anchoredPosition = new Vector2(0, -28);
            top.sizeDelta = new Vector2(-48, 180);

            _hudTitle = Label(top, "LEVEL", 40, Cream, TextAlignmentOptions.Left);
            Place(_hudTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(46, -30), new Vector2(560, 60));

            _hudMoves = Label(top, "MOVES 0", 42, Gold, TextAlignmentOptions.Left);
            Place(_hudMoves.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(46, 30), new Vector2(300, 60));

            _hudPar = Label(top, "PAR 0", 30, Muted, TextAlignmentOptions.Left);
            Place(_hudPar.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(320, 32), new Vector2(220, 56));

            MakeIconButton(top, "ui3_icon_reset", new Vector2(1f, 0.5f), new Vector2(-270, 0), new Vector2(116, 116),
                () => RestartPressed?.Invoke());
            MakeIconButton(top, "ui3_icon_pause", new Vector2(1f, 0.5f), new Vector2(-140, 0), new Vector2(116, 116),
                () => ResumePressed?.Invoke());

            var hintBar = Panel(screen, "Hint Bar", "ui3_panel_soft", Color.white);
            hintBar.anchorMin = new Vector2(0f, 0f);
            hintBar.anchorMax = new Vector2(1f, 0f);
            hintBar.pivot = new Vector2(0.5f, 0f);
            hintBar.anchoredPosition = new Vector2(0, 40);
            hintBar.sizeDelta = new Vector2(-64, 96);

            var hint = Label(hintBar, "TAP A MIRROR OR PRISM TO ROTATE IT", 26, Palette.Alpha(Muted, 0.95f));
            Stretch(hint.rectTransform);
        }

        private void BuildPause()
        {
            var overlay = Overlay("Pause", out _pauseScreen);

            var panel = Panel(overlay, "Pause Panel", "ui3_panel", Color.white);
            Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720, 780));

            var title = Label(panel, "PAUSED", 76, Cream);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -120), new Vector2(680, 100));
            AddShadow(title, Palette.Alpha(Pink, 0.5f), new Vector2(3, -4));

            MakeButton(panel, "RESUME", "ui3_button_mint", new Vector2(0.5f, 0.5f), new Vector2(0, 140), new Vector2(560, 120),
                () => ResumePressed?.Invoke());
            MakeButton(panel, "RESTART", "ui3_button_ghost", new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(560, 120),
                () => RestartPressed?.Invoke());
            MakeButton(panel, "LEVELS", "ui3_button_ghost", new Vector2(0.5f, 0.5f), new Vector2(0, -140), new Vector2(560, 120),
                () => MenuPressed?.Invoke());

            SoundButton(panel, new Vector2(0.5f, 0f), new Vector2(0, 82));
            _pauseScreen.SetActive(false);
        }

        private void BuildWin()
        {
            var overlay = Overlay("Win", out _winScreen);

            var panel = Panel(overlay, "Win Panel", "ui3_panel", Color.white);
            Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(790, 860));

            var title = Label(panel, "BLOOM!", 92, Cream);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -120), new Vector2(740, 120));
            AddShadow(title, Palette.Alpha(Pink, 0.6f), new Vector2(4, -5));

            for (var i = 0; i < 3; i++)
            {
                var star = NewImage(panel, "ui3_star_empty", Color.white);
                Place(star.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((i - 1) * 150, -260), new Vector2(110, 110));
                _winStars[i] = star;
            }

            _winMoves = Label(panel, "MOVES 0   ·   PAR 0", 32, Palette.Alpha(Mint, 0.95f));
            Place(_winMoves.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -370), new Vector2(700, 60));

            _nextButton = MakeButton(panel, "NEXT", "ui3_button_mint", new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(560, 120),
                () => NextPressed?.Invoke());
            MakeButton(panel, "REPLAY", "ui3_button_ghost", new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(560, 120),
                () => ReplayPressed?.Invoke());
            MakeButton(panel, "LEVELS", "ui3_button_ghost", new Vector2(0.5f, 0.5f), new Vector2(0, -210), new Vector2(560, 120),
                () => MenuPressed?.Invoke());

            _winScreen.SetActive(false);
        }

        // ------------------------------------------------------------ transitions

        private void ShowScreen(GameObject active)
        {
            _menuScreen.SetActive(active == _menuScreen);
            _levelScreen.SetActive(active == _levelScreen);
            _hudScreen.SetActive(active == _hudScreen);
            if (active != _hudScreen)
            {
                _pauseScreen.SetActive(false);
                _winScreen.SetActive(false);
            }
            FadeIn(active.GetComponent<CanvasGroup>());
        }

        private void FadeIn(CanvasGroup group)
        {
            if (group == null) return;
            if (!Application.isPlaying)
            {
                group.alpha = 1f;
                return;
            }
            StopCoroutineIfRunning(group);
            StartCoroutine(FadeRoutine(group));
        }

        private readonly Dictionary<CanvasGroup, Coroutine> _fades = new Dictionary<CanvasGroup, Coroutine>();

        private void StopCoroutineIfRunning(CanvasGroup group)
        {
            Coroutine running;
            if (_fades.TryGetValue(group, out running) && running != null) StopCoroutine(running);
            _fades[group] = null;
        }

        private IEnumerator FadeRoutine(CanvasGroup group)
        {
            group.alpha = 0f;
            var t = 0f;
            const float duration = 0.22f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.SmoothStep(0f, 1f, t / duration);
                yield return null;
            }
            group.alpha = 1f;
            _fades[group] = null;
        }

        // ------------------------------------------------------------ helpers

        private RectTransform Screen(string name, out GameObject screen)
        {
            var rt = NewRect(name, _safeRoot);
            Stretch(rt);
            rt.gameObject.AddComponent<CanvasGroup>();
            screen = rt.gameObject;
            return rt;
        }

        private RectTransform Overlay(string name, out GameObject screen)
        {
            var rt = Screen(name, out screen);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(0.03f, 0.01f, 0.08f, 0.78f);
            img.raycastTarget = true;
            return rt;
        }

        private RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private RectTransform Panel(Transform parent, string name, string sprite, Color color)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = _art.GetSliced(sprite);
            img.type = Image.Type.Sliced;
            img.color = color;
            return rt;
        }

        private TextMeshProUGUI Label(Transform parent, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rt = NewRect("Label", parent);
            var label = rt.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = _font;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.text = text;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            return label;
        }

        private Image NewImage(Transform parent, string sprite, Color color)
        {
            var rt = NewRect("Image", parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = _art.Get(sprite);
            img.color = color;
            img.raycastTarget = false;
            img.preserveAspect = true;
            return img;
        }

        private Button MakeButton(Transform parent, string label, string art, Vector2 anchor, Vector2 pos,
            Vector2 size, Action onClick, float fontSize = 44)
        {
            var rt = Panel(parent, "Button " + label, art, Color.white);
            Place(rt, anchor, anchor, pos, size);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = rt.GetComponent<Image>();
            button.transition = Selectable.Transition.ColorTint;
            button.onClick.AddListener(() => onClick());
            var text = Label(rt, label, fontSize, Cream);
            Stretch(text.rectTransform);
            return button;
        }

        private Button MakeIconButton(Transform parent, string icon, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick)
        {
            var rt = Panel(parent, "Icon " + icon, "ui3_button_ghost", Color.white);
            Place(rt, anchor, anchor, pos, size);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = rt.GetComponent<Image>();
            button.onClick.AddListener(() => onClick());
            var img = NewImage(rt, icon, Cream);
            Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x * 0.5f, size.y * 0.5f));
            return button;
        }

        private void SoundButton(Transform parent, Vector2 anchor, Vector2 pos)
        {
            var rt = Panel(parent, "Sound", "ui3_button_ghost", Color.white);
            Place(rt, anchor, anchor, pos, new Vector2(120, 120));
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = rt.GetComponent<Image>();
            button.onClick.AddListener(() => SoundPressed?.Invoke());
            var img = NewImage(rt, "ui3_icon_sound_on", Cream);
            Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60, 60));
            _soundIcons.Add(img);
        }

        private static void AddShadow(TextMeshProUGUI text, Color color, Vector2 distance)
        {
            if (text == null) return;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = color;
            shadow.effectDistance = distance;
        }
    }
}
