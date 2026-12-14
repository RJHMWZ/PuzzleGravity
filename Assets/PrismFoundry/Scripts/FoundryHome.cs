using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PrismFoundry
{
    // Built beside Safe Area so the artwork bleeds to the edges while the controls stay inset.
    internal sealed class FoundryHome
    {
        private const string CutKey = "PrismDrift.GlassTransition";
        private static readonly Vector2 Center = new Vector2(.5f, .5f);
        private readonly RectTransform root, controls, settings, gear;
        private readonly Text play, sound, effects;
        private readonly Font font;
        private readonly Material glass;
        private readonly Button home;
        private readonly GameObject best;

        public bool SettingsOpen => settings.gameObject.activeInHierarchy;
        public bool GlassEnabled { get; private set; }

        public FoundryHome(Transform canvas, Text record, FoundryGame game)
        {
            font = record.font;
            best = record.gameObject;
            glass = new Material(Resources.Load<Shader>("PrismDrift/TitleGlass"));
            root = Stretch("Main Menu", canvas);
            var art = root.gameObject.AddComponent<RawImage>();
            art.texture = Resources.Load<Texture2D>("PrismDrift/Aurora");
            art.material = glass;
            controls = Stretch("Controls", root);
            gear = (RectTransform)Action("Settings", controls, new Vector2(0,1), new Vector2(116,-116),
                new Vector2(148,148), 1, () => ShowSettings(true)).transform;

            var start = Action("Start", controls, new Vector2(.5f,.255f), Vector2.zero,
                new Vector2(720,190), 2, game.PrimaryAction);
            play = Label(start.transform, "", 79, new Vector2(37,4));
            play.color = new Color32(10,24,64,255);
            var select = Action("Level Select", controls, new Vector2(.5f,.146f), Vector2.zero,
                new Vector2(548,128), 3, game.OpenLevels);
            Label(select.transform, "LEVEL SELECT", 42, new Vector2(32,1));

            settings = Stretch("Options", root);
            var dim = settings.gameObject.AddComponent<Image>();
            dim.color = new Color32(3,5,30,200);
            settings.gameObject.AddComponent<Button>().onClick.AddListener(() => ShowSettings(false));
            var panel = Box("Settings Panel", settings, Center, Vector2.zero, new Vector2(820,748));
            Surface(panel, 4);
            Label(panel, "SETTINGS", 65, new Vector2(0,247));
            sound = Option("Sound", panel, 75, game.ToggleSound);
            effects = Option("Transition", panel, -70, ToggleEffect);
            var back = Action("Back", panel, Center, new Vector2(0,-244), new Vector2(340,122), 5,
                () => ShowSettings(false));
            Label(back.transform, "BACK", 40, Vector2.zero);

            home = Action("Home", record.transform.parent, Center, new Vector2(-350,8),
                new Vector2(218,104), 5, game.ReturnHome);
            Label(home.transform, "HOME", 32, Vector2.zero);
            GlassEnabled = PlayerPrefs.GetInt(CutKey, 1) != 0;
            UpdateEffect();
            ShowSettings(false);
        }

        public void Show(int level)
        {
            play.text = "Level " + level;
            ShowSettings(false);
            root.gameObject.SetActive(true);
            Layout();
        }

        public void Hide() => root.gameObject.SetActive(false);
        public void SetSound(bool muted) => sound.text = muted ? "SOUND     OFF" : "SOUND     ON";

        public void OfferHome(bool show)
        {
            home.gameObject.SetActive(show);
            best.SetActive(!show);
        }

        public void ShowSettings(bool show)
        {
            settings.gameObject.SetActive(show);
            controls.gameObject.SetActive(!show);
        }

        private void ToggleEffect()
        {
            GlassEnabled = !GlassEnabled;
            PlayerPrefs.SetInt(CutKey, GlassEnabled ? 1 : 0);
            PlayerPrefs.Save();
            UpdateEffect();
        }

        private void UpdateEffect() => effects.text = GlassEnabled ? "TRANSITION     GLASS" : "TRANSITION     FADE";

        public void Layout()
        {
            Rect safe = Screen.safeArea;
            float w = Mathf.Max(Screen.width,1), h = Mathf.Max(Screen.height,1);
            controls.anchorMin = new Vector2(safe.xMin / w, safe.yMin / h);
            controls.anchorMax = new Vector2(safe.xMax / w, safe.yMax / h);
            // Keep the gear clear of the wordmark even on tall phones with a deep cutout.
            gear.anchoredPosition = new Vector2(110, -Mathf.Min(110, controls.rect.height * .05f));
        }

        private Text Option(string name, Transform panel, float y, UnityAction action)
        {
            var button = Action(name, panel, Center, new Vector2(0,y), new Vector2(664,124), 5, action);
            return Label(button.transform, "", 42, Vector2.zero);
        }

        private Button Action(string name, Transform parent, Vector2 anchor, Vector2 position,
            Vector2 size, int style, UnityAction action)
        {
            var rect = Box(name, parent, anchor, position, size);
            var image = Surface(rect, style);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.pressedColor = new Color(.56f,.71f,.88f);
            colors.fadeDuration = .065f;
            button.colors = colors;
            button.onClick.AddListener(action);
            return button;
        }

        private RawImage Surface(RectTransform rect, int style)
        {
            var image = rect.gameObject.AddComponent<RawImage>();
            image.material = glass;
            // Offset the UVs to select a style without duplicating the material.
            image.uvRect = new Rect(0, style * 2, 1, 1);
            return image;
        }

        private Text Label(Transform parent, string value, int size, Vector2 offset)
        {
            var rect = Box("Label", parent, Center, offset, ((RectTransform)parent).sizeDelta);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.fontStyle = FontStyle.BoldAndItalic;
            label.text = value;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform Stretch(string name, Transform parent)
        {
            var rect = Box(name, parent, Center, Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            return rect;
        }

        private static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            return rect;
        }

        public void Dispose() => Object.Destroy(glass);
    }
}
