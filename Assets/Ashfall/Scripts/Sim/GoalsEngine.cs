using System;
using System.Collections.Generic;

namespace Ashfall.Sim
{
    public sealed class AmbitionTemplate
    {
        public string Id;
        public string ScenarioId; // null = universal
        public string Title;
        public string Desc;
        public string RewardDesc;
        public string[][] StageTypes;
        public GoalStageState[] Stages;
        public CrossroadDefState Crossroad;
    }

    public sealed class NpcAgendaTemplate
    {
        public string Id;
        public string Title;
        public string Alignment;
        public string Kind;
        public int TargetCount;
        public string[] StageTypes;
        public string Desc;
        public string Reward;
        public string[] RoleBias;
    }

    /// <summary>
    /// Branching 3-chapter Hero Ambitions, Chapter 2 Moral Crossroads & competing NPC alignment agendas.
    /// Port of src/sim/goalsEngine.js.
    /// </summary>
    public static class GoalsEngine
    {
        public static readonly AmbitionTemplate[] Ambitions =
        {
            new AmbitionTemplate
            {
                Id = "counter_strain", ScenarioId = "zombies",
                Title = "Synthesize the Counter-Strain",
                Desc = "Gather neural samples, confront a moral crossroads over infected medicine, and broadcast the cure.",
                RewardDesc = "+25% Tether, +2 Meds, +30 Hearth Rep",
                StageTypes = new[] { new[] { "Clinic", "Cold Storage" }, new[] { "Library", "Greenhouse", "Water Tower" }, new[] { "Sanctuary", "Radio Relay" } },
                Stages = new[]
                {
                    new GoalStageState { Title = "Recover Neural Samples", Speech = "Sealed vials from the cold rack - these could break the Dead Tide." },
                    new GoalStageState { Title = "Test the Counter-Strain", Speech = "The strain reacts cleanly... now who gets the first dose?" },
                    new GoalStageState { Title = "Broadcast Cure Protocol", Speech = "Transmitting synthesis steps across every open band!" },
                },
                Crossroad = new CrossroadDefState
                {
                    Prompt = "One pure vial of Counter-Strain remains. A fevered scavenger begs for it, while the lab needs it to replicate cures for everyone.",
                    OptionA = new CrossroadOption { Id = "save_one", Label = "Save the Scavenger", Desc = "+18 Morale, +15 Hearth Rep, +12 Faith, +6% Tether" },
                    OptionB = new CrossroadOption { Id = "mass_synth", Label = "Synthesize for the Masses", Desc = "+18% Tether, +10 Scrap, -10 Hearth Rep, +10 Exchange Rep" },
                }
            },
            new AmbitionTemplate
            {
                Id = "rift_conduit", ScenarioId = "monsters",
                Title = "Seal the Apex Conduit",
                Desc = "Chart dimensional tremors, decide whether to weaponize or shatter rift shards, and anchor the fissure.",
                RewardDesc = "+25% Tether, +1 Gear, Rift Warden Legacy",
                StageTypes = new[] { new[] { "Observatory", "Quarry" }, new[] { "Overpass", "Rail Yard", "Metro Depot" }, new[] { "Sanctuary", "Radio Relay" } },
                Stages = new[]
                {
                    new GoalStageState { Title = "Map the Rift Faults", Speech = "The ground hums under the quarry - that is where the beasts crawl through." },
                    new GoalStageState { Title = "Harvest Resonance Shards", Speech = "These violet shards shake like tuning forks... weapon or seal?" },
                    new GoalStageState { Title = "Lock the Conduit Anchor", Speech = "Drive the final harmonic pin and shut the rift door!" },
                },
                Crossroad = new CrossroadDefState
                {
                    Prompt = "Rift shards burn with terrifying energy. Forge them into monster-slaying blades or shatter them to stabilize the sky?",
                    OptionA = new CrossroadOption { Id = "shatter_seal", Label = "Shatter to Calm the Rift", Desc = "+20% Tether, +15 Faith, +12 Morale" },
                    OptionB = new CrossroadOption { Id = "forge_blades", Label = "Forge Rift Weapons", Desc = "+1 Hero Gear, +8 Scrap, -12% Tether" },
                }
            },
            new AmbitionTemplate
            {
                Id = "ark_grid", ScenarioId = "disasters",
                Title = "Reboot the Ark Grid",
                Desc = "Salvage relay coils, decide who receives priority power, and link Signal Peak against cataclysms.",
                RewardDesc = "+25% Tether, +2 Food, +10 Scrap",
                StageTypes = new[] { new[] { "Rail Yard", "Metro Depot" }, new[] { "Water Tower", "Greenhouse", "Diner" }, new[] { "Sanctuary", "Observatory" } },
                Stages = new[]
                {
                    new GoalStageState { Title = "Pull Relay Coils", Speech = "Copper cores under the soot - enough to jump-start the weather grid." },
                    new GoalStageState { Title = "Route Emergency Power", Speech = "We only have half the output. Homes or the beacon spire?" },
                    new GoalStageState { Title = "Ignite the Ark Array", Speech = "The horizon clears when the array spins up!" },
                },
                Crossroad = new CrossroadDefState
                {
                    Prompt = "Emergency turbines carry only one load: heat the shelters now or charge the regional Weather Beacon?",
                    OptionA = new CrossroadOption { Id = "heat_shelters", Label = "Heat the Shelters", Desc = "+20 Morale, +15 Hearth Rep, +2 Food" },
                    OptionB = new CrossroadOption { Id = "charge_beacon", Label = "Charge the Weather Beacon", Desc = "+22% Tether, +15 Exchange Rep, +6 Scrap" },
                }
            },
            new AmbitionTemplate
            {
                Id = "starfall_uplink", ScenarioId = "aliens",
                Title = "Hijack the Starfall Uplink",
                Desc = "Decode alien transponder wreckage, choose whether to jam or answer the signal, and shut orbital beams off.",
                RewardDesc = "+25% Tether, +1 Gear, +12 Scrap",
                StageTypes = new[] { new[] { "Observatory", "Radio Relay" }, new[] { "Overpass", "Suburb", "Rail Yard" }, new[] { "Sanctuary", "Radio Relay" } },
                Stages = new[]
                {
                    new GoalStageState { Title = "Salvage Drone Core", Speech = "Blue alloy still warm from entry - their uplink rides this frequency." },
                    new GoalStageState { Title = "Crack the Orbital Cipher", Speech = "I can blind their targeting grid... or send a treaty ping back up." },
                    new GoalStageState { Title = "Invert the Harvester Beam", Speech = "Pushing the counter-pulse skyward - watch those saucers wobble!" },
                },
                Crossroad = new CrossroadDefState
                {
                    Prompt = "The alien uplink accepts one command: inject a viral kill-code into the drones, or reveal our coordinates to offer a ceasefire?",
                    OptionA = new CrossroadOption { Id = "kill_code", Label = "Inject Kill-Code", Desc = "+22% Tether, +1 Hero Gear, -10 Faith" },
                    OptionB = new CrossroadOption { Id = "ceasefire_ping", Label = "Transmit Ceasefire Ping", Desc = "+18 Faith, +15 Morale, +8 Scrap, -10% Tether" },
                }
            },
            new AmbitionTemplate
            {
                Id = "sister_elena", ScenarioId = null,
                Title = "Find Sister Elena",
                Desc = "Follow faded clinic notes, face a harsh witness bargain, and reunite with Elena Delgado before Day 100.",
                RewardDesc = "Elena Delgado joins as Loyal Medic (+85 Bond), +15% Tether",
                StageTypes = new[] { new[] { "Clinic", "Library" }, new[] { "Suburb", "Diner", "Greenhouse" }, new[] { "Sanctuary", "Radio Relay" } },
                Stages = new[]
                {
                    new GoalStageState { Title = "Trace Intake Ledger", Speech = "Her handwriting is on this triage tag - she moved east alive." },
                    new GoalStageState { Title = "Question the Road Witness", Speech = "A courier knows where she headed... for a price in medicine." },
                    new GoalStageState { Title = "Signal Elena's Frequency", Speech = "Two chimes and a pause. Elena, if you hear this, come home." },
                },
                Crossroad = new CrossroadDefState
                {
                    Prompt = "A desperate courier offers Elena's exact trail - if you hand over your spare medical supplies.",
                    OptionA = new CrossroadOption { Id = "pay_meds", Label = "Trade Supplies for Truth", Desc = "+16 Morale, +12 Faith, +10% Tether, -1 Med" },
                    OptionB = new CrossroadOption { Id = "keep_meds", Label = "Keep Meds & Track Manually", Desc = "+1 Med, +6 Scrap, -10 Exchange Rep" },
                }
            },
            new AmbitionTemplate
            {
                Id = "free_republic", ScenarioId = null,
                Title = "Unite the Free Republic",
                Desc = "Carry charters between districts, settle a faction tax dispute, and raise a neutral banner at Signal Peak.",
                RewardDesc = "+25 Hearth & Exchange Rep, +18% Tether, +10 Scrap",
                StageTypes = new[] { new[] { "Library", "Diner" }, new[] { "Suburb", "Ferry Dock", "Water Tower" }, new[] { "Sanctuary", "Observatory" } },
                Stages = new[]
                {
                    new GoalStageState { Title = "Draft the Road Charter", Speech = "No more tolls at gunpoint. People need rules they wrote together." },
                    new GoalStageState { Title = "Break the Barter Impasse", Speech = "Hearthkeepers and Jackals both claim the depot gate." },
                    new GoalStageState { Title = "Raise the Free Banner", Speech = "Three districts under one lantern. Maybe tomorrow lasts." },
                },
                Crossroad = new CrossroadDefState
                {
                    Prompt = "Ash Jackals threaten to burn a supply convoy unless granted veto rights in your Free Republic council.",
                    OptionA = new CrossroadOption { Id = "seat_jackals", Label = "Give Them a Council Seat", Desc = "+22 Jackals Rep, +10 Scrap, -12 Hearth Rep" },
                    OptionB = new CrossroadOption { Id = "refuse_extortion", Label = "Stand Firm With Neighbors", Desc = "+20 Hearth Rep, +14% Tether, +10 Morale, -15 Jackals Rep" },
                }
            },
        };

