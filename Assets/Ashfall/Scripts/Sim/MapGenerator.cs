using System;
using System.Collections.Generic;

namespace Ashfall.Sim
{
    public sealed class BuiltWorldMap
    {
        public List<TownNode> Nodes;
        public uint SeedHash;
    }

    /// <summary>
    /// Port of src/sim/mapGen.js: 4 distinct terrain heightfields, 15-node connected graph, and BFS routing.
    /// </summary>
    public static class MapGenerator
    {
        private const float MapScale = 0.145f;

        private static SimVec2 ToWorldXZ(float lx, float ly)
        {
            return new SimVec2((lx - 450f) * MapScale, (ly - 260f) * MapScale);
        }

        public static float SampleBaseHeight(string mapId, uint seedHash, float wx, float wz)
        {
            float k = 0.095f / 0.145f;
            float sx = wx * k;
            float sz = wz * k;
            float n = SimMath.FbmNoise(wx * 0.72f, wz * 0.72f, seedHash);

            if (mapId == "iron_gorge")
            {
                float canyonCenter = (float)Math.Sin(sz * 0.14f + (seedHash % 7) * 0.4f) * 3.8f;
                float dGorge = Math.Abs(sx - canyonCenter);
                float rim = SimMath.SmoothStep(3.8f, 12.2f, dGorge);
                float eastLift = SimMath.SmoothStep(14f, 38f, sx) * 2.6f;
                float backPeak = SimMath.SmoothStep(16f, 30f, Math.Abs(sz)) * 3.1f;
                return SimMath.Lerp(-2.75f, 4.1f, rim) + eastLift + backPeak + n * (1.2f + rim * 0.7f);
            }

            if (mapId == "shattered_causeway")
            {
                float[,] islands =
                {
                    { -27f, -8f, 14f, 12f, 4.8f },
                    { -22f, 13f, 12f, 10f, 3.9f },
                    { -3f, -2f, 13f, 13f, 4.4f },
                    { 14f, 12f, 12f, 10f, 4.6f },
                    { 15f, -12f, 12f, 10f, 5.0f },
                    { 34f, -1f, 11f, 12f, 8.1f },
                };
                float maxI = -1.65f;
                for (int i = 0; i < 6; i++)
                {
                    float dx = (sx - islands[i, 0]) / islands[i, 2];
                    float dz = (sz - islands[i, 1]) / islands[i, 3];
                    float d = SimMath.Hypot(dx, dz);
                    float mound = (1f - SimMath.SmoothStep(0.25f, 1.08f, d)) * (islands[i, 4] + 1.65f) - 1.65f;
                    if (mound > maxI) maxI = mound;
                }
                return maxI + n * 0.95f;
            }

            if (mapId == "twin_ridges")
            {
                float dValley = Math.Abs(sz);
                float ridgeProfile = SimMath.SmoothStep(4.2f, 14.8f, dValley);
                float outerDrop = SimMath.SmoothStep(23.5f, 31f, dValley) * 1.4f;
                float eastClimb = SimMath.SmoothStep(14f, 38f, sx) * 4.2f;
                float wave = (float)Math.Sin(sx * 0.22f + (seedHash % 11) * 0.3f) * 1.05f * ridgeProfile;
                return 1.15f + ridgeProfile * 6.3f + wave + eastClimb - outerDrop + n * 1.05f;
            }

            // Default: sunken_basin
            float rNorm = SimMath.Hypot(sx / 39f, sz / 24f);
            float bowl = SimMath.SmoothStep(0.28f, 1.08f, rNorm);
            float eastPeak = SimMath.SmoothStep(0.35f, 1.1f, (sx - 10f) / 30f) * 3.4f;
            float centerDip = (float)Math.Exp(-(sx * sx + sz * sz) / 140f) * 1.1f;
            return 1.25f + bowl * 6.4f + eastPeak - centerDip + n * 1.1f;
        }

