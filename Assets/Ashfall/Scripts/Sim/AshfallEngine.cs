using System;
using System.Collections.Generic;

namespace Ashfall.Sim
{
    /// <summary>
    /// Serializable snapshot DTOs compatible with BOTH UnityEngine.JsonUtility and System.Text.Json.
    /// </summary>
    [Serializable]
    public sealed class WorldSnapshot
    {
        public string Seed;
        public uint SeedHash;
        public string ScenarioId;
        public string MapId;
        public int Day;
        public float GameMinutes;
        public float TotalMinutes;
        public float SimSpeed;
        public int LastHourProcessed;
        public int Influence;
        public int MaxInfluence;
        public int WindsCooldown;
        public bool SanctuaryActive;
        public int RepHearth;
        public int RepExchange;
        public int RepJackals;
        public bool Ended;
        public bool Victory;
        public string EpilogueTitle;
        public string EpilogueBody;
        public int SelectedNodeId;
        public string SelectedPersonId;
        public int EnemySeq;
        public float Tether;
        public float TetherMax;
        public int WaveIndex;
        public int NextWaveDay;
        public string DisasterPhase;
        public PendingCrossroadState PendingCrossroad;
        public bool TetherSevered;
        public SimStats Stats;
        public List<TownNode> Nodes = new List<TownNode>();
        public List<Person> People = new List<Person>();
        public List<ChronicleEntry> Chronicle = new List<ChronicleEntry>();
        public List<ChatterEntry> Chatter = new List<ChatterEntry>();
    }

    public static class WorldSaveCodec
    {
        public static WorldSnapshot ToSnapshot(WorldState world)
        {
            return new WorldSnapshot
            {
                Seed = world.Seed,
                SeedHash = world.SeedHash,
                ScenarioId = world.Scenario != null ? world.Scenario.Id : "zombies",
                MapId = world.Map != null ? world.Map.Id : "sunken_basin",
                Day = world.Day,
                GameMinutes = world.GameMinutes,
                TotalMinutes = world.TotalMinutes,
                SimSpeed = world.SimSpeed,
                LastHourProcessed = world.LastHourProcessed,
                Influence = world.Influence,
                MaxInfluence = world.MaxInfluence,
                WindsCooldown = world.WindsCooldown,
                SanctuaryActive = world.SanctuaryActive,
                RepHearth = world.RepHearth,
                RepExchange = world.RepExchange,
                RepJackals = world.RepJackals,
                Ended = world.Ended,
                Victory = world.Victory,
                EpilogueTitle = world.EpilogueTitle,
                EpilogueBody = world.EpilogueBody,
                SelectedNodeId = world.SelectedNodeId,
                SelectedPersonId = world.SelectedPersonId,
                EnemySeq = world.EnemySeq,
                Tether = world.Tether,
                TetherMax = world.TetherMax,
                WaveIndex = world.WaveIndex,
                NextWaveDay = world.NextWaveDay,
                DisasterPhase = world.DisasterPhase,
                PendingCrossroad = world.PendingCrossroad,
                TetherSevered = world.TetherSevered,
                Stats = world.Stats ?? new SimStats(),
                Nodes = world.Nodes ?? new List<TownNode>(),
                People = world.People ?? new List<Person>(),
                Chronicle = world.Chronicle ?? new List<ChronicleEntry>(),
                Chatter = world.Chatter ?? new List<ChatterEntry>(),
            };
        }

        public static WorldState FromSnapshot(WorldSnapshot snap)
        {
            if (snap == null || snap.Nodes == null || snap.People == null) return null;
            string scId = GameData.ResolveScenarioId(snap.ScenarioId);
            MapDef map;
            if (!GameData.Maps.TryGetValue(snap.MapId ?? "", out map)) map = GameData.Maps["sunken_basin"];
            var rng = new SimRng((snap.Seed ?? "ASH-SAVE") + "-D" + snap.Day);
            var world = new WorldState
            {
                Seed = snap.Seed ?? rng.SeedStr,
                SeedHash = snap.SeedHash,
                Scenario = GameData.Scenarios[scId],
                Map = map,
                Rng = rng,
                Day = Math.Max(1, snap.Day),
                GameMinutes = snap.GameMinutes,
                TotalMinutes = snap.TotalMinutes,
                SimSpeed = SimMath.Clamp(snap.SimSpeed <= 0f ? 1f : snap.SimSpeed, 1f, 8f),
                LastHourProcessed = snap.LastHourProcessed,
                Phase = GameData.GetPhase(Math.Max(1, snap.Day)),
                Influence = snap.Influence,
                MaxInfluence = snap.MaxInfluence <= 0 ? 10 : snap.MaxInfluence,
                WindsCooldown = snap.WindsCooldown,
                SanctuaryActive = snap.SanctuaryActive,
                RepHearth = snap.RepHearth,
                RepExchange = snap.RepExchange,
                RepJackals = snap.RepJackals,
                Ended = snap.Ended,
                Victory = snap.Victory,
                EpilogueTitle = snap.EpilogueTitle,
                EpilogueBody = snap.EpilogueBody,
                SelectedNodeId = snap.SelectedNodeId,
                SelectedPersonId = string.IsNullOrEmpty(snap.SelectedPersonId) ? "hero" : snap.SelectedPersonId,
                EnemySeq = Math.Max(1, snap.EnemySeq),
                Tether = snap.Tether,
                TetherMax = snap.TetherMax <= 0f ? 100f : snap.TetherMax,
                WaveIndex = snap.WaveIndex,
                NextWaveDay = snap.NextWaveDay <= 0 ? 20 : snap.NextWaveDay,
                DisasterPhase = string.IsNullOrEmpty(snap.DisasterPhase) ? "ashfall" : snap.DisasterPhase,
                PendingCrossroad = snap.PendingCrossroad,
                TetherSevered = snap.TetherSevered,
                Stats = snap.Stats ?? new SimStats(),
                Nodes = snap.Nodes,
                People = snap.People,
                Chronicle = snap.Chronicle ?? new List<ChronicleEntry>(),
                Chatter = snap.Chatter ?? new List<ChatterEntry>(),
                NextChatterMin = snap.TotalMinutes + 8f,
            };
            for (int i = 0; i < world.People.Count; i++)
            {
                world.UsedNames.Add(world.People[i].Name);
                if (world.People[i].Pose == null) world.People[i].Pose = new ActorRuntimePose();
            }
            WatcherThreatSystem.InitWatcherThreat(world);
            return world;
        }
    }

    /// <summary>
    /// Full headless v3 simulation engine for ASHFALL: 100 Days (Unity 6 & .NET 8 compatible).
    /// Zero UnityEngine dependencies.
    /// </summary>
    public static class AshfallEngine
    {
        public static string CreateUniqueName(SimRng rng, HashSet<string> used)
        {
            for (int i = 0; i < 60; i++)
            {
                string full = rng.Pick(GameData.FirstNames) + " " + rng.Pick(GameData.LastNames);
                if (used.Add(full)) return full;
            }
            string fb = "Survivor " + (used.Count + 1);
            used.Add(fb);
            return fb;
        }

