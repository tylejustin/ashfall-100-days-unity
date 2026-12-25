using System;
using System.Collections.Generic;

namespace Ashfall.Sim
{
    /// <summary>
    /// Revolving Knowledge, Cross-Town Rumor & Personality-Clash Dialogue Engine.
    /// Includes the v3 15-point priority window, anti-repetition ring buffer,
    /// Disruptor/Tether/Aliens/alignment topics, and zero robotic fallback lines.
    /// </summary>
    public static class DialogueEngine
    {
        private struct ChemistryDef
        {
            public string Tone;
            public string Label;
            public int RelDelta;
            public int MoraleDelta;
        }

        private sealed class TopicCandidate
        {
            public string Key;
            public string Kind;
            public string TopicLabel;
            public string Source;
            public string FactClause;
            public string Subject;
            public string Hook;
            public int Score;
            public MemoryFact SharedFact;
        }

        private static readonly Dictionary<string, ChemistryDef> PairChemistry = new Dictionary<string, ChemistryDef>
        {
            { "cynic:optimist", new ChemistryDef { Tone = "clash", Label = "Realist vs. Dreamer", RelDelta = -1, MoraleDelta = 1 } },
            { "optimist:cynic", new ChemistryDef { Tone = "clash", Label = "Dreamer vs. Realist", RelDelta = 0, MoraleDelta = 2 } },
            { "hothead:stoic", new ChemistryDef { Tone = "clash", Label = "Spark vs. Stone", RelDelta = -2, MoraleDelta = 0 } },
            { "stoic:hothead", new ChemistryDef { Tone = "mentor", Label = "Cooling the Fuse", RelDelta = 1, MoraleDelta = 1 } },
            { "hustler:caretaker", new ChemistryDef { Tone = "clash", Label = "Ledger vs. Mercy", RelDelta = -2, MoraleDelta = 0 } },
            { "caretaker:hustler", new ChemistryDef { Tone = "clash", Label = "Mercy vs. Ledger", RelDelta = -1, MoraleDelta = 1 } },
            { "tinkerer:cynic", new ChemistryDef { Tone = "debate", Label = "Proof vs. Doubt", RelDelta = 2, MoraleDelta = 1 } },
            { "cynic:tinkerer", new ChemistryDef { Tone = "debate", Label = "Doubt vs. Blueprint", RelDelta = 1, MoraleDelta = 0 } },
            { "loner:caretaker", new ChemistryDef { Tone = "comfort", Label = "Quiet Check-In", RelDelta = 3, MoraleDelta = 2 } },
            { "caretaker:loner", new ChemistryDef { Tone = "comfort", Label = "Warmth at the Edge", RelDelta = 3, MoraleDelta = 2 } },
            { "hustler:hothead", new ChemistryDef { Tone = "scheme", Label = "High-Risk Pitch", RelDelta = 2, MoraleDelta = 1 } },
            { "hothead:hustler", new ChemistryDef { Tone = "scheme", Label = "Bold Bargain", RelDelta = 2, MoraleDelta = 1 } },
            { "optimist:caretaker", new ChemistryDef { Tone = "solidarity", Label = "Shared Hope", RelDelta = 4, MoraleDelta = 3 } },
            { "caretaker:optimist", new ChemistryDef { Tone = "solidarity", Label = "Steady Kindness", RelDelta = 4, MoraleDelta = 3 } },
            { "stoic:loner", new ChemistryDef { Tone = "solidarity", Label = "Silent Understanding", RelDelta = 3, MoraleDelta = 1 } },
            { "loner:stoic", new ChemistryDef { Tone = "solidarity", Label = "Silent Understanding", RelDelta = 3, MoraleDelta = 1 } },
            { "tinkerer:optimist", new ChemistryDef { Tone = "banter", Label = "Big Ideas", RelDelta = 3, MoraleDelta = 2 } },
            { "optimist:tinkerer", new ChemistryDef { Tone = "banter", Label = "Bright Blueprints", RelDelta = 3, MoraleDelta = 2 } },
            { "hustler:cynic", new ChemistryDef { Tone = "banter", Label = "Sharp Eyes", RelDelta = 2, MoraleDelta = 0 } },
            { "cynic:hustler", new ChemistryDef { Tone = "banter", Label = "Mutual Suspicion", RelDelta = 1, MoraleDelta = 0 } },
        };