        public static float ComputeWorldHeight(string mapId, uint seedHash, IList<TownNode> nodes, float wx, float wz)
        {
            float h = SampleBaseHeight(mapId, seedHash, wx, wz);
            if (nodes == null || nodes.Count == 0) return h;
            float totalW = 0f;
            float blendH = 0f;
            for (int i = 0; i < nodes.Count; i++)
            {
                TownNode n = nodes[i];
                float d = SimMath.Hypot(wx - n.Wx, wz - n.Wz);
                float inner = n.IsSanctuary ? 5.2f : 4.0f;
                float outer = n.IsSanctuary ? 9.0f : 7.0f;
                if (d < outer)
                {
                    float w = 1f - SimMath.SmoothStep(inner, outer, d);
                    totalW += w;
                    blendH += w * n.Wy;
                }
            }
            if (totalW > 0f)
            {
                h = SimMath.Lerp(h, blendH / totalW, SimMath.Clamp(totalW, 0f, 1f));
            }
            return h;
        }

        public static BuiltWorldMap BuildWorldMap(SimRng rng, ScenarioDef scenario, MapDef mapDef)
        {
            MapDef activeMap = mapDef ?? GameData.Maps["sunken_basin"];
            uint seedHash = SimMath.HashSeed(rng.SeedStr);
            var nodes = new List<TownNode>(15);
            const float padX = 76f, padY = 66f, W = 900f, H = 520f;
            List<NodeTemplateDef> chosenMeta = rng.Shuffle(GameData.NodePool);

            Action<int, float, float, NodeTemplateDef, bool> pushNode = (idx, lx, ly, meta, isSanctuary) =>
            {
                SimVec2 pos = ToWorldXZ(lx, ly);
                float rawH = SampleBaseHeight(activeMap.Id, seedHash, pos.x, pos.z);
                float wy = Math.Max(activeMap.WaterLevel + (isSanctuary ? 2.8f : 0.95f), rawH);
                if (isSanctuary) wy = Math.Max(wy, 7.2f);
                int salvage = SimMath.ClampInt((int)Math.Round(meta.Salvage + rng.Range(-10f, 12f)), 25, 98);
                int danger = SimMath.ClampInt((int)Math.Round(meta.Danger + rng.Range(-10f, 12f)), 15, 85);
                int shelter = SimMath.ClampInt((int)Math.Round(meta.Shelter + rng.Range(-10f, 10f)), 22, 92);
                if (!isSanctuary && activeMap.Id == "twin_ridges")
                {
                    if (Math.Abs(pos.z) < 6.5f) salvage = SimMath.ClampInt(salvage + 10, 25, 98);
                    else shelter = SimMath.ClampInt(shelter + 10, 22, 96);
                }

                var node = new TownNode
                {
                    Id = idx,
                    Name = meta.Name,
                    Type = meta.Type,
                    X = (int)Math.Round(lx),
                    Y = (int)Math.Round(ly),
                    Wx = (float)Math.Round(pos.x, 2),
                    Wy = (float)Math.Round(wy, 2),
                    Wz = (float)Math.Round(pos.z, 2),
                    Salvage = isSanctuary ? GameData.SanctuaryNode.Salvage : salvage,
                    Danger = isSanctuary ? GameData.SanctuaryNode.Danger : danger,
                    Shelter = isSanctuary ? GameData.SanctuaryNode.Shelter : shelter,
                    FoodRich = meta.FoodRich || isSanctuary,
                    MedRich = meta.MedRich || isSanctuary,
                    IsSanctuary = isSanctuary,
                    FactionControl = isSanctuary ? "hearth" : "free",
                    Settlement = isSanctuary
                        ? new SettlementCounts { Campfire = 2, Tents = 2, Barricades = 3, Garden = 1, Market = 1, Workshop = 0, Watchtower = 1, BarricadeHp = 180f, BarricadeMaxHp = 180f }
                        : new SettlementCounts { BarricadeHp = 0f, BarricadeMaxHp = 0f }
                };
                nodes.Add(node);
            };

            float sanctuaryX = activeMap.Id == "shattered_causeway" ? 808f : rng.Range(795f, 832f);
            float sanctuaryY = activeMap.Id == "shattered_causeway" ? 250f : rng.Range(180f, 325f);

            if (activeMap.Id == "iron_gorge")
            {
                int westCount = 0, tries = 0;
                while (nodes.Count < 14 && tries < 2800)
                {
                    tries++;
                    bool wantWest = westCount < 7;
                    float lx = wantWest ? rng.Range(padX, 370f) : rng.Range(530f, 745f);
                    float ly = rng.Range(padY, H - padY);
                    float minSp = tries > 1500 ? 96f : 114f;
                    if (SimMath.Dist2D(lx, ly, sanctuaryX, sanctuaryY) < minSp + 10f) continue;
                    bool tooClose = false;
                    for (int i = 0; i < nodes.Count; i++)
                    {
                        if (SimMath.Dist2D(lx, ly, nodes[i].X, nodes[i].Y) < minSp) { tooClose = true; break; }
                    }
                    if (tooClose) continue;
                    pushNode(nodes.Count, lx, ly, chosenMeta[nodes.Count], false);
                    if (wantWest) westCount++;
                }
            }
            else if (activeMap.Id == "shattered_causeway")
            {
                float[,] anchors =
                {
                    { 160, 175 }, { 125, 250 }, { 220, 120 },
                    { 200, 390 }, { 295, 360 },
                    { 385, 235 }, { 450, 165 }, { 435, 315 },
                    { 555, 370 }, { 645, 355 }, { 600, 440 },
                    { 565, 130 }, { 645, 170 }, { 500, 95 },
                };
                for (int idx = 0; idx < 14; idx++)
                {
                    float lx = SimMath.Clamp(anchors[idx, 0] + rng.Range(-18f, 18f), 80f, 745f);
                    float ly = SimMath.Clamp(anchors[idx, 1] + rng.Range(-16f, 16f), 72f, 448f);
                    pushNode(idx, lx, ly, chosenMeta[idx], false);
                }
            }
            else if (activeMap.Id == "twin_ridges")
            {
                int idx = 0;
                for (int i = 0; i < 5; i++)
                {
                    float lx = rng.Range(82f + i * 130f, Math.Min(735f, 175f + i * 130f));
                    pushNode(idx, lx, rng.Range(68f, 155f), chosenMeta[idx], false);
                    idx++;
                }
                for (int i = 0; i < 4; i++)
                {
                    float lx = rng.Range(120f + i * 155f, Math.Min(735f, 235f + i * 155f));
                    pushNode(idx, lx, rng.Range(215f, 305f), chosenMeta[idx], false);
                    idx++;
                }
                for (int i = 0; i < 5; i++)
                {
                    float lx = rng.Range(82f + i * 130f, Math.Min(735f, 175f + i * 130f));
                    pushNode(idx, lx, rng.Range(365f, 452f), chosenMeta[idx], false);
                    idx++;
                }
            }
            else
            {
                int attempts = 0;
                while (nodes.Count < 14 && attempts < 2500)
                {
                    attempts++;
                    float lx = rng.Range(padX, W - 155f);
                    float ly = rng.Range(padY, H - padY);
                    float minSp = attempts > 1400 ? 105f : 122f;
                    if (SimMath.Dist2D(lx, ly, sanctuaryX, sanctuaryY) < minSp + 12f) continue;
                    bool tooClose = false;
                    for (int i = 0; i < nodes.Count; i++)
                    {
                        if (SimMath.Dist2D(lx, ly, nodes[i].X, nodes[i].Y) < minSp) { tooClose = true; break; }
                    }
                    if (tooClose) continue;
                    pushNode(nodes.Count, lx, ly, chosenMeta[nodes.Count], false);
                }
            }

            while (nodes.Count < 14)
            {
                int idx = nodes.Count;
                int col = idx % 4;
                int row = idx / 4;
                pushNode(idx, 105f + col * 190f + rng.Range(-20f, 20f), 85f + row * 120f + rng.Range(-16f, 16f), chosenMeta[idx], false);
            }

            pushNode(14, sanctuaryX, sanctuaryY, GameData.SanctuaryNode, true);

            // Connect via Prim's MST so all 15 nodes are guaranteed reachable
            var connected = new HashSet<int> { 0 };
            Action<int, int> addEdge = (a, b) =>
            {
                if (a == b) return;
                if (!nodes[a].Neighbors.Contains(b)) nodes[a].Neighbors.Add(b);
                if (!nodes[b].Neighbors.Contains(a)) nodes[b].Neighbors.Add(a);
            };

            while (connected.Count < nodes.Count)
            {
                int bestU = 0, bestV = 0;
                float bestD = float.MaxValue;
                foreach (int u in connected)
                {
                    for (int v = 0; v < nodes.Count; v++)
                    {
                        if (connected.Contains(v)) continue;
                        float d = SimMath.Dist2D(nodes[u].X, nodes[u].Y, nodes[v].X, nodes[v].Y);
                        if (d < bestD) { bestD = d; bestU = u; bestV = v; }
                    }
                }
                addEdge(bestU, bestV);
                connected.Add(bestV);
            }

            // Extra loop edges for interesting routing
            var pairs = new List<Tuple<int, int, float>>();
            for (int i = 0; i < 14; i++)
            {
                for (int j = i + 1; j < 14; j++)
                {
                    if (nodes[i].Neighbors.Contains(j)) continue;
                    if (activeMap.Id == "iron_gorge" && ((nodes[i].X < 450) != (nodes[j].X < 450))) continue;
                    float d = SimMath.Dist2D(nodes[i].X, nodes[i].Y, nodes[j].X, nodes[j].Y);
                    if (d <= 245f) pairs.Add(Tuple.Create(i, j, d));
                }
            }
            pairs.Sort((a, b) => a.Item3.CompareTo(b.Item3));
            for (int i = 0; i < pairs.Count; i++)
            {
                int a = pairs[i].Item1, b = pairs[i].Item2;
                if (nodes[a].Neighbors.Count >= 4 || nodes[b].Neighbors.Count >= 4) continue;
                if (rng.Chance(0.55f)) addEdge(a, b);
            }

            // Ensure Signal Peak has at least 2 eastern approaches
            if (nodes[14].Neighbors.Count < 2)
            {
                var sorted = new List<TownNode>();
                for (int i = 0; i < 14; i++) sorted.Add(nodes[i]);
                sorted.Sort((a, b) =>
                    SimMath.Dist2D(a.X, a.Y, nodes[14].X, nodes[14].Y)
                    .CompareTo(SimMath.Dist2D(b.X, b.Y, nodes[14].X, nodes[14].Y)));
                for (int i = 0; i < sorted.Count && nodes[14].Neighbors.Count < 2; i++)
                {
                    addEdge(sorted[i].Id, 14);
                }
            }

            return new BuiltWorldMap { Nodes = nodes, SeedHash = seedHash };
        }

        public static int BfsNextStep(WorldState world, int fromId, int targetId)
        {
            if (world == null || fromId == targetId || fromId < 0 || fromId >= world.Nodes.Count) return -1;
            var visited = new HashSet<int> { fromId };
            var queue = new Queue<int>();
            var firstStep = new Dictionary<int, int>();

            List<int> startNb = world.Nodes[fromId].Neighbors;
            for (int i = 0; i < startNb.Count; i++)
            {
                int nb = startNb[i];
                if (world.Nodes[fromId].Effects.SealedDays > 0 || world.Nodes[nb].Effects.SealedDays > 0) continue;
                if (nb == targetId) return nb;
                if (visited.Add(nb))
                {
                    firstStep[nb] = nb;
                    queue.Enqueue(nb);
                }
            }

            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                List<int> nbs = world.Nodes[cur].Neighbors;
                for (int i = 0; i < nbs.Count; i++)
                {
                    int nb = nbs[i];
                    if (nb == targetId) return firstStep[cur];
                    if (visited.Add(nb))
                    {
                        firstStep[nb] = firstStep[cur];
                        queue.Enqueue(nb);
                    }
                }
            }
            return -1;
        }
    }
}
