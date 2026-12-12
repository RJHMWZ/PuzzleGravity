using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace PrismFoundry.Editor
{
    public static class FoundrySceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/PrismFoundry.unity";
        private const string Surface = "Prism Foundry/Coated";
        private static readonly Color Ink = new Color32(11, 28, 38, 255);
        private static readonly Color Slate = new Color32(62, 67, 139, 228);
        private static readonly Color Paper = new Color32(235, 247, 240, 255);
        private static readonly Color Mist = new Color32(184, 194, 232, 255);
        private static readonly Color Mint = new Color32(116, 250, 221, 255);
        private static readonly Vector2 Top = new Vector2(.5f, 1f);
        private static readonly Vector2 Bottom = new Vector2(.5f, 0f);
        private static readonly Vector2 Center = new Vector2(.5f, .5f);
        private static Sprite panel;
        private static Sprite cap;
        private static Font font;

        [MenuItem("Prism Foundry/Open Game Scene")]
        public static void OpenOrCreate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (File.Exists(ScenePath))
                EditorSceneManager.OpenScene(ScenePath);
            else
                Build();
        }

        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(FoundryArt.Generated))
                AssetDatabase.CreateFolder("Assets/PrismFoundry", "Generated");

            FoundryTuning tuning = CreateTuning();
            tuning.shapes = GateGeometry.CreateSet();
            EditorUtility.SetDirty(tuning);
            panel = FoundryArt.Panel(false);
            cap = FoundryArt.Panel(true);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var game = new GameObject("Prism Foundry").AddComponent<FoundryGame>();
            FoundryStage stage = CreateStage(tuning);
            FoundryHud hud = CreateHud(game);
            Wire(game, ("tuning", tuning), ("stage", stage), ("hud", hud));

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettingsScene[] previous = EditorBuildSettings.scenes;
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (EditorBuildSettingsScene entry in previous)
                if (entry.path != ScenePath)
                    scenes.Add(entry);
            EditorBuildSettings.scenes = scenes.ToArray();
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            AssetDatabase.SaveAssets();
            Debug.Log("Prism Foundry scene saved to " + ScenePath);
        }

        private static FoundryTuning CreateTuning()
        {
            string path = $"{FoundryArt.Generated}/Game Tuning.asset";
            FoundryTuning tuning = AssetDatabase.LoadAssetAtPath<FoundryTuning>(path);
            if (tuning)
                return tuning;

            tuning = ScriptableObject.CreateInstance<FoundryTuning>();
            tuning.turnSound = FoundryArt.Sound("Index Click", .18f, (t, n) =>
                (.38f * FoundryArt.Sine(470f * t - 630f * t * t) + .2f * n) * Mathf.Exp(-33f * t));
            tuning.landingSound = FoundryArt.Sound("Crystal Contact", .19f, (t, n) =>
                (.42f * FoundryArt.Sine(146f * t - 180f * t * t) + .13f * FoundryArt.Sine(1070f * t) + n * .1f) * Mathf.Exp(-19f * t));
            tuning.clearSound = FoundryArt.Sound("Crystal Chime", .64f, (t, n) =>
                Chime(t, 0f, 587.33f) + Chime(t, .044f, 739.99f) + Chime(t, .091f, 880f));
            tuning.failSound = FoundryArt.Sound("Stack Overload", .48f, (t, n) =>
                (.32f * FoundryArt.Sine(241f * t - 140f * t * t) + .15f * FoundryArt.Sine(314f * t - 190f * t * t) + n * .07f) * Mathf.Exp(-7.6f * t));
            AssetDatabase.CreateAsset(tuning, path);
            return tuning;
        }

        private static float Chime(float time, float delay, float frequency)
        {
            float t = time - delay;
            if (t < 0f)
                return 0f;
            float fundamental = FoundryArt.Sine(t * frequency);
            float overtone = FoundryArt.Sine(t * frequency * 2.02f) * .16f * Mathf.Exp(-21f * t);
            return (fundamental + overtone) * .24f * Mathf.Clamp01(t * 300f) * Mathf.Exp(-8.4f * t);
        }

        private static FoundryStage CreateStage(FoundryTuning tuning)
        {
            var stage = new GameObject("Drift Chamber").AddComponent<FoundryStage>();
            Transform root = stage.transform;
            var cameraObject = new GameObject("Game Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            cameraObject.transform.SetParent(root, false);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.fieldOfView = 44.45f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Ink;
            camera.transform.localPosition = new Vector3(0f, 9f, -5.8f);
            camera.transform.LookAt(Vector3.up * 1.58f);

            GameObject backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
            backdrop.name = "Star Tunnel";
            Object.DestroyImmediate(backdrop.GetComponent<Collider>());
            backdrop.transform.SetParent(camera.transform, false);
            backdrop.transform.localPosition = Vector3.forward * 40f;
            MeshRenderer sky = backdrop.GetComponent<MeshRenderer>();
            sky.sharedMaterial = FoundryArt.Material("Chamber Floor", "Prism Foundry/Chamber", Color.white);
            sky.shadowCastingMode = ShadowCastingMode.Off;
            sky.receiveShadows = false;

            Material enamel = FoundryArt.Material("Fired Porcelain", Surface, Paper, .32f);
            Material keyCoat = FoundryArt.Material("Solar Glass", Surface, new Color32(255, 155, 67, 255), .62f, .16f);
            Material light = FoundryArt.Material("Orbit Light", Surface, Mint, .5f, .38f);
            MeshRenderer key = MeshObject("Falling Key", root, tuning.shapes[0].piece, keyCoat, Vector3.up * 3.27f);
            Mesh ring = FoundryArt.Annulus("Orbit Inlay", 1.478f, 1.515f, -167f, 334f, 84);
            MeshRenderer template = MeshObject("Portal", null, tuning.shapes[0].gate, enamel, Vector3.zero);
            MeshObject("Inlay", template.transform, ring, light, Vector3.up * .005f);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(template.gameObject, FoundryArt.Generated + "/Portal.prefab");
            Object.DestroyImmediate(template.gameObject);

            MeshFilter[] gates = new MeshFilter[4];
            MeshRenderer[] inlays = new MeshRenderer[gates.Length];
            for (int i = 0; i < gates.Length; i++)
            {
                GameObject disk = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                disk.name = "Portal " + (i + 1);
                disk.transform.localPosition = Vector3.down * (i * 3.8f);
                disk.transform.localScale = Vector3.one / (1f + i * .55f);
                disk.transform.localRotation = Quaternion.Euler(0f, i == 0 ? 90f : 0f, 0f);
                gates[i] = disk.GetComponent<MeshFilter>();
                gates[i].sharedMesh = tuning.shapes[i].gate;
                inlays[i] = disk.transform.GetChild(0).GetComponent<MeshRenderer>();
                PrefabUtility.RecordPrefabInstancePropertyModifications(gates[i]);
                PrefabUtility.RecordPrefabInstancePropertyModifications(disk.transform);
            }

            ParticleSystem sparks = CreateParticles(root);
            AudioSource audio = Child("Feedback Audio", root).gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            Wire(stage, ("stageCamera", camera), ("key", key.GetComponent<MeshFilter>()),
                ("sky", sky), ("sparks", sparks), ("speaker", audio));
            var serialized = new SerializedObject(stage);
            SerializedProperty plates = serialized.FindProperty("gates");
            SerializedProperty trim = serialized.FindProperty("inlays");
            plates.arraySize = trim.arraySize = gates.Length;
            for (int i = 0; i < gates.Length; i++)
            {
                plates.GetArrayElementAtIndex(i).objectReferenceValue = gates[i];
                trim.GetArrayElementAtIndex(i).objectReferenceValue = inlays[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return stage;
        }

        private static ParticleSystem CreateParticles(Transform parent)
        {
            ParticleSystem sparks = Child("Crystal Sparks", parent).gameObject.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 176;
            main.gravityModifier = .31f;
            var emission = sparks.emission;
            emission.enabled = false;
            var shape = sparks.shape;
            shape.enabled = false;
            var colors = sparks.colorOverLifetime;
            colors.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.78f, .43f), new GradientAlphaKey(0f, 1f) });
            colors.color = gradient;
            var size = sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = FoundryArt.Material("Crystal Spark", "Prism Foundry/Spark", Color.white);
            return sparks;
        }

        private static FoundryHud CreateHud(FoundryGame game)
        {
            var canvasObject = new GameObject("Portrait UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var hud = canvasObject.AddComponent<FoundryHud>();
            RectTransform safe = Box("Safe Area", canvasObject.transform, Center, Vector2.zero, Vector2.zero);
            safe.anchorMin = Vector2.zero;
            safe.anchorMax = Vector2.one;
            safe.offsetMin = safe.offsetMax = Vector2.zero;

            RectTransform header = Box("Header", safe, Top, new Vector2(0, -114), new Vector2(944, 136));
            Text level = Label("Stage", header, "STAGE  01", 44, Mint, FontStyle.Bold, TextAnchor.MiddleCenter,
                Center, new Vector2(0, 25), new Vector2(440, 64));
            Image track = Plate("Stage Track", header, Center, new Vector2(0, -33), new Vector2(344, 12), new Color32(76, 87, 143, 255), null);
            Image progress = Plate("Progress", track.transform, Center, Vector2.zero, track.rectTransform.sizeDelta, Mint, null);
            progress.rectTransform.anchorMin = Vector2.zero;
            progress.rectTransform.anchorMax = Vector2.up;
            progress.rectTransform.offsetMin = progress.rectTransform.offsetMax = Vector2.zero;
            Text score = Label("Score", safe, "0", 116, Paper, FontStyle.Bold, TextAnchor.MiddleCenter,
                Top, new Vector2(0, -234), new Vector2(640, 148));
            Text best = Label("Best", header, "BEST  0", 32, Mist, FontStyle.Bold, TextAnchor.MiddleLeft,
                Center, new Vector2(-329, 12), new Vector2(267, 67));
            Button sound = Action("Sound", header, Center, new Vector2(294, 8), new Vector2(117, 102), Slate, game.ToggleSound);
            Label("Sound Label", sound.transform, "SOUND", 19, Mist, FontStyle.Bold, TextAnchor.MiddleCenter, Center, new Vector2(0, 18), new Vector2(101, 32));
            Text soundLabel = Label("Sound State", sound.transform, "ON", 27, Paper, FontStyle.Bold, TextAnchor.MiddleCenter, Center, new Vector2(0, -13), new Vector2(101, 37));
            Button pause = Action("Pause", header, Center, new Vector2(419, 8), new Vector2(99, 102), Slate, game.TogglePause);
            Plate("Pause Bar Left", pause.transform, Center, new Vector2(-9, 0), new Vector2(9, 35), Paper, null);
            Plate("Pause Bar Right", pause.transform, Center, new Vector2(9, 0), new Vector2(9, 35), Paper, null);
            pause.gameObject.SetActive(false);

            RectTransform controls = Box("Turn Controls", safe, Bottom, new Vector2(0, 161), new Vector2(932, 180));
            Button left = Action("Turn Left", controls, Center, new Vector2(-349, 0), new Vector2(212, 152), Slate, game.TurnLeft);
            Button right = Action("Turn Right", controls, Center, new Vector2(349, 0), new Vector2(212, 152), Slate, game.TurnRight);
            DrawTurn(left.transform, -1);
            DrawTurn(right.transform, 1);
            controls.gameObject.SetActive(false);
            Text guidance = Label("Guidance", safe, "", 30, Mist, FontStyle.Bold, TextAnchor.MiddleCenter,
                Bottom, new Vector2(0, 67), new Vector2(824, 51));

            RectTransform feedback = Box("Score Feedback", safe, Top, new Vector2(0, -364), new Vector2(880, 100));
            CanvasGroup toastGroup = feedback.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            Text toast = Label("Clear Gain", feedback, "", 47, Mint, FontStyle.Bold, TextAnchor.MiddleCenter, Center, Vector2.zero, new Vector2(880, 100));
            var shadow = toast.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Ink;
            shadow.effectDistance = new Vector2(0f, -4f);

            Image card = Plate("Run Card", safe, Bottom, new Vector2(0, 199), new Vector2(820, 299), new Color32(36, 40, 91, 246), panel);
            CanvasGroup overlay = card.gameObject.AddComponent<CanvasGroup>();
            Text title = Label("Run Title", card.transform, "Prism Drift", 63, Paper, FontStyle.Bold, TextAnchor.MiddleCenter, Center, new Vector2(0, 91), new Vector2(756, 72));
            Text body = Label("Run Instructions", card.transform, "Rotate the disc to fit the falling shape.", 31, Mist, FontStyle.Normal, TextAnchor.MiddleCenter, Center, new Vector2(0, 18), new Vector2(746, 104));
            Button primary = Action("Play or Resume", card.transform, Center, new Vector2(0, -91), new Vector2(630, 88), Mint, game.PrimaryAction);
            Text primaryLabel = Label("Action Label", primary.transform, "PLAY", 36, Ink, FontStyle.Bold, TextAnchor.MiddleCenter, Center, Vector2.zero, new Vector2(610, 67));

            new GameObject("Event System", typeof(EventSystem), typeof(StandaloneInputModule));
            Wire(hud, ("safeArea", safe), ("score", score), ("best", best), ("guidance", guidance),
                ("overlayTitle", title), ("overlayBody", body), ("actionLabel", primaryLabel), ("soundLabel", soundLabel),
                ("level", level), ("progress", progress.rectTransform), ("controls", controls.gameObject), ("pauseButton", pause.gameObject), ("overlay", overlay), ("toastGroup", toastGroup), ("toast", toast));
            return hud;
        }

        private static void DrawTurn(Transform parent, int direction)
        {
            Plate("Arrow Shaft", parent, Center, new Vector2(-direction * 6f, 0), new Vector2(48, 9), Mint, null);
            for (int side = -1; side <= 1; side += 2)
            {
                Image stroke = Plate("Arrow Head", parent, Center, new Vector2(direction * 10f, side * 10f), new Vector2(29, 9), Mint, null);
                stroke.rectTransform.localRotation = Quaternion.Euler(0, 0, -direction * side * 41f);
            }
        }

        private static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image Plate(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color, Sprite sprite)
        {
            Image image = Box(name, parent, anchor, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            if (sprite)
                image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text Label(string name, Transform parent, string text, int size, Color color, FontStyle style, TextAnchor alignment, Vector2 anchor, Vector2 position, Vector2 dimensions)
        {
            Text label = Box(name, parent, anchor, position, dimensions).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.text = text;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        private static Button Action(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color, UnityAction callback)
        {
            Image image = Plate(name, parent, anchor, position, size, color, cap);
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.highlightedColor = new Color(1f, 1f, 1f);
            colors.pressedColor = new Color(.7f, .82f, .86f);
            colors.fadeDuration = .08f;
            button.colors = colors;
            UnityEventTools.AddPersistentListener(button.onClick, callback);
            return button;
        }

        private static Transform Child(string name, Transform parent)
        {
            var transform = new GameObject(name).transform;
            transform.SetParent(parent, false);
            return transform;
        }

        private static MeshRenderer MeshObject(string name, Transform parent, Mesh mesh, Material material, Vector3 position)
        {
            Transform transform = Child(name, parent);
            transform.localPosition = position;
            transform.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = transform.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static void Wire(Object target, params (string field, Object value)[] references)
        {
            var serialized = new SerializedObject(target);
            foreach ((string field, Object value) in references)
                serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
