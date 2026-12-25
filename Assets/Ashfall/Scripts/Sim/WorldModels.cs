using System;
using System.Collections.Generic;

namespace Ashfall.Sim
{
    [Serializable]
    public sealed class SettlementCounts
    {
        public int Campfire;
        public int Tents;
        public int Barricades;
        public int Garden;
        public int Market;
        public int Workshop;
        public int Watchtower;
        public float BuildProgress;
        public float BarricadeHp;
        public float BarricadeMaxHp;

        public int TotalBuilt()
        {
            return Campfire + Tents + Barricades + Garden + Market + Workshop + Watchtower;
        }
    }

    [Serializable]
    public sealed class NodeEffects
    {
        public int CacheDays;
        public int BeaconDays;
        public int PoweredDays;
        public int WarningDays;
        public int SealedDays;
        public int WhisperDays;
        public int DecoyDays;
        public int MirageDays;
        public int MendDays;

        public void TickDaily()
        {
            if (CacheDays > 0) CacheDays--;
            if (BeaconDays > 0) BeaconDays--;
            if (PoweredDays > 0) PoweredDays--;
            if (WarningDays > 0) WarningDays--;
            if (SealedDays > 0) SealedDays--;
            if (WhisperDays > 0) WhisperDays--;
            if (DecoyDays > 0) DecoyDays--;
            if (MirageDays > 0) MirageDays--;
            if (MendDays > 0) MendDays--;
        }
    }

    [Serializable]
    public sealed class BuildingPlotState
    {
        public string PlotId;
        public string Type;
        public string Status; // "blueprint" or "built"
        public float Progress;
        public int BuiltDay;
    }

    [Serializable]
    public sealed class DisruptorState
    {
        public string Id;
        public string Kind;
        public string Name;
        public string ShortLabel;
        public float Hp;
        public float MaxHp;
        public float Wx;
        public float Wz;
        public int SpawnedDay;
        public float DrainPerDay;
    }

    [Serializable]
    public sealed class EnemySquad
    {
        public string Id;
        public string Kind;
        public string Name;
        public string PersonalityId;
        public string PersonalityName;
        public int EntryFromNodeId = -1;
        public float Morale = 75f;
        public int Count = 2;
        public float Hp = 40f;
        public float MaxHp = 40f;
        public float Strength = 10f;
    }

    [Serializable]
    public sealed class TownNode
    {
        public int Id;
        public string Name;
        public string Type;
        public int X;
        public int Y;
        public float Wx;
        public float Wy;
        public float Wz;
        public List<int> Neighbors = new List<int>();
        public int Salvage;
        public int Danger;
        public int Shelter;
        public bool FoodRich;
        public bool MedRich;
        public bool IsSanctuary;
        public bool HazardWeather;
        public string FactionControl = "free";
        public NodeEffects Effects = new NodeEffects();
        public SettlementCounts Settlement = new SettlementCounts();
        public List<BuildingPlotState> Buildings = new List<BuildingPlotState>();
        public DisruptorState Disruptor;
        public List<EnemySquad> Enemies = new List<EnemySquad>();

        public bool HasBuiltBuilding(string type)
        {
            for (int i = 0; i < Buildings.Count; i++)
            {
                if (Buildings[i].Status == "built" && Buildings[i].Type == type) return true;
            }
            return false;
        }

        public BuildingPlotState GetPlot(string plotId)
        {
            for (int i = 0; i < Buildings.Count; i++)
            {
                if (Buildings[i].PlotId == plotId) return Buildings[i];
            }
            return null;
        }
    }

    [Serializable]
    public sealed class TravelState
    {
        public int FromNodeId;
        public int ToNodeId;
        public float StartedTotalMin;
        public float PackingUntilMin;
        public float ArriveTotalMin;
        public string Label;
    }

    [Serializable]
    public sealed class GoalStageState
    {
        public string Title;
        public string Speech;
    }

