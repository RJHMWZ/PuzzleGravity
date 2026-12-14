using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PrismFoundry.Editor
{
    internal static class JourneyCheck
    {
        [MenuItem("Prism Foundry/Validate Campaign")]
        public static void Run()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<FoundryTuning>(FoundryArt.Generated + "/Game Tuning.asset");
            if (!tuning) throw new InvalidOperationException("Missing Game Tuning");
            string error = tuning.ValidationError();
            if (error != null) throw new InvalidOperationException(error);
            var routes = new HashSet<string>();
            var board = new FoundryBoard(tuning);
            var retry = new FoundryBoard(tuning);
            int count = 0;
            for (int level = 1; level <= FoundryJourney.Last; level++)
            {
                string route = FoundryJourney.Route(level);
                if (string.IsNullOrEmpty(FoundryJourney.Title(level)) || string.IsNullOrEmpty(route)
                    || !routes.Add(route) || route.Trim('r','l','R','L').Length > 0)
                    throw new InvalidOperationException("Invalid or repeated route at level " + level);
                int goal = tuning.Goal(level);
                board.StartLevel(level);
                retry.StartLevel(level);
                float angle = 0;
                for (int gate = 0; gate < goal; gate++)
                {
                    var drop = board.Next(gate);
                    var repeat = retry.Next(gate);
                    float turn = drop.shape.AngleError(angle,drop.gateAngle);
                    angle += turn;
                    if (drop.shape != repeat.shape || drop.gateAngle != repeat.gateAngle
                        || !(tuning.Duration(level,gate) > 0f)
                        || !(Mathf.Abs(drop.shape.AngleError(angle,drop.gateAngle)) <= tuning.fitTolerance))
                        throw new InvalidOperationException($"Invalid drop at level {level}, gate {gate+1}");
                    count++;
                }
            }
            Debug.Log($"Campaign OK: {FoundryJourney.WorldCount} worlds, {routes.Count} levels, {count} gates.");
        }
    }
}