        public static readonly NpcAgendaTemplate[] NpcAgendas =
        {
            new NpcAgendaTemplate { Id = "shield_hearth", Title = "Guard the Hearth", Alignment = "Protector", Kind = "defenses", TargetCount = 2, Desc = "Repel 2 threats attacking occupied towns.", Reward = "+1 Gear, +15 Morale", RoleBias = new[] { "Ex-Firefighter", "Field Medic" } },
            new NpcAgendaTemplate { Id = "stockpile_tribute", Title = "Build a Private Stash", Alignment = "Opportunist", Kind = "scrap_goal", TargetCount = 16, Desc = "Hoard 16 scrap before Day 100.", Reward = "+1 Gear, +2 Food", RoleBias = new[] { "Scavenger", "Drifter" } },
            new NpcAgendaTemplate { Id = "map_ruins", Title = "Chart Five Districts", Alignment = "Seeker", Kind = "visit_count", TargetCount = 5, Desc = "Personally explore 5 unique towns.", Reward = "+1 Gear, +14 Morale", RoleBias = new[] { "Courier", "Surveyor" } },
            new NpcAgendaTemplate { Id = "kindle_faith", Title = "Spread the Watcher's Word", Alignment = "Zealot", Kind = "visit_targets", TargetCount = 2, StageTypes = new[] { "Radio Relay", "Observatory", "Library" }, Desc = "Visit 2 signal/archive sites to preach omens.", Reward = "+18 Faith, +12% Tether", RoleBias = new[] { "Archivist", "Field Medic" } },
            new NpcAgendaTemplate { Id = "undermine_tolls", Title = "Break the Supply Line", Alignment = "Saboteur", Kind = "visit_targets", TargetCount = 1, StageTypes = new[] { "Rail Yard", "Overpass", "Quarry" }, Desc = "Infiltrate a strategic choke point.", Reward = "+8 Scrap, +14 Jackals Rep", RoleBias = new[] { "Drifter", "Mechanic" } },
            new NpcAgendaTemplate { Id = "caravan_broker", Title = "Corner the Barter Market", Alignment = "Opportunist", Kind = "barters", TargetCount = 3, Desc = "Complete 3 live barters at trading posts.", Reward = "+7 Scrap, +2 Food", RoleBias = new[] { "Courier", "Scavenger" } },
            new NpcAgendaTemplate { Id = "sanctuary_pilgrim", Title = "Reach Signal Peak", Alignment = "Seeker", Kind = "visit_sanctuary", TargetCount = 1, Desc = "Survive the journey east to Signal Peak.", Reward = "+20 Morale, +2 Food", RoleBias = new[] { "Botanist", "Signal Tech" } },
            new NpcAgendaTemplate { Id = "rebuild_bastion", Title = "Fortify the Town", Alignment = "Protector", Kind = "builds", TargetCount = 2, Desc = "Contribute to 2 town structures or walls.", Reward = "+1 Gear, +15 Morale", RoleBias = new[] { "Mechanic", "Ex-Firefighter" } },
        };

