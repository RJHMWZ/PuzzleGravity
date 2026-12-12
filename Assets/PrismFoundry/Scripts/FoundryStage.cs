using UnityEngine;

namespace PrismFoundry
{
    public sealed class FoundryStage : MonoBehaviour
    {
        public const float StartHeight = 3.58f;
        private const float Spacing = 3.8f;
        private static readonly int TintId = Shader.PropertyToID("_Color");
        private static readonly int GlowId = Shader.PropertyToID("_Glow");
        private static readonly Color Porcelain = new Color32(219, 235, 255, 255);
        private static readonly Color Shadow = new Color32(10, 16, 46, 255);

        [SerializeField] private Camera stageCamera;
        [SerializeField] private MeshFilter key;
        [SerializeField] private MeshFilter[] gates;
        [SerializeField] private MeshRenderer[] inlays;
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private AudioSource speaker;
        [SerializeField] private MeshRenderer sky;

        private FoundryTuning tuning;
        private FoundryBoard.Drop[] queue;
        private MeshRenderer[] plates;
        private MeshRenderer keyRenderer;
        private MaterialPropertyBlock properties;
        private Transform cameraTransform;
        private Vector3 cameraHome;
        private float lastAspect;
        private float baseFov;
        private float lastWave = -1f;
        private float pulseAge;
        private float impulse;
        private float travel;
        private float skyTime;
        private static readonly int TravelId = Shader.PropertyToID("_Travel");

        public FoundryBoard.Drop Current => queue[0];

        public string Prepare(FoundryTuning settings)
        {
            // A scene opened before script reload may retain the previous serialized layout.
            // Only fill missing references, scoped to this chamber, once at startup.
            if (!stageCamera) stageCamera = GetComponentInChildren<Camera>(true);
            if (!key) key = transform.Find("Falling Key")?.GetComponent<MeshFilter>();
            if (!sky && stageCamera) sky = stageCamera.transform.Find("Star Tunnel")?.GetComponent<MeshRenderer>();
            if (!sparks) sparks = transform.Find("Crystal Sparks")?.GetComponent<ParticleSystem>();
            if (!speaker) speaker = transform.Find("Feedback Audio")?.GetComponent<AudioSource>();

            if (!stageCamera || !sky || !sparks || !speaker)
                return "Check Game Camera, Star Tunnel, Crystal Sparks and Feedback Audio.";
            if (!key || !key.TryGetComponent(out keyRenderer))
                return "Falling Key requires a MeshFilter and MeshRenderer.";

            if (gates == null || gates.Length == 0)
                gates = new MeshFilter[4];
            if (inlays == null || inlays.Length != gates.Length)
                System.Array.Resize(ref inlays, gates.Length);
            plates = new MeshRenderer[gates.Length];
            for (int i = 0; i < gates.Length; i++)
            {
                if (!gates[i]) gates[i] = transform.Find($"Portal {i + 1}")?.GetComponent<MeshFilter>();
                if (gates[i] && !inlays[i])
                    inlays[i] = gates[i].transform.Find("Inlay")?.GetComponent<MeshRenderer>();
                if (!gates[i] || !gates[i].TryGetComponent(out plates[i]) || !inlays[i])
                    return $"Check Portal {i + 1}, its mesh components and Inlay.";
            }
            tuning = settings;
            properties = new MaterialPropertyBlock();
            cameraTransform = stageCamera.transform;
            cameraHome = cameraTransform.localPosition;
            queue = new FoundryBoard.Drop[gates.Length];
            return null;
        }

        public void ResetRun(FoundryBoard board)
        {
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            speaker.Stop();
            impulse = pulseAge = travel = 0f;
            for (int i = 0; i < queue.Length; i++)
                queue[i] = board.Next(i);
            Bind(1f);
            Tick(0f);
        }

        public void Advance(FoundryBoard board, int passed)
        {
            for (int i = 1; i < queue.Length; i++)
                queue[i - 1] = queue[i];
            queue[queue.Length - 1] = board.Next(passed + queue.Length - 1);
            Bind(.74f);
        }

        private void Bind(float spawnScale)
        {
            for (int i = 0; i < queue.Length; i++)
            {
                FoundryBoard.Drop drop = queue[i];
                gates[i].sharedMesh = drop.shape.gate;
                gates[i].transform.localRotation = Quaternion.Euler(0f, 90f * (drop.orientation + drop.offset), 0f);
            }
            key.sharedMesh = Current.shape.piece;
            key.transform.localRotation = Quaternion.Euler(0f, Current.orientation * 90f, 0f);
            Tint(keyRenderer, Current.color, .2f);
            PlaceKey(StartHeight, spawnScale);
            MoveStack(0f);
        }

        public void Rotate(float offset)
        {
            gates[0].transform.localRotation = Quaternion.Euler(0f, Current.orientation * 90f + offset, 0f);
        }