        private static string AssignPersonality(Person p, SimRng rng)
        {
            string[] ids = GameData.PersonalityIds;
            float[] weights =
            {
                20f + (p.Bravery - 40) * 0.4f,
                18f + (p.Empathy - 40) * 0.45f + (p.Trust - 40) * 0.3f,
                18f + (55 - p.Trust) * 0.5f,
                14f + (p.Bravery - 50) * 0.5f + (50 - p.Empathy) * 0.35f,
                16f + (p.Curiosity - 45) * 0.55f,
                16f + (p.Empathy - 45) * 0.55f,
                14f + (p.Curiosity - 45) * 0.3f + (55 - p.Empathy) * 0.35f,
                14f + (50 - p.Trust) * 0.45f,
            };
            string best = "stoic";
            float bestVal = -999f;
            for (int i = 0; i < ids.Length; i++)
            {
                float v = weights[i] + rng.Range(0f, 32f);
                if (v > bestVal) { bestVal = v; best = ids[i]; }
            }
            p.PersonalityId = best;
            return best;
        }

        public static string ComputeMood(Person p, WorldState world)
        {
            if (!p.Alive) return "Fallen";
            TownNode n = world.Nodes[SimMath.ClampInt(p.NodeId, 0, world.Nodes.Count - 1)];
            if (p.Health < 38f) return "Wounded";
            if (p.Hunger > 70f) return "Starving";
            if (p.Exposure > 65f) return "Exhausted";
            if (p.Morale < 30f) return "Bitter";
            if (n.Enemies.Count > 0) return p.Bravery > 62 ? "Focused" : "Anxious";
            if (p.Travel != null) return "Determined";
            if (p.Morale >= 78f) return p.PersonalityId == "optimist" ? "Inspired" : "Hopeful";
            if (n.HazardWeather) return "Wary";
            return p.PersonalityId == "cynic" ? "Guarded" : "Steady";
        }

        public static Person CreatePerson(SimRng rng, string id, HashSet<string> usedNames, int nodeId, bool isHero)
        {
            RoleDef roleObj = rng.Pick(GameData.Roles);
            string name = CreateUniqueName(rng, usedNames);
            int bravery = SimMath.ClampInt((int)Math.Round(rng.Range(28f, 86f) + roleObj.BraveryBias), 10, 98);
            int empathy = SimMath.ClampInt((int)Math.Round(rng.Range(28f, 88f) + roleObj.EmpathyBias), 5, 98);
            int curiosity = SimMath.ClampInt((int)Math.Round(rng.Range(25f, 88f) + roleObj.CuriosityBias), 10, 98);
            int trust = SimMath.ClampInt((int)Math.Round(rng.Range(25f, 82f) + roleObj.TrustBias), 8, 95);

            string factionId = "free";
            if (!isHero)
            {
                if (empathy >= 60 && roleObj.Role != "Drifter") factionId = "hearth";
                else if (roleObj.Role == "Courier" || roleObj.Role == "Mechanic" || (curiosity >= 62 && empathy >= 38)) factionId = "exchange";
                else if (empathy < 40 || roleObj.Role == "Drifter" || (roleObj.Role == "Scavenger" && trust < 36)) factionId = "jackals";
                else factionId = rng.Chance(0.45f) ? "hearth" : (rng.Chance(0.55f) ? "exchange" : "free");
            }

            int unlockDay = isHero ? 1 : ((id == "npc_1" || id == "npc_2" || id == "npc_3" || id == "npc_4") ? 1 : rng.Int(2, 7));
            int spaceIdx = name.IndexOf(' ');
            var p = new Person
            {
                Id = id,
                Name = name,
                ShortName = spaceIdx > 0 ? name.Substring(0, spaceIdx) : name,
                Role = roleObj.Role,
                IsHero = isHero,
                Alive = true,
                NodeId = nodeId,
                PrevNodeId = nodeId,
                Health = isHero ? 92f : (float)Math.Round(rng.Range(78f, 100f)),
                Hunger = (float)Math.Round(rng.Range(10f, 26f)),
                Morale = isHero ? 74f : (float)Math.Round(rng.Range(52f, 82f)),
                Exposure = (float)Math.Round(rng.Range(0f, 14f)),
                Food = isHero ? 5 : roleObj.Food + rng.Int(0, 1),
                Meds = isHero ? 2 : roleObj.Meds,
                Gear = isHero ? 2 : roleObj.Gear,
                Scrap = isHero ? 8 : rng.Int(4, 11),
                FactionId = factionId,
                Faith = SimMath.Clamp((float)Math.Round(trust * 0.55f + curiosity * 0.45f), 15f, 95f),
                Bravery = isHero ? SimMath.ClampInt(bravery + 8, 35, 96) : bravery,
                Empathy = isHero ? SimMath.ClampInt(empathy + 6, 30, 96) : empathy,
                Curiosity = curiosity,
                Trust = trust,
                QuestUnlockDay = unlockDay,
                ActivityUntilMin = 390f + rng.Int(10, 55),
                Visited = new List<int> { nodeId },
            };
            AssignPersonality(p, rng);

            if (isHero)
            {
                p.Epithet = rng.Pick(GameData.HeroEpithets);
                p.Backstory = rng.Pick(GameData.HeroBackstories);
                p.Quirk = rng.Pick(GameData.HeroQuirks);
                GoalsEngine.AddMemory(p, 1, "Began the 100-day watch as the collapse settled in.");
            }
            else
            {
                GoalsEngine.AddMemory(p, 1, "Awoke seeking safety and steady rations (" + GameData.Factions[factionId].ShortLabel + ").");
            }
            return p;
        }

