using System;
using System.Collections.Generic;

namespace Ashfall.Sim
{
    public struct ThreatTickResult
    {
        public float TetherDelta;
        public bool WaveTriggered;
        public bool Severed;
    }

    /// <summary>
    /// Watcher Tether Threat Loop, Disruptor beacons, 20-day Cataclysm Waves & weekly Disaster rotation.
    /// Exact tuned C# port of src/sim/watcherThreat.js.
    /// </summary>
    public static class WatcherThreatSystem
    {
        public static void InitWatcherThreat(WorldState world)
        {
            if (world == null) return;
            if (world.TetherMax <= 0f) world.TetherMax = 100f;
            if (world.Tether <= 0f && !world.TetherSevered && world.Day <= 1) world.Tether = 100f;
            if (world.NextWaveDay <= 0) world.NextWaveDay = 20;
            if (string.IsNullOrEmpty(world.DisasterPhase)) world.DisasterPhase = GameData.DisasterPhases[0];
            if (world.QuakeTimer <= 0f) world.QuakeTimer = 28f;
            if (world.OrbitalTimer <= 0f) world.OrbitalTimer = 22f;
        }

        public static List<TownNode> GetActiveDisruptorNodes(WorldState world)
        {
            var list = new List<TownNode>();
            if (world == null) return list;
            for (int i = 0; i < world.Nodes.Count; i++)
            {
                TownNode n = world.Nodes[i];
                if (n != null && n.Disruptor != null && n.Disruptor.Hp > 0f) list.Add(n);
            }
            return list;
        }

        public static DisruptorState SpawnDisruptor(WorldState world, TownNode preferredNode = null)
        {
            if (world == null || world.Ended) return null;
            if (GetActiveDisruptorNodes(world).Count >= 2) return null;

            TownNode target = preferredNode;
            if (target == null || target.Disruptor != null)
            {
                Person hero = world.GetHero();
                int heroNode = hero != null ? hero.NodeId : -1;
                var pool = new List<TownNode>();
                var fallback = new List<TownNode>();
                for (int i = 0; i < world.Nodes.Count; i++)
                {
                    TownNode n = world.Nodes[i];
                    if (n.IsSanctuary || n.Disruptor != null) continue;
                    fallback.Add(n);
                    if (n.Id != heroNode) pool.Add(n);
                }
                List<TownNode> src = pool.Count > 0 ? pool : fallback;
                if (src.Count == 0) return null;
                target = world.Rng.Pick(src);
            }

            ScenarioDef sc = world.Scenario ?? GameData.Scenarios["zombies"];
            int phaseId = world.Phase != null ? world.Phase.Id : 1;
            int hp = sc.DisruptorMaxHp + phaseId * 8;
            // Deterministic clear spot away from buildings/avenues
            float[,] safeSpots =
            {
                { 10.5f, -3.5f }, { -10.5f, 3.5f }, { 8.5f, 10.5f }, { -8.5f, -3.5f }, { 19.0f, 3.6f }, { -19.0f, -3.6f }
            };
            int sIdx = world.Rng.Int(0, safeSpots.GetLength(0) - 1);
            var d = new DisruptorState
            {
                Id = "disrupt_" + world.Day + "_" + world.Rng.Int(100, 9999),
                Kind = sc.DisruptorKind,
                Name = sc.DisruptorName,
                ShortLabel = sc.DisruptorShort,
                Hp = hp,
                MaxHp = hp,
                Wx = safeSpots[sIdx, 0],
                Wz = safeSpots[sIdx, 1],
                SpawnedDay = world.Day,
                DrainPerDay = 1.2f,
            };
            target.Disruptor = d;
            world.LogEvent("TETHER ALERT: A " + d.Name + " manifested at " + target.Name + "! (-1.2% Tether/day until shattered)", "crisis", target.Id);
            return d;
        }

