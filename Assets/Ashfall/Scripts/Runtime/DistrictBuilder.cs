using System;
using System.Collections.Generic;
using Ashfall.Sim;
using UnityEngine;

namespace Ashfall.Runtime
{
    public sealed class DistrictBuildResult
    {
        public GameObject Root;
        public TownPhysicsWorld PhysicsWorld;
        public Light CampfireLight;
        public GameObject DisruptorRoot;
        public GameObject DisruptorBeam;
        public GameObject AmbientSaucersRoot;
        public readonly List<Transform> SaucerTransforms = new List<Transform>();
    }

    /// <summary>
    /// Builds the 1 playable 76x76 St. Jude Clinic Crossroads foundation district in URP,
    /// synchronizing EVERY building, vehicle, campfire, tent, prop, tree, and skyline block
    /// to both Unity Physics colliders and TownPhysicsWorld (zero-phasing parity).
    /// </summary>
    public static class DistrictBuilder
    {
        public static DistrictBuildResult Build(TownNode node, WorldState world, UrpMaterialLibrary mats, AshfallVisualConfig cfg, Transform parent)
        {
            var res = new DistrictBuildResult();
            var root = new GameObject("AshfallDistrict_" + (node != null ? node.Name.Replace(" ", "") : "Clinic"));
            if (parent != null) root.transform.SetParent(parent, false);
            res.Root = root;

            string scId = (world != null && world.Scenario != null) ? world.Scenario.Id : "zombies";
            Color groundTint = scId == "aliens"
                ? new Color(0.24f, 0.28f, 0.30f)
                : scId == "monsters"
                    ? new Color(0.26f, 0.24f, 0.29f)
                    : scId == "disasters"
                        ? new Color(0.32f, 0.29f, 0.25f)
                        : new Color(0.27f, 0.29f, 0.26f);

            var solid = new MeshBucketBuilder();
            var glow = new MeshBucketBuilder();
            var physicsParent = new GameObject("SolidColliders").transform;
            physicsParent.SetParent(root.transform, false);

            // 1. Weathered asphalt apron, cross-streets, parking lines, raised sidewalks & central plaza (zero lime-green octagons)
            solid.AddBox(new Vector3(0f, -0.6f, 0f), new Vector3(132f, 1.0f, 132f), new Color(0.16f, 0.17f, 0.18f));
            solid.AddBox(new Vector3(0f, -0.05f, 0f), new Vector3(106f, 0.10f, 106f), groundTint);

            Color asphalt = new Color(0.18f, 0.19f, 0.21f);
            Color sidewalk = new Color(0.40f, 0.40f, 0.38f);
            Color curb = new Color(0.56f, 0.55f, 0.50f);
            Color stripe = new Color(0.76f, 0.72f, 0.58f);
            Color plaza = new Color(0.33f, 0.34f, 0.33f);

            solid.AddBox(new Vector3(0f, 0.03f, 0f), new Vector3(104f, 0.06f, 6.8f), asphalt);
            solid.AddBox(new Vector3(0f, 0.03f, 0f), new Vector3(6.8f, 0.06f, 104f), asphalt);
            solid.AddBox(new Vector3(0f, 0.025f, -28f), new Vector3(102f, 0.05f, 4.4f), asphalt * 1.08f);
            solid.AddBox(new Vector3(0f, 0.025f, 28f), new Vector3(102f, 0.05f, 4.4f), asphalt * 1.08f);
            solid.AddBox(new Vector3(-36f, 0.025f, 0f), new Vector3(4.4f, 0.05f, 102f), asphalt * 1.08f);
            solid.AddBox(new Vector3(36f, 0.025f, 0f), new Vector3(4.4f, 0.05f, 102f), asphalt * 1.08f);

            // Sidewalks & curb trim
            float[,] swBlocks = { { -12.2f, -12.2f }, { 12.2f, -12.2f }, { -12.2f, 12.2f }, { 12.2f, 12.2f } };
            for (int i = 0; i < 4; i++)
            {
                float sx = swBlocks[i, 0], sz = swBlocks[i, 1];
                solid.AddBox(new Vector3(sx, 0.08f, sz), new Vector3(15.8f, 0.14f, 15.8f), sidewalk);
                solid.AddBox(new Vector3(sx, 0.16f, sz + (sz < 0f ? 7.78f : -7.78f)), new Vector3(15.8f, 0.04f, 0.28f), curb);
                solid.AddBox(new Vector3(sx + (sx < 0f ? 7.78f : -7.78f), 0.16f, sz), new Vector3(0.28f, 0.04f, 15.8f), curb);
            }
            solid.AddBox(new Vector3(0f, 0.05f, 0f), new Vector3(12.4f, 0.10f, 12.4f), plaza);

            // Crosswalks & road dashes
            for (int i = -2; i <= 2; i++)
            {
                solid.AddBox(new Vector3(i * 1.15f, 0.07f, -4.4f), new Vector3(0.46f, 0.02f, 1.35f), stripe);
                solid.AddBox(new Vector3(i * 1.15f, 0.07f, 4.4f), new Vector3(0.46f, 0.02f, 1.35f), stripe);
                solid.AddBox(new Vector3(-4.4f, 0.07f, i * 1.15f), new Vector3(1.35f, 0.02f, 0.46f), stripe);
                solid.AddBox(new Vector3(4.4f, 0.07f, i * 1.15f), new Vector3(1.35f, 0.02f, 0.46f), stripe);
            }
            float[] dashes = { 8.5f, 13.5f, 18.5f, 23.5f, 32f, 39f, 45f };
            for (int i = 0; i < dashes.Length; i++)
            {
                float d = dashes[i];
                solid.AddBox(new Vector3(0f, 0.07f, d), new Vector3(0.22f, 0.02f, 1.8f), stripe);
                solid.AddBox(new Vector3(0f, 0.07f, -d), new Vector3(0.22f, 0.02f, 1.8f), stripe);
                solid.AddBox(new Vector3(d, 0.07f, 0f), new Vector3(1.8f, 0.02f, 0.22f), stripe);
                solid.AddBox(new Vector3(-d, 0.07f, 0f), new Vector3(1.8f, 0.02f, 0.22f), stripe);
            }

            // 2. Iconic NW St. Jude Clinic Landmark (optional prefab override!)
            if (cfg != null && cfg.clinicLandmarkPrefab != null)
            {
                GameObject clinicGo = UnityEngine.Object.Instantiate(cfg.clinicLandmarkPrefab, new Vector3(-11.5f, 0.16f, -11.5f), Quaternion.identity, root.transform);
                clinicGo.name = "ClinicLandmark_Prefab";
            }
            else
            {
                BuildClinicLandmark(solid, glow);
            }

            // 3. Five repurposable neighborhood buildings + containers + gas station
            Color wallA = new Color(0.56f, 0.50f, 0.46f);
            Color wallB = new Color(0.46f, 0.48f, 0.52f);
            Color wallC = new Color(0.60f, 0.56f, 0.48f);
            Color wallD = new Color(0.38f, 0.40f, 0.44f);
            Color roofA = new Color(0.28f, 0.26f, 0.26f);
            Color roofB = new Color(0.34f, 0.28f, 0.24f);
            Color winCol = (node != null && node.Effects.PoweredDays > 0) ? new Color(1f, 0.84f, 0.42f) : new Color(0.18f, 0.28f, 0.34f);

            AddBuilding(solid, glow, 14.0f, -12.4f, 7.2f, 6.2f, 5.4f, 0f, wallB, roofA, winCol, 3); // NE Apartments
            AddBuilding(solid, glow, 24.8f, -11.0f, 7.0f, 4.2f, 5.6f, Mathf.PI * 0.5f, wallD, roofB, winCol, 2); // East Warehouse
            solid.AddBox(new Vector3(23.2f, 1.35f, -17.5f), new Vector3(5.6f, 2.3f, 2.4f), new Color(0.54f, 0.28f, 0.22f), 0.05f);
            solid.AddBox(new Vector3(29.0f, 1.35f, -17.2f), new Vector3(5.2f, 2.3f, 2.4f), new Color(0.24f, 0.40f, 0.50f), -0.08f);

            // NW Gas station + canopy + pumps
            solid.AddBox(new Vector3(-23.5f, 1.65f, -12.2f), new Vector3(6.8f, 2.9f, 5.2f), wallC);
            solid.AddBox(new Vector3(-23.5f, 3.65f, -6.2f), new Vector3(7.8f, 0.48f, 3.8f), new Color(0.72f, 0.30f, 0.24f));
            solid.AddBox(new Vector3(-26.5f, 1.9f, -5.8f), new Vector3(0.34f, 3.6f, 0.34f), new Color(0.58f, 0.60f, 0.62f));
            solid.AddBox(new Vector3(-20.5f, 1.9f, -5.8f), new Vector3(0.34f, 3.6f, 0.34f), new Color(0.58f, 0.60f, 0.62f));
            solid.AddBox(new Vector3(-24.8f, 0.72f, -6.2f), new Vector3(0.62f, 1.15f, 0.48f), new Color(0.80f, 0.78f, 0.74f));
            solid.AddBox(new Vector3(-22.2f, 0.72f, -6.2f), new Vector3(0.62f, 1.15f, 0.48f), new Color(0.80f, 0.78f, 0.74f));

            AddBuilding(solid, glow, -13.5f, 13.0f, 6.6f, 3.8f, 4.6f, 0.05f, wallC, roofB, winCol, 2); // SW Row House
            AddBuilding(solid, glow, -24.0f, 13.2f, 6.8f, 4.4f, 5.8f, -Mathf.PI * 0.5f, wallA, roofA, winCol, 2);
            AddBuilding(solid, glow, 13.8f, 12.6f, 6.2f, 2.8f, 4.2f, -0.06f, wallA, roofA, winCol, 1); // SE Storefront
            AddBuilding(solid, glow, 24.8f, 13.2f, 7.4f, 4.6f, 5.4f, Mathf.PI, wallD, roofB, winCol, 2);

            // Blueprint/Built rooftop beacon accents on claimed neighborhood buildings
            if (node != null && node.Buildings != null)
            {
                for (int i = 0; i < node.Buildings.Count; i++)
                {
                    BuildingPlotState bp = node.Buildings[i];
                    BuildingTypeDef def;
                    if (!GameData.BuildingTypes.TryGetValue(bp.Type, out def)) continue;
                    TownBuildingPlotDef plot = null;
                    for (int k = 0; k < GameData.TownBuildingPlots.Length; k++)
                    {
                        if (GameData.TownBuildingPlots[k].Id == bp.PlotId) { plot = GameData.TownBuildingPlots[k]; break; }
                    }
                    if (plot == null) continue;
                    Color bc = new Color(def.Color.r, def.Color.g, def.Color.b);
                    glow.AddBox(new Vector3(plot.X, plot.H + 0.85f, plot.Z), new Vector3(plot.W * 0.45f, 0.25f, 0.35f), bc);
                }
            }

            // 4. Six solid detailed vehicles (car_3 yellow school bus, ambulance, pickups, sedans)
            AddVehicle(solid, -8.5f, -2.0f, 0.08f, new Color(0.88f, 0.88f, 0.86f), "ambulance");
            AddVehicle(solid, 9.6f, 1.9f, Mathf.PI + 0.14f, new Color(0.28f, 0.42f, 0.54f), "pickup");
            AddVehicle(solid, -2.0f, 13.8f, Mathf.PI * 0.5f - 0.14f, new Color(0.60f, 0.56f, 0.38f), "sedan");
            AddVehicle(solid, 1.9f, -18.5f, 0.05f, new Color(0.80f, 0.64f, 0.22f), "bus");
            AddVehicle(solid, -21.0f, 1.9f, Mathf.PI * 0.5f + 0.22f, new Color(0.46f, 0.36f, 0.30f), "pickup");
            AddVehicle(solid, 22.0f, -1.9f, -Mathf.PI * 0.5f - 0.10f, new Color(0.36f, 0.44f, 0.48f), "sedan");

            // 5. Scavenge crates + drums + jersey barriers + utility poles + lamps
            Color crateCol = new Color(0.60f, 0.44f, 0.26f);
            Color drumCol = new Color(0.34f, 0.46f, 0.54f);
            for (int i = 0; i < TownSpots.Scavenge.Length; i++)
            {
                SimVec2 sp = TownSpots.Scavenge[i];
                solid.AddBox(new Vector3(sp.x, 0.48f, sp.z), new Vector3(1.05f, 0.78f, 0.85f), crateCol, i * 0.4f);
                solid.AddCylinder(new Vector3(sp.x + 0.92f, 0.12f, sp.z - 0.32f), 0.28f, 0.28f, 0.85f, 8, drumCol);
            }
            solid.AddBox(new Vector3(-17.2f, 0.48f, 2.5f), new Vector3(2.6f, 0.76f, 0.46f), new Color(0.58f, 0.58f, 0.56f), 0.12f);
            solid.AddBox(new Vector3(17.4f, 0.48f, -2.4f), new Vector3(2.6f, 0.76f, 0.46f), new Color(0.58f, 0.58f, 0.56f), -0.18f);
            solid.AddBox(new Vector3(2.4f, 0.48f, 24.0f), new Vector3(2.6f, 0.76f, 0.46f), new Color(0.58f, 0.58f, 0.56f), Mathf.PI * 0.5f);
            solid.AddBox(new Vector3(-2.4f, 0.48f, -24.5f), new Vector3(2.6f, 0.76f, 0.46f), new Color(0.58f, 0.58f, 0.56f), Mathf.PI * 0.5f);

            float[] poles = { -42f, -26f, -12f, 12f, 26f, 42f };
            for (int i = 0; i < poles.Length; i++)
            {
                solid.AddCylinder(new Vector3(poles[i], 0.10f, -3.9f), 0.12f, 0.09f, 5.2f, 6, new Color(0.32f, 0.25f, 0.18f));
                solid.AddBox(new Vector3(poles[i], 4.9f, -3.9f), new Vector3(0.16f, 0.14f, 1.8f), new Color(0.28f, 0.20f, 0.15f));
            }
            for (int i = 0; i < TownSpots.Lamps.Length; i++)
            {
                SimVec2 lp = TownSpots.Lamps[i];
                solid.AddCylinder(new Vector3(lp.x, 0.12f, lp.z), 0.08f, 0.06f, 3.05f, 6, new Color(0.22f, 0.24f, 0.28f));
                glow.AddBox(new Vector3(lp.x, 3.25f, lp.z), new Vector3(0.34f, 0.30f, 0.34f), new Color(1.0f, 0.85f, 0.42f));
            }

            // 6. Persistent settlement structures matching node.Settlement
            SettlementCounts st = (node != null && node.Settlement != null) ? node.Settlement : new SettlementCounts { Campfire = 1, Tents = 1 };
            if (st.Campfire >= 1)
            {
                for (int i = 0; i < 8; i++)
                {
                    float a = (i / 8f) * Mathf.PI * 2f;
                    solid.AddBox(new Vector3(Mathf.Cos(a) * 0.92f, 0.20f, 0.4f + Mathf.Sin(a) * 0.92f), new Vector3(0.38f, 0.24f, 0.38f), new Color(0.46f, 0.46f, 0.48f), a);
                }
                // Widened log benches at x = +-2.35
                solid.AddBox(new Vector3(-2.35f, 0.36f, 0.4f), new Vector3(0.44f, 0.36f, 1.95f), new Color(0.44f, 0.30f, 0.18f));
                solid.AddBox(new Vector3(2.35f, 0.36f, 0.4f), new Vector3(0.44f, 0.36f, 1.95f), new Color(0.44f, 0.30f, 0.18f));
                glow.AddCone(new Vector3(0f, 0.26f, 0.4f), 0.48f, 1.05f, 7, new Color(1.0f, 0.48f, 0.12f));
                glow.AddCone(new Vector3(0f, 0.30f, 0.4f), 0.26f, 0.78f, 6, new Color(1.0f, 0.86f, 0.28f));

                var fireLightGo = new GameObject("CampfireLight");
                fireLightGo.transform.SetParent(root.transform, false);
                fireLightGo.transform.localPosition = new Vector3(0f, 1.8f, 0.4f);
                Light fl = fireLightGo.AddComponent<Light>();
                fl.type = LightType.Point;
                fl.color = new Color(1.0f, 0.62f, 0.26f);
                fl.range = 14f;
                fl.intensity = 2.6f;
                res.CampfireLight = fl;
            }

            // A-frame tents with tightened ridge seam (matching v3 polish fix)
            Color tentA = new Color(0.66f, 0.60f, 0.45f);
            Color tentB = new Color(0.42f, 0.52f, 0.44f);
            for (int i = 0; i < Mathf.Min(4, st.Tents); i++)
            {
                SimVec3 tp = TownSpots.Tents[i];
                Color tc = (i % 2 == 1) ? tentB : tentA;
                Quaternion q = Quaternion.Euler(0f, -tp.y * Mathf.Rad2Deg, 0f);
                Vector3 basePos = new Vector3(tp.x, 0.18f, tp.z);
                solid.AddBox(basePos, new Vector3(2.15f, 0.06f, 2.35f), new Color(0.24f, 0.22f, 0.19f), tp.y);
                solid.AddBox(basePos + q * new Vector3(-0.54f, 0.70f, 0f), new Vector3(0.10f, 1.72f, 2.38f), tc, tp.y, 0f, -0.62f);
                solid.AddBox(basePos + q * new Vector3(0.54f, 0.70f, 0f), new Vector3(0.10f, 1.72f, 2.38f), tc, tp.y, 0f, 0.62f);
                solid.AddBox(basePos + q * new Vector3(0f, 0.50f, -1.08f), new Vector3(1.75f, 1.15f, 0.10f), tc * 0.74f, tp.y);
                solid.AddBox(basePos + q * new Vector3(0f, 1.38f, 0f), new Vector3(0.08f, 0.08f, 2.44f), new Color(0.32f, 0.22f, 0.14f), tp.y);
            }

            // Timber Barricades
            for (int i = 0; i < Mathf.Min(4, st.Barricades); i++)
            {
                SimVec3 bp = TownSpots.Barricades[i];
                solid.AddBox(new Vector3(bp.x, 0.66f, bp.z), new Vector3(6.2f, 1.15f, 0.54f), new Color(0.48f, 0.34f, 0.20f), bp.y);
                solid.AddBox(new Vector3(bp.x, 0.34f, bp.z + (bp.y == 0f ? 0.52f : 0f)), new Vector3(5.2f, 0.46f, 0.62f), new Color(0.66f, 0.60f, 0.46f), bp.y);
            }

            // Garden beds
            for (int i = 0; i < Mathf.Min(3, st.Garden); i++)
            {
                float gx = TownSpots.Garden.x + (i == 2 ? 2.5f : 0f);
                float gz = TownSpots.Garden.z + (i % 2) * 2.2f;
                solid.AddBox(new Vector3(gx, 0.36f, gz), new Vector3(2.2f, 0.44f, 1.35f), new Color(0.46f, 0.32f, 0.20f));
                solid.AddBox(new Vector3(gx, 0.60f, gz), new Vector3(1.98f, 0.08f, 1.15f), new Color(0.24f, 0.44f, 0.22f));
            }
            if (st.Garden >= 1)
            {
                solid.AddCylinder(new Vector3(TownSpots.Garden.x - 1.6f, 0.14f, TownSpots.Garden.z), 0.36f, 0.36f, 0.96f, 8, new Color(0.22f, 0.46f, 0.62f));
            }

            // Workshop
            if (st.Workshop >= 1)
            {
                solid.AddBox(new Vector3(TownSpots.Workshop.x, 0.68f, TownSpots.Workshop.z), new Vector3(2.9f, 0.88f, 1.35f), new Color(0.48f, 0.34f, 0.22f));
                solid.AddBox(new Vector3(TownSpots.Workshop.x, 2.05f, TownSpots.Workshop.z), new Vector3(3.2f, 0.16f, 1.95f), new Color(0.44f, 0.46f, 0.48f), 0f, 0.12f);
            }

            // Barter Post
            if (st.Market >= 1)
            {
                solid.AddBox(new Vector3(TownSpots.Market.x, 0.58f, TownSpots.Market.z), new Vector3(2.8f, 0.88f, 1.45f), new Color(0.52f, 0.36f, 0.22f));
                solid.AddBox(new Vector3(TownSpots.Market.x, 2.35f, TownSpots.Market.z), new Vector3(3.1f, 0.14f, 1.95f), new Color(0.22f, 0.64f, 0.66f), 0f, 0.12f);
            }

            // Watchtower
            if (st.Watchtower >= 1)
            {
                float tx = TownSpots.Watchtower.x, tz = TownSpots.Watchtower.z;
                solid.AddBox(new Vector3(tx - 0.95f, 3.45f, tz - 0.95f), new Vector3(0.24f, 6.7f, 0.24f), new Color(0.46f, 0.32f, 0.20f));
                solid.AddBox(new Vector3(tx + 0.95f, 3.45f, tz - 0.95f), new Vector3(0.24f, 6.7f, 0.24f), new Color(0.46f, 0.32f, 0.20f));
                solid.AddBox(new Vector3(tx - 0.95f, 3.45f, tz + 0.95f), new Vector3(0.24f, 6.7f, 0.24f), new Color(0.46f, 0.32f, 0.20f));
                solid.AddBox(new Vector3(tx + 0.95f, 3.45f, tz + 0.95f), new Vector3(0.24f, 6.7f, 0.24f), new Color(0.46f, 0.32f, 0.20f));
                solid.AddBox(new Vector3(tx, 4.25f, tz), new Vector3(2.5f, 0.24f, 2.5f), new Color(0.54f, 0.38f, 0.24f));
                solid.AddBox(new Vector3(tx, 6.90f, tz), new Vector3(2.75f, 0.18f, 2.75f), new Color(0.30f, 0.32f, 0.35f));
                glow.AddBox(new Vector3(tx, 5.10f, tz + 1.28f), new Vector3(0.42f, 0.42f, 0.42f), new Color(1.0f, 0.90f, 0.46f));
            }

            // 7. Dense perimeter skyline blocks + triage tent + O2 tanks + corner pines
            float[,] outerBlocks =
            {
                { -38f, -38f, 9f, 9.5f, 7f }, { -22f, -38f, 10f, 13.0f, 6.5f }, { -11f, -38f, 7.5f, 7.2f, 6f }, { 12f, -38f, 8f, 11.5f, 6.5f }, { 24f, -38f, 10f, 8.2f, 7f }, { 39f, -38f, 9f, 12.0f, 6.5f },
                { -38f, 38f, 9f, 7.5f, 7f },  { -22f, 38f, 10f, 6.0f, 6.5f },  { -11f, 38f, 7.5f, 5.2f, 6f },  { 12f, 38f, 8f, 6.8f, 6.5f },  { 24f, 38f, 10f, 7.5f, 7f },  { 39f, 38f, 9f, 6.0f, 6.5f },
                { -44f, -20f, 6.5f, 10.5f, 10f }, { -44f, -10f, 6f, 7.5f, 6.5f }, { -44f, 12f, 6.5f, 8.2f, 8f }, { -44f, 24f, 7f, 6.5f, 8.5f },
                { 44f, -20f, 6.5f, 9.0f, 10f },  { 44f, -10f, 6f, 12.2f, 6.5f },  { 44f, 12f, 6.5f, 7.8f, 8f },  { 44f, 24f, 7f, 9.2f, 8.5f },
                { -34f, -21f, 5.5f, 5.4f, 5f }, { 34f, -21f, 5.5f, 6.2f, 5f }, { -34f, 21f, 5.5f, 4.8f, 5f }, { 34f, 21f, 5.5f, 5.6f, 5f },
                { -15f, -22f, 5.5f, 5.2f, 4.5f }, { 15f, -22f, 5.5f, 4.6f, 4.5f }, { -15f, 22f, 5.5f, 4.2f, 4.5f }, { 15f, 22f, 5.5f, 4.8f, 4.5f },
            };
            for (int i = 0; i < outerBlocks.GetLength(0); i++)
            {
                float bx = outerBlocks[i, 0], bz = outerBlocks[i, 1], bw = outerBlocks[i, 2], bh = outerBlocks[i, 3], bd = outerBlocks[i, 4];
                Color wc = (i % 3 == 0) ? wallB : ((i % 3 == 1) ? wallD : wallA);
                solid.AddBox(new Vector3(bx, bh * 0.5f, bz), new Vector3(bw, bh, bd), wc * (0.85f + (i % 4) * 0.06f));
                solid.AddBox(new Vector3(bx, bh + 0.25f, bz), new Vector3(bw + 0.3f, 0.5f, bd + 0.3f), roofA);
            }

            // Clinic triage tent & O2 tanks
            solid.AddBox(new Vector3(-22.0f, 1.3f, -20.5f), new Vector3(4.2f, 2.4f, 3.0f), new Color(0.76f, 0.80f, 0.78f), 0.1f);
            solid.AddCylinder(new Vector3(-17.8f, 0.12f, -14.2f), 0.42f, 0.42f, 1.9f, 8, new Color(0.28f, 0.62f, 0.46f));
            solid.AddCylinder(new Vector3(-17.8f, 0.12f, -12.8f), 0.42f, 0.42f, 1.9f, 8, new Color(0.28f, 0.62f, 0.46f));

            // Pines
            RgbColor scPine = (world != null && world.Scenario != null) ? world.Scenario.PineCol : new RgbColor(0.22f, 0.29f, 0.22f);
            Color pine = new Color(scPine.r, scPine.g, scPine.b);
            float[,] trees =
            {
                { -18.8f, -19.2f }, { 18.8f, -19.2f }, { -18.8f, 19.2f }, { 18.8f, 19.2f },
                { -31.5f, -14.5f }, { 31.5f, -14.5f }, { -31.5f, 14.5f }, { 31.5f, 14.5f },
                { -29.0f, -31.0f }, { 29.0f, -31.0f }, { -29.0f, 31.0f }, { 29.0f, 31.0f },
                { -49.0f, -6.5f }, { 49.0f, 6.5f }, { -6.5f, -49.0f }, { 6.5f, 49.0f },
            };
            for (int i = 0; i < trees.GetLength(0); i++)
            {
                float tx = trees[i, 0], tz = trees[i, 1];
                solid.AddCylinder(new Vector3(tx, 0.08f, tz), 0.20f, 0.13f, 1.4f, 6, new Color(0.28f, 0.22f, 0.17f));
                solid.AddCone(new Vector3(tx, 1.0f, tz), 1.2f, 2.2f, 7, pine * 0.92f);
                solid.AddCone(new Vector3(tx, 2.2f, tz), 0.9f, 1.8f, 7, pine * 1.12f);
            }

            solid.BuildObject("DistrictSolidGeometry", mats, root.transform, false, true);
            glow.BuildObject("DistrictGlowGeometry", mats, root.transform, true, false);

            // 8. Build shared SimColliders AND matching Unity Box/Capsule Colliders
            List<SimCollider> simColliders = TownPhysicsWorld.BuildClinicDistrictDefaultColliders(node);
            res.PhysicsWorld = new TownPhysicsWorld(simColliders, 4.0f);
            SyncUnityColliders(simColliders, physicsParent);

            // 9. Active Disruptor structure + vertical pulsing beacon beam
            if (node != null && node.Disruptor != null && node.Disruptor.Hp > 0f)
            {
                BuildDisruptor(node.Disruptor, mats, cfg, root.transform, out res.DisruptorRoot, out res.DisruptorBeam);
            }

            // 10. Orbiting Alien Scout Saucers with sleek dual glowing hover rings (no opaque cone)
            if (scId == "aliens")
            {
                var saucerRoot = new GameObject("AlienScoutSaucers");
                saucerRoot.transform.SetParent(root.transform, false);
                res.AmbientSaucersRoot = saucerRoot;
                for (int i = 0; i < 3; i++)
                {
                    var sSolid = new MeshBucketBuilder();
                    var sGlow = new MeshBucketBuilder();
                    sSolid.AddCylinder(new Vector3(0f, 0f, 0f), 2.35f, 1.05f, 0.55f, 12, new Color(0.58f, 0.66f, 0.72f));
                    sSolid.AddCylinder(new Vector3(0f, 0.50f, 0f), 1.05f, 0.42f, 0.52f, 10, new Color(0.20f, 0.30f, 0.38f));
                    sGlow.AddHollowRing(new Vector3(0f, -0.06f, 0f), 1.55f, 2.05f, 0.08f, 14, new Color(0.16f, 0.96f, 0.96f));
                    sGlow.AddHollowRing(new Vector3(0f, -0.22f, 0f), 0.55f, 0.95f, 0.06f, 12, new Color(0.24f, 0.98f, 0.88f));
                    sGlow.AddCylinder(new Vector3(0f, -0.18f, 0f), 0.42f, 0.34f, 0.14f, 8, new Color(0.55f, 0.98f, 1.0f));

                    var go = new GameObject("ScoutSaucer_" + i);
                    go.transform.SetParent(saucerRoot.transform, false);
                    sSolid.BuildObject("Hull", mats, go.transform, false, true);
                    sGlow.BuildObject("HoverRings", mats, go.transform, true, false);
                    res.SaucerTransforms.Add(go.transform);
                }
            }

            return res;
        }