        public static void AddMemory(Person p, int day, string text)
        {
            if (p == null) return;
            p.Memories.Insert(0, "D" + day + ": " + text);
            if (p.Memories.Count > 8) p.Memories.RemoveAt(p.Memories.Count - 1);
        }

        public static OriginGoalState AssignDeepHeroAmbition(WorldState world, Person hero, string forceGoalId = null)
        {
            if (world == null || hero == null) return null;
            string scId = world.Scenario != null ? world.Scenario.Id : "zombies";
            var pool = new List<AmbitionTemplate>();
            AmbitionTemplate forced = null;
            for (int i = 0; i < Ambitions.Length; i++)
            {
                AmbitionTemplate t = Ambitions[i];
                if (!string.IsNullOrEmpty(forceGoalId) && t.Id == forceGoalId) forced = t;
                if (t.ScenarioId == null || t.ScenarioId == scId) pool.Add(t);
            }
            AmbitionTemplate tpl = forced ?? world.Rng.Pick(pool);

            TownNode startNode = world.Nodes[SimMath.ClampInt(hero.NodeId, 0, world.Nodes.Count - 1)];
            var byDist = new List<TownNode>();
            for (int i = 0; i < world.Nodes.Count; i++)
            {
                if (world.Nodes[i].Id != hero.NodeId) byDist.Add(world.Nodes[i]);
            }
            byDist.Sort((a, b) => SimMath.Dist2D(startNode.X, startNode.Y, a.X, a.Y).CompareTo(SimMath.Dist2D(startNode.X, startNode.Y, b.X, b.Y)));

            var chosen = new List<int>(3);
            Func<string[], int, int, int> pickUnique = (prefTypes, startIdx, endIdx) =>
            {
                int lo = SimMath.ClampInt(startIdx, 0, Math.Max(0, byDist.Count - 1));
                int hi = SimMath.ClampInt(endIdx, lo, Math.Max(lo, byDist.Count));
                for (int i = lo; i < hi; i++)
                {
                    if (chosen.Contains(byDist[i].Id)) continue;
                    for (int k = 0; k < prefTypes.Length; k++)
                    {
                        if (byDist[i].Type == prefTypes[k]) return byDist[i].Id;
                    }
                }
                for (int i = lo; i < hi; i++)
                {
                    if (!chosen.Contains(byDist[i].Id)) return byDist[i].Id;
                }
                for (int i = 0; i < byDist.Count; i++)
                {
                    if (!chosen.Contains(byDist[i].Id)) return byDist[i].Id;
                }
                return byDist.Count > 0 ? byDist[0].Id : 0;
            };

            chosen.Add(pickUnique(tpl.StageTypes[0], 0, Math.Max(4, (int)(byDist.Count * 0.4f))));
            chosen.Add(pickUnique(tpl.StageTypes[1], (int)(byDist.Count * 0.3f), Math.Max(6, (int)(byDist.Count * 0.78f))));
            chosen.Add(pickUnique(tpl.StageTypes[2], (int)(byDist.Count * 0.6f), byDist.Count));

            var stagesCopy = new List<GoalStageState>();
            for (int i = 0; i < tpl.Stages.Length; i++)
            {
                stagesCopy.Add(new GoalStageState { Title = tpl.Stages[i].Title, Speech = tpl.Stages[i].Speech });
            }

            hero.OriginGoal = new OriginGoalState
            {
                Id = tpl.Id,
                Title = tpl.Title,
                Desc = tpl.Desc,
                RewardDesc = tpl.RewardDesc,
                ScenarioSpecific = tpl.ScenarioId == scId,
                Stages = stagesCopy,
                StageNodes = chosen,
                Stage = 0,
                Completed = false,
                Crossroad = new CrossroadDefState
                {
                    Prompt = tpl.Crossroad.Prompt,
                    OptionA = new CrossroadOption { Id = tpl.Crossroad.OptionA.Id, Label = tpl.Crossroad.OptionA.Label, Desc = tpl.Crossroad.OptionA.Desc },
                    OptionB = new CrossroadOption { Id = tpl.Crossroad.OptionB.Id, Label = tpl.Crossroad.OptionB.Label, Desc = tpl.Crossroad.OptionB.Desc },
                },
            };
            return hero.OriginGoal;
        }