        public static bool DamageTownDisruptor(WorldState world, TownNode node, float dmg, string sourceLabel, out float remaining)
        {
            remaining = node != null && node.Disruptor != null ? node.Disruptor.Hp : 0f;
            if (world == null || node == null || node.Disruptor == null || dmg <= 0f) return false;
            node.Disruptor.Hp = Math.Max(0f, (float)Math.Round(node.Disruptor.Hp - dmg, 1));
            remaining = node.Disruptor.Hp;
            if (node.Disruptor.Hp <= 0f)
            {
                string label = node.Disruptor.Name;
                node.Disruptor = null;
                world.Tether = SimMath.Clamp(world.Tether + 14f, 0f, world.TetherMax);
                world.Stats.DisruptorsDestroyed++;
                world.LogEvent("DISRUPTOR SHATTERED: " + sourceLabel + " destroyed the " + label + " at " + node.Name + "! (+14% Watcher Tether)", "milestone", node.Id);
                return true;
            }
            return false;
        }

        public static bool StabilizeWatcherTether(WorldState world, TownNode node, out int gain)
        {
            gain = 0;
            if (world == null || world.Ended) return false;
            InitWatcherThreat(world);
            float before = world.Tether;
            world.Tether = SimMath.Clamp(world.Tether + 20f, 0f, world.TetherMax);
            gain = (int)Math.Round(world.Tether - before);
            if (node != null && node.Disruptor != null)
            {
                float rem;
                DamageTownDisruptor(world, node, 18f, "Watcher Anchor", out rem);
            }
            world.LogEvent("Watcher stabilized the Tether Anchor (" + (int)Math.Round(before) + "% -> " + (int)Math.Round(world.Tether) + "%).", "watcher", node != null ? node.Id : world.SelectedNodeId);
            return true;
        }

        private static bool IsWaveDay(int day)
        {
            for (int i = 0; i < GameData.WaveDays.Length; i++)
            {
                if (GameData.WaveDays[i] == day) return true;
            }
            return false;
        }

        public static ThreatTickResult TickWatcherThreatDaily(
            WorldState world,
            Action<WorldState, TownNode, string, int> spawnEnemySquadFn,
            Action<WorldState, bool, string> finishStoryFn)
        {
            var result = new ThreatTickResult();
            if (world == null || world.Ended) return result;
            InitWatcherThreat(world);

            // Rotate Natural Disaster weekly phase
            if (world.Scenario != null && world.Scenario.Id == "disasters")
            {
                int phaseIdx = ((world.Day - 1) / 7) % GameData.DisasterPhases.Length;
                string nextPhase = GameData.DisasterPhases[phaseIdx];
                if (nextPhase != world.DisasterPhase)
                {
                    world.DisasterPhase = nextPhase;
                    Person h = world.GetHero();
                    world.LogEvent("CATACLYSM SHIFT: The skies turn to " + nextPhase.ToUpperInvariant() + " across the wasteland!", "crisis", h != null ? h.NodeId : 0);
                }
            }

            // Spawn Disruptors starting Day 14 (max 2 active)
            List<TownNode> activeBefore = GetActiveDisruptorNodes(world);
            if (world.Day >= 14 && activeBefore.Count < 2)
            {
                float chance = activeBefore.Count == 0 ? 0.22f : 0.10f;
                if (world.Rng.Chance(chance))
                {
                    SpawnDisruptor(world);
                }
            }

            // Autonomous defenders damage local Disruptors daily (-14 HP/day base); unattended burn out after 14 days
            List<TownNode> current = GetActiveDisruptorNodes(world);
            for (int i = 0; i < current.Count; i++)
            {
                TownNode n = current[i];
                List<Person> occ = world.GetOccupants(n.Id);
                if (occ.Count > 0)
                {
                    bool hasTower = n.Settlement.Watchtower > 0;
                    float dmg = 14f + (occ.Count - 1) * 4f + (hasTower ? 8f : 0f);
                    float rem;
                    DamageTownDisruptor(world, n, dmg, occ[0].ShortName, out rem);
                }
                else if (world.Day - n.Disruptor.SpawnedDay >= 14)
                {
                    world.LogEvent("The unattended " + n.Disruptor.Name + " at " + n.Name + " burned itself out.", "info", n.Id);
                    n.Disruptor = null;
                }
            }

            // Tuned daily Tether drift
            List<TownNode> activeAfter = GetActiveDisruptorNodes(world);
            float disruptorDrain = Math.Min(2.4f, activeAfter.Count * 1.2f);
            Person hero = world.GetHero();
            float faith = hero != null ? hero.Faith : 50f;
            float faithDelta = faith < 25f ? -0.8f : (faith >= 55f ? 1.5f : 0f);
            int shrineCount = 0;
            for (int i = 0; i < world.Nodes.Count; i++)
            {
                if (world.Nodes[i].HasBuiltBuilding("shrine") && world.GetOccupants(world.Nodes[i].Id).Count > 0) shrineCount++;
            }
            float tetherDelta = (float)Math.Round(shrineCount * 4.0f + faithDelta - disruptorDrain, 1);
            world.Tether = SimMath.Clamp(world.Tether + tetherDelta, 0f, world.TetherMax);
            result.TetherDelta = tetherDelta;

            if (world.Tether < 25f && world.Tether > 0f)
            {
                world.LogEvent("WARNING: Watcher Tether critically low (" + (int)Math.Round(world.Tether) + "%)! Stabilize Anchor or shatter Disruptors.", "crisis", hero != null ? hero.NodeId : 0);
            }

            // 20-day Cataclysm Waves
            if (world.Day >= world.NextWaveDay && IsWaveDay(world.Day))
            {
                result.WaveTriggered = true;
                TriggerCataclysmWave(world, spawnEnemySquadFn, finishStoryFn);
            }

            if (world.Tether <= 0f && !world.Ended)
            {
                world.TetherSevered = true;
                result.Severed = true;
                if (finishStoryFn != null) finishStoryFn(world, false, "tether_severed");
            }
            return result;
        }