        private static void BuildClinicLandmark(MeshBucketBuilder solid, MeshBucketBuilder glow)
        {
            const float lx = -11.5f, lz = -11.5f, sc = 1.75f;
            solid.AddBox(new Vector3(lx, 0.16f, lz), new Vector3(9.2f, 0.28f, 9.2f), new Color(0.52f, 0.50f, 0.46f));
            solid.AddBox(new Vector3(lx - 0.3f * sc, 0.18f + 1.1f * sc, lz), new Vector3(2.8f * sc, 2.2f * sc, 1.7f * sc), new Color(0.84f, 0.86f, 0.84f));
            solid.AddBox(new Vector3(lx + 1.2f * sc, 0.18f + 0.75f * sc, lz + 0.3f * sc), new Vector3(1.3f * sc, 1.5f * sc, 1.5f * sc), new Color(0.76f, 0.80f, 0.78f));
            solid.AddBox(new Vector3(lx - 0.3f * sc, 0.18f + 1.45f * sc, lz + 0.88f * sc), new Vector3(2.3f * sc, 0.36f * sc, 0.10f), new Color(0.28f, 0.50f, 0.56f));
            solid.AddBox(new Vector3(lx - 0.3f * sc, 0.18f + 0.75f * sc, lz + 0.88f * sc), new Vector3(2.3f * sc, 0.36f * sc, 0.10f), new Color(0.28f, 0.50f, 0.56f));
            solid.AddBox(new Vector3(lx + 0.35f * sc, 0.18f + 0.35f * sc, lz + 1.1f * sc), new Vector3(0.95f * sc, 0.14f * sc, 0.65f * sc), new Color(0.22f, 0.62f, 0.44f));
            // Rooftop red cross
            glow.AddBox(new Vector3(lx - 0.3f * sc, 0.18f + 2.75f * sc, lz), new Vector3(0.38f * sc, 1.1f * sc, 0.24f * sc), new Color(0.88f, 0.22f, 0.20f));
            glow.AddBox(new Vector3(lx - 0.3f * sc, 0.18f + 2.75f * sc, lz), new Vector3(1.1f * sc, 0.38f * sc, 0.24f * sc), new Color(0.88f, 0.22f, 0.20f));
        }