        public static WorldState CreateGame(string scenarioId = "random", string seedStr = null, string mapId = "random")
        {
            var rng = new SimRng(seedStr);
            string pickedSc = (string.IsNullOrEmpty(scenarioId) || scenarioId == "random")
                ? rng.Pick(GameData.ScenarioOrder)
                : GameData.ResolveScenarioId(scenarioId);
            ScenarioDef scenario = GameData.Scenarios[pickedSc];

            string pickedMap = (!string.IsNullOrEmpty(mapId) && mapId != "random" && GameData.Maps.ContainsKey(mapId))
                ? mapId
                : rng.Pick(GameData.MapOrder);
            MapDef mapDef = GameData.Maps[pickedMap];

            BuiltWorldMap built = MapGenerator.BuildWorldMap(rng, scenario, mapDef);
            var nodes = built.Nodes;

            // Choose a western starting node (prefer St. Jude Clinic when near west so foundation matches)
            int heroStart = 0;
            var nonSanc = new List<TownNode>();
            for (int i = 0; i < nodes.Count; i++)
            {
                if (!nodes[i].IsSanctuary) nonSanc.Add(nodes[i]);
            }
            nonSanc.Sort((a, b) => a.X.CompareTo(b.X));
            int pickRange = Math.Min(4, nonSanc.Count);
            heroStart = nonSanc[rng.Int(0, pickRange - 1)].Id;

            var world = new WorldState
            {
                Seed = rng.SeedStr,
                SeedHash = built.SeedHash,
                Scenario = scenario,
                Map = mapDef,
                Rng = rng,
                Phase = GameData.GetPhase(1),
                Nodes = nodes,
                SelectedNodeId = heroStart,
                SelectedPersonId = "hero",
            };

            Person hero = CreatePerson(rng, "hero", world.UsedNames, heroStart, true);
            world.People.Add(hero);

            for (int i = 1; i <= 13; i++)
            {
                int startId;
                if (i == 1 || i == 2) startId = heroStart;
                else if (i == 3 && nodes[heroStart].Neighbors.Count > 0) startId = rng.Pick(nodes[heroStart].Neighbors);
                else startId = rng.Pick(nonSanc).Id;
                Person npc = CreatePerson(rng, "npc_" + i, world.UsedNames, startId, false);
                world.People.Add(npc);
            }

            if (world.People.Count > 1 && world.People[1].FactionId == "jackals") world.People[1].FactionId = "exchange";

            // Seed initial relationships
            for (int i = 0; i < world.People.Count; i++)
            {
                for (int j = i + 1; j < world.People.Count; j++)
                {
                    Person a = world.People[i], b = world.People[j];
                    int sameFac = (a.FactionId == b.FactionId && a.FactionId != "free") ? 14 : 0;
                    int clash = ((a.FactionId == "jackals" && b.FactionId == "hearth") || (b.FactionId == "jackals" && a.FactionId == "hearth")) ? -18 : 0;
                    int val = SimMath.ClampInt((int)Math.Round(((a.Empathy + b.Empathy) - 110) * 0.25f + sameFac + clash + rng.Range(-26f, 24f)), -65, 55);
                    a.SetRelationship(b.Id, val);
                    b.SetRelationship(a.Id, val);
                }
            }

            WatcherThreatSystem.InitWatcherThreat(world);
            GoalsEngine.AssignDeepHeroAmbition(world, hero);

            TownNode startNode = nodes[heroStart];
            startNode.Settlement.Campfire = 1;
            startNode.Settlement.Tents = 1;
            startNode.Settlement.Barricades = 1;
            startNode.Settlement.BarricadeMaxHp = 60f;
            startNode.Settlement.BarricadeHp = 60f;
            startNode.FactionControl = "hearth";

            SpawnEnemySquad(world, startNode, scenario.PrimaryEnemy, 2);
            var dangerSorted = new List<TownNode>(nonSanc);
            dangerSorted.Remove(startNode);
            dangerSorted.Sort((a, b) => b.Danger.CompareTo(a.Danger));
            for (int i = 0; i < Math.Min(6, dangerSorted.Count); i++)
            {
                string kind = (i % 2 == 0) ? scenario.PrimaryEnemy : scenario.SecondaryEnemy;
                SpawnEnemySquad(world, dangerSorted[i], kind, rng.Int(2, 3));
            }

            DistributeWeekOneQuests(world);
            for (int i = 0; i < world.People.Count; i++)
            {
                Person p = world.People[i];
                DialogueEngine.SeedRumorFromNode(world, p, nodes[p.NodeId]);
                p.Mood = ComputeMood(p, world);
            }

            // Place starting town occupants cleanly around the plaza
            List<Person> startOcc = world.GetOccupants(heroStart);
            float[,] initSpots = { { -3.8f, 1.8f }, { 3.8f, 1.8f }, { 0.2f, -4.6f } };
            for (int i = 0; i < startOcc.Count; i++)
            {
                int k = i % 3;
                startOcc[i].Pose.X = initSpots[k, 0];
                startOcc[i].Pose.Z = initSpots[k, 1];
                startOcc[i].Pose.Mode = i == 0 ? "guard" : (i == 1 ? "barter" : "build");
                startOcc[i].ActivityLabel = i == 0 ? "Watching " + startNode.Name : (i == 1 ? "Trading notes" : "Reinforcing hearth");
            }
            if (startOcc.Count >= 2)
            {
                ActiveChat chat = DialogueEngine.ComposeDynamicConversation(world, startNode, startOcc[1], startOcc[0]);
                if (chat != null)
                {
                    world.ActiveChats.Add(chat);
                    world.AddChatter(startNode.Id, chat.Turns[0].SpeakerId, chat.Turns[0].SpeakerName, chat.Kind, chat.Turns[0].Text, startOcc[0].ShortName);
                }
            }

            world.LogEvent("Day 1 - " + scenario.Name + " (" + scenario.Category + ") grips " + mapDef.Name + ". " + hero.Name + " vows \"" + hero.OriginGoal.Title + "\".", "milestone", heroStart);
            return world;
        }

        public static void DistributeWeekOneQuests(WorldState world)
        {
            for (int i = 0; i < world.People.Count; i++)
            {
                Person p = world.People[i];
                if (!p.Alive || p.IsHero || p.PersonalQuest != null) continue;
                if (world.Day >= p.QuestUnlockDay || world.Day >= 7)
                {
                    GoalsEngine.AssignNpcAgenda(world, p);
                }
            }
        }

        public static EnemySquad SpawnEnemySquad(WorldState world, TownNode node, string kind, int count = 2, int fromNodeId = -1)
        {
            if (world == null || node == null || node.Enemies.Count >= 2) return null;
            string safeKind = string.IsNullOrEmpty(kind) ? "hounds" : kind;
            if (!GameData.EnemyPersonalities.ContainsKey(safeKind)) safeKind = "hounds";
            EnemyArchetypeDef pers = world.Rng.Pick(GameData.EnemyPersonalities[safeKind]);

            string name = "Threat";
            if (safeKind == "hounds") name = "Feral Hounds";
            else if (safeKind == "raiders") name = "Raider Marauders";
            else if (safeKind == "stalkers") name = world.Scenario != null ? world.Scenario.StalkerName : "Void Stalkers";
            else if (safeKind == "zombies") name = "Shambling Dead";
            else if (safeKind == "monsters") name = "Rift Behemoths";
            else if (safeKind == "aliens_trooper") name = "Alien Troopers";
            else if (safeKind == "aliens_drone") name = "Hover Drones";
            else if (safeKind == "aliens_tripod") name = "Harvester Tripod";

            int baseHp = safeKind == "aliens_tripod" ? 90
                : safeKind == "monsters" ? 54
                : safeKind == "aliens_trooper" ? 44
                : safeKind == "stalkers" ? 42
                : safeKind == "raiders" ? 38
                : safeKind == "zombies" ? 34
                : safeKind == "aliens_drone" ? 32
                : 28;
            int strength = safeKind == "aliens_tripod" ? 20
                : safeKind == "monsters" ? 15
                : safeKind == "aliens_trooper" ? 14
                : safeKind == "stalkers" ? 14
                : safeKind == "raiders" ? 12
                : safeKind == "aliens_drone" ? 12
                : safeKind == "zombies" ? 10
                : 9;
            int cnt = Math.Max(1, count);
            int maxHp = baseHp + (cnt - 1) * 14;
            int phaseId = world.Phase != null ? world.Phase.Id : 1;

            var sq = new EnemySquad
            {
                Id = "enemy_" + (world.EnemySeq++),
                Kind = safeKind,
                Name = name,
                PersonalityId = pers.Id,
                PersonalityName = pers.Name,
                EntryFromNodeId = fromNodeId,
                Morale = safeKind == "zombies" ? 100f : (safeKind.StartsWith("aliens") ? 95f : 75f),
                Count = cnt,
                Hp = maxHp,
                MaxHp = maxHp,
                Strength = strength + phaseId * 2,
            };
            node.Enemies.Add(sq);
            return sq;
        }