    [Serializable]
    public sealed class CrossroadOption
    {
        public string Id;
        public string Label;
        public string Desc;
    }

    [Serializable]
    public sealed class CrossroadDefState
    {
        public string Prompt;
        public CrossroadOption OptionA;
        public CrossroadOption OptionB;
    }

    [Serializable]
    public sealed class PendingCrossroadState
    {
        public string GoalId;
        public string Title;
        public int NodeId;
        public string Prompt;
        public CrossroadOption OptionA;
        public CrossroadOption OptionB;
        public int OpenedDay;
    }

    [Serializable]
    public sealed class OriginGoalState
    {
        public string Id;
        public string Title;
        public string Desc;
        public string RewardDesc;
        public bool ScenarioSpecific;
        public List<GoalStageState> Stages = new List<GoalStageState>();
        public List<int> StageNodes = new List<int>();
        public int Stage;
        public bool Completed;
        public CrossroadDefState Crossroad;
        public bool CrossroadResolved;
        public string CrossroadChoice;
    }

    [Serializable]
    public sealed class NpcAgendaState
    {
        public string Id;
        public string Title;
        public string Alignment;
        public string Desc;
        public string Kind;
        public int TargetCount;
        public int Progress;
        public List<int> TargetNodeIds = new List<int>();
        public List<int> VisitedTargets = new List<int>();
        public int AssignedDay;
        public int DeadlineDay = 100;
        public bool Completed;
        public int CompletedDay;
        public string Reward;
        public bool Mutated;
        public string TraumaFrom;
    }

    [Serializable]
    public sealed class MemoryFact
    {
        public int Day;
        public string Kind;
        public int TownId;
        public string TownName;
        public string Subject;
        public string Detail;
        public int Valence;
        public int TimesShared;
    }

    [Serializable]
    public sealed class RelationshipEntry
    {
        public string TargetId;
        public int Value;
    }

    [Serializable]
    public sealed class ActorRuntimePose
    {
        public float X;
        public float Z;
        public float Yaw;
        public string Mode = "idle"; // walk, run, work, build, barter, combat, rest, sleep, guard, idle
        public bool BenchSeated;
        public bool KnockedDown;
        public List<SimVec2> Path = new List<SimVec2>();
        public float TargetX;
        public float TargetZ;
        public float ActionTimer;
    }

    [Serializable]
    public sealed class Person
    {
        public string Id;
        public string Name;
        public string ShortName;
        public string Role;
        public bool IsHero;
        public bool Alive = true;
        public int DeathDay;
        public string DeathCause;
        public int NodeId;
        public int PrevNodeId;
        public float Health = 90f;
        public float Hunger = 15f;
        public float Morale = 70f;
        public float Exposure = 5f;
        public int Food = 3;
        public int Meds = 1;
        public int Gear = 2;
        public int Scrap = 6;
        public string FactionId = "free";
        public float Faith = 50f;
        public int Bravery = 50;
        public int Empathy = 50;
        public int Curiosity = 50;
        public int Trust = 50;
        public string PersonalityId = "stoic";
        public string Mood = "Steady";
        public string Activity = "WARM_FIRE";
        public string ActivityLabel = "Surveying the square";
        public string ActivitySpot = "campfire";
        public float ActivityUntilMin = 420f;
        public TravelState Travel;
        public OriginGoalState OriginGoal;
        public NpcAgendaState PersonalQuest;
        public int QuestUnlockDay = 1;
        public float LastSpokenMin = -999f;
        public bool FollowingHero;
        public string Epithet;
        public string Backstory;
        public string Quirk;
        public List<int> Visited = new List<int>();
        public List<string> Memories = new List<string>();
        public List<MemoryFact> KnowledgeFacts = new List<MemoryFact>();
        public List<RelationshipEntry> Relationships = new List<RelationshipEntry>();
        public string LastActionSummary = "Taking stock on Day 1.";
        public ActorRuntimePose Pose = new ActorRuntimePose();