        private static readonly Dictionary<string, string[]> Openers = new Dictionary<string, string[]>
        {
            { "stoic", new[] { "Straight report: {0}.", "Mark it down - {0}.", "Heads up for the shift: {0}." } },
            { "optimist", new[] { "Silver lining - {0}.", "Good word worth hearing: {0}!", "Keep your chin up - {0}." } },
            { "cynic", new[] { "Of course. {0}.", "Add it to the pile: {0}.", "Figures - {0}." } },
            { "hothead", new[] { "Nobody is moving fast enough - {0}!", "Listen up - {0}!", "Enough waiting around: {0}!" } },
            { "tinkerer", new[] { "Ran the angles on this: {0}.", "Worth factoring in: {0}.", "Quick readout - {0}." } },
            { "caretaker", new[] { "We should look out for everyone - {0}.", "Just making sure you heard: {0}.", "Before night drops, know that {0}." } },
            { "hustler", new[] { "Value tip before word spreads: {0}.", "Read the margin on this: {0}.", "Trade intel - {0}." } },
            { "loner", new[] { "Not usually one to talk, but {0}.", "Caught this from the edge lane: {0}.", "Short version - {0}." } },
        };

        private static readonly Dictionary<string, string[]> Reactions = new Dictionary<string, string[]>
        {
            { "stoic", new[] { "Keep calm, {0}. Handle {1} one bolt at a time.", "No panicking over {1}, {0}. Steady hands win.", "Noted, {0}. Hold the line around {1}.", "We adjust to {1} and keep the gates tight." } },
            { "optimist", new[] { "We can turn {1} into a win together, {0}!", "Every rough patch like {1} teaches us how to beat it, {0}.", "At least we caught {1} early - half the battle!", "Imagine how proud we'll feel once {1} is behind us, {0}!" } },
            { "cynic", new[] { "Sure, {0}. How long until {1} blows up in our face?", "Color me shocked - {1} sounds like another trap.", "I'll believe {1} pays off when I see dry boots, {0}.", "Classic. Right when things calm down, {1} shows up." } },
            { "hothead", new[] { "I say we hit {1} head-on right now, {0}!", "Why tiptoe past {1}? Let's deal with it loud and clean!", "If {1} blocks us, we shove straight through.", "Tired of stalling on {1}, {0}. Give me the green light." } },
            { "tinkerer", new[] { "If {1} holds up, I can rig a latch around it.", "Two brackets and twine could fix half of {1}, {0}.", "Let me inspect {1} first - numbers beat guesses.", "Interesting... {1} lines up with the salvage drift east." } },
            { "caretaker", new[] { "Just tell me nobody gets hurt over {1}, {0}.", "If {1} drags on, folks need hot broth before dusk.", "Promise we check the weakest links around {1}, {0}.", "People first, then we sort out {1}." } },
            { "hustler", new[] { "What's the margin on {1}, {0}? Nobody moves free.", "Every mess like {1} raises scrap prices two notches.", "Hold off announcing {1} - leverage matters.", "Play {1} smart and we clear extra tins by dusk, {0}." } },
            { "loner", new[] { "Less noise around {1}, better odds we walk clean.", "I'd rather scout {1} solo than drag a crowd.", "Shadows near {1} tell more than gossip ever will, {0}.", "Stay low near {1}. Leave shouting to raiders." } },
        };

