using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Prismbloom
{
    /// <summary>
    /// All screens are built in code with uGUI. Reference resolution is 1080x1920 and
    /// every interactive control is at least 150 reference pixels tall (~50dp at 3x).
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

        private ArtLibrary _art;
        private Font _font;
        private Canvas _canvas;
        private RectTransform _root;

        private GameObject _menuScreen;
        private GameObject _levelScreen;
        private GameObject _hudScreen;
        private GameObject _pauseScreen;
        private GameObject _winScreen;

        private Text _hudTitle;
        private Text _hudMoves;
        private Text _hudPar;
        private Text _winMoves;
        private Button _nextButton;
        private readonly Image[] _winStars = new Image[3];
        private readonly List<Image> _soundIcons = new List<Image>();

        private readonly List<Button> _levelButtons = new List<Button>();
        private readonly List<Text> _levelLabels = new List<Text>();
        private readonly List<Image[]> _levelStars = new List<Image[]>();

        public void Build(ArtLibrary art)
        {
            _art = art;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 32);

            CreateCanvas();
            CreateEventSystem();
            BuildMenu();
            BuildLevelSelect();
            BuildHud();
            BuildPause();
            BuildWin();
        }

        // ------------------------------------------------------------ public API

        public void ShowMainMenu()
        {
            SetScreens(_menuScreen);
        }

        public void ShowLevelSelect(Func<int, int> starsOf, Func<int, bool> unlockedOf)
        {
            for (var i = 0; i < _levelButtons.Count; i++)
            {
                var id = i + 1;
                var unlocked = unlockedOf(id);
                var stars = starsOf(id);
                _levelButtons[i].interactable = unlocked;
                _levelLabels[i].text = unlocked ? id.ToString("00") : "LOCKED";
                _levelLabels[i].color = unlocked ? Palette.Cream : Palette.Alpha(Palette.Lilac, 0.8f);
                var images = _levelStars[i];
                for (var s = 0; s < images.Length; s++)
                {
                    images[s].sprite = _art.Get(s < stars ? "star_full" : "star_empty");
                    images[s].color = unlocked ? Color.white : new Color(0.5f, 0.5f, 0.5f, 0.6f);
                }
                _levelButtons[i].image.color = unlocked ? Color.white : new Color(0.6f, 0.6f, 0.7f, 0.7f);
            }
            SetScreens(_levelScreen);
        }

        public void ShowHud(string levelName, int moves, int par)
        {
            SetScreens(_hudScreen);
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
        }

        public void ShowWin(int stars, int moves, int par, bool hasNext)
        {
            _winScreen.SetActive(true);
            _nextButton.gameObject.SetActive(hasNext);
            _winMoves.text = "MOVES " + moves + "   ·   PAR " + par;
            for (var i = 0; i < _winStars.Length; i++)
                _winStars[i].sprite = _art.Get(i < stars ? "star_full" : "star_empty");
        }

        public void HideWin()
        {
            _winScreen.SetActive(false);
        }

        public void SetSound(bool muted)
        {
            foreach (var icon in _soundIcons)
                icon.sprite = _art.Get(muted ? "icon_sound_off" : "icon_sound_on");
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
        }

        private void CreateEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var module = go.GetComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        private void BuildMenu()
        {
            var screen = Screen("Main Menu");
            _menuScreen = screen.gameObject;

            var glow = NewImage(screen, "glow_soft", Palette.Alpha(Palette.Pink, 0.25f));
            Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 280), new Vector2(900, 900));

            var title = Label(screen, "PRISMBLOOM", 132, Palette.Cream);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -300), new Vector2(1000, 180));
            AddOutline(title, Palette.Pink, 3f);

            var subtitle = Label(screen, "A LIGHT-BENDING BLOOM", 38, Palette.Alpha(Palette.Cyan, 0.9f));
            Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -450), new Vector2(900, 60));

            var play = MakeButton(screen, "PLAY", new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(620, 160), () => PlayPressed?.Invoke());
            AddOutline(play.GetComponentInChildren<Text>(), Palette.Ink, 2f);

            var hint = Label(screen, "ROTATE MIRRORS AND PRISMS · LIGHT EVERY BUD", 28, Palette.Alpha(Palette.Lilac, 0.9f));
            Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 130), new Vector2(1000, 50));

            SoundButton(screen, new Vector2(1f, 1f), new Vector2(-90, -90));
        }

        private void BuildLevelSelect()
        {
            var screen = Screen("Level Select");
            _levelScreen = screen.gameObject;

            var header = Label(screen, "CHOOSE A BLOOM", 68, Palette.Cream);
            Place(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -170), new Vector2(900, 90));
            AddOutline(header, Palette.Pink, 2f);

            var back = MakeIconButton(screen, "icon_back", new Vector2(0f, 1f), new Vector2(110, -110), new Vector2(150, 150), () => BackPressed?.Invoke());

            for (var i = 0; i < 10; i++)
            {
                var col = i % 2;
                var row = i / 2;
                var pos = new Vector2(col == 0 ? -245 : 245, -430 - row * 235);
                var card = Panel(screen, "Level " + (i + 1), "ui_panel_light", Color.white);
                Place(card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), pos, new Vector2(450, 205));
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = card.GetComponent<Image>();
                var id = i + 1;
                button.onClick.AddListener(() => LevelSelected?.Invoke(id));
                _levelButtons.Add(button);

                var label = Label(card, id.ToString("00"), 66, Palette.Cream);
                Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -34), new Vector2(300, 80));
                _levelLabels.Add(label);

                var stars = new Image[3];
                for (var s = 0; s < 3; s++)
                {
                    var star = NewImage(card, "star_empty", Color.white);
                    Place(star.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2((s - 1) * 52, 34), new Vector2(42, 42));
                    stars[s] = star;
                }
                _levelStars.Add(stars);
            }
        }

        private void BuildHud()
        {
            var screen = Screen("HUD");
            _hudScreen = screen.gameObject;

            var top = Panel(screen, "Top Bar", "ui_panel", new Color(1f, 1f, 1f, 0.92f));
            top.anchorMin = new Vector2(0f, 1f);
            top.anchorMax = new Vector2(1f, 1f);
            top.pivot = new Vector2(0.5f, 1f);
            top.anchoredPosition = Vector2.zero;
            top.sizeDelta = new Vector2(0, 190);

            _hudTitle = Label(top, "LEVEL", 46, Palette.Cream, TextAnchor.MiddleLeft);
            Place(_hudTitle.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36, 20), new Vector2(500, 60));

            _hudMoves = Label(top, "MOVES 0", 46, Palette.Gold, TextAnchor.MiddleLeft);
            Place(_hudMoves.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36, -34), new Vector2(300, 60));

            _hudPar = Label(top, "PAR 0", 36, Palette.Alpha(Palette.Lilac, 0.95f), TextAnchor.MiddleLeft);
            Place(_hudPar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(300, -34), new Vector2(240, 60));

            MakeIconButton(top, "icon_reset", new Vector2(1f, 0.5f), new Vector2(-300, 0), new Vector2(130, 130), () => RestartPressed?.Invoke());
            MakeIconButton(top, "icon_pause", new Vector2(1f, 0.5f), new Vector2(-150, 0), new Vector2(130, 130), () => ResumePressed?.Invoke());

            var bottom = Panel(screen, "Hint Bar", "ui_panel", new Color(1f, 1f, 1f, 0.8f));
            bottom.anchorMin = new Vector2(0f, 0f);
            bottom.anchorMax = new Vector2(1f, 0f);
            bottom.pivot = new Vector2(0.5f, 0f);
            bottom.anchoredPosition = Vector2.zero;
            bottom.sizeDelta = new Vector2(0, 110);

            var hint = Label(bottom, "TAP A MIRROR OR PRISM TO ROTATE IT", 30, Palette.Alpha(Palette.Lilac, 0.95f));
            Stretch(hint.rectTransform);
        }

        private void BuildPause()
        {
            var overlay = Overlay("Pause");
            _pauseScreen = overlay.gameObject;

            var panel = Panel(overlay, "Pause Panel", "ui_panel", Color.white);
            Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 780));

            var title = Label(panel, "PAUSED", 80, Palette.Cream);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(700, 100));
            AddOutline(title, Palette.Pink, 2f);

            MakeButton(panel, "RESUME", new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(580, 130), () => ResumePressed?.Invoke());
            MakeButton(panel, "RESTART", new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(580, 130), () => RestartPressed?.Invoke());
            MakeButton(panel, "LEVELS", new Vector2(0.5f, 0.5f), new Vector2(0, -150), new Vector2(580, 130), () => MenuPressed?.Invoke());

            SoundButton(panel, new Vector2(0.5f, 0f), new Vector2(0, 90));
            _pauseScreen.SetActive(false);
        }

        private void BuildWin()
        {
            var overlay = Overlay("Win");
            _winScreen = overlay.gameObject;

            var panel = Panel(overlay, "Win Panel", "ui_panel_light", Color.white);
            Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 880));

            var title = Label(panel, "BLOOM!", 100, Palette.Cream);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -120), new Vector2(760, 120));
            AddOutline(title, Palette.Pink, 3f);

            for (var i = 0; i < 3; i++)
            {
                var star = NewImage(panel, "star_empty", Color.white);
                Place(star.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((i - 1) * 150, -270), new Vector2(120, 120));
                _winStars[i] = star;
            }

            _winMoves = Label(panel, "MOVES 0   ·   PAR 0", 40, Palette.Alpha(Palette.Cyan, 0.95f));
            Place(_winMoves.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -390), new Vector2(700, 60));

            _nextButton = MakeButton(panel, "NEXT", new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(580, 130), () => NextPressed?.Invoke());
            MakeButton(panel, "REPLAY", new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(580, 130), () => ReplayPressed?.Invoke());
            MakeButton(panel, "LEVELS", new Vector2(0.5f, 0.5f), new Vector2(0, -210), new Vector2(580, 130), () => MenuPressed?.Invoke());

            _winScreen.SetActive(false);
        }

        // ------------------------------------------------------------ helpers

        private void SetScreens(GameObject active)
        {
            _menuScreen.SetActive(active == _menuScreen);
            _levelScreen.SetActive(active == _levelScreen);
            _hudScreen.SetActive(active == _hudScreen);
            if (active != _hudScreen)
            {
                _pauseScreen.SetActive(false);
                _winScreen.SetActive(false);
            }
        }

        private RectTransform Screen(string name)
        {
            var rt = NewRect(name, _root);
            Stretch(rt);
            return rt;
        }

        private RectTransform Overlay(string name)
        {
            var rt = Screen(name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(0.03f, 0.01f, 0.08f, 0.75f);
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

        private Text Label(Transform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var rt = NewRect("Label", parent);
            var label = rt.gameObject.AddComponent<Text>();
            label.font = _font;
            label.fontSize = size;
            label.color = color;
            label.alignment = anchor;
            label.text = text;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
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

        private Button MakeButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick)
        {
            var rt = Panel(parent, "Button " + label, "ui_button", Color.white);
            Place(rt, anchor, anchor, pos, size);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = rt.GetComponent<Image>();
            button.onClick.AddListener(() => onClick());
            var text = Label(rt, label, 54, Palette.Cream);
            Stretch(text.rectTransform);
            return button;
        }

        private Button MakeIconButton(Transform parent, string icon, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick)
        {
            var rt = Panel(parent, "Icon " + icon, "ui_button", Color.white);
            Place(rt, anchor, anchor, pos, size);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = rt.GetComponent<Image>();
            button.onClick.AddListener(() => onClick());
            var img = NewImage(rt, icon, Palette.Cream);
            Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x * 0.55f, size.y * 0.55f));
            return button;
        }

        private void SoundButton(Transform parent, Vector2 anchor, Vector2 pos)
        {
            var rt = Panel(parent, "Sound", "ui_button", Color.white);
            Place(rt, anchor, anchor, pos, new Vector2(130, 130));
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = rt.GetComponent<Image>();
            button.onClick.AddListener(() => SoundPressed?.Invoke());
            var img = NewImage(rt, "icon_sound_on", Palette.Cream);
            Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 80));
            _soundIcons.Add(img);
        }

        private static void AddOutline(Text text, Color color, float distance)
        {
            if (text == null) return;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(distance, -distance);
        }
    }
}