        public static bool AdvanceHeroAmbition(WorldState world, Person hero, TownNode node)
        {
            if (world == null || hero == null || hero.OriginGoal == null || hero.OriginGoal.Completed) return false;
            OriginGoalState g = hero.OriginGoal;
            GoalStageState st = g.Stages[SimMath.ClampInt(g.Stage, 0, g.Stages.Count - 1)];
            g.Stage++;
            world.Stats.GoalStagesDone++;
            hero.Morale = SimMath.Clamp(hero.Morale + 8f, 0f, 100f);
            hero.Scrap += 3;
            world.LogEvent("Chapter " + g.Stage + "/" + g.Stages.Count + ": " + hero.ShortName + " finished \"" + st.Title + "\" at " + node.Name + ".", "milestone", node.Id);
            AddMemory(hero, world.Day, "Completed ambition chapter: " + st.Title + ".");
            world.AddChatter(node.Id, hero.Id, hero.ShortName, "goal", st.Speech);

            if (g.Stage == 2 && g.Crossroad != null && !g.CrossroadResolved)
            {
                world.PendingCrossroad = new PendingCrossroadState
                {
                    GoalId = g.Id,
                    Title = g.Title,
                    NodeId = node.Id,
                    Prompt = g.Crossroad.Prompt,
                    OptionA = new CrossroadOption { Id = g.Crossroad.OptionA.Id, Label = g.Crossroad.OptionA.Label, Desc = g.Crossroad.OptionA.Desc },
                    OptionB = new CrossroadOption { Id = g.Crossroad.OptionB.Id, Label = g.Crossroad.OptionB.Label, Desc = g.Crossroad.OptionB.Desc },
                    OpenedDay = world.Day,
                };
                world.LogEvent("MORAL CROSSROAD: " + hero.ShortName + " faces a defining choice in \"" + g.Title + "\"!", "crisis", node.Id);
            }

            if (g.Stage >= g.Stages.Count)
            {
                g.Completed = true;
                hero.Morale = SimMath.Clamp(hero.Morale + 12f, 0f, 100f);
                world.Tether = SimMath.Clamp(world.Tether + 20f, 0f, world.TetherMax);
                if (g.Id == "counter_strain")
                {
                    hero.Meds += 2;
                    world.AddFactionRep("hearth", 30);
                }
                else if (g.Id == "rift_conduit" || g.Id == "starfall_uplink")
                {
                    hero.Gear = Math.Min(5, hero.Gear + 1);
                    hero.Scrap += 10;
                }
                else if (g.Id == "ark_grid")
                {
                    hero.Food += 2;
                    hero.Scrap += 10;
                }
                else if (g.Id == "free_republic")
                {
                    world.AddFactionRep("hearth", 25);
                    world.AddFactionRep("exchange", 25);
                    hero.Scrap += 10;
                }
                else if (g.Id == "sister_elena")
                {
                    world.Tether = SimMath.Clamp(world.Tether + 15f, 0f, world.TetherMax);
                    const string elenaId = "npc_elena_kin";
                    if (world.GetPerson(elenaId) == null)
                    {
                        Person elena = AshfallEngine.CreatePerson(world.Rng, elenaId, world.UsedNames, node.Id, false);
                        elena.Name = "Elena Delgado";
                        elena.ShortName = "Elena";
                        elena.Role = "Field Medic";
                        elena.FactionId = "hearth";
                        elena.FollowingHero = true;
                        elena.SetRelationship(hero.Id, 85);
                        hero.SetRelationship(elena.Id, 85);
                        world.People.Add(elena);
                        world.Stats.AlliesJoined++;
                    }
                }
                world.LogEvent("AMBITION FULFILLED: " + hero.Name + " completed \"" + g.Title + "\"! (+20% Watcher Tether)", "milestone", node.Id);
            }
            return true;
        }

