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
            tuning.crunch = FoundryArt.Sound("Ceramic Rupture", .4f, (t,n) =>
                ImpactBass(t) + .35f*n*Mathf.Exp(-44*t) + Chips(t,n,810f,.14f));
            tuning.splinter = FoundryArt.Sound("Ice Cascade", .52f, (t,n) =>
                ImpactBass(t)*.72f + Chips(t,n,1710f,.23f) + Chips(t,n,2680f,.17f));
            tuning.surge = FoundryArt.Sound("Vortex Break", .41f, (t,n) =>
                ImpactBass(t) + .27f*FoundryArt.Sine(626*t/(1+9*t))*Mathf.Exp(-12*t) +
                Chips(t,n,1230f,.16f));
            tuning.powerSound = FoundryArt.Sound("Power Pulse", .5f, (t,n) =>
                (.28f * FoundryArt.Sine(355f*t + 850f*t*t) + .18f * FoundryArt.Sine(527f*t + 1170f*t*t))*Mathf.Exp(-7f*t));
            tuning.winSound = FoundryArt.Sound("World Clear", 1.4f, (t,n) =>
                Chime(t,0,523.25f) + Chime(t,.115f,659.25f) + Chime(t,.23f,784f) +
                Chime(t,.38f,1046.5f) + Chime(t,.52f,1568f)*.6f);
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

        private static float ImpactBass(float t) =>
            .71f * FoundryArt.Sine(63*t + 1.75f*(1-Mathf.Exp(-78*t))) * Mathf.Exp(-21*t);

        private static float Chips(float t, float noise, float frequency, float volume)
        {
            float signal = 0f;
            for (int i = 0; i < 7; i++)
            {
                float age = t - i * (.009f + .0042f*i);
                if (age < 0f) break;
                float note = frequency * (1 + ((i*5)%7)*.117f);
                signal += volume * (.56f*FoundryArt.Sine(note*age)*Mathf.Exp(-56*age) +
                    noise*Mathf.Exp(-172*age)) * (1f - i*.105f);
            }
            return signal;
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
            camera.fieldOfView = FoundryStage.FieldOfView;
            camera.allowHDR = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Ink;
            camera.transform.localPosition = FoundryStage.CameraPosition;
            camera.transform.localRotation = Quaternion.Euler(FoundryStage.CameraPitch, 0f, 0f);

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
            MeshRenderer key = MeshObject("Falling Key", root, tuning.shapes[0].piece, keyCoat, Vector3.zero);
            MeshRenderer template = MeshObject("Portal", null, tuning.shapes[0].gate, enamel, Vector3.zero);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(template.gameObject, FoundryArt.Generated + "/Portal.prefab");
            Object.DestroyImmediate(template.gameObject);

            MeshFilter[] gates = new MeshFilter[5];
            for (int i = 0; i < gates.Length; i++)
            {
                GameObject disk = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                disk.name = "Portal " + (i + 1);
                disk.transform.localPosition = Vector3.up * (FoundryStage.ContactHeight - FoundryStage.Spacing * (i + 1));
                disk.transform.localScale = Vector3.one;
                disk.transform.localRotation = Quaternion.Euler(0f, 38f + i * 57f, 0f);
                gates[i] = disk.GetComponent<MeshFilter>();
                gates[i].sharedMesh = tuning.shapes[i].gate;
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
            plates.arraySize = gates.Length;
            for (int i = 0; i < gates.Length; i++)
            {
                plates.GetArrayElementAtIndex(i).objectReferenceValue = gates[i];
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
            var renderer = sparks.GetComponent<ParticleSystemRenderer>();
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = cube.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(cube);
            renderer.sharedMaterial = FoundryArt.Material("Crystal Spark", "Prism Foundry/Spark", Color.white);
            var spin = sparks.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = 5f;
            spin.y = -8f;
            spin.z = 3f;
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
                Top, new Vector2(0, -215), new Vector2(640, 148));
            Text best = Label("Best", header, "BEST  0", 32, Mist, FontStyle.Bold, TextAnchor.MiddleLeft,
                Center, new Vector2(-329, 31), new Vector2(267, 67));
            Button sound = Action("Sound", header, Center, new Vector2(294, 8), new Vector2(117, 102), Slate, game.ToggleSound);
            Label("Sound Label", sound.transform, "SOUND", 19, Mist, FontStyle.Bold, TextAnchor.MiddleCenter, Center, new Vector2(0, 18), new Vector2(101, 32));
            Text soundLabel = Label("Sound State", sound.transform, "ON", 27, Paper, FontStyle.Bold, TextAnchor.MiddleCenter, Center, new Vector2(0, -13), new Vector2(101, 37));
            Button pause = Action("Pause", header, Center, new Vector2(419, 8), new Vector2(99, 102), Slate, game.TogglePause);
            Plate("Pause Bar Left", pause.transform, Center, new Vector2(-9, 0), new Vector2(9, 35), Paper, null);
            Plate("Pause Bar Right", pause.transform, Center, new Vector2(9, 0), new Vector2(9, 35), Paper, null);
            pause.gameObject.SetActive(false);

            Plate("Hint Shade",safe,Bottom,new Vector2(0,311),new Vector2(627,66),new Color32(11,15,47,235),panel);
            Text guidance = Label("Guidance", safe, "", 30, Mist, FontStyle.Bold, TextAnchor.MiddleCenter,
                Bottom, new Vector2(0, 311), new Vector2(824, 51));

            RectTransform feedback = Box("Score Feedback", safe, Top, new Vector2(0, -318), new Vector2(880, 100));
            CanvasGroup toastGroup = feedback.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            Text toast = Label("Clear Gain", feedback, "", 47, Mint, FontStyle.Bold, TextAnchor.MiddleCenter, Center, Vector2.zero, new Vector2(880, 100));
            var shadow = toast.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Ink;
            shadow.effectDistance = new Vector2(0f, -4f);

            CreateDeck(safe, game);
            var hintShadow = guidance.gameObject.AddComponent<Shadow>();
            hintShadow.effectDistance = new Vector2(0,-3);
            hintShadow.effectColor = new Color(0f,0f,0f,.95f);
            Image card = Plate("Run Card", safe, Bottom, new Vector2(0, 211), new Vector2(944, 356), new Color32(19, 24, 57, 248), panel);
            CanvasGroup overlay = card.gameObject.AddComponent<CanvasGroup>();
            Text title = Label("Run Title", card.transform, "Puzzle Drift", 63, Paper, FontStyle.Bold, TextAnchor.MiddleCenter, Center, new Vector2(0, 109), new Vector2(840, 72));
            Text body = Label("Run Instructions", card.transform, "Drag left or right to spin the block.", 31, Mist, FontStyle.Normal, TextAnchor.MiddleCenter, Center, new Vector2(0, 23), new Vector2(870, 104));
            Button primary = Action("Play or Resume", card.transform, Center, new Vector2(142, -89), new Vector2(552, 111), Mint, game.PrimaryAction);
            Text primaryLabel = Label("Action Label", primary.transform, "PLAY", 36, Ink, FontStyle.Bold, TextAnchor.MiddleCenter, Center, Vector2.zero, new Vector2(535, 67));

            var levels = Action("Levels",card.transform,Center,new Vector2(-286,-89),new Vector2(262,111),Slate,game.OpenLevels);
            Caption("Label",levels.transform,"LEVELS",32,Paper,Vector2.zero);
            Stars(card.transform, "Rating", 860, 217);
            CreateMap(safe,game);
            new GameObject("Event System", typeof(EventSystem), typeof(StandaloneInputModule));
            Wire(hud, ("safeArea", safe), ("score", score), ("best", best), ("guidance", guidance),
                ("overlayTitle", title), ("overlayBody", body), ("actionLabel", primaryLabel), ("soundLabel", soundLabel),
                ("level", level), ("progress", progress.rectTransform), ("pauseButton", pause.gameObject), ("overlay", overlay), ("toastGroup", toastGroup), ("toast", toast));
            return hud;
        }

        private static Text Caption(string name, Transform parent, string value, int size, Color tint, Vector2 pos)
        {
            return Label(name,parent,value,size,tint,FontStyle.Bold,TextAnchor.MiddleCenter,Center,pos,new Vector2(212,70));
        }

        private static void Stars(Transform parent,string name,float y,float size)
        {
            RectTransform group=Box(name,parent,Center,new Vector2(0,y),new Vector2(4*size,size));
            Sprite star=FoundryArt.Medal(3);
            for(int i=0;i<3;i++)
                Plate("Star "+i,group,Center,new Vector2((i-1)*size*1.17f,i==1?size*.14f:0),Vector2.one*size,Paper,star).type=Image.Type.Simple;
        }

        private static void CreateDeck(RectTransform safe, FoundryGame game)
        {
            var deck=Box("Powers",safe,Bottom,new Vector2(0,156),new Vector2(896,239));
            string[] names={"Freeze","Align","Shield"};
            UnityAction[] actions={game.Freeze,game.AutoAlign,game.Shield};
            for(int i=0;i<3;i++)
            {
                var button=Action(names[i],deck,Center,new Vector2((i-1)*283,13),Vector2.one*164,Color.white,actions[i]);
                button.image.sprite=FoundryArt.Medal(i);
                button.image.type=Image.Type.Simple;
                var label=Caption("State",button.transform,names[i].ToUpperInvariant(),29,Paper,new Vector2(0,-105));
                label.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(0,-3);
            }
            deck.gameObject.SetActive(false);
            var line=Plate("Deadline",safe,Bottom,new Vector2(0,262),new Vector2(448,12),new Color32(255,96,125,255),null);
            line.rectTransform.localScale=new Vector3(0,1,1);
            var count=Label("Count",safe,"0 / 5",30,Mint,FontStyle.Bold,TextAnchor.MiddleLeft,Top,new Vector2(-329,-140),new Vector2(267,44));
            count.raycastTarget=false;
        }

        private static void CreateMap(RectTransform safe, FoundryGame game)
        {
            var map=Plate("Worlds",safe,Bottom,new Vector2(0,365),new Vector2(966,620),new Color32(20,24,58,247),panel).rectTransform;
            Caption("World",map,"",30,Mint,new Vector2(0,248));
            Caption("Name",map,"",62,Paper,new Vector2(0,167));
            for(int i=0;i<2;i++)
            {
                var button=Action(i==0?"Previous":"Next",map,Center,new Vector2(i==0?-383:383,189),Vector2.one*115,Slate,null);
                UnityEventTools.AddIntPersistentListener(button.onClick,game.ChangePage,i==0?-1:1);
                Caption("Arrow",button.transform,i==0?"<":">",53,Mint,Vector2.zero);
            }
            for(int i=0;i<FoundryJourney.PerWorld;i++)
            {
                var slot=Action("Level "+i,map,Center,new Vector2((i-2)*180,-21),new Vector2(164,174),Slate,null);
                Caption("Number",slot.transform,"",53,Paper,new Vector2(0,24));
                Stars(slot.transform,"Rating",-43,37);
            }
            Caption("Help",map,"",28,Mist,new Vector2(0,-153));
            var back=Action("Back",map,Center,new Vector2(0,-233),new Vector2(306,85),Mint,game.CloseLevels);
            Caption("Label",back.transform,"BACK",32,Ink,Vector2.zero);
            map.gameObject.SetActive(false);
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
            if (callback != null) UnityEventTools.AddPersistentListener(button.onClick, callback);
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