        private static readonly Dictionary<string, string[]> Followups = new Dictionary<string, string[]>
        {
            { "stoic", new[] { "Fair point, {0}. I'll hold my line until {1}.", "Disciplined plan. Check back once {1}.", "Keep your boots dry until {1}, {0}.", "Solid call - let's regroup before {1}." } },
            { "optimist", new[] { "You'll see, {0} - even {1} works out if we push.", "Deal! Bet we're grinning once {1}.", "That's the spirit, {0}. Ready when {1}!", "Count on me - {1} could be our turning point." } },
            { "cynic", new[] { "Fine, {0}, wake me when {1} actually pays off.", "Write it in chalk - odds are {1} slips anyway.", "Just don't bet my rations on {1}, {0}.", "Sure. Let's survive till {1} first." } },
            { "hothead", new[] { "Say the word and I'll clear {1} before dark.", "Then move fast, {0} - I won't stall past {1}.", "No hesitating when {1}. Hit hard and first.", "Clock's ticking toward {1}. Keep pace, {0}!" } },
            { "tinkerer", new[] { "Ten minutes with spare wire and {1} runs smoother.", "I'll pack insulated tape before {1}, {0}.", "If gauges stay flat through {1}, we're golden.", "Clever angle, {0}. I'll rig a fix before {1}." } },
            { "caretaker", new[] { "Promise you'll rest right after {1}, {0}.", "I'll keep clean bandages packed until {1}.", "Nobody walks out alone when {1}, alright {0}?", "Warm kettle will be waiting once {1}." } },
            { "hustler", new[] { "Shake on it before {1} changes the price, {0}.", "Remember who spotted it first once {1}.", "Save me the brass fittings when {1}.", "Good doing business until {1}, {0}." } },
            { "loner", new[] { "Understood, {0}. I'll wave if {1}.", "I'll keep an eye from the curb until {1}.", "Quiet routes only until {1}.", "See you on the next shift, {0}." } },
        };

        private static readonly Dictionary<string, string[]> SoloRemarks = new Dictionary<string, string[]>
        {
            { "stoic", new[] { "Boots dry, blade sharp at {0}.", "Wall holds if we hold. Simple math.", "{1} never stops the sun from rising.", "One lock check, then one hour of rest." } },
            { "optimist", new[] { "Smell that? Firewood and a fresh start in {0}!", "Wait till we get {0} lit like a lantern!", "Even through {1}, we're still standing!", "One step closer to Day 100 from {0}!" } },
            { "cynic", new[] { "Great - more {1}. Just what {0} needed.", "Nobody leaves free crates without a catch.", "Scrap buys more than promises out here.", "Quiet block in {0} always hides a catch." } },
            { "hothead", new[] { "Let whatever lurks past {0} test this wall!", "Tired of waiting out the {1}!", "Point me at the perimeter and clear the curb!", "Keep the lantern high - nothing scares this crew!" } },
            { "tinkerer", new[] { "Could wire a buzzer to {0}'s north curb post.", "Two bent springs away from a clean radio dial.", "Wonder what voltage the street relay still carries.", "Need copper coils before the next storm hits." } },
            { "caretaker", new[] { "Gotta check everyone's blisters before night falls.", "Boiled water cools fast during {1}.", "Extra blanket tucked inside the corner tent.", "Nobody skips supper on my watch at {0}." } },
            { "hustler", new[] { "Three scrap buys hope; six buys sturdy boots.", "Heard the next town pays double for dry gauze.", "Every rumor has a price tag if you listen.", "Smart money bets on whoever owns the walls." } },
            { "loner", new[] { "Easier to hear footsteps away from the fire.", "Roads feel honest when nobody's shouting.", "I'll take the edge post past {0}.", "Less talk, cleaner perimeter." } },
        };

        public static void RecordMemory(Person p, MemoryFact fact)
        {
            if (p == null || fact == null) return;
            for (int i = 0; i < p.KnowledgeFacts.Count; i++)
            {
                if (p.KnowledgeFacts[i].Subject == fact.Subject && p.KnowledgeFacts[i].TownId == fact.TownId)
                {
                    p.KnowledgeFacts[i].Day = fact.Day;
                    p.KnowledgeFacts[i].Detail = fact.Detail;
                    return;
                }
            }
            p.KnowledgeFacts.Insert(0, fact);
            if (p.KnowledgeFacts.Count > 14) p.KnowledgeFacts.RemoveAt(p.KnowledgeFacts.Count - 1);
        }