        private static void AddBuilding(MeshBucketBuilder solid, MeshBucketBuilder glow, float x, float z, float w, float h, float d, float ry, Color wall, Color roof, Color winCol, int floors)
        {
            solid.AddBox(new Vector3(x, 0.16f + h * 0.5f, z), new Vector3(w, h, d), wall, ry);
            solid.AddBox(new Vector3(x, 0.16f + h + 0.18f, z), new Vector3(w + 0.3f, 0.36f, d + 0.3f), roof, ry);
            Quaternion q = Quaternion.Euler(0f, -ry * Mathf.Rad2Deg, 0f);
            for (int f = 0; f < floors; f++)
            {
                float wy = 1.2f + f * (h / Mathf.Max(1, floors));
                for (int wx = -1; wx <= 1; wx++)
                {
                    Vector3 off = q * new Vector3(wx * (w * 0.26f), wy, d * 0.51f);
                    glow.AddBox(new Vector3(x + off.x, off.y, z + off.z), new Vector3(0.95f, 0.72f, 0.08f), winCol, ry);
                }
            }
        }

        private static void AddVehicle(MeshBucketBuilder solid, float x, float z, float ry, Color paint, string kind)
        {
            float bw = kind == "bus" ? 2.45f : (kind == "ambulance" ? 2.1f : 1.92f);
            float bl = kind == "bus" ? 7.6f : (kind == "ambulance" ? 4.6f : (kind == "pickup" ? 4.4f : 4.0f));
            float bh = kind == "bus" ? 2.2f : (kind == "ambulance" ? 1.85f : 0.92f);
            Color tire = new Color(0.11f, 0.11f, 0.12f);
            Color glass = new Color(0.18f, 0.28f, 0.34f);

            solid.AddBox(new Vector3(x, 0.42f + bh * 0.42f, z), new Vector3(bw, bh, bl), paint, ry);
            if (kind == "sedan" || kind == "pickup")
            {
                solid.AddBox(new Vector3(x, 0.42f + bh + 0.32f, z), new Vector3(bw * 0.86f, 0.70f, bl * (kind == "pickup" ? 0.38f : 0.50f)), glass, ry);
            }
            else
            {
                solid.AddBox(new Vector3(x, 0.42f + bh * 0.72f, z), new Vector3(bw + 0.05f, 0.45f, bl * 0.84f), glass, ry);
            }

            Quaternion q = Quaternion.Euler(0f, -ry * Mathf.Rad2Deg, 0f);
            float wx = bw * 0.48f, wz = bl * 0.34f;
            Vector3[] wheels =
            {
                new Vector3(-wx, 0.36f, -wz), new Vector3(wx, 0.36f, -wz),
                new Vector3(-wx, 0.36f, wz), new Vector3(wx, 0.36f, wz)
            };
            for (int i = 0; i < 4; i++)
            {
                Vector3 wp = new Vector3(x, 0f, z) + q * wheels[i];
                solid.AddBox(wp, new Vector3(0.32f, 0.72f, 0.72f), tire, ry);
            }
        }

