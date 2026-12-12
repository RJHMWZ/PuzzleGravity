using System;
using UnityEngine;

namespace PrismFoundry
{
    [Serializable]
    public sealed class FoundryShape
    {
        public string name;
        public Mesh piece;
        public Mesh gate;
        [Range(1, 4)] public int symmetryPeriod = 4;
        [Min(0f)] public float weight = 1f;

        public bool Fits(int quarterTurns) => quarterTurns % Mathf.Clamp(symmetryPeriod, 1, 4) == 0;

        public int MinimumTurns(int quarterTurns)
        {
            for (int turns = 0; turns <= 2; turns++)
                if (Fits(quarterTurns + turns) || Fits(quarterTurns - turns))
                    return turns;
            return 2;
        }
    }

    public sealed class FoundryBoard
    {
        public struct Drop
        {
            public FoundryShape shape;
            public int orientation;
            public int offset;
            public Color color;
        }

        private readonly FoundryTuning tuning;
        private readonly System.Random random = new System.Random();
        private int previous = -1;

        public FoundryBoard(FoundryTuning tuning) => this.tuning = tuning;

        public Drop Next(int index)
        {
            if (index == 0) previous = -1;
            float total = 0f;
            for (int i = 0; i < tuning.shapes.Length; i++)
                if (i != previous)
                    total += Mathf.Max(0f, tuning.shapes[i].weight);

            int chosen = Mathf.Max(0, previous);
            float pick = (float)random.NextDouble() * total;
            for (int i = 0; i < tuning.shapes.Length; i++)
            {
                if (i == previous || tuning.shapes[i].weight <= 0f)
                    continue;
                chosen = i;
                pick -= tuning.shapes[i].weight;
                if (pick < 0f)
                    break;
            }

            // Start with a one-turn example. A symmetric piece never starts in a solved pose.
            if (index == 0 && tuning.shapes[0].weight > 0f)
                chosen = 0;
            previous = chosen;
            FoundryShape shape = tuning.shapes[chosen];
            int offset = index == 0 ? 1 : random.Next(1, shape.symmetryPeriod);
            return new Drop
            {
                shape = shape,
                orientation = index == 0 ? 0 : random.Next(4),
                offset = offset,
                color = tuning.palette[index % tuning.palette.Length]
            };
        }
    }
}