        public static string NextBuildKey(SettlementCounts st)
        {
            for (int i = 0; i < GameData.BuildOrder.Length; i++)
            {
                BuildOrderStepDef step = GameData.BuildOrder[i];
                int cur = GetBuildLevel(st, step.Key);
                if (cur < step.MaxLevel) return step.Key;
            }
            return null;
        }

        private static int GetBuildLevel(SettlementCounts st, string key)
        {
            if (key == "campfire") return st.Campfire;
            if (key == "tents") return st.Tents;
            if (key == "barricades") return st.Barricades;
            if (key == "garden") return st.Garden;
            if (key == "market") return st.Market;
            if (key == "workshop") return st.Workshop;
            if (key == "watchtower") return st.Watchtower;
            return 0;
        }

        public static void AdvanceSettlementBuild(WorldState world, TownNode node, Person builder, float progressDelta)
        {
            string key = NextBuildKey(node.Settlement);
            if (key == null) return;
            node.Settlement.BuildProgress += progressDelta;
            if (node.Settlement.BuildProgress < 2.0f) return;
            node.Settlement.BuildProgress = 0f;
            if (key == "campfire") node.Settlement.Campfire++;
            else if (key == "tents") node.Settlement.Tents++;
            else if (key == "barricades") { node.Settlement.Barricades++; node.Settlement.BarricadeMaxHp += 60f; node.Settlement.BarricadeHp += 60f; }
            else if (key == "garden") node.Settlement.Garden++;
            else if (key == "market") node.Settlement.Market++;
            else if (key == "workshop") node.Settlement.Workshop++;
            else if (key == "watchtower") node.Settlement.Watchtower++;
            world.Stats.StructuresBuilt++;
            world.LogEvent((builder != null ? builder.ShortName : "Crew") + " built " + key + " in " + node.Name + ".", "build", node.Id);
            if (builder != null) GoalsEngine.CheckNpcAgendaProgress(world, builder, "build");
        }

        public static void KillPerson(WorldState world, Person person, string causeKey)
        {
            if (!person.Alive) return;
            person.Alive = false;
            person.Health = 0f;
            person.DeathDay = world.Day;
            string causeText;
            if (!GameData.DeathCauses.TryGetValue(causeKey ?? "", out causeText)) causeText = "the collapse";
            person.DeathCause = causeText;
            TownNode n = world.Nodes[SimMath.ClampInt(person.NodeId, 0, world.Nodes.Count - 1)];
            world.LogEvent(person.Name + " (" + person.Role + ") fell at " + n.Name + " - " + causeText + ".", person.IsHero ? "hero-death" : "death", n.Id);

            List<Person> living = world.GetLiving();
            for (int i = 0; i < living.Count; i++)
            {
                Person other = living[i];
                int rel = other.GetRelationship(person.Id);
                if (rel >= 35 || other.NodeId == person.NodeId)
                {
                    other.Morale = SimMath.Clamp(other.Morale - (rel >= 50 ? 14f : 6f), 0f, 100f);
                    GoalsEngine.AddMemory(other, world.Day, "Lost " + person.ShortName + " at " + n.Name + ".");
                    if (rel >= 30 && !other.IsHero) GoalsEngine.MutateAgendaOnTrauma(world, other, person);
                }
            }

            if (person.IsHero)
            {
                FinishStory(world, false, "hero_fallen");
            }
        }

        public static void FinishStory(WorldState world, bool victory, string reason = null)
        {
            if (world == null || world.Ended) return;
            world.Ended = true;
            world.Victory = victory;
            if (reason == "tether_severed")
            {
                world.TetherSevered = true;
                world.EpilogueTitle = "Signal Severed";
                world.EpilogueBody = "On Day " + world.Day + ", Disruptor interference broke your Watcher Tether before Day 100.";
            }
            else if (victory)
            {
                world.EpilogueTitle = "Day 100 Dawn";
                world.EpilogueBody = world.GetHero().Name + " endured all 100 days of " + world.Scenario.Name + " with " + (int)Math.Round(world.Tether) + "% Tether remaining.";
            }
            else
            {
                world.EpilogueTitle = "The Quiet After";
                world.EpilogueBody = world.GetHero().Name + " fell on Day " + world.Day + " in " + world.Scenario.Name + ".";
            }
            world.LogEvent(world.EpilogueTitle + ": " + world.EpilogueBody, victory ? "milestone" : "hero-death", world.GetHero() != null ? world.GetHero().NodeId : 0);
        }

        public static bool ApplyWatcherPower(WorldState world, string powerId, int nodeId, out string message)
        {
            message = "";
            if (world == null || world.Ended) { message = "Story has concluded."; return false; }
            WatcherPowerDef def;
            if (!GameData.WatcherPowers.TryGetValue(powerId ?? "", out def)) { message = "Unknown power."; return false; }
            if (powerId == "winds" && world.WindsCooldown > 0) { message = "Shift Winds cooling down."; return false; }
            if (world.Influence < def.Cost) { message = "Need " + def.Cost + " Influence."; return false; }

            TownNode node = world.Nodes[SimMath.ClampInt(nodeId, 0, world.Nodes.Count - 1)];
            world.Influence -= def.Cost;
            world.Stats.InterventionsUsed++;

            if (powerId == "cache") node.Effects.CacheDays = def.Duration;
            else if (powerId == "beacon") node.Effects.BeaconDays = def.Duration;
            else if (powerId == "power") node.Effects.PoweredDays = def.Duration;
            else if (powerId == "warning") node.Effects.WarningDays = def.Duration;
            else if (powerId == "seal") node.Effects.SealedDays = def.Duration;
            else if (powerId == "whisper") node.Effects.WhisperDays = def.Duration;
            else if (powerId == "decoy") node.Effects.DecoyDays = def.Duration;
            else if (powerId == "mirage") node.Effects.MirageDays = def.Duration;
            else if (powerId == "mend")
            {
                node.Effects.MendDays = def.Duration;
                node.Settlement.BarricadeHp = node.Settlement.BarricadeMaxHp;
            }
            else if (powerId == "winds")
            {
                world.WindsCooldown = def.Cooldown;
                for (int i = 0; i < world.Nodes.Count; i++) world.Nodes[i].HazardWeather = false;
            }
            else if (powerId == "stabilize")
            {
                int gain;
                WatcherThreatSystem.StabilizeWatcherTether(world, node, out gain);
                message = "Stabilized Anchor (+" + gain + "% Tether).";
                return true;
            }

            List<Person> occ = world.GetOccupants(node.Id);
            for (int i = 0; i < occ.Count; i++)
            {
                occ[i].Faith = SimMath.Clamp(occ[i].Faith + 4f, 0f, 100f);
                occ[i].Morale = SimMath.Clamp(occ[i].Morale + 3f, 0f, 100f);
            }
            world.LogEvent("Watcher cast " + def.Label + " on " + node.Name + ".", "watcher", node.Id);
            message = def.Label + " active on " + node.Name + ".";
            return true;
        }