        public static bool ResolveGoalCrossroad(WorldState world, string optionKey, out CrossroadOption chosen)
        {
            chosen = null;
            if (world == null || world.PendingCrossroad == null) return false;
            PendingCrossroadState cr = world.PendingCrossroad;
            Person hero = world.GetHero();
            if (hero == null) return false;
            bool pickA = optionKey == "A" || (cr.OptionA != null && optionKey == cr.OptionA.Id);
            chosen = pickA ? cr.OptionA : cr.OptionB;

            if (hero.OriginGoal != null)
            {
                hero.OriginGoal.CrossroadResolved = true;
                hero.OriginGoal.CrossroadChoice = chosen.Id;
            }
            world.PendingCrossroad = null;

            string id = chosen.Id;
            if (id == "save_one") { hero.Morale = SimMath.Clamp(hero.Morale + 18f, 0f, 100f); hero.Faith = SimMath.Clamp(hero.Faith + 12f, 0f, 100f); world.AddFactionRep("hearth", 15); world.Tether = SimMath.Clamp(world.Tether + 6f, 0f, world.TetherMax); }
            else if (id == "mass_synth") { world.Tether = SimMath.Clamp(world.Tether + 18f, 0f, world.TetherMax); hero.Scrap += 10; world.AddFactionRep("hearth", -10); world.AddFactionRep("exchange", 10); }
            else if (id == "shatter_seal") { world.Tether = SimMath.Clamp(world.Tether + 20f, 0f, world.TetherMax); hero.Faith = SimMath.Clamp(hero.Faith + 15f, 0f, 100f); hero.Morale = SimMath.Clamp(hero.Morale + 12f, 0f, 100f); }
            else if (id == "forge_blades") { hero.Gear = Math.Min(5, hero.Gear + 1); hero.Scrap += 8; world.Tether = SimMath.Clamp(world.Tether - 12f, 0f, world.TetherMax); }
            else if (id == "heat_shelters") { hero.Morale = SimMath.Clamp(hero.Morale + 20f, 0f, 100f); hero.Food += 2; world.AddFactionRep("hearth", 15); }
            else if (id == "charge_beacon") { world.Tether = SimMath.Clamp(world.Tether + 22f, 0f, world.TetherMax); hero.Scrap += 6; world.AddFactionRep("exchange", 15); }
            else if (id == "kill_code") { world.Tether = SimMath.Clamp(world.Tether + 22f, 0f, world.TetherMax); hero.Gear = Math.Min(5, hero.Gear + 1); hero.Faith = SimMath.Clamp(hero.Faith - 10f, 0f, 100f); }
            else if (id == "ceasefire_ping") { hero.Faith = SimMath.Clamp(hero.Faith + 18f, 0f, 100f); hero.Morale = SimMath.Clamp(hero.Morale + 15f, 0f, 100f); hero.Scrap += 8; world.Tether = SimMath.Clamp(world.Tether - 10f, 0f, world.TetherMax); }
            else if (id == "pay_meds") { if (hero.Meds > 0) hero.Meds--; hero.Morale = SimMath.Clamp(hero.Morale + 16f, 0f, 100f); hero.Faith = SimMath.Clamp(hero.Faith + 12f, 0f, 100f); world.Tether = SimMath.Clamp(world.Tether + 10f, 0f, world.TetherMax); }
            else if (id == "keep_meds") { hero.Meds++; hero.Scrap += 6; world.AddFactionRep("exchange", -10); }
            else if (id == "seat_jackals") { world.AddFactionRep("jackals", 22); world.AddFactionRep("hearth", -12); hero.Scrap += 10; }
            else if (id == "refuse_extortion") { world.AddFactionRep("hearth", 20); world.AddFactionRep("jackals", -15); world.Tether = SimMath.Clamp(world.Tether + 14f, 0f, world.TetherMax); hero.Morale = SimMath.Clamp(hero.Morale + 10f, 0f, 100f); }

            AddMemory(hero, world.Day, "Crossroad choice: " + chosen.Label + ".");
            world.LogEvent("CROSSROAD DECIDED: " + hero.ShortName + " chose \"" + chosen.Label + "\".", "milestone", cr.NodeId);
            return true;
        }

