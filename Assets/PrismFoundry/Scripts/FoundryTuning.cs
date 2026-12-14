using UnityEngine;

namespace PrismFoundry
{
    [CreateAssetMenu(menuName = "Prism Foundry/Game Tuning")]
    public sealed class FoundryTuning : ScriptableObject
    {
        [Header("Shapes and colors")]
        public FoundryShape[] shapes;
        public Color[] palette =
        {
            new Color32(255, 155, 67, 255), new Color32(42, 229, 196, 255),
            new Color32(255, 92, 130, 255), new Color32(174, 128, 255, 255),
            new Color32(255, 213, 65, 255), new Color32(60, 193, 255, 255)
        };

        [Header("Journey")]
        [Min(1)] public int firstLevelGates = 5;
        [Tooltip("Maximum number of gates per level")]
        [Min(1)] public int gatesPerLevel = 10;
        [Min(1f)] public float freezeSeconds = 4f;
        [Range(0f, 1f)] public float effectIntensity = .84f;

        [Header("Perfect backgrounds")]
        public bool changeSkyOnPerfect = true;
        [Range(.25f, .75f)] public float skyTransitionSeconds = .52f;
        [Range(0f, 1f)] public float skyRimIntensity = .82f;

        [Header("Tempo")]
        [Min(.3f)] public float firstDropSeconds = 2.2f;
        [Min(.3f)] public float dropSeconds = 1.67f;
        [Min(.3f)] public float fastestDropSeconds = .94f;
        [Min(1)] public int dropsToMaximumSpeed = 107;
        public AnimationCurve speedCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Min(.04f)] public float clearTime = .12f;
        [Min(.12f)] public float failTime = .45f;

        [Header("Rotation and alignment")]
        [Min(1f)] public float dragDegreesPerWidth = 360f;
        [Min(1f)] public float keyboardStartSpeed = 180f;
        [Min(1f)] public float keyboardMaxSpeed = 360f;
        [Min(0f)] public float keyboardAcceleration = 10f;
        [Range(1f, 20f)] public float fitTolerance = 7f;
        [Min(.1f)] public float correctionSeconds = 2f;

        [Header("Score")]
        [Min(0)] public int gatePoints = 10;
        [Min(0)] public int perfectBonus = 5;
        [Min(1)] public int maxChain = 5;

        [Header("Feedback")]
        [Range(0, 100)] public int sparkCount = 32;
        [Range(0f, .15f)] public float cameraShake = .05f;
        [Range(0f, 5f)] public float cameraZoom = 1.35f;
        [Range(0f, 1f)] public float soundVolume = .55f;
        public AudioClip turnSound;
        public AudioClip landingSound;
        public AudioClip clearSound;
        public AudioClip failSound;
        public AudioClip powerSound;
        public AudioClip winSound;

        [Header("Fracture")]
        [Range(.24f,.85f)] public float fragmentDuration = .57f;
        [Range(2f,10f)] public float fragmentSpeed = 5.75f;
        [Range(0f,.08f)] public float impactHold = .042f;
        [Range(0f,1f)] public float hitVolume = .74f;
        public AudioClip crunch;
        public AudioClip splinter;
        public AudioClip surge;

        public string ValidationError()
        {
            if (shapes == null || shapes.Length == 0) return "Game Tuning has no shapes.";
            if (palette == null || palette.Length == 0) return "Game Tuning has no colors.";
            if (dragDegreesPerWidth <= 0f || correctionSeconds <= 0f || fitTolerance <= 0f ||
                keyboardStartSpeed <= 0f || keyboardMaxSpeed < keyboardStartSpeed)
                return "Check rotation and alignment in Game Tuning.";
            if (speedCurve == null || gatesPerLevel < 1 || firstLevelGates < 1 || freezeSeconds <= 0f ||
                firstDropSeconds <= 0f || dropSeconds <= 0f || fastestDropSeconds <= 0f ||
                clearTime <= 0f || failTime <= 0f) return "Check the tempo settings in Game Tuning.";
            bool hasShape = false;
            for (int i = 0; i < shapes.Length; i++)
            {
                var shape = shapes[i];
                if (shape == null) return $"Game Tuning is missing shape {i + 1}.";
                if (shape.weight <= 0f) continue;
                if (!shape.gate || !shape.piece) return $"Missing mesh for shape {i + 1} ({shape.name}).";
                if (shape.symmetryPeriod != 1 && shape.symmetryPeriod != 2 && shape.symmetryPeriod != 4)
                    return $"Shape {i + 1} requires symmetry period 1, 2 or 4.";
                hasShape = true;
            }
            return hasShape ? null : "Enable at least one shape in Game Tuning.";
        }

        public int Goal(int level) => Mathf.Clamp(firstLevelGates +
            FoundryJourney.Route(level).Length - FoundryJourney.Route(1).Length, 1, gatesPerLevel);

        public float Duration(int level, int passed)
        {
            float progress = Mathf.Clamp01(((level - 1) * 2f + passed) / Mathf.Max(1, dropsToMaximumSpeed));
            float duration = Mathf.Lerp(dropSeconds, fastestDropSeconds, speedCurve.Evaluate(progress));
            return passed == 0 ? Mathf.Max(duration, firstDropSeconds - progress * .55f) : duration;
        }
    }
}