        public int GetRelationship(string otherId)
        {
            if (string.IsNullOrEmpty(otherId)) return 0;
            for (int i = 0; i < Relationships.Count; i++)
            {
                if (Relationships[i].TargetId == otherId) return Relationships[i].Value;
            }
            return 0;
        }

        public void SetRelationship(string otherId, int value)
        {
            if (string.IsNullOrEmpty(otherId)) return;
            int clamped = SimMath.ClampInt(value, -100, 100);
            for (int i = 0; i < Relationships.Count; i++)
            {
                if (Relationships[i].TargetId == otherId)
                {
                    Relationships[i].Value = clamped;
                    return;
                }
            }
            Relationships.Add(new RelationshipEntry { TargetId = otherId, Value = clamped });
        }
    }

    [Serializable]
    public sealed class EnemyAgentState
    {
        public string Id;
        public string SquadId;
        public string Kind;
        public string PersonalityId;
        public string PersonalityName;
        public float X;
        public float Z;
        public float Yaw;
        public float Hp;
        public float MaxHp;
        public string State = "approach"; // approach, flank, loot, cover, shoot, claw_wall, charge, flee, hover, stomp
        public float StateTimer;
        public float AttackCooldown;
        public string Bark;
        public float BarkTtl;
        public bool Dead;
    }

    [Serializable]
    public sealed class ChatTurn
    {
        public string SpeakerId;
        public string SpeakerName;
        public string Text;
    }

    [Serializable]
    public sealed class ActiveChat
    {
        public string Id;
        public int NodeId;
        public string AId;
        public string BId;
        public string Kind;
        public string TopicKind;
        public string TopicLabel;
        public string ChemistryLabel;
        public string KnowledgeSource;
        public string RumorShared;
        public int RelDelta;
        public int MoraleDelta;
        public List<ChatTurn> Turns = new List<ChatTurn>();
        public int TurnIdx;
        public float NextTurnMin;
        public float ExpiresMin;
    }

    [Serializable]
    public sealed class SoloBubble
    {
        public int NodeId;
        public string SpeakerId;
        public string SpeakerName;
        public string Kind;
        public string Text;
        public float ExpiresMin;
    }

    [Serializable]
    public sealed class ChronicleEntry
    {
        public int Day;
        public string Text;
        public string Kind;
        public int NodeId;
    }

    [Serializable]
    public sealed class ChatterEntry
    {
        public int Day;
        public string Time;
        public int NodeId;
        public string SpeakerId;
        public string SpeakerName;
        public string Kind;
        public string Text;
        public string PartnerName;
    }

    [Serializable]
    public sealed class SimStats
    {
        public int InterventionsUsed;
        public int StructuresBuilt;
        public int EnemiesDefeated;
        public int EnemyClashes;
        public int BartersCompleted;
        public int FactionClashes;
        public int GoalStagesDone;
        public int NpcQuestsAssigned;
        public int NpcQuestsCompleted;
        public int TravelsCompleted;
        public int DisruptorsDestroyed;
        public int WavesRepelled;
        public int AlliesJoined;
        public bool PeakNodeVisited;
    }

    public sealed class SimEventCallbacks
    {
        public Action<TownNode> OnDisruptorDestroyed;
        public Action OnTetherSevered;
        public Action<TownNode> OnQuake;
        public Action<TownNode> OnOrbitalSweep;
        public Action<Person, string, float, float> OnSurvivorKnockdown;
        public Action<EnemyAgentState, float, float> OnEnemyKilled;
        public Action<TownNode, string> OnDistrictChanged;
    }