        public static NpcAgendaState AssignNpcAgenda(WorldState world, Person npc)
        {
            if (world == null || npc == null || npc.IsHero || !npc.Alive || npc.PersonalQuest != null) return null;
            var weighted = new List<NpcAgendaTemplate>();
            for (int i = 0; i < NpcAgendas.Length; i++)
            {
                NpcAgendaTemplate t = NpcAgendas[i];
                weighted.Add(t);
                if (t.RoleBias != null)
                {
                    for (int k = 0; k < t.RoleBias.Length; k++)
                    {
                        if (t.RoleBias[k] == npc.Role) { weighted.Add(t); weighted.Add(t); break; }
                    }
                }
                if (npc.FactionId == "jackals" && (t.Alignment == "Saboteur" || t.Alignment == "Opportunist")) weighted.Add(t);
                if (npc.FactionId == "hearth" && t.Alignment == "Protector") weighted.Add(t);
            }
            NpcAgendaTemplate tpl = world.Rng.Pick(weighted);
            var targetIds = new List<int>();
            if (tpl.Kind == "visit_sanctuary")
            {
                targetIds.Add(Math.Min(14, world.Nodes.Count - 1));
            }
            else if (tpl.StageTypes != null && tpl.StageTypes.Length > 0)
            {
                var cands = new List<TownNode>();
                var fb = new List<TownNode>();
                for (int i = 0; i < world.Nodes.Count; i++)
                {
                    TownNode n = world.Nodes[i];
                    if (n.Id == npc.NodeId) continue;
                    fb.Add(n);
                    for (int k = 0; k < tpl.StageTypes.Length; k++)
                    {
                        if (n.Type == tpl.StageTypes[k]) { cands.Add(n); break; }
                    }
                }
                List<TownNode> src = world.Rng.Shuffle(cands.Count >= tpl.TargetCount ? cands : fb);
                for (int i = 0; i < Math.Min(tpl.TargetCount, src.Count); i++) targetIds.Add(src[i].Id);
            }

            npc.PersonalQuest = new NpcAgendaState
            {
                Id = tpl.Id,
                Title = tpl.Title,
                Alignment = tpl.Alignment,
                Desc = tpl.Desc,
                Kind = tpl.Kind,
                TargetCount = tpl.TargetCount,
                TargetNodeIds = targetIds,
                AssignedDay = world.Day,
                DeadlineDay = 100,
                Reward = tpl.Reward,
            };
            world.Stats.NpcQuestsAssigned++;
            world.LogEvent("Agenda (D" + world.Day + "): " + npc.ShortName + " [" + tpl.Alignment + "] vowed \"" + tpl.Title + "\".", "info", npc.NodeId);
            AddMemory(npc, world.Day, "Swore " + tpl.Alignment + " agenda: " + tpl.Title + ".");
            return npc.PersonalQuest;
        }