        public static void SeedRumorFromNode(WorldState world, Person p, TownNode node)
        {
            if (world == null || p == null || node == null) return;
            if (node.Enemies.Count > 0)
            {
                EnemySquad sq = node.Enemies[0];
                RecordMemory(p, new MemoryFact
                {
                    Day = world.Day, Kind = "enemy", TownId = node.Id, TownName = node.Name,
                    Subject = sq.Name + " in " + node.Name,
                    Detail = sq.Name + " were spotted prowling around " + node.Name,
                    Valence = -2
                });
            }
            else if (node.Disruptor != null)
            {
                RecordMemory(p, new MemoryFact
                {
                    Day = world.Day, Kind = "disruptor", TownId = node.Id, TownName = node.Name,
                    Subject = node.Disruptor.ShortLabel + " at " + node.Name,
                    Detail = "a humming " + node.Disruptor.ShortLabel + " is jamming the sky over " + node.Name,
                    Valence = -3
                });
            }
            else if (node.Salvage >= 65)
            {
                RecordMemory(p, new MemoryFact
                {
                    Day = world.Day, Kind = "salvage", TownId = node.Id, TownName = node.Name,
                    Subject = "rich salvage at " + node.Name,
                    Detail = node.Name + " still holds untouched salvage crates",
                    Valence = 1
                });
            }
            else if (world.Scenario != null && world.Scenario.Id == "aliens")
            {
                RecordMemory(p, new MemoryFact
                {
                    Day = world.Day, Kind = "aliens", TownId = node.Id, TownName = node.Name,
                    Subject = "scout saucers near " + node.Name,
                    Detail = "silver scout saucers swept low past " + node.Name,
                    Valence = -2
                });
            }
        }

        private static bool WasRecentlyUsed(WorldState world, string key, string rendered)
        {
            if (world == null) return false;
            if (!string.IsNullOrEmpty(key) && world.RecentDialogueKeys.Contains(key)) return true;
            if (!string.IsNullOrEmpty(rendered) && world.RecentDialogueTexts.Contains(rendered)) return true;
            return false;
        }

        private static void RecordUsed(WorldState world, string key, string rendered)
        {
            if (world == null) return;
            if (!string.IsNullOrEmpty(key))
            {
                world.RecentDialogueKeys.Add(key);
                if (world.RecentDialogueKeys.Count > 64) world.RecentDialogueKeys.RemoveAt(0);
            }
            if (!string.IsNullOrEmpty(rendered))
            {
                world.RecentDialogueTexts.Add(rendered);
                if (world.RecentDialogueTexts.Count > 48) world.RecentDialogueTexts.RemoveAt(0);
            }
        }

        private static string PickUnused(WorldState world, string[] bank, Func<string, string> formatFn, string keyPrefix)
        {
            int start = world != null ? world.Rng.Int(0, bank.Length - 1) : 0;
            for (int off = 0; off < bank.Length; off++)
            {
                int i = (start + off) % bank.Length;
                string rendered = formatFn(bank[i]);
                string k = keyPrefix + "_" + i;
                if (!WasRecentlyUsed(world, k, rendered))
                {
                    RecordUsed(world, k, rendered);
                    return rendered;
                }
            }
            string fb = formatFn(bank[start]);
            RecordUsed(world, keyPrefix + "_fb_" + start, fb);
            return fb;
        }

        private static ChemistryDef GetChemistry(string pa, string pb)
        {
            ChemistryDef ch;
            if (PairChemistry.TryGetValue(pa + ":" + pb, out ch)) return ch;
            if (pa == pb) return new ChemistryDef { Tone = "solidarity", Label = "Kindred Minds", RelDelta = 3, MoraleDelta = 2 };
            return new ChemistryDef { Tone = "debate", Label = "Roadside Exchange", RelDelta = 1, MoraleDelta = 1 };
        }