        public void PlaceKey(float y, float scale)
        {
            key.transform.localPosition = Vector3.up * y;
            Vector3 size = Vector3.one * Mathf.Max(.001f, scale);
            if (key.transform.localScale != size) key.transform.localScale = size;
        }

        public void ShowFit(bool aligned)
        {
            Tint(inlays[0], aligned ? new Color32(58, 255, 206, 255) : Current.color, aligned ? .85f : .25f);
            Tint(plates[0], aligned ? new Color32(183, 255, 232, 255) : Porcelain, aligned ? .26f : .1f);
        }

        public void Pass(float t)
        {
            float lift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.23f, 1f, t));
            PlaceKey(.28f - t * 2.6f, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.19f, .56f, t)));
            // The passing plate keeps its aligned tint until it disappears.
            if (lift > 0f) MoveStack(lift, 1);
            gates[0].transform.localScale = Vector3.one * Mathf.Max(.001f, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.24f, .63f, t)));
            travel = t >= 1f ? 0f : Mathf.Sin(t * Mathf.PI);
        }

        private void MoveStack(float progress, int first = 0)
        {
            for (int i = first; i < gates.Length; i++)
            {
                float depth = Mathf.Max(0f, i - progress);
                Transform plate = gates[i].transform;
                plate.localPosition = Vector3.down * (depth * Spacing);
                plate.localScale = Vector3.one / (1f + .55f * depth);
                float fog = 1f - Mathf.Exp(-depth * 1.05f);
                Tint(plates[i], Color.Lerp(Porcelain, Shadow, fog), .1f);
                Tint(inlays[i], Color.Lerp(queue[i].color, Shadow, fog), .26f);
            }
        }

        public void Fail(float t)
        {
            PlaceKey(.28f + Mathf.Sin(t * Mathf.PI) * .53f, 1f - t * .08f);
            Tint(keyRenderer, Color.Lerp(Current.color, new Color32(255, 60, 93, 255), t), .24f);
            Tint(plates[0], Color.Lerp(Porcelain, new Color32(244, 136, 164, 255), t), .1f);
        }

        private void Tint(MeshRenderer target, Color color, float glow)
        {
            properties.Clear();
            properties.SetColor(TintId, color);
            properties.SetFloat(GlowId, glow);
            target.SetPropertyBlock(properties);
        }

        public void Impact(bool success, int chain)
        {
            impulse = success ? .7f : 1.45f;
            pulseAge = 0f;
            if (!success) Play(tuning.landingSound, .55f);
            Play(success ? tuning.clearSound : tuning.failSound, 1f, success ? 1f + .055f * chain : 1f);
            Color color = success ? Current.color : new Color32(255, 71, 109, 255);
            for (int i = 0; i < tuning.sparkCount; i++)
            {
                Vector2 radial = Random.insideUnitCircle.normalized;
                Vector3 direction = new Vector3(radial.x, Random.Range(.15f, 1.3f), radial.y);
                var particle = new ParticleSystem.EmitParams
                {
                    position = direction * .6f,
                    velocity = direction * Random.Range(1.5f, 4.8f),
                    startColor = Color.Lerp(color, Color.white, Random.value * .8f),
                    startLifetime = Random.Range(.22f, .57f),
                    startSize = Random.Range(.038f, .11f),
                    rotation = Random.Range(0f, 180f)
                };
                sparks.Emit(particle, 1);
            }
        }

        public void SetMuted(bool muted) => speaker.mute = muted;

        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (speaker.mute || !clip) return;
            speaker.pitch = pitch;
            speaker.PlayOneShot(clip, volume * tuning.soundVolume);
        }

        public void Tick(float dt)
        {
            skyTime += dt * (.7f + travel * 3f);
            properties.Clear();
            properties.SetFloat(TravelId, skyTime);
            sky.SetPropertyBlock(properties);
            float wave = 0f;
            if (impulse > 0f)
            {
                pulseAge += dt;
                wave = Mathf.Max(0f, 1f - pulseAge * 4.7f) * impulse;
                if (wave == 0f) impulse = 0f;
            }
            float aspect = Mathf.Clamp(stageCamera.aspect, .28f, .5625f);
            if (wave == 0f && lastWave == 0f && aspect == lastAspect) return;
            if (aspect != lastAspect)
            {
                lastAspect = aspect;
                baseFov = 2f * Mathf.Rad2Deg * Mathf.Atan(.23f / aspect);
            }
            lastWave = wave;
            cameraTransform.localPosition = wave == 0f ? cameraHome :
                cameraHome + cameraTransform.localRotation * new Vector3(Mathf.Sin(pulseAge * 86f),
                    Mathf.Sin(pulseAge * 119f) * .56f, 0f) * (wave * tuning.cameraShake);
            stageCamera.fieldOfView = baseFov - wave * tuning.cameraZoom;
        }
    }
}
