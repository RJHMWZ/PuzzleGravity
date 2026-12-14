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
        [Tooltip("For curved pieces, number of equal rotations in a full turn. Leave at zero for grid shapes.")]
        [Range(0,6)] public int radialOrder;
        public float Period => radialOrder > 0 ? 360f / radialOrder : 90f * symmetryPeriod;
        [Min(0f)] public float weight = 1f;

        // Period is stored in quarter turns for compatibility with existing shape assets.
        public float AngleError(float pieceAngle, float gateAngle)
        {
            float period = Period;
            return Mathf.Repeat(gateAngle - pieceAngle + period * .5f, period) - period * .5f;
        }
    }

    public sealed class FoundryBoard
    {
        public struct Drop
        {
            public FoundryShape shape;
            public float gateAngle;
            public Color color;
            public int finish;
        }

        private readonly FoundryTuning tuning;
        private System.Random random;
        private int level;
        private string route;
        private float lastAngle;
        private int previous = -1;
        private readonly bool[] dealt;

        public FoundryBoard(FoundryTuning tuning)
        {
            this.tuning = tuning;
            dealt = new bool[tuning.shapes.Length];
        }

        public void StartLevel(int number)
        {
            level = number;
            route = FoundryJourney.Route(number);
            random = new System.Random(7127 + number * 104729);
            previous = -1;
            Array.Clear(dealt, 0, dealt.Length);
            lastAngle = 0f;
        }

        private int Pick(bool curved, bool matchFamily)
        {
            int choice = -1;
            float total = 0f;
            for (int i = 0; i < tuning.shapes.Length; i++)
            {
                var item = tuning.shapes[i];
                if (dealt[i] || previous == i || item.weight <= 0f ||
                    (matchFamily && curved != (item.radialOrder > 0))) continue;
                total += item.weight;
                if (random.NextDouble() * total < item.weight) choice = i;
            }
            return choice;
        }

        public Drop Next(int index)
        {
            // Alternate outline families and exhaust the weighted bag before repeating.
            bool curved = previous < 0 ? level % 2 == 0 : tuning.shapes[previous].radialOrder == 0;
            int chosen = index == 0 && level == 1 && tuning.shapes[0].weight > 0f ? 0 : Pick(curved,true);
            if (chosen < 0) chosen = Pick(curved,false);
            if (chosen < 0)
            {
                Array.Clear(dealt, 0, dealt.Length);
                chosen = Pick(curved,true);
                if (chosen < 0) chosen = Pick(curved,false);
                if (chosen < 0) chosen = previous;
            }
            dealt[chosen] = true;
            previous = chosen;
            FoundryShape shape = tuning.shapes[chosen];
            char turn = route[index % route.Length];
            bool wide = turn == 'L' || turn == 'R';
            float limit = Mathf.Min(68f + (level-1)*3f, shape.Period * .5f);
            float middle = Mathf.Lerp(20f,limit,.48f);
            float roll = (float)random.NextDouble();
            float delta = wide ? Mathf.Lerp(middle,limit,roll) : Mathf.Lerp(20f,middle,roll);
            lastAngle = index == 0 && level == 1 ? 38f :
                Mathf.Repeat(lastAngle + (turn == 'R' || turn == 'r' ? delta : -delta), 360f);
            return new Drop
            {
                shape = shape,
                gateAngle = lastAngle,
                finish = (level - 1 + index + (index / 6) * 2) % 6,
                color = tuning.palette[(index + level - 1 + (level-1)/3) % tuning.palette.Length]
            };
        }
    }
}
