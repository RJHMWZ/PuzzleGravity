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

        [Header("Tempo")]
        [Min(1)] public int gatesPerLevel = 6;
        [Min(.3f)] public float firstDropSeconds = 4.2f;
        [Min(.3f)] public float dropSeconds = 2.55f;
        [Min(.3f)] public float fastestDropSeconds = .94f;
        [Min(1)] public int dropsToMaximumSpeed = 46;
        public AnimationCurve speedCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Min(1f)] public float turnDegreesPerSecond = 610f;
        [Min(.04f)] public float minimumTurnTime = .115f;
        [Min(.12f)] public float clearTime = .52f;
        [Min(.12f)] public float failTime = .45f;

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

        public string ValidationError()
        {
            if (shapes == null || shapes.Length == 0) return "Game Tuning has no shapes.";
            if (palette == null || palette.Length == 0) return "Game Tuning has no colors.";
            if (speedCurve == null || gatesPerLevel < 1 || turnDegreesPerSecond <= 0f ||
                firstDropSeconds <= 0f || dropSeconds <= 0f || fastestDropSeconds <= 0f ||
                clearTime <= 0f || failTime <= 0f) return "Check the tempo settings in Game Tuning.";
            bool hasShape = false;
            for (int i = 0; i < shapes.Length; i++)
            {
                var shape = shapes[i];
                if (shape == null) return $"Game Tuning is missing shape {i + 1}.";
                if (shape.weight <= 0f) continue;
                if (!shape.gate || !shape.piece) return $"Missing mesh for shape {i + 1} ({shape.name}).";
                if (shape.symmetryPeriod != 2 && shape.symmetryPeriod != 4)
                    return $"Shape {i + 1} requires symmetry period 2 or 4.";
                hasShape = true;
            }
            return hasShape ? null : "Enable at least one shape in Game Tuning.";
        }

        public float Duration(int passed)
        {
            if (passed == 0) return firstDropSeconds;
            float progress = Mathf.Clamp01((float)passed / Mathf.Max(1, dropsToMaximumSpeed));
            return Mathf.Lerp(dropSeconds, fastestDropSeconds, speedCurve.Evaluate(progress));
        }
    }
}