        public static bool CheckNpcAgendaProgress(WorldState world, Person npc, string eventKind = "tick")
        {
            if (world == null || npc == null || npc.IsHero || !npc.Alive || npc.PersonalQuest == null || npc.PersonalQuest.Completed) return false;
            NpcAgendaState q = npc.PersonalQuest;
            if (world.Day >= q.DeadlineDay) return false;
            bool done = false;

            if (q.Kind == "visit_targets")
            {
                if (q.TargetNodeIds.Contains(npc.NodeId) && !q.VisitedTargets.Contains(npc.NodeId))
                {
                    q.VisitedTargets.Add(npc.NodeId);
                    q.Progress = q.VisitedTargets.Count;
                }
                done = q.Progress >= q.TargetCount;
            }
            else if (q.Kind == "visit_sanctuary")
            {
                if (world.Nodes[npc.NodeId].IsSanctuary) { q.Progress = 1; done = true; }
            }
            else if (q.Kind == "visit_count")
            {
                q.Progress = Math.Min(q.TargetCount, Math.Max(0, npc.Visited.Count - 1));
                done = q.Progress >= q.TargetCount;
            }
            else if (q.Kind == "builds" && eventKind == "build")
            {
                q.Progress = Math.Min(q.TargetCount, q.Progress + 1);
                done = q.Progress >= q.TargetCount;
            }
            else if (q.Kind == "barters" && eventKind == "barter")
            {
                q.Progress = Math.Min(q.TargetCount, q.Progress + 1);
                done = q.Progress >= q.TargetCount;
            }
            else if (q.Kind == "defenses" && eventKind == "defense")
            {
                q.Progress = Math.Min(q.TargetCount, q.Progress + 1);
                done = q.Progress >= q.TargetCount;
            }
            else if (q.Kind == "scrap_goal")
            {
                q.Progress = Math.Min(q.TargetCount, npc.Scrap);
                done = npc.Scrap >= q.TargetCount;
            }

            if (done)
            {
                q.Completed = true;
                q.CompletedDay = world.Day;
                world.Stats.NpcQuestsCompleted++;
                if (q.Alignment == "Zealot") world.Tether = SimMath.Clamp(world.Tether + 12f, 0f, world.TetherMax);
                if (q.Alignment == "Protector") { npc.Gear = Math.Min(5, npc.Gear + 1); npc.Morale = SimMath.Clamp(npc.Morale + 15f, 0f, 100f); }
                if (q.Alignment == "Opportunist") { npc.Scrap += 6; npc.Food += 2; }
                if (q.Alignment == "Saboteur") { npc.Scrap += 8; world.AddFactionRep("jackals", 14); }
                world.LogEvent("AGENDA COMPLETE: " + npc.ShortName + " [" + q.Alignment + "] fulfilled \"" + q.Title + "\"!", "milestone", npc.NodeId);
                AddMemory(npc, world.Day, "Fulfilled " + q.Alignment + " agenda: " + q.Title + ".");
                return true;
            }
            return false;
        }