        private static void BuildDisruptor(DisruptorState d, UrpMaterialLibrary mats, AshfallVisualConfig cfg, Transform parent, out GameObject rootOut, out GameObject beamOut)
        {
            Color col = d.Kind == "jammer" ? new Color(0.14f, 0.94f, 0.98f)
                : d.Kind == "totem" ? new Color(0.76f, 0.24f, 0.98f)
                : d.Kind == "emp" ? new Color(0.98f, 0.78f, 0.16f)
                : new Color(0.46f, 0.94f, 0.26f);

            var root = new GameObject("Disruptor_" + d.Kind);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(d.Wx, 0.15f, d.Wz);
            rootOut = root;

            if (cfg != null && cfg.disruptorPrefab != null)
            {
                UnityEngine.Object.Instantiate(cfg.disruptorPrefab, root.transform, false);
            }
            else
            {
                var ds = new MeshBucketBuilder();
                var dg = new MeshBucketBuilder();
                ds.AddCylinder(Vector3.zero, 1.35f, 0.95f, 0.55f, 8, new Color(0.20f, 0.22f, 0.26f));
                ds.AddCylinder(new Vector3(0f, 0.55f, 0f), 0.52f, 0.28f, 2.8f, 6, new Color(0.14f, 0.16f, 0.20f));
                dg.AddHollowRing(new Vector3(0f, 2.3f, 0f), 0.65f, 0.95f, 0.14f, 12, col);
                dg.AddBox(new Vector3(0f, 3.65f, 0f), new Vector3(0.65f, 0.65f, 0.65f), col);
                ds.BuildObject("Structure", mats, root.transform, false, true);
                dg.BuildObject("Core", mats, root.transform, true, false);
            }

            // Vertical beacon beam
            var beamMb = new MeshBucketBuilder();
            beamMb.AddCylinder(new Vector3(0f, 3.2f, 0f), 0.22f, 0.08f, 22f, 8, col);
            GameObject beamGo = beamMb.BuildObject("BeaconBeam", mats, root.transform, true, false);
            MeshRenderer mr = beamGo.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mats.CreateUniqueTransparent(col, 0.34f, true);
            }
            beamOut = beamGo;
        }