        private static void TriggerCataclysmWave(
            WorldState world,
            Action<WorldState, TownNode, string, int> spawnEnemySquadFn,
            Action<WorldState, bool, string> finishStoryFn)
        {
            int waveDay = world.NextWaveDay;
            Person hero = world.GetHero();
            TownNode targetNode = world.Nodes[SimMath.ClampInt(hero != null ? hero.NodeId : 0, 0, world.Nodes.Count - 1)];
            string waveName = world.Scenario != null ? world.Scenario.WaveName : "Cataclysm Wave";
            world.WaveIndex++;

            List<Person> occ = world.GetOccupants(targetNode.Id);
            float occDef = 0f;
            for (int i = 0; i < occ.Count; i++) occDef += 12f + occ[i].Gear * 5f;
            float defenseScore =
                targetNode.Settlement.Barricades * 14f +
                targetNode.Settlement.Watchtower * 18f +
                occDef +
                (targetNode.Effects.PoweredDays > 0 ? 16f : 0f) +
                (targetNode.Effects.WarningDays > 0 ? 10f : 0f);
            float waveThreat = 32f + world.WaveIndex * 18f;

            if (spawnEnemySquadFn != null && world.Scenario != null)
            {
                spawnEnemySquadFn(world, targetNode, world.Scenario.PrimaryEnemy, Math.Min(3, 1 + (int)Math.Floor(world.WaveIndex * 0.6f)));
                if (world.WaveIndex >= 2 && targetNode.Enemies.Count < 2)
                {
                    spawnEnemySquadFn(world, targetNode, world.Scenario.SecondaryEnemy, 2);
                }
            }
            if (GetActiveDisruptorNodes(world).Count < 2)
            {
                SpawnDisruptor(world, targetNode.Disruptor == null ? targetNode : null);
            }

            if (defenseScore >= waveThreat)
            {
                world.Tether = SimMath.Clamp(world.Tether + 18f, 0f, world.TetherMax);
                world.Stats.WavesRepelled++;
                world.LogEvent("DAY " + waveDay + " " + waveName.ToUpperInvariant() + " REPELLED! " + targetNode.Name + " held the line (+18% Tether).", "milestone", targetNode.Id);
                if (hero != null)
                {
                    hero.Morale = SimMath.Clamp(hero.Morale + 10f, 0f, 100f);
                    GoalsEngine.AddMemory(hero, world.Day, "Withstood the " + waveName + " on Day " + waveDay + ".");
                }
            }
            else
            {
                int tetherHit = Math.Min(12, (int)Math.Round(5f + world.WaveIndex * 1.5f));
                world.Tether = SimMath.Clamp(world.Tether - tetherHit, 0f, world.TetherMax);
                world.LogEvent("DAY " + waveDay + " " + waveName.ToUpperInvariant() + "! Surge overwhelmed " + targetNode.Name + " (-" + tetherHit + "% Tether).", "crisis", targetNode.Id);
                if (hero != null)
                {
                    hero.Morale = SimMath.Clamp(hero.Morale - 8f, 0f, 100f);
                    GoalsEngine.AddMemory(hero, world.Day, "Barely survived the " + waveName + " on Day " + waveDay + ".");
                }
            }

            int nextWave = 100;
            for (int i = 0; i < GameData.WaveDays.Length; i++)
            {
                if (GameData.WaveDays[i] > world.Day) { nextWave = GameData.WaveDays[i]; break; }
            }
            world.NextWaveDay = nextWave;

            if (world.Tether <= 0f && finishStoryFn != null)
            {
                world.TetherSevered = true;
                finishStoryFn(world, false, "tether_severed");
            }
        }

