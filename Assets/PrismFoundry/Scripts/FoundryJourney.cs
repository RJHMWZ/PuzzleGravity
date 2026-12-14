using UnityEngine;

namespace PrismFoundry
{
    public static class FoundryJourney
    {
        public const int PerWorld = 5;
        public const int WorldCount = 10;
        public const int Last = PerWorld * WorldCount;
        private const string Prefix = "PrismDrift.Journey.";
        private static readonly string[] Worlds =
        {
            "Aurora Reef", "Laser Highway", "Solar Eclipse", "Glass Garden", "The Watcher",
            "Event Horizon", "Scarlet Moon", "Neon Tunnel", "Bubble Tide", "Clockwork Sky"
        };

        // Five routes per sky. Each letter is a gate. Uppercase calls for a longer
        // turn, relative to the current shape's symmetry, from the previous target.
        private static readonly string[] Routes =
        {
            "rrrll", "lllrr", "rlrlrl", "rrllrr", "rlRlrL",
            "llrrll", "rrLrrL", "llRllR", "rLrlRlr", "RlrLlrl",
            "RrrLll", "lRlrLr", "rllRllr", "LrlRlrl", "rrLLrrLL",
            "rlRrlLl", "lrLlrRr", "rLrRlLr", "RllRllRl", "RlrLLrlR",
            "RrLlRrL", "LlRrLlR", "rRlLrRlL", "LrrlRllr", "RlLrRrLlR",
            "rrRllLrr", "llLrrRll", "RrRLlLRr", "lrRLrlLRr", "RLRrlLRLl",
            "LrLlRlRr", "RRllLLrr", "lRLrrLRll", "RrlLRlrRL", "rLLrRllRRl",
            "RlRlLrLr", "lRRlLrrLl", "RrLLrRllR", "LRlrRLrlR", "RlRLLrLRlr",
            "LrlRrLlRl", "RlLLrRrlLR", "rRLLrLRRll", "LLrRlRRlLr", "RrLlLRrLlR",
            "RRlLLrRRlL", "LrrLLRllRR", "RlRLlRLrLR", "LRRllRLLrr", "RLRrLLrlRL"
        };

        public static int World(int level) => (level - 1) / PerWorld;
        public static string Route(int level) => Routes[level-1];
        public static string Title(int level) => Worlds[World(level)];
        public static int Unlocked
        {
            get
            {
                int open = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Open", 1), 1, Last);
                // A completed save from the old campaign was capped at level 24.
                return open == 24 && Stars(24) > 0 ? 25 : open;
            }
        }
        public static int Stars(int level) => PlayerPrefs.GetInt(Prefix + "Stars." + level, 0);
        public static int Best(int level) => PlayerPrefs.GetInt(Prefix + "Best." + level, 0);

        public static int Complete(int level, int score, int perfect, int goal)
        {
            int stars = perfect == goal ? 3 : perfect * 5 >= goal * 3 ? 2 : 1;
            PlayerPrefs.SetInt(Prefix + "Stars." + level, Mathf.Max(stars, Stars(level)));
            PlayerPrefs.SetInt(Prefix + "Best." + level, Mathf.Max(score, Best(level)));
            PlayerPrefs.SetInt(Prefix + "Open", Mathf.Max(Unlocked, Mathf.Min(level + 1, Last)));
            PlayerPrefs.Save();
            return stars;
        }
    }
}
