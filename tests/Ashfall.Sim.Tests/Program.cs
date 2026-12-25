using System;
using System.Collections.Generic;
using System.Text.Json;
using Ashfall.Sim;

namespace Ashfall.Sim.Tests
{
    public static class Program
    {
        private static void Assert(bool cond, string msg)
        {
            if (!cond) throw new Exception("ASSERTION FAILED: " + msg);
        }

        public static int Main()
        {
            Console.WriteLine("=== ASHFALL: 100 Days — Unity C# Sim Verification ===");

            // 1. Scenarios & legacy ID migration
            Assert(GameData.Scenarios.Count == 4, "Expected 4 scenarios");
            Assert(GameData.ResolveScenarioId("dead_tide") == "zombies", "dead_tide -> zombies");
            Assert(GameData.ResolveScenarioId("abyss_rift") == "monsters", "abyss_rift -> monsters");
            Assert(GameData.ResolveScenarioId("apex_swarm") == "monsters", "apex_swarm -> monsters");
            Assert(GameData.ResolveScenarioId("solar_scorch") == "disasters", "solar_scorch -> disasters");
            Assert(GameData.WatcherPowers.Count == 11, "Expected 11 watcher powers");

            int archetypeCount = 0;
            foreach (var kv in GameData.EnemyPersonalities) archetypeCount += kv.Value.Length;
            Assert(archetypeCount == 20, "Expected 20 enemy archetypes, got " + archetypeCount);

            // 2. All 16 scenario x map combinations produce 15 connected nodes above water
            int combos = 0;
            for (int si = 0; si < GameData.ScenarioOrder.Length; si++)
            {
                for (int mi = 0; mi < GameData.MapOrder.Length; mi++)
                {
                    string scId = GameData.ScenarioOrder[si];
                    string mapId = GameData.MapOrder[mi];
                    WorldState w = AshfallEngine.CreateGame(scId, "TEST-" + si + "-" + mi, mapId);
                    Assert(w.Nodes.Count == 15, scId + "/" + mapId + " must have 15 nodes");
                    var seen = new HashSet<int> { 0 };
                    var q = new Queue<int>();
                    q.Enqueue(0);
                    while (q.Count > 0)
                    {
                        int cur = q.Dequeue();
                        List<int> nbs = w.Nodes[cur].Neighbors;
                        for (int k = 0; k < nbs.Count; k++)
                        {
                            if (seen.Add(nbs[k])) q.Enqueue(nbs[k]);
                        }
                    }
                    Assert(seen.Count == 15, scId + "/" + mapId + " graph not fully connected (" + seen.Count + ")");
                    for (int ni = 0; ni < w.Nodes.Count; ni++)
                    {
                        Assert(w.Nodes[ni].Wy > w.Map.WaterLevel, scId + "/" + mapId + " node below water");
                    }
                    combos++;
                }
            }
            Console.WriteLine("[PASS] scenarioMapCombos: " + combos + " connected & above water");

            // 3. TownPhysicsWorld zero-phasing + A*
            WorldState physW = AshfallEngine.CreateGame("zombies", "PHYS-1", "sunken_basin");
            TownNode pNode = physW.Nodes[physW.SelectedNodeId];
            var colList = TownPhysicsWorld.BuildClinicDistrictDefaultColliders(pNode);
            Assert(colList.Count >= 85, "Expected >= 85 clinic colliders, got " + colList.Count);
            var pw = new TownPhysicsWorld(colList, 4.0f);
            Assert(!pw.IsPointFree(1.9f, -18.5f, 0.42f), "car_3 bus must block");
            Assert(!pw.IsPointFree(0.0f, 0.4f, 0.42f), "campfire must block");
            Assert(!pw.IsPointFree(-11.5f, -11.5f, 0.42f), "NW Clinic must block");
            SimVec2 freeSpot = pw.FindNearestFreePoint(1.9f, -18.5f, 0.44f, 0f, 0f);
            Assert(pw.IsPointFree(freeSpot.x, freeSpot.z, 0.42f), "FindNearestFreePoint must return free point");
            List<SimVec2> path = pw.ComputeGridPath(-3.8f, 1.8f, -11.5f, -19.5f);
            Assert(path.Count >= 1, "A* path must have waypoints");
            for (int i = 0; i < path.Count; i++)
            {
                Assert(pw.IsPointFree(path[i].x, path[i].z, 0.36f), "A* waypoint must be free");
            }
            Console.WriteLine("[PASS] physics: colliders=" + colList.Count + " astarSteps=" + path.Count);

            // 4. VerletRagdoll wall bounce + fatal fade + KO recovery
            var rSys = new RagdollSystem();
            RagdollInstance fatalRd = rSys.Spawn("enemy_test", 1.9f, 0.14f, -13.2f, 0f, 0f, 3.0f, -14.0f, true, "zombies", null, true);
            for (int i = 0; i < 160; i++) rSys.Step(0.03f, pw);
            Assert(fatalRd.BouncedWall, "Fatal ragdoll must bounce off car_3/wall");
            Assert(fatalRd.Expired, "Fatal ragdoll must expire after 4.2s");

            bool recoveredFlag = false;
            Person heroP = physW.GetHero();
            rSys.Spawn(heroP.Id, 0f, 0.14f, 5.0f, 0f, 4.0f, 3.0f, 0.8f, false, null, heroP, false);
            for (int i = 0; i < 110; i++) rSys.Step(0.025f, pw, r => { recoveredFlag = true; });
            Assert(recoveredFlag, "Non-lethal survivor ragdoll must recover");
            Console.WriteLine("[PASS] ragdoll: bouncedWall=true koRecovered=true");

            // 5. WatcherThreatSystem: Disruptor, Stabilize, Day 20 wave, weekly disaster rotation, tether_severed
            WorldState disW = AshfallEngine.CreateGame("disasters", "THREAT-1", "iron_gorge");
            var seenDisasters = new HashSet<string>();
            bool waveHit = false;
            for (int d = 1; d <= 28; d++)
            {
                seenDisasters.Add(disW.DisasterPhase);
                ThreatTickResult tr = WatcherThreatSystem.TickWatcherThreatDaily(
                    disW,
                    (w, n, k, c) => AshfallEngine.SpawnEnemySquad(w, n, k, c),
                    (w, vic, r) => AshfallEngine.FinishStory(w, vic, r));
                if (tr.WaveTriggered) waveHit = true;
                disW.Day++;
            }
            Assert(seenDisasters.Count == 4, "Disasters must rotate all 4 phases, got " + seenDisasters.Count);
            Assert(waveHit, "Day 20 Cataclysm Wave must trigger");

            for (int i = 0; i < disW.Nodes.Count; i++) disW.Nodes[i].Disruptor = null;
            DisruptorState spD = WatcherThreatSystem.SpawnDisruptor(disW, disW.Nodes[0]);
            Assert(spD != null, "SpawnDisruptor should spawn");
            disW.Tether = 40f;
            int gain;
            WatcherThreatSystem.StabilizeWatcherTether(disW, disW.Nodes[0], out gain);
            Assert(gain == 20 && Math.Abs(disW.Tether - 60f) < 0.01f, "Stabilize must grant +20% Tether");

            disW.Tether = 0.5f;
            disW.GetHero().Faith = 10f;
            disW.NextWaveDay = 100;
            WatcherThreatSystem.SpawnDisruptor(disW, disW.Nodes[1]);
            WatcherThreatSystem.TickWatcherThreatDaily(disW, null, (w, vic, r) => AshfallEngine.FinishStory(w, vic, r));
            Assert(disW.Ended && disW.TetherSevered, "Zero Tether must trigger tether_severed defeat");
            Console.WriteLine("[PASS] watcherThreat: 4 disaster phases, Day 20 wave, stabilize +20%, tether_severed");

            // 6. GoalsEngine: Chapter 2 Crossroad, Elena spawn, Trauma mutation
            WorldState gW = AshfallEngine.CreateGame("zombies", "GOAL-1", "sunken_basin");
            Person gHero = gW.GetHero();
            GoalsEngine.AssignDeepHeroAmbition(gW, gHero, "sister_elena");
            GoalsEngine.AdvanceHeroAmbition(gW, gHero, gW.Nodes[0]);
            GoalsEngine.AdvanceHeroAmbition(gW, gHero, gW.Nodes[1]);
            Assert(gW.PendingCrossroad != null, "Chapter 2 must trigger PendingCrossroad");
            CrossroadOption pickedOpt;
            Assert(GoalsEngine.ResolveGoalCrossroad(gW, "A", out pickedOpt), "ResolveGoalCrossroad should succeed");
            Assert(gW.PendingCrossroad == null && gHero.OriginGoal.CrossroadResolved, "Crossroad must clear after choice");
            GoalsEngine.AdvanceHeroAmbition(gW, gHero, gW.Nodes[2]);
            Assert(gW.GetPerson("npc_elena_kin") != null, "Completing sister_elena must spawn Elena Delgado");

            Person ally = gW.People[1];
            Person friend = gW.People[2];
            ally.SetRelationship(friend.Id, 60);
            Assert(GoalsEngine.MutateAgendaOnTrauma(gW, ally, friend), "Trauma mutation should fire for rel >= 30");
            Assert(ally.PersonalQuest.Mutated && ally.PersonalQuest.Title.StartsWith("Avenge "), "Mutated agenda must be Avenge");
            Console.WriteLine("[PASS] goalsEngine: crossroad, Elena spawn, trauma mutation");

            // 7. DialogueEngine: uniqueness >= 92%, 0 consecutive repeats, 0 robotic fallback lines, rumor propagation
            WorldState dW = AshfallEngine.CreateGame("aliens", "TALK-1", "sunken_basin");
            TownNode dNode = dW.Nodes[dW.SelectedNodeId];
            Person da = dW.GetHero();
            Person db = dW.GetOccupants(dNode.Id).Find(x => !x.IsHero);
            dNode.Enemies.Clear();
            dNode.Disruptor = null;
            da.KnowledgeFacts.Clear();
            db.KnowledgeFacts.Clear();
            DialogueEngine.RecordMemory(da, new MemoryFact
            {
                Day = 1, Kind = "salvage", TownId = 4, TownName = "Subzero Vault",
                Subject = "sealed rations at Subzero Vault", Detail = "Subzero Vault holds untouched rations", Valence = 1
            });
            ActiveChat rumorChat = DialogueEngine.ComposeDynamicConversation(dW, dNode, da, db);
            Assert(rumorChat != null && rumorChat.RumorShared != null, "High-priority rumor must propagate in 15pt window");

            var allLines = new List<string>();
            int consecRepeats = 0;
            int roboticBad = 0;
            string prev = "";
            for (int i = 0; i < 24; i++)
            {
                Person s1 = dW.People[i % 6];
                Person s2 = dW.People[(i + 1) % 6];
                ActiveChat ch = DialogueEngine.ComposeDynamicConversation(dW, dNode, s1, s2);
                for (int t = 0; t < ch.Turns.Count; t++)
                {
                    string txt = ch.Turns[t].Text;
                    if (txt == prev) consecRepeats++;
                    if (txt.Contains("logs ") || txt.Contains("unfolding in the square")) roboticBad++;
                    allLines.Add(txt);
                    prev = txt;
                }
            }
            var uniq = new HashSet<string>(allLines);
            float uniquePct = (float)uniq.Count / allLines.Count * 100f;
            Assert(uniquePct >= 92f, "Dialogue uniqueness too low: " + uniquePct.ToString("0.0") + "%");
            Assert(consecRepeats == 0 && roboticBad == 0, "Dialogue quality check failed");
            Console.WriteLine("[PASS] dialogue: uniquePct=" + uniquePct.ToString("0.0") + "% consecRepeats=0 roboticBad=0");

            // 8. WorldSaveCodec JSON round-trip (System.Text.Json with IncludeFields matching JsonUtility)
            var jsonOpts = new JsonSerializerOptions { IncludeFields = true };
            WorldSnapshot snap = WorldSaveCodec.ToSnapshot(gW);
            string json = JsonSerializer.Serialize(snap, jsonOpts);
            WorldSnapshot snap2 = JsonSerializer.Deserialize<WorldSnapshot>(json, jsonOpts);
            WorldState restored = WorldSaveCodec.FromSnapshot(snap2);
            Assert(restored != null && restored.Day == gW.Day && Math.Abs(restored.Tether - gW.Tether) < 0.01f && restored.People.Count == gW.People.Count, "JSON save round-trip failed");
            Console.WriteLine("[PASS] saveCodec: JSON round-trip verified (" + json.Length + " bytes)");

            // 9. Balance verification: 24 baseline vs 16 Watcher-bot runs
            int baseWins = 0;
            int totalDays = 0;
            var causes = new Dictionary<string, int>();
            for (int r = 0; r < 24; r++)
            {
                WorldState w = AshfallEngine.CreateGame(GameData.ScenarioOrder[r % 4], "BASE-" + r, GameData.MapOrder[r % 4]);
                for (int d = 0; d < 105 && !w.Ended; d++) AshfallEngine.AdvanceDay(w);
                totalDays += w.Day;
                if (w.Victory) baseWins++;
                else
                {
                    string key = w.TetherSevered ? "tether_severed" : (w.GetHero().DeathCause ?? "unknown");
                    causes[key] = causes.ContainsKey(key) ? causes[key] + 1 : 1;
                }
            }
            string causeStr = "";
            foreach (var kv in causes) causeStr += kv.Key + ":" + kv.Value + " ";
            Console.WriteLine("[DIAG] avgDay=" + (totalDays / 24f).ToString("0.0") + " causes: " + causeStr);
            int botWins = 0;
            for (int r = 0; r < 16; r++)
            {
                WorldState w = AshfallEngine.CreateGame(GameData.ScenarioOrder[r % 4], "BOT-" + r, GameData.MapOrder[r % 4]);
                for (int d = 0; d < 105 && !w.Ended; d++)
                {
                    Person h = w.GetHero();
                    if (w.PendingCrossroad != null)
                    {
                        CrossroadOption co;
                        GoalsEngine.ResolveGoalCrossroad(w, "A", out co);
                    }
                    string msg;
                    if (w.Tether < 65f && w.Influence >= 4) AshfallEngine.ApplyWatcherPower(w, "stabilize", h.NodeId, out msg);
                    else if (h.Food <= 3 && w.Influence >= 3) AshfallEngine.ApplyWatcherPower(w, "cache", h.NodeId, out msg);
                    else if ((h.Exposure >= 40f || h.Health < 70f) && w.Influence >= 3) AshfallEngine.ApplyWatcherPower(w, "power", h.NodeId, out msg);
                    else if (w.Nodes[h.NodeId].Enemies.Count > 0 && w.Influence >= 3) AshfallEngine.ApplyWatcherPower(w, "mend", h.NodeId, out msg);
                    AshfallEngine.AdvanceDay(w);
                }
                if (w.Victory) botWins++;
            }
            float basePct = baseWins / 24f * 100f;
            float botPct = botWins / 16f * 100f;
            float liftPp = botPct - basePct;
            Console.WriteLine("[INFO] balance: baseline24=" + basePct.ToString("0") + "% watcherBot16=" + botPct.ToString("0") + "% lift=" + liftPp.ToString("+0;-0;0") + "pp");
            Assert(basePct >= 10f && basePct <= 60f, "Baseline survival out of [10,60]%: " + basePct);
            Assert(liftPp >= 20f, "Watcher bot lift below +20pp: " + liftPp);

            Console.WriteLine("ALL_UNITY_SIM_ASSERTIONS_PASS");
            return 0;
        }
    }
}