        public static bool PlaceBlueprintOmen(WorldState world, int nodeId, string plotId, string buildingType, out string message)
        {
            message = "";
            if (world == null || world.Ended) { message = "Story has ended."; return false; }
            TownNode node = world.Nodes[SimMath.ClampInt(nodeId, 0, world.Nodes.Count - 1)];
            BuildingTypeDef def;
            if (!GameData.BuildingTypes.TryGetValue(buildingType ?? "", out def)) { message = "Unknown building."; return false; }
            if (world.Influence < def.CostInf) { message = "Need " + def.CostInf + " Influence."; return false; }

            TownBuildingPlotDef chosen = null;
            for (int i = 0; i < GameData.TownBuildingPlots.Length; i++)
            {
                TownBuildingPlotDef pl = GameData.TownBuildingPlots[i];
                if (!string.IsNullOrEmpty(plotId))
                {
                    if (pl.Id == plotId && node.GetPlot(pl.Id) == null) { chosen = pl; break; }
                }
                else if (node.GetPlot(pl.Id) == null) { chosen = pl; break; }
            }
            if (chosen == null) { message = "No empty plots left in " + node.Name + "."; return false; }

            world.Influence -= def.CostInf;
            world.Stats.InterventionsUsed++;
            node.Buildings.Add(new BuildingPlotState
            {
                PlotId = chosen.Id,
                Type = def.Id,
                Status = "blueprint",
                Progress = 0f,
            });
            world.LogEvent("Blueprint placed: " + def.Name + " on " + chosen.Name + " in " + node.Name + ".", "build", node.Id);
            message = def.Name + " blueprint placed.";
            return true;
        }

        public static void TickRealTime(WorldState world, float dtSec, TownPhysicsWorld physicsWorld, SimEventCallbacks hooks = null)
        {
            if (world == null || world.Paused || world.Ended) return;
            float safeDt = SimMath.Clamp(dtSec, 0f, 0.25f);
            if (safeDt <= 0f) return;

            // 1 real minute = 1 game hour at 1x speed
            float gameMinDelta = safeDt * world.SimSpeed;
            world.GameMinutes += gameMinDelta;
            world.TotalMinutes += gameMinDelta;

            // Expire old chats / advance active chat turns
            for (int i = world.ActiveChats.Count - 1; i >= 0; i--)
            {
                ActiveChat c = world.ActiveChats[i];
                if (world.TotalMinutes >= c.NextTurnMin && c.TurnIdx + 1 < c.Turns.Count)
                {
                    c.TurnIdx++;
                    c.NextTurnMin = world.TotalMinutes + 6.5f;
                    ChatTurn t = c.Turns[c.TurnIdx];
                    Person partner = world.GetPerson(t.SpeakerId == c.AId ? c.BId : c.AId);
                    world.AddChatter(c.NodeId, t.SpeakerId, t.SpeakerName, c.Kind, t.Text, partner != null ? partner.ShortName : null);
                }
                if (world.TotalMinutes >= c.ExpiresMin)
                {
                    world.ActiveChats.RemoveAt(i);
                }
            }
            for (int i = world.SoloBubbles.Count - 1; i >= 0; i--)
            {
                if (world.TotalMinutes >= world.SoloBubbles[i].ExpiresMin) world.SoloBubbles.RemoveAt(i);
            }

            // Periodic live conversation / solo remark
            if (world.TotalMinutes >= world.NextChatterMin)
            {
                world.NextChatterMin = world.TotalMinutes + world.Rng.Range(10f, 18f);
                TownNode sel = world.Nodes[SimMath.ClampInt(world.SelectedNodeId, 0, world.Nodes.Count - 1)];
                List<Person> occ = world.GetOccupants(sel.Id);
                if (occ.Count >= 2 && world.ActiveChats.Count < 2)
                {
                    Person a = world.Rng.Pick(occ);
                    Person b = occ.Find(x => x.Id != a.Id);
                    if (b != null)
                    {
                        ActiveChat chat = DialogueEngine.ComposeDynamicConversation(world, sel, a, b);
                        if (chat != null)
                        {
                            world.ActiveChats.Add(chat);
                            world.AddChatter(sel.Id, chat.Turns[0].SpeakerId, chat.Turns[0].SpeakerName, chat.Kind, chat.Turns[0].Text, b.ShortName);
                        }
                    }
                }
                else if (occ.Count >= 1)
                {
                    Person speaker = world.Rng.Pick(occ);
                    string line = DialogueEngine.ComposeDynamicSoloRemark(world, speaker, sel);
                    if (!string.IsNullOrEmpty(line))
                    {
                        world.SoloBubbles.Add(new SoloBubble
                        {
                            NodeId = sel.Id, SpeakerId = speaker.Id, SpeakerName = speaker.ShortName,
                            Kind = "talk", Text = line, ExpiresMin = world.TotalMinutes + 10f
                        });
                        world.AddChatter(sel.Id, speaker.Id, speaker.ShortName, "talk", line);
                    }
                }
            }

            // Update survivor activities inside the viewed district (night sleep, seated rest, work, guard)
            TimeOfDayBand tod = GameData.GetTimeOfDayBand(world.GameMinutes);
            TownNode viewNode = world.Nodes[SimMath.ClampInt(world.SelectedNodeId, 0, world.Nodes.Count - 1)];
            List<Person> viewOcc = world.GetOccupants(viewNode.Id);
            for (int i = 0; i < viewOcc.Count; i++)
            {
                Person p = viewOcc[i];
                if (p.Pose.KnockedDown) continue;
                if (world.TotalMinutes >= p.ActivityUntilMin)
                {
                    p.ActivityUntilMin = world.TotalMinutes + world.Rng.Range(18f, 45f);
                    SimVec2 goal;
                    if (viewNode.Enemies.Count > 0)
                    {
                        p.Pose.Mode = "combat";
                        p.Pose.BenchSeated = false;
                        p.ActivityLabel = "Defending " + viewNode.Name;
                        goal = TownSpots.Barricades[i % Math.Max(1, Math.Min(4, viewNode.Settlement.Barricades))].x == 0f
                            ? new SimVec2((i % 2 == 0 ? -1.4f : 1.4f), 11.8f)
                            : new SimVec2(viewNode.Settlement.Barricades > 0 ? 0f : 3.5f, 3.8f);
                    }
                    else if (tod.NightFactor >= 0.85f && viewNode.Settlement.Tents > 0)
                    {
                        SimVec3 tp = TownSpots.Tents[i % Math.Min(4, viewNode.Settlement.Tents)];
                        p.Pose.Mode = "sleep";
                        p.Pose.BenchSeated = false;
                        p.ActivityLabel = "Sleeping in tent";
                        goal = new SimVec2(tp.x, tp.z);
                    }
                    else if (tod.Id == "dusk" || world.Rng.Chance(0.32f))
                    {
                        p.Pose.Mode = "rest";
                        p.Pose.BenchSeated = true;
                        p.ActivityLabel = "Resting by campfire";
                        goal = (i % 2 == 0) ? TownSpots.BenchWest : TownSpots.BenchEast;
                    }
                    else if (world.Rng.Chance(0.38f))
                    {
                        p.Pose.Mode = "build";
                        p.Pose.BenchSeated = false;
                        p.ActivityLabel = "Building " + viewNode.Name;
                        goal = new SimVec2(TownSpots.Workshop.x, TownSpots.Workshop.z - 1.5f);
                    }
                    else
                    {
                        p.Pose.Mode = "work";
                        p.Pose.BenchSeated = false;
                        p.ActivityLabel = "Scavenging crates";
                        SimVec2 sc = TownSpots.Scavenge[world.Rng.Int(0, 3)];
                        goal = new SimVec2(sc.x, sc.z - 1.4f);
                    }

                    if (physicsWorld != null && p.Pose.Mode != "sleep" && p.Pose.Mode != "rest")
                    {
                        p.Pose.TargetX = goal.x;
                        p.Pose.TargetZ = goal.z;
                        p.Pose.Path = physicsWorld.ComputeGridPath(p.Pose.X, p.Pose.Z, goal.x, goal.z);
                    }
                    else
                    {
                        p.Pose.TargetX = goal.x;
                        p.Pose.TargetZ = goal.z;
                        p.Pose.Path.Clear();
                        p.Pose.X = goal.x;
                        p.Pose.Z = goal.z;
                    }
                }
            }

            // Hourly rollover & midnight day transition
            int curHour = ((int)Math.Floor(world.GameMinutes / 60f)) % 24;
            if (curHour != world.LastHourProcessed)
            {
                world.LastHourProcessed = curHour;
                if (world.GameMinutes >= 1440f)
                {
                    world.GameMinutes -= 1440f;
                    AdvanceDay(world, hooks);
                }
            }

            WatcherThreatSystem.TickWatcherThreatRealtime(world, safeDt * world.SimSpeed, hooks);
        }

