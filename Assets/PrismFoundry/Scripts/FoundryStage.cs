using UnityEngine;

namespace PrismFoundry
{
    public sealed class FoundryStage : MonoBehaviour
    {
        public const float Spacing = 13f;
        public const float ContactHeight = -.275f;
        public const float CameraPitch = 70f;
        public const float FieldOfView = 46f;
        public static readonly Vector3 CameraPosition = new Vector3(0f, 8.7f, -4.02f);
        private static readonly int TintId = Shader.PropertyToID("_Color");
        private static readonly int GlowId = Shader.PropertyToID("_Glow");
        private static readonly Color Porcelain = new Color32(219, 235, 255, 255);

        [SerializeField] private Camera stageCamera;
        [SerializeField] private MeshFilter key;
        [SerializeField] private MeshFilter[] gates;
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private AudioSource speaker;
        [SerializeField] private MeshRenderer sky;

        private static readonly int FinishId = Shader.PropertyToID("_Finish");
        private static readonly int InkId = Shader.PropertyToID("_Ink");
        private FoundryFracture brokenPiece, brokenGate;
        private AudioSource impacts;
        private FoundryTuning tuning;
        private FoundryBoard.Drop[] queue;
        private MeshRenderer[] plates;
        private MeshRenderer keyRenderer;
        private MaterialPropertyBlock properties;
        private Transform cameraTransform;
        private Vector3 cameraHome;
        private float lastAspect;
        private float spacing;
        private float lift;
        private float reveal;
        private float lastWave = -1f;
        private float pulseAge;
        private float impulse;
        private float travel;
        private float skyTime;
        private int world, variation, remaining;
        // Chamber.shader has ten chapter skies plus a bonus jellyfish sky.
        private const int SkyCount = 11;
        private readonly int[] skyDeck = new int[SkyCount - 1];
        private readonly System.Random skyRandom = new System.Random();
        private int skiesLeft, previousSky, previewPage = -1;
        private float skyProgress = 1f, skyStrength;
        private static readonly int PortalId = Shader.PropertyToID("_Portal");
        private float energy, pulse, victory;
        private bool shield, ice, failed;
        private Color pulseColor;
        private static readonly int SceneId = Shader.PropertyToID("_Scene");
        private static readonly int EffectId = Shader.PropertyToID("_Effect");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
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
                gates = new MeshFilter[transform.Find("Portal 5") ? 5 : 4];
            plates = new MeshRenderer[gates.Length];
            for (int i = 0; i < gates.Length; i++)
            {
                if (!gates[i]) gates[i] = transform.Find($"Portal {i + 1}")?.GetComponent<MeshFilter>();
                if (!gates[i] || !gates[i].TryGetComponent(out plates[i]))
                    return $"Check Portal {i + 1} and its mesh components.";
                // Older open scenes may still contain the circular outline.
                Transform ring = gates[i].transform.Find("Inlay");
                if (ring) ring.gameObject.SetActive(false);
                gates[i].transform.localScale = Vector3.one;
            }
            tuning = settings;
            stageCamera.allowHDR = false;
            brokenPiece = new FoundryFracture(transform, "Piece shards", keyRenderer.sharedMaterial);
            brokenGate = new FoundryFracture(transform, "Gate shards", plates[0].sharedMaterial);
            impacts = speaker.gameObject.AddComponent<AudioSource>();
            impacts.playOnAwake = false;
            impacts.spatialBlend = 0f;
            properties = new MaterialPropertyBlock();
            cameraTransform = stageCamera.transform;
            cameraTransform.localRotation = Quaternion.Euler(CameraPitch, 0f, 0f);
            key.transform.localPosition = Vector3.zero;
            key.transform.localScale = Vector3.one;
            sparks.transform.localPosition = Vector3.zero;
            queue = new FoundryBoard.Drop[gates.Length];
            return null;
        }

        public void SetLevel(int level, int goal)
        {
            sky.enabled = true;
            previewPage = -1;
            previousSky = world = FoundryJourney.World(level);
            skyProgress = 1f;
            skiesLeft = 0;
            variation = (level - 1) % FoundryJourney.PerWorld;
            remaining = goal;
            pulse = energy = victory = 0f;
            shield = ice = failed = false;
            keyRenderer.enabled = true;
        }

        public void Preview(int page)
        {
            // The title artwork covers the whole screen. Skip the procedural sky beneath it.
            sky.enabled = page >= 0;
            previewPage = page;
            victory = pulse = 0f;
            ice = shield = false;
            energy = 0f;
            ClearDebris();
            SetVisible(false);
        }

        public void ClosePreview(bool show)
        {
            previewPage = -1;
            SetVisible(show);
            // A paused game skips Tick until resume. Restore its sky immediately.
            Tick(0f);
        }