        private static void SyncUnityColliders(List<SimCollider> simColliders, Transform parent)
        {
            for (int i = 0; i < simColliders.Count; i++)
            {
                SimCollider c = simColliders[i];
                var go = new GameObject("Col_" + c.Tag + "_" + i);
                go.transform.SetParent(parent, false);
                if (c.Shape == ColliderShape.Circle)
                {
                    go.transform.localPosition = new Vector3(c.Cx, 1.0f, c.Cz);
                    var cap = go.AddComponent<CapsuleCollider>();
                    cap.radius = c.Radius;
                    cap.height = 2.0f;
                }
                else if (c.Shape == ColliderShape.Aabb)
                {
                    go.transform.localPosition = new Vector3((c.X1 + c.X2) * 0.5f, 1.2f, (c.Z1 + c.Z2) * 0.5f);
                    var box = go.AddComponent<BoxCollider>();
                    box.size = new Vector3(c.X2 - c.X1, 2.4f, c.Z2 - c.Z1);
                }
                else
                {
                    go.transform.localPosition = new Vector3(c.Cx, 1.2f, c.Cz);
                    go.transform.localRotation = Quaternion.Euler(0f, -c.RotY * Mathf.Rad2Deg, 0f);
                    var box = go.AddComponent<BoxCollider>();
                    box.size = new Vector3(c.Hw * 2f, 2.4f, c.Hd * 2f);
                }
            }
        }
    }
}