        public static void AdvanceDay(WorldState world, SimEventCallbacks hooks = null)
        {
            if (world == null || world.Ended) return;
            world.Day++;
            world.Phase = GameData.GetPhase(world.Day);
            if (world.WindsCooldown > 0) world.WindsCooldown--;
            if (world.Day >= 70) world.SanctuaryActive = true;

            // Regenerate Watcher Influence
            int shrineBonus = 0;
            if (world.Day % 2 == 0)
            {
                for (int i = 0; i < world.Nodes.Count; i++)
                {
                    if (world.Nodes[i].HasBuiltBuilding("shrine") && world.GetOccupants(world.Nodes[i].Id).Count > 0) shrineBonus++;
                }
            }
            world.Influence = Math.Min(world.MaxInfluence, world.Influence + 1 + shrineBonus);

            // Drift weather & decay power durations
            for (int i = 0; i < world.Nodes.Count; i++)
            {
                TownNode n = world.Nodes[i];
                n.HazardWeather = false;
                n.Effects.TickDaily();
                if (world.Day % 6 == 0)
                {
                    n.Salvage = SimMath.ClampInt(n.Salvage - world.Rng.Int(1, 3), 18, 98);
                    n.Danger = SimMath.ClampInt(n.Danger + (n.IsSanctuary ? 0 : 1), 15, 95);
                }
                // Advance blueprint progress
                for (int b = 0; b < n.Buildings.Count; b++)
                {
                    BuildingPlotState bp = n.Buildings[b];
                    if (bp.Status == "blueprint" && world.GetOccupants(n.Id).Count > 0)
                    {
                        bp.Progress += 34f;
                        if (bp.Progress >= 100f)
                        {
                            bp.Progress = 100f;
                            bp.Status = "built";
                            bp.BuiltDay = world.Day;
                            world.LogEvent(GameData.BuildingTypes[bp.Type].Name + " completed in " + n.Name + "!", "build", n.Id);
                        }
                    }
                }
            }
            List<TownNode> weatherCands = world.Rng.Shuffle(world.Nodes);
            for (int i = 0; i < Math.Min(world.Phase.WeatherCount, weatherCands.Count); i++)
            {
                if (!weatherCands[i].IsSanctuary) weatherCands[i].HazardWeather = true;
            }

            // Daily vitals
            List<Person> living = world.GetLiving();
            for (int i = 0; i < living.Count; i++)
            {
                Person p = living[i];
                TownNode n = world.Nodes[SimMath.ClampInt(p.NodeId, 0, world.Nodes.Count - 1)];
                p.Hunger = SimMath.Clamp(p.Hunger + world.Phase.FoodDrain + (p.Health < 50f ? 2f : 0f), 0f, 100f);
                if (p.Hunger >= 36f && p.Food > 0)
                {
                    p.Food--;
                    p.Hunger = SimMath.Clamp(p.Hunger - 28f, 0f, 100f);
                }
                if (p.Hunger >= 80f) { p.Health = SimMath.Clamp(p.Health - 11f, 0f, 100f); p.Morale = SimMath.Clamp(p.Morale - 6f, 0f, 100f); }
                else if (p.Hunger >= 60f) { p.Health = SimMath.Clamp(p.Health - 5f, 0f, 100f); }

                if (p.Health <= 0f) { KillPerson(world, p, "starvation"); continue; }

                bool hasSolar = n.HasBuiltBuilding("solar");
                bool hasClinic = n.HasBuiltBuilding("clinic");
                if (n.HazardWeather && n.Effects.PoweredDays <= 0)
                {
                    float eGain = (15f * world.Scenario.HazardMult - n.Shelter * 0.05f - (n.Settlement.Campfire + n.Settlement.Tents) * 1.2f) * (hasSolar ? 0.5f : 1f) * (hasClinic ? 0.5f : 1f);
                    p.Exposure = SimMath.Clamp(p.Exposure + Math.Max(2f, eGain), 0f, 100f);
                }
                else if (n.Effects.PoweredDays > 0 || hasSolar)
                {
                    p.Exposure = SimMath.Clamp(p.Exposure - (world.Scenario.PowerBonus + n.Settlement.Campfire * 2f), 0f, 100f);
                    p.Morale = SimMath.Clamp(p.Morale + 2f, 0f, 100f);
                }
                else
                {
                    p.Exposure = SimMath.Clamp(p.Exposure - (3f + n.Settlement.Campfire * 2f), 0f, 100f);
                }

                if (hasClinic) p.Health = SimMath.Clamp(p.Health + 8f, 0f, 100f);
                if (p.Exposure >= 74f) { p.Health = SimMath.Clamp(p.Health - 10f, 0f, 100f); p.Morale = SimMath.Clamp(p.Morale - 5f, 0f, 100f); }
                else if (p.Exposure >= 52f) { p.Health = SimMath.Clamp(p.Health - 4f, 0f, 100f); }

                if (p.Health <= 0f) { KillPerson(world, p, "exposure"); continue; }
                if (p.Morale < 25f) p.Health = SimMath.Clamp(p.Health - 2.5f, 0f, 100f);
                if (n.IsSanctuary && world.SanctuaryActive) { p.Health = SimMath.Clamp(p.Health + 4f, 0f, 100f); p.Morale = SimMath.Clamp(p.Morale + 3f, 0f, 100f); }
                if (p.Health <= 0f) KillPerson(world, p, "infection");
            }
            if (world.Ended) return;

            DistributeWeekOneQuests(world);

            // Autonomous AI decision per living survivor
            living = world.GetLiving();
            for (int i = 0; i < living.Count; i++)
            {
                if (world.Ended) break;
                RunAutonomousDayAction(world, living[i]);
            }
            if (world.Ended) return;

            // Daily Hero wasteland encounter (matching v3 resolveCurrentEncounter supply & tension pacing)
            ResolveDailyHeroEncounter(world);
            if (world.Ended) return;

            // Garden harvests every 4 days (matching v3 engine.js)
            if (world.Day % 4 == 0)
            {
                for (int i = 0; i < world.Nodes.Count; i++)
                {
                    TownNode gn = world.Nodes[i];
                    if (gn.Settlement.Garden > 0)
                    {
                        List<Person> gOcc = world.GetOccupants(gn.Id);
                        if (gOcc.Count > 0)
                        {
                            Person lucky = gOcc[world.Day % gOcc.Count];
                            lucky.Food += 1;
                        }
                    }
                }
            }

            // Occasional new enemy spawns
            if (world.Rng.Chance(0.28f + world.Phase.Id * 0.06f))
            {
                TownNode target = world.Rng.Pick(world.Nodes);
                if (!target.IsSanctuary && target.Enemies.Count < 2)
                {
                    string kind = world.Rng.Chance(0.62f) ? world.Scenario.PrimaryEnemy : world.Scenario.SecondaryEnemy;
                    SpawnEnemySquad(world, target, kind, world.Rng.Int(2, 3));
                }
            }

            // Watcher Tether threat tick, Disruptors, 20-day Waves, weekly Disasters rotation
            WatcherThreatSystem.TickWatcherThreatDaily(
                world,
                (w, node, kind, cnt) => SpawnEnemySquad(w, node, kind, cnt),
                (w, vic, reason) => FinishStory(w, vic, reason));

            if (!world.Ended && world.Day >= 100)
            {
                FinishStory(world, world.GetHero() != null && world.GetHero().Alive && !world.TetherSevered, "day_100");
            }

            for (int i = 0; i < world.People.Count; i++)
            {
                world.People[i].Mood = ComputeMood(world.People[i], world);
            }
        }