        private void RevealSky(int chain, bool finale)
        {
            // Draw without replacement, independently of piece generation and particles.
            if (skiesLeft == 0)
            {
                for (int i = 0; i < SkyCount; i++)
                    if (i != world) skyDeck[skiesLeft++] = i;
            }

            int pick = skyRandom.Next(skiesLeft);
            previousSky = world;
            world = skyDeck[pick];
            skyDeck[pick] = skyDeck[--skiesLeft];
            skyProgress = 0f;
            skyStrength = tuning.skyRimIntensity * (finale ? 1.25f : .76f + .06f * Mathf.Min(chain, 5));
        }

        private void SetVisible(bool show)
        {
            keyRenderer.enabled = show && !failed;
            for (int i = 0; i < plates.Length; i++) plates[i].enabled = show && i < remaining;
        }

        public void SetCharge(int combo, bool shielded, bool frozen)
        {
            energy = Mathf.Clamp01((float)combo / Mathf.Max(1, tuning.maxChain));
            shield = shielded;
            ice = frozen;
        }

        public void Power(int tool)
        {
            pulseColor = tool == 0 ? new Color32(75, 215, 255, 255) :
                tool == 1 ? new Color32(224, 145, 255, 255) : new Color32(255, 190, 55, 255);
            pulse = 1f;
            Play(tuning.powerSound ? tuning.powerSound : tuning.turnSound, .85f, .85f + .18f * tool);
        }

        public void Celebrate()
        {
            victory = 1f;
            ice = shield = false;
            pulseColor = Current.color;
            pulse = 1f;
            impulse = 1.6f;
            SetVisible(false);
            Burst(Current.color, Mathf.Min(72, tuning.sparkCount * 2), 1.6f);
            Play(tuning.winSound ? tuning.winSound : tuning.clearSound);
        }

        private void ClearDebris()
        {
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            brokenPiece.Clear();
            brokenGate.Clear();
            impacts.Stop();
        }

        public void ResetRun(FoundryBoard board)
        {
            ClearDebris();
            speaker.Stop();
            impulse = pulseAge = travel = 0f;
            for (int i = 0; i < queue.Length && i < remaining; i++)
                queue[i] = board.Next(i);
            Bind();
            reveal = 1f;
            key.transform.localScale = Vector3.one;
            Tick(0f);
        }

        public void Advance(FoundryBoard board, int passed)
        {
            remaining--;
            for (int i = 1; i < queue.Length && i <= remaining; i++)
                queue[i - 1] = queue[i];
            if (remaining >= queue.Length)
                queue[queue.Length - 1] = board.Next(passed + queue.Length - 1);
            Bind();
            reveal = 0f;
            key.transform.localScale = Vector3.one * .001f;
        }

        private void Bind()
        {
            for (int i = 0; i < queue.Length; i++)
            {
                plates[i].enabled = i < remaining;
                if (i >= remaining) continue;
                gates[i].sharedMesh = queue[i].shape.gate;
                gates[i].transform.localRotation = Quaternion.Euler(0f, queue[i].gateAngle, 0f);
                if (i > 0) Coat(plates[i], queue[i], true, 0, 0);
            }
            key.sharedMesh = Current.shape.piece;
            Rise(0f);
        }

        public void RotatePiece(float degrees) =>
            key.transform.localRotation = Quaternion.Euler(0f, degrees, 0f);

        // The camera follows the player. Actual depth provides all foreshortening.
        // At lift 1 the second gate occupies exactly the next first gate's starting pose.
        public void Rise(float progress)
        {
            lift = progress;
            for (int i = 0; i < gates.Length && i < remaining; i++)
                gates[i].transform.localPosition = Vector3.up * (ContactHeight - spacing * (i + 1 - lift));
        }

        public void ShowFit(bool aligned)
        {
            Coat(keyRenderer, Current, false, aligned ? 1f : 0f, 0);
            Coat(plates[0], Current, true, aligned ? 1f : 0f, 0);
        }

        public void Insert(float progress, float angle, float nextLift)
        {
            // Keep the rest of the queue moving while the current piece settles.
            Rise(1f + nextLift);
            // Close the tolerance gap on the plate, without changing the player's angle.
            float correction = Current.shape.AngleError(angle, Current.gateAngle);
            float t = Mathf.SmoothStep(0f, 1f, progress);
            gates[0].transform.localRotation = Quaternion.Euler(0f, Current.gateAngle - correction * t, 0f);
            gates[0].transform.localPosition = Vector3.up * Mathf.Lerp(ContactHeight, 0f, t);
            float charge = t*t;
            Coat(plates[0], Current, true, 1, charge);
            Coat(keyRenderer, Current, false, 1, charge);
            key.transform.localScale = new Vector3(1f, 1f - .25f * Mathf.Sin(t * Mathf.PI), 1f);
        }

        public void Blocked()
        {
            Coat(plates[0], Current, true, -1, 0);
            Play(tuning.landingSound, .7f);
            impulse = .42f;
            pulseAge = 0f;
        }

        private void Coat(MeshRenderer target, FoundryBoard.Drop drop, bool gate, float fit, float stress)
        {
            properties.Clear();
            properties.SetColor(TintId, gate ? Porcelain : drop.color);
            properties.SetColor(InkId, drop.color);
            properties.SetVector(FinishId, new Vector4(drop.finish, gate ? 1 : 0, fit, stress));
            properties.SetFloat(GlowId, fit > 0 ? .68f : .14f);
            target.SetPropertyBlock(properties);
        }

