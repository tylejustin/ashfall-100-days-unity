using UnityEngine;

namespace Ashfall.Runtime
{
    /// <summary>
    /// Optional prefab-override slots for local Unity/unityMCP art upgrades.
    /// Leave any slot empty to fall back automatically to procedural URP meshes.
    /// </summary>
    [CreateAssetMenu(fileName = "AshfallVisualConfig", menuName = "Ashfall/Visual Config")]
    public class AshfallVisualConfig : ScriptableObject
    {
        [Header("Survivor Prefab Overrides (Optional)")]
        public GameObject heroPrefab;
        public GameObject survivorPrefab;

        [Header("Enemy Prefab Overrides (Optional)")]
        public GameObject zombiePrefab;
        public GameObject monsterPrefab;
        public GameObject raiderPrefab;
        public GameObject houndPrefab;
        public GameObject stalkerPrefab;
        public GameObject alienTrooperPrefab;
        public GameObject alienDronePrefab;
        public GameObject alienTripodPrefab;

        [Header("Environment Prefab Overrides (Optional)")]
        public GameObject clinicLandmarkPrefab;
        public GameObject disruptorPrefab;

        [Header("Camera & Simulation Tuning")]
        public float defaultOrthoSize = 15.0f;
        public float minOrthoSize = 7.0f;
        public float maxOrthoSize = 32.0f;
        public float actorMoveSpeed = 3.8f;
        public float enemyMoveSpeed = 2.6f;

        [Header("Day / Scenario Sky Tints")]
        public Color zombieSkyTint = new Color(0.56f, 0.62f, 0.56f);
        public Color monsterSkyTint = new Color(0.56f, 0.44f, 0.66f);
        public Color disasterSkyTint = new Color(0.68f, 0.62f, 0.54f);
        public Color alienSkyTint = new Color(0.38f, 0.58f, 0.68f);

        public GameObject GetEnemyPrefab(string kind)
        {
            if (kind == "zombies") return zombiePrefab;
            if (kind == "monsters") return monsterPrefab;
            if (kind == "raiders") return raiderPrefab;
            if (kind == "hounds") return houndPrefab;
            if (kind == "stalkers") return stalkerPrefab;
            if (kind == "aliens_trooper") return alienTrooperPrefab;
            if (kind == "aliens_drone") return alienDronePrefab;
            if (kind == "aliens_tripod") return alienTripodPrefab;
            return null;
        }

        public Color GetScenarioSky(string scenarioId)
        {
            if (scenarioId == "monsters") return monsterSkyTint;
            if (scenarioId == "disasters") return disasterSkyTint;
            if (scenarioId == "aliens") return alienSkyTint;
            return zombieSkyTint;
        }
    }
}