        private static void RunAutonomousDayAction(WorldState world, Person p)
        {
            TownNode node = world.Nodes[SimMath.ClampInt(p.NodeId, 0, world.Nodes.Count - 1)];
            SimRng rng = world.Rng;

            // 1. Hero Ambition completion if standing on next target site
            if (p.IsHero && p.OriginGoal != null && !p.OriginGoal.Completed)
            {
                int targetId = p.OriginGoal.StageNodes[SimMath.ClampInt(p.OriginGoal.Stage, 0, p.OriginGoal.StageNodes.Count - 1)];
                if (node.Id == targetId)
                {
                    GoalsEngine.AdvanceHeroAmbition(world, p, node);
                    p.LastActionSummary = "Advanced ambition at " + node.Name + ".";
                    return;
                }
            }

            // 1B. Critical medkit before anything if near death
            if (p.Health < 35f && p.Meds > 0)
            {
                p.Meds--;
                p.Health = SimMath.Clamp(p.Health + 21f + node.Settlement.Campfire * 2f, 0f, 100f);
                p.Exposure = SimMath.Clamp(p.Exposure - 8f, 0f, 100f);
                p.Morale = SimMath.Clamp(p.Morale + 4f, 0f, 100f);
                p.LastActionSummary = "Used emergency medkit in " + node.Name + ".";
                return;
            }

            // 1C. Acute starvation breaks rest/defend deadlock
            bool acuteStarving = (p.Food == 0 && p.Hunger >= 45f) || (p.Food <= 1 && p.Hunger >= 60f);

            // 2. Heal/Rest if wounded (only when not acutely starving)
            if (!acuteStarving && (p.Health < 55f || p.Exposure > 55f))
            {
                int heal = 3 + node.Settlement.Campfire * 2 + (node.Effects.PoweredDays > 0 ? 10 : 0);
                if (p.Meds > 0 && p.Health < 55f) { p.Meds--; heal += 18; }
                p.Health = SimMath.Clamp(p.Health + heal, 0f, 100f);
                p.Exposure = SimMath.Clamp(p.Exposure - 8f - (node.Effects.PoweredDays > 0 ? world.Scenario.PowerBonus : 0), 0f, 100f);
                p.Morale = SimMath.Clamp(p.Morale + 4f, 0f, 100f);
                p.LastActionSummary = "Rested and recovered in " + node.Name + ".";
                return;
            }

            // 3. Defend town if enemies are present (only when not acutely starving)
            if (!acuteStarving && node.Enemies.Count > 0 && p.Health >= 44f)
            {
                EnemySquad sq = node.Enemies[0];
                world.Stats.EnemyClashes++;
                GoalsEngine.CheckNpcAgendaProgress(world, p, "defense");
                int allies = Math.Max(0, world.GetOccupants(node.Id).Count - 1);
                float dmg = 14f + p.Gear * 4f + p.Bravery * 0.14f + allies * 4f + node.Settlement.Barricades * 4f + node.Settlement.Watchtower * 8f + (node.Effects.PoweredDays > 0 ? 8f : 0f);
                sq.Hp -= dmg;
                int retal = Math.Max(3, (int)Math.Round(sq.Strength + 2f - p.Gear * 1.6f - node.Settlement.Barricades * 1.6f - (node.Effects.PoweredDays > 0 ? 4f : 0f) - allies * 1.2f));
                if (sq.Hp <= 0f)
                {
                    node.Enemies.RemoveAt(0);
                    world.Stats.EnemiesDefeated++;
                    p.Morale = SimMath.Clamp(p.Morale + 10f, 0f, 100f);
                    p.Scrap += 2;
                    world.LogEvent(p.ShortName + " drove off " + sq.Name + " at " + node.Name + "!", "ally", node.Id);
                    p.LastActionSummary = "Defeated " + sq.Name + ".";
                }
                else
                {
                    p.Health = SimMath.Clamp(p.Health - rng.Int(Math.Max(1, retal / 2), retal), 0f, 100f);
                    sq.Count = Math.Max(1, (int)Math.Ceiling((sq.Hp / sq.MaxHp) * 3f));
                    p.LastActionSummary = "Clashed with " + sq.Name + ".";
                    if (p.Health <= 0f) KillPerson(world, p, "raid");
                }
                return;
            }

            // 4. Scavenge, share rations, barter, or migrate to richer salvage when food is low or cache is present
            if (acuteStarving || p.Food <= 2 || node.Effects.CacheDays > 0)
            {
                if (node.Effects.CacheDays > 0)
                {
                    node.Effects.CacheDays = 0;
                    p.Food += 3; p.Scrap += 4;
                    if (rng.Chance(0.55f)) p.Meds++;
                    p.Morale = SimMath.Clamp(p.Morale + 8f, 0f, 100f);
                    p.LastActionSummary = "Claimed Staged Cache.";
                    return;
                }
                List<Person> lowOcc = world.GetOccupants(node.Id);
                if (p.Food <= 1 && lowOcc.Count >= 2)
                {
                    Person sharer = lowOcc.Find(x =>
                        x.Id != p.Id && x.Food >= 3 &&
                        (x.FollowingHero || x.FactionId == "hearth" || p.GetRelationship(x.Id) >= 15));
                    if (sharer != null)
                    {
                        sharer.Food--;
                        p.Food++;
                        p.Morale = SimMath.Clamp(p.Morale + 3f, 0f, 100f);
                        sharer.Morale = SimMath.Clamp(sharer.Morale + 3f, 0f, 100f);
                        p.LastActionSummary = sharer.ShortName + " shared a ration.";
                        return;
                    }
                    if (p.Scrap >= 3)
                    {
                        Person seller = lowOcc.Find(x => x.Id != p.Id && x.Food >= 2);
                        if (seller != null)
                        {
                            p.Scrap -= 3; seller.Scrap += 3; seller.Food--; p.Food++;
                            world.Stats.BartersCompleted++;
                            GoalsEngine.CheckNpcAgendaProgress(world, p, "barter");
                            GoalsEngine.CheckNpcAgendaProgress(world, seller, "barter");
                            p.LastActionSummary = "Bartered rations from " + seller.ShortName + ".";
                            return;
                        }
                    }
                }
                if (node.Salvage < 38)
                {
                    int richestNb = -1;
                    int bestSal = node.Salvage + 12;
                    for (int i = 0; i < node.Neighbors.Count; i++)
                    {
                        int nbId = node.Neighbors[i];
                        if (world.Nodes[nbId].Effects.SealedDays > 0) continue;
                        if (world.Nodes[nbId].Salvage > bestSal)
                        {
                            bestSal = world.Nodes[nbId].Salvage;
                            richestNb = nbId;
                        }
                    }
                    if (richestNb >= 0 && rng.Chance(0.55f))
                    {
                        p.PrevNodeId = p.NodeId;
                        p.NodeId = richestNb;
                        if (!p.Visited.Contains(richestNb)) p.Visited.Add(richestNb);
                        world.Stats.TravelsCompleted++;
                        p.LastActionSummary = "Moved to " + world.Nodes[richestNb].Name + " for salvage.";
                        return;
                    }
                }
                float chance = SimMath.Clamp(0.46f + (p.IsHero ? 0.04f : 0.12f) + node.Salvage / 210f + p.Gear * 0.03f - world.Phase.Id * 0.04f, 0.34f, 0.88f);
                if (rng.Chance(chance))
                {
                    p.Food += node.FoodRich ? (rng.Chance(0.58f) ? 2 : 1) : (rng.Chance(0.24f) ? 2 : 1);
                    p.Scrap += rng.Int(2, 4);
                    if (node.MedRich && rng.Chance(0.22f)) p.Meds++;
                    node.Salvage = Math.Max(18, node.Salvage - rng.Int(1, 3));
                    p.LastActionSummary = "Scavenged supplies in " + node.Name + ".";
                }
                else
                {
                    p.Scrap += 1;
                    if (rng.Chance(0.22f)) p.Health = SimMath.Clamp(p.Health - rng.Int(3, 8), 0f, 100f);
                    p.LastActionSummary = "Searched rubble (+1 scrap).";
                    if (p.Health <= 0f) KillPerson(world, p, "hazard");
                }
                return;
            }

            // 5. Barter with neighbor if present
            List<Person> occ = world.GetOccupants(node.Id);
            if (occ.Count >= 2 && rng.Chance(0.30f))
            {
                Person other = occ.Find(x => x.Id != p.Id);
                if (other != null && p.Scrap >= 3 && other.Food >= 2)
                {
                    p.Scrap -= 3; other.Scrap += 3; other.Food--; p.Food++;
                    world.Stats.BartersCompleted++;
                    GoalsEngine.CheckNpcAgendaProgress(world, p, "barter");
                    GoalsEngine.CheckNpcAgendaProgress(world, other, "barter");
                    p.LastActionSummary = "Bartered with " + other.ShortName + ".";
                    return;
                }
            }

            // 6. Travel toward goal or sanctuary
            int stepId = -1;
            if (p.IsHero && p.OriginGoal != null && !p.OriginGoal.Completed)
            {
                stepId = MapGenerator.BfsNextStep(world, node.Id, p.OriginGoal.StageNodes[SimMath.ClampInt(p.OriginGoal.Stage, 0, p.OriginGoal.StageNodes.Count - 1)]);
            }
            else if (world.SanctuaryActive && !node.IsSanctuary)
            {
                stepId = MapGenerator.BfsNextStep(world, node.Id, Math.Min(14, world.Nodes.Count - 1));
            }
            if (stepId >= 0 && rng.Chance(0.42f))
            {
                p.PrevNodeId = p.NodeId;
                p.NodeId = stepId;
                if (!p.Visited.Contains(stepId)) p.Visited.Add(stepId);
                world.Stats.TravelsCompleted++;
                TownNode dest = world.Nodes[stepId];
                if (p.IsHero && dest.IsSanctuary) world.Stats.PeakNodeVisited = true;
                DialogueEngine.SeedRumorFromNode(world, p, dest);
                GoalsEngine.CheckNpcAgendaProgress(world, p, "arrive");
                p.LastActionSummary = "Traveled to " + dest.Name + ".";
                return;
            }

            // 7. Build settlement structures
            AdvanceSettlementBuild(world, node, p, node.Effects.PoweredDays > 0 ? 2f : 1f);
            p.LastActionSummary = "Fortified " + node.Name + ".";
        }