        public static bool MutateAgendaOnTrauma(WorldState world, Person survivor, Person fallenAlly)
        {
            if (world == null || survivor == null || survivor.IsHero || !survivor.Alive || fallenAlly == null) return false;
            int rel = survivor.GetRelationship(fallenAlly.Id);
            if (rel < 30) return false;
            if (survivor.PersonalQuest != null && survivor.PersonalQuest.Mutated) return false;
            string alignment = rel >= 55 ? "Zealot" : "Saboteur";
            survivor.PersonalQuest = new NpcAgendaState
            {
                Id = "avenge_" + fallenAlly.Id,
                Title = "Avenge " + fallenAlly.ShortName,
                Alignment = alignment,
                Desc = "After losing " + fallenAlly.ShortName + ", " + survivor.ShortName + " turns ruthless to clear the threats.",
                Kind = "defenses",
                TargetCount = 2,
                Progress = 0,
                TargetNodeIds = new List<int> { fallenAlly.NodeId },
                AssignedDay = world.Day,
                DeadlineDay = 100,
                Reward = "+1 Gear, +12% Tether, Vengeance Closure",
                Mutated = true,
                TraumaFrom = fallenAlly.ShortName,
            };
            survivor.Morale = SimMath.Clamp(survivor.Morale - 8f, 0f, 100f);
            world.LogEvent("AGENDA MUTATED: Grief over " + fallenAlly.ShortName + " shifted " + survivor.ShortName + " to [" + alignment + "] \"Avenge " + fallenAlly.ShortName + "\"!", "crisis", survivor.NodeId);
            AddMemory(survivor, world.Day, "Grief mutated goal into \"Avenge " + fallenAlly.ShortName + "\".");
            return true;
        }
    }
}