    public sealed class WorldState
    {
        public string Seed;
        public uint SeedHash;
        public ScenarioDef Scenario;
        public MapDef Map;
        public SimRng Rng;
        public int Day = 1;
        public float GameMinutes = 360f;
        public float TotalMinutes = 360f;
        public float SimSpeed = 1f;
        public bool Paused;
        public int LastHourProcessed = 6;
        public float NextChatterMin = 368f;
        public PhaseDef Phase;
        public int Influence = 6;
        public int MaxInfluence = 10;
        public int WindsCooldown;
        public bool SanctuaryActive;
        public int RepHearth = 10;
        public int RepExchange = 5;
        public int RepJackals = -10;
        public List<TownNode> Nodes = new List<TownNode>();
        public List<Person> People = new List<Person>();
        public HashSet<string> UsedNames = new HashSet<string>();
        public List<ChronicleEntry> Chronicle = new List<ChronicleEntry>();
        public List<ChatterEntry> Chatter = new List<ChatterEntry>();
        public List<string> RecentDialogueKeys = new List<string>();
        public List<string> RecentDialogueTexts = new List<string>();
        public List<ActiveChat> ActiveChats = new List<ActiveChat>();
        public List<SoloBubble> SoloBubbles = new List<SoloBubble>();
        public bool Ended;
        public bool Victory;
        public string EpilogueTitle;
        public string EpilogueBody;
        public int SelectedNodeId;
        public string SelectedPersonId = "hero";
        public int EnemySeq = 1;
        public float Tether = 100f;
        public float TetherMax = 100f;
        public int WaveIndex;
        public int NextWaveDay = 20;
        public string DisasterPhase = "ashfall";
        public PendingCrossroadState PendingCrossroad;
        public bool TetherSevered;
        public float QuakeTimer = 28f;
        public float OrbitalTimer = 22f;
        public SimStats Stats = new SimStats();

        public Person GetHero()
        {
            return People.Count > 0 ? People[0] : null;
        }

        public Person GetPerson(string id)
        {
            for (int i = 0; i < People.Count; i++)
            {
                if (People[i].Id == id) return People[i];
            }
            return null;
        }

        public List<Person> GetLiving()
        {
            var list = new List<Person>();
            for (int i = 0; i < People.Count; i++)
            {
                if (People[i].Alive) list.Add(People[i]);
            }
            return list;
        }

        public List<Person> GetOccupants(int nodeId)
        {
            var list = new List<Person>();
            for (int i = 0; i < People.Count; i++)
            {
                Person p = People[i];
                if (p.Alive && p.NodeId == nodeId) list.Add(p);
            }
            return list;
        }

        public int GetFactionRep(string factionId)
        {
            if (factionId == "hearth") return RepHearth;
            if (factionId == "exchange") return RepExchange;
            if (factionId == "jackals") return RepJackals;
            return 0;
        }

        public void AddFactionRep(string factionId, int delta)
        {
            if (factionId == "hearth") RepHearth = SimMath.ClampInt(RepHearth + delta, -100, 100);
            else if (factionId == "exchange") RepExchange = SimMath.ClampInt(RepExchange + delta, -100, 100);
            else if (factionId == "jackals") RepJackals = SimMath.ClampInt(RepJackals + delta, -100, 100);
        }

        public void LogEvent(string text, string kind = "info", int nodeId = -1)
        {
            Chronicle.Insert(0, new ChronicleEntry { Day = Day, Text = text, Kind = kind, NodeId = nodeId });
            if (Chronicle.Count > 240) Chronicle.RemoveAt(Chronicle.Count - 1);
        }

        public void AddChatter(int nodeId, string speakerId, string speakerName, string kind, string text, string partnerName = null, string timeStr = null)
        {
            string ts = string.IsNullOrEmpty(timeStr) ? GameData.FormatGameClock(GameMinutes) : timeStr;
            Chatter.Insert(0, new ChatterEntry
            {
                Day = Day, Time = ts, NodeId = nodeId, SpeakerId = speakerId, SpeakerName = speakerName,
                Kind = kind, Text = text, PartnerName = partnerName
            });
            if (Chatter.Count > 60) Chatter.RemoveAt(Chatter.Count - 1);
        }

        public float HeightAt(float wx, float wz)
        {
            return MapGenerator.ComputeWorldHeight(Map.Id, SeedHash, Nodes, wx, wz);
        }
    }
}