        private static readonly string[] EncounterTitles =
        {
            "Derelict Pharmacy",
            "Exchange Caravan Stop",
            "Cellar Cache",
            "Overpass Ambush",
            "Collapsed Greenhouse",
        };

        private static void ResolveDailyHeroEncounter(WorldState world)
        {
            if (world == null || world.Ended) return;
            Person hero = world.GetHero();
            if (hero == null || !hero.Alive) return;
            TownNode node = world.Nodes[SimMath.ClampInt(hero.NodeId, 0, world.Nodes.Count - 1)];
            string title = world.Rng.Pick(EncounterTitles);
            float chance = SimMath.Clamp(
                0.54f + hero.Gear * 0.04f + (hero.Morale - 50f) * 0.002f - world.Phase.Id * 0.05f + (node.Effects.WarningDays > 0 ? 0.10f : 0f),
                0.34f,
                0.86f);
            if (world.Rng.Chance(chance))
            {
                hero.Food += world.Rng.Chance(0.28f) ? 2 : 1;
                hero.Scrap += world.Rng.Int(1, 3);
                if (world.Rng.Chance(0.18f)) hero.Meds += 1;
                hero.Exposure = SimMath.Clamp(hero.Exposure - 6f, 0f, 100f);
                hero.Morale = SimMath.Clamp(hero.Morale + 4f, 0f, 100f);
                world.LogEvent(title + " - " + hero.ShortName + " weathered it and gathered supplies.", "encounter-ok", node.Id);
            }
            else
            {
                hero.Health = SimMath.Clamp(hero.Health - world.Rng.Int(6, 11), 0f, 100f);
                hero.Exposure = SimMath.Clamp(hero.Exposure + 6f, 0f, 100f);
                hero.Morale = SimMath.Clamp(hero.Morale - 4f, 0f, 100f);
                world.LogEvent(title + " - " + hero.ShortName + " took a rough hit.", "encounter-bad", node.Id);
                if (hero.Health <= 0f) KillPerson(world, hero, "hazard");
            }
        }
    }
}