        public static ActiveChat ComposeDynamicConversation(WorldState world, TownNode node, Person a, Person b)
        {
            if (world == null || node == null || a == null || b == null) return null;
            string pa = string.IsNullOrEmpty(a.PersonalityId) ? "stoic" : a.PersonalityId;
            string pb = string.IsNullOrEmpty(b.PersonalityId) ? "stoic" : b.PersonalityId;
            if (!Openers.ContainsKey(pa)) pa = "stoic";
            if (!Openers.ContainsKey(pb)) pb = "stoic";
            ChemistryDef chem = GetChemistry(pa, pb);
            TimeOfDayBand band = GameData.GetTimeOfDayBand(world.GameMinutes);
            string weather = world.Scenario != null ? world.Scenario.WeatherWord.ToLowerInvariant() : "ash";

            var cands = new List<TopicCandidate>();

            // 1. Cross-town rumor knowledge propagation (high priority!)
            for (int i = 0; i < a.KnowledgeFacts.Count; i++)
            {
                MemoryFact f = a.KnowledgeFacts[i];
                bool bKnows = false;
                for (int j = 0; j < b.KnowledgeFacts.Count; j++)
                {
                    if (b.KnowledgeFacts[j].Subject == f.Subject && b.KnowledgeFacts[j].TownId == f.TownId) { bKnows = true; break; }
                }
                if (!bKnows)
                {
                    cands.Add(new TopicCandidate
                    {
                        Key = "rumor_" + f.TownId + "_" + f.Kind + "_" + f.Day,
                        Kind = "rumor",
                        TopicLabel = "Rumor: " + f.TownName,
                        Source = f.TownName,
                        FactClause = "word is " + f.Detail,
                        Subject = f.Subject,
                        Hook = "we verify " + f.TownName,
                        Score = 92 + (f.TownId != node.Id ? 6 : 0) - f.TimesShared * 4,
                        SharedFact = f,
                    });
                    break;
                }
            }

            // 2. Active Disruptor & Watcher Tether
            if (node.Disruptor != null && node.Disruptor.Hp > 0f)
            {
                cands.Add(new TopicCandidate
                {
                    Key = "disruptor_" + node.Id + "_" + node.Disruptor.Kind,
                    Kind = "omen",
                    TopicLabel = node.Disruptor.ShortLabel,
                    Source = node.Name,
                    FactClause = "that " + node.Disruptor.ShortLabel + " in " + node.Name + " is bleeding the sky link down to " + (int)Math.Round(world.Tether) + "%",
                    Subject = node.Disruptor.ShortLabel,
                    Hook = "we shatter that beacon",
                    Score = 96,
                });
            }
            else if (world.Tether < 55f)
            {
                cands.Add(new TopicCandidate
                {
                    Key = "tether_low_" + ((int)world.Tether / 10),
                    Kind = "omen",
                    TopicLabel = "Fading Sky Tether",
                    Source = node.Name,
                    FactClause = "our sky signal feels thin at " + (int)Math.Round(world.Tether) + "% this " + band.TimeWord,
                    Subject = "the fading tether",
                    Hook = "the next signal holds",
                    Score = 82,
                });
            }

            // 3. Active enemy squad in district
            if (node.Enemies.Count > 0)
            {
                EnemySquad sq = node.Enemies[0];
                cands.Add(new TopicCandidate
                {
                    Key = "enemy_" + node.Id + "_" + sq.Id,
                    Kind = "combat",
                    TopicLabel = sq.Name,
                    Source = node.Name,
                    FactClause = sq.Name + " (" + sq.PersonalityName + ") are circling " + node.Name,
                    Subject = sq.Name,
                    Hook = "the barricade clears",
                    Score = 88,
                });
            }

            // 4. Aliens / Disaster phase flavor
            if (world.Scenario != null && world.Scenario.Id == "aliens")
            {
                cands.Add(new TopicCandidate
                {
                    Key = "aliens_sky_" + node.Id + "_" + world.Day,
                    Kind = "omen",
                    TopicLabel = "Orbital Sweep",
                    Source = node.Name,
                    FactClause = "silver saucers skimmed right past the rooftops at " + band.TimeWord,
                    Subject = "the saucer sweep",
                    Hook = "their beam cycles off",
                    Score = 76,
                });
            }
            else if (world.Scenario != null && world.Scenario.Id == "disasters")
            {
                cands.Add(new TopicCandidate
                {
                    Key = "disaster_phase_" + world.DisasterPhase + "_" + world.Day,
                    Kind = "talk",
                    TopicLabel = world.DisasterPhase.ToUpperInvariant(),
                    Source = node.Name,
                    FactClause = "this week's " + world.DisasterPhase + " front keeps chewing through roof tarps",
                    Subject = "the " + world.DisasterPhase,
                    Hook = "the wind swings east",
                    Score = 74,
                });
            }

            // 5. Hero Ambition or NPC Alignment Agenda
            if (a.IsHero && a.OriginGoal != null && !a.OriginGoal.Completed)
            {
                int nextIdx = SimMath.ClampInt(a.OriginGoal.Stage, 0, a.OriginGoal.StageNodes.Count - 1);
                string tName = world.Nodes[a.OriginGoal.StageNodes[nextIdx]].Name;
                cands.Add(new TopicCandidate
                {
                    Key = "hero_goal_" + a.OriginGoal.Id + "_" + a.OriginGoal.Stage,
                    Kind = "goal",
                    TopicLabel = a.OriginGoal.Title,
                    Source = tName,
                    FactClause = "I still need to reach " + tName + " for " + a.OriginGoal.Title,
                    Subject = a.OriginGoal.Title,
                    Hook = "we reach " + tName,
                    Score = 72,
                });
            }
            else if (!a.IsHero && a.PersonalQuest != null && !a.PersonalQuest.Completed)
            {
                cands.Add(new TopicCandidate
                {
                    Key = "npc_agenda_" + a.Id + "_" + a.PersonalQuest.Id,
                    Kind = "goal",
                    TopicLabel = a.PersonalQuest.Alignment + " Vow",
                    Source = node.Name,
                    FactClause = "my " + a.PersonalQuest.Alignment.ToLowerInvariant() + " vow to finish " + a.PersonalQuest.Title + " keeps nagging me",
                    Subject = a.PersonalQuest.Title,
                    Hook = "Day " + Math.Min(100, world.Day + 5),
                    Score = 68,
                });
            }

            // 6. Barter & town building topics
            cands.Add(new TopicCandidate
            {
                Key = "barter_" + node.Id + "_" + a.Scrap + "_" + world.Day,
                Kind = "trade",
                TopicLabel = "Supply Trade",
                Source = node.Name,
                FactClause = "I've got " + a.Scrap + " scrap and " + a.Food + " rations if you want fair weight",
                Subject = "supply prices",
                Hook = "the next barter opens",
                Score = 60,
            });
            cands.Add(new TopicCandidate
            {
                Key = "town_life_" + node.Id + "_" + band.Id + "_" + node.Settlement.TotalBuilt(),
                Kind = "talk",
                TopicLabel = node.Name + " Watch",
                Source = node.Name,
                FactClause = band.TimeWord + " air feels steadier around " + node.Name + " with " + node.Settlement.TotalBuilt() + " builds standing through the " + weather,
                Subject = node.Name + "'s setup",
                Hook = "the next watch shift",
                Score = 54,
            });

            // v3 15-point priority window across fresh candidates
            cands.Sort((x, y) => y.Score.CompareTo(x.Score));
            var fresh = new List<TopicCandidate>();
            for (int i = 0; i < cands.Count; i++)
            {
                if (!WasRecentlyUsed(world, cands[i].Key, null)) fresh.Add(cands[i]);
            }
            List<TopicCandidate> pool = fresh.Count > 0 ? fresh : cands;
            int topScore = pool[0].Score;
            var window = new List<TopicCandidate>();
            for (int i = 0; i < pool.Count && window.Count < 3; i++)
            {
                if (pool[i].Score >= topScore - 15) window.Add(pool[i]);
            }
            TopicCandidate picked = world.Rng.Pick(window.Count > 0 ? window : pool);
            RecordUsed(world, picked.Key, null);

            string rumorShared = null;
            if (picked.SharedFact != null)
            {
                picked.SharedFact.TimesShared++;
                RecordMemory(b, new MemoryFact
                {
                    Day = picked.SharedFact.Day,
                    Kind = picked.SharedFact.Kind,
                    TownId = picked.SharedFact.TownId,
                    TownName = picked.SharedFact.TownName,
                    Subject = picked.SharedFact.Subject,
                    Detail = picked.SharedFact.Detail,
                    Valence = picked.SharedFact.Valence,
                });
                rumorShared = picked.SharedFact.Subject;
            }

            string line1 = PickUnused(world, Openers[pa], tpl => string.Format(tpl, picked.FactClause), "op_" + pa + "_" + picked.Kind);
            string line2 = PickUnused(world, Reactions[pb], tpl => string.Format(tpl, a.ShortName, picked.Subject), "rx_" + pb + "_" + picked.Kind);
            string line3 = PickUnused(world, Followups[pa], tpl => string.Format(tpl, b.ShortName, picked.Hook), "fu_" + pa + "_" + picked.Kind);

            float nowMin = world.TotalMinutes;
            var chat = new ActiveChat
            {
                Id = "chat_" + (int)Math.Floor(nowMin) + "_" + world.Rng.Int(100, 9999),
                NodeId = node.Id,
                AId = a.Id,
                BId = b.Id,
                Kind = picked.Kind,
                TopicKind = picked.Kind,
                TopicLabel = picked.TopicLabel,
                ChemistryLabel = chem.Label,
                KnowledgeSource = picked.Source,
                RumorShared = rumorShared,
                RelDelta = chem.RelDelta,
                MoraleDelta = chem.MoraleDelta,
                Turns = new List<ChatTurn>
                {
                    new ChatTurn { SpeakerId = a.Id, SpeakerName = a.ShortName, Text = line1 },
                    new ChatTurn { SpeakerId = b.Id, SpeakerName = b.ShortName, Text = line2 },
                    new ChatTurn { SpeakerId = a.Id, SpeakerName = a.ShortName, Text = line3 },
                },
                TurnIdx = 0,
                NextTurnMin = nowMin + 6.5f,
                ExpiresMin = nowMin + 24f,
            };
            a.LastSpokenMin = nowMin;
            b.LastSpokenMin = nowMin;
            a.SetRelationship(b.Id, a.GetRelationship(b.Id) + chem.RelDelta);
            b.SetRelationship(a.Id, b.GetRelationship(a.Id) + chem.RelDelta);
            a.Morale = SimMath.Clamp(a.Morale + chem.MoraleDelta, 0f, 100f);
            b.Morale = SimMath.Clamp(b.Morale + chem.MoraleDelta, 0f, 100f);
            return chat;
        }

        public static string ComposeDynamicSoloRemark(WorldState world, Person p, TownNode node)
        {
            if (world == null || p == null || node == null) return "";
            string pid = string.IsNullOrEmpty(p.PersonalityId) ? "stoic" : p.PersonalityId;
            if (!SoloRemarks.ContainsKey(pid)) pid = "stoic";
            string weather = world.Scenario != null ? world.Scenario.WeatherWord.ToLowerInvariant() : "ash";
            string text = PickUnused(world, SoloRemarks[pid], tpl => string.Format(tpl, node.Name, weather), "solo_" + pid);
            p.LastSpokenMin = world.TotalMinutes;
            return text;
        }
    }
}