        public void Impact(bool success, int chain)
        {
            bool finale = success && remaining == 1;
            // BeginPass resets the chain to zero on corrections and assisted passes.
            if (success && chain > 0 && tuning.changeSkyOnPerfect) RevealSky(chain, finale);
            float intensity = 1f + Mathf.Min(chain,5) * .062f + (finale ? .28f : 0f);
            int mode = Current.finish == 1 || Current.finish == 3 ? 2 :
                Current.finish == 2 || Current.finish == 4 ? 1 : 0;
            float force = tuning.fragmentSpeed * intensity;
            float length = tuning.fragmentDuration;
            failed = !success;
            if (failed) Coat(keyRenderer, Current, false, -1, 1);
            brokenPiece.Release(key,keyRenderer,mode,force*1.24f,length,.83f * intensity);
            if (success)
                brokenGate.Release(gates[0],plates[0],mode,force,length,intensity);
            else
                keyRenderer.enabled = false;

            AudioClip clip = mode == 2 ? tuning.splinter : mode == 1 ? tuning.surge : tuning.crunch;
            if (!impacts.mute && clip)
            {
                impacts.pitch = 1f + Mathf.Min(chain,5) * .023f;
                impacts.PlayOneShot(clip, tuning.hitVolume * tuning.soundVolume);
            }
            impulse = success ? 1.16f*intensity : 1.45f;
            pulseAge = 0f;
            travel = success ? 1f : 0f;
            Play(success ? tuning.clearSound : tuning.failSound, .75f, success ? 1f + .055f * chain : 1f);
            Color color = success ? Current.color : new Color32(255, 71, 109, 255);
            pulse = 1f;
            pulseColor = color;
            Burst(color, tuning.sparkCount / 2 + chain * 2, 1f);
        }

        private void Burst(Color color, int count, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 radial = Random.insideUnitCircle.normalized;
                Vector3 direction = new Vector3(radial.x, Random.Range(.15f, 1.3f), radial.y);
                var particle = new ParticleSystem.EmitParams
                {
                    position = new Vector3(radial.x, 0, radial.y) * Random.Range(.38f, .96f),
                    velocity = direction * Random.Range(2.7f, 5.8f) * scale,
                    startColor = Color.Lerp(color, Color.white, Random.Range(.35f, 1f)),
                    startLifetime = Random.Range(.22f, .57f) * scale,
                    startSize = Random.Range(.038f, .115f),
                    rotation = Random.Range(0f, 180f)
                };
                sparks.Emit(particle, 1);
            }
        }

        public void SetMuted(bool muted) => impacts.mute = speaker.mute = muted;

        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (speaker.mute || !clip) return;
            speaker.pitch = pitch;
            speaker.PlayOneShot(clip, volume * tuning.soundVolume);
        }

        public void Tick(float dt)
        {
            brokenPiece.Tick(dt);
            brokenGate.Tick(dt);
            if (reveal < 1f)
            {
                reveal = Mathf.Min(1f, reveal + dt / .23f);
                float t = Mathf.InverseLerp(.19f,1f,reveal);
                float size = 1f - (1f - t) * (1f - t) * (1f - 2.8f*t);
                key.transform.localScale = Vector3.one * Mathf.Max(.001f,size);
            }
            travel = Mathf.MoveTowards(travel, 0f, dt * 5f);
            pulse = Mathf.MoveTowards(pulse, 0f, dt * 1.9f);
            victory = Mathf.MoveTowards(victory, 0f, dt * .64f);
            skyTime += dt * (ice ? .08f : .55f + energy * .56f + travel * 2.5f + victory * 3f);
            properties.Clear();
            properties.SetFloat(TravelId, skyTime);
            bool preview = previewPage >= 0;
            if (!preview && skyProgress < 1f)
                skyProgress = Mathf.Min(1f, skyProgress + dt / Mathf.Max(.01f, tuning.skyTransitionSeconds));
            properties.SetVector(SceneId, new Vector4(preview ? previewPage : world, preview ? 3 : variation,
                energy, tuning.effectIntensity));
            properties.SetVector(PortalId, new Vector4(previousSky, preview ? 1f : skyProgress, skyStrength, 0f));
            properties.SetVector(EffectId, new Vector4(ice ? 1f : 0f, shield ? 1f : 0f, pulse, victory));
            properties.SetColor(FlashId, pulseColor);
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
                float distance = .5625f / aspect;
                cameraHome = CameraPosition * distance;
                spacing = Spacing * distance;
                Rise(lift);
            }
            lastWave = wave;
            cameraTransform.localPosition = wave == 0f ? cameraHome :
                cameraHome + cameraTransform.localRotation * new Vector3(Mathf.Sin(pulseAge * 86f),
                    Mathf.Sin(pulseAge * 119f) * .56f, 0f) * (wave * tuning.cameraShake);
            stageCamera.fieldOfView = FieldOfView - wave * tuning.cameraZoom;
        }
    }
}