        public static bool TickWatcherThreatRealtime(WorldState world, float dtSec, SimEventCallbacks hooks = null)
        {
            if (world == null || world.Paused || world.Ended) return false;
            InitWatcherThreat(world);
            float safeDt = SimMath.Clamp(dtSec, 0f, 0.25f);
            if (safeDt <= 0f) return false;

            bool changed = false;
            int selIdx = SimMath.ClampInt(world.SelectedNodeId, 0, world.Nodes.Count - 1);
            TownNode selNode = world.Nodes[selIdx];

            if (selNode.Disruptor != null && selNode.Disruptor.Hp > 0f)
            {
                world.Tether = SimMath.Clamp(world.Tether - 0.12f * safeDt, 0f, world.TetherMax);
                changed = true;
                List<Person> occ = world.GetOccupants(selNode.Id);
                int activeCount = 0;
                string attacker = "Watchtower";
                for (int i = 0; i < occ.Count; i++)
                {
                    if (occ[i].Travel == null)
                    {
                        if (activeCount == 0) attacker = occ[i].ShortName;
                        activeCount++;
                    }
                }
                float towerBonus = selNode.Settlement.Watchtower > 0 ? 1.8f : 0f;
                float defenseDps = activeCount * 0.55f + towerBonus;
                if (defenseDps > 0f)
                {
                    float rem;
                    bool destroyed = DamageTownDisruptor(world, selNode, defenseDps * safeDt, attacker, out rem);
                    if (destroyed && hooks != null && hooks.OnDisruptorDestroyed != null)
                    {
                        hooks.OnDisruptorDestroyed(selNode);
                    }
                }
                if (world.Tether <= 0f && !world.Ended)
                {
                    world.TetherSevered = true;
                    if (hooks != null && hooks.OnTetherSevered != null) hooks.OnTetherSevered();
                }
            }

            if (world.Scenario != null && world.Scenario.Id == "disasters" && world.DisasterPhase == "quake")
            {
                world.QuakeTimer -= safeDt;
                if (world.QuakeTimer <= 0f)
                {
                    world.QuakeTimer = world.Rng.Range(24f, 40f);
                    if (hooks != null && hooks.OnQuake != null) hooks.OnQuake(selNode);
                }
            }

            if (world.Scenario != null && world.Scenario.Id == "aliens")
            {
                world.OrbitalTimer -= safeDt;
                if (world.OrbitalTimer <= 0f)
                {
                    world.OrbitalTimer = world.Rng.Range(18f, 32f);
                    if (hooks != null && hooks.OnOrbitalSweep != null) hooks.OnOrbitalSweep(selNode);
                }
            }

            return changed;
        }
    }
}
