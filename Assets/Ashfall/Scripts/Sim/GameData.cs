using System;
using System.Collections.Generic;

namespace Ashfall.Sim
{
    public sealed class ScenarioDef
    {
        public string Id;
        public string Name;
        public string ShortLabel;
        public string Category;
        public string WeatherWord;
        public string WeatherNoun;
        public string Summary;
        public string ExposureLabel;
        public string ParticleMode;
        public float HazardMult;
        public int PowerBonus;
        public string PrimaryEnemy;
        public string SecondaryEnemy;
        public string StalkerName;
        public string DisruptorName;
        public string DisruptorShort;
        public string DisruptorKind;
        public int DisruptorMaxHp;
        public string WaveName;
        public string[] RotatingDisasters;
        public RgbColor SkyLight;
        public RgbColor SkyDark;
        public RgbColor PineCol;
    }

    public sealed class MapDef
    {
        public string Id;
        public string Name;
        public string ShortLabel;
        public string Desc;
        public float WaterLevel;
        public float DefaultYaw;
        public float DefaultPitch;
        public float DefaultDist;
    }

    public sealed class PhaseDef
    {
        public int Id;
        public int StartDay;
        public int EndDay;
        public string Name;
        public float SalvageMult;
        public int DangerAdd;
        public int WeatherCount;
        public int FoodDrain;
    }

    public sealed class NodeTemplateDef
    {
        public string Name;
        public string Type;
        public int Salvage;
        public int Danger;
        public int Shelter;
        public bool FoodRich;
        public bool MedRich;
        public bool IsSanctuary;
    }

    public sealed class FactionDef
    {
        public string Id;
        public string Name;
        public string ShortLabel;
        public string Motto;
        public RgbColor Color;
    }

    public sealed class WatcherPowerDef
    {
        public string Id;
        public string Label;
        public int Cost;
        public int Duration;
        public int Cooldown;
    }

    public sealed class BuildOrderStepDef
    {
        public string Key;
        public int MaxLevel;
        public string Label;
    }

    public sealed class TownBuildingPlotDef
    {
        public string Id;
        public string Name;
        public float X;
        public float Z;
        public float W;
        public float H;
        public float D;
    }

    public sealed class BuildingTypeDef
    {
        public string Id;
        public string Name;
        public string ShortLabel;
        public int CostInf;
        public string SpecGroup;
        public RgbColor Color;
        public string Desc;
    }

    public sealed class FaithArcDef
    {
        public string Id;
        public string Label;
        public float SalvageBonus;
        public float HeedBonus;
        public int MoraleOnOmen;
        public string EpilogueTag;
    }

    public sealed class RoleDef
    {
        public string Role;
        public int Food;
        public int Meds;
        public int Gear;
        public int EmpathyBias;
        public int BraveryBias;
        public int CuriosityBias;
        public int TrustBias;
        public RgbColor CoatColor;
    }

    public sealed class PersonalityDef
    {
        public string Id;
        public string Name;
        public string Tagline;
        public string Voice;
    }

    public sealed class EnemyArchetypeDef
    {
        public string Species;
        public string Id;
        public string Name;
        public float Speed;
        public float Aggression;
        public float LootBias;
        public float CoverBias;
        public float LightFear;
        public float FleeHpPct;
        public float PreferredRange;
        public string Desc;
    }

    public struct TimeOfDayBand
    {
        public string Id;
        public string Label;
        public string TimeWord;
        public float NightFactor;
    }

    public static class GameData
    {
        public static readonly string[] DisasterPhases = { "ashfall", "heatwave", "flood", "quake" };
        public static readonly int[] WaveDays = { 20, 40, 60, 80, 100 };

        public static readonly Dictionary<string, string> LegacyScenarioMap = new Dictionary<string, string>
        {
            { "ash_winter", "disasters" },
            { "solar_scorch", "disasters" },
            { "blackout_flood", "disasters" },
            { "nuclear_fallout", "disasters" },
            { "dead_tide", "zombies" },
            { "spore_bloom", "zombies" },
            { "abyss_rift", "monsters" },
            { "apex_swarm", "monsters" },
        };

        public static readonly Dictionary<string, ScenarioDef> Scenarios = new Dictionary<string, ScenarioDef>
        {
            {
                "zombies", new ScenarioDef
                {
                    Id = "zombies", Name = "Dead Tide", ShortLabel = "Zombie Horde", Category = "Zombies",
                    WeatherWord = "Horde Drift", WeatherNoun = "roving undead tide",
                    Summary = "A neural virus empties the morgues into relentless hordes drawn to noise, beacons, and gunfire.",
                    ExposureLabel = "Infection", ParticleMode = "spore", HazardMult = 0.98f, PowerBonus = 12,
                    PrimaryEnemy = "zombies", SecondaryEnemy = "hounds", StalkerName = "Spore Runners",
                    DisruptorName = "Psychic Screamer Nest", DisruptorShort = "Screamer Nest", DisruptorKind = "screamer", DisruptorMaxHp = 60,
                    WaveName = "Blood Moon Megahorde",
                    SkyLight = new RgbColor(0.72f, 0.74f, 0.70f), SkyDark = new RgbColor(0.09f, 0.11f, 0.10f),
                    PineCol = new RgbColor(0.22f, 0.29f, 0.22f),
                }
            },
            {
                "monsters", new ScenarioDef
                {
                    Id = "monsters", Name = "Apex Rift", ShortLabel = "Mutant Monsters", Category = "Monsters",
                    WeatherWord = "Rift Surge", WeatherNoun = "violet rift mist",
                    Summary = "Dimensional fissures release towering horned predators and leaping Stalkers.",
                    ExposureLabel = "Dread", ParticleMode = "rift", HazardMult = 1.04f, PowerBonus = 13,
                    PrimaryEnemy = "monsters", SecondaryEnemy = "stalkers", StalkerName = "Void Stalkers",
                    DisruptorName = "Rift Dread Totem", DisruptorShort = "Dread Totem", DisruptorKind = "totem", DisruptorMaxHp = 72,
                    WaveName = "Apex Rift Stampede",
                    SkyLight = new RgbColor(0.76f, 0.70f, 0.80f), SkyDark = new RgbColor(0.11f, 0.08f, 0.15f),
                    PineCol = new RgbColor(0.24f, 0.20f, 0.30f),
                }
            },
            {
                "disasters", new ScenarioDef
                {
                    Id = "disasters", Name = "Cataclysm", ShortLabel = "Natural Disasters", Category = "Natural Disasters",
                    WeatherWord = "Ash Squall", WeatherNoun = "rotating cataclysm",
                    Summary = "Ashfall, Heatwaves, Flash Floods, and Seismic Quakes rotate every week while raiders prowl.",
                    ExposureLabel = "Exposure", ParticleMode = "ash", HazardMult = 1.02f, PowerBonus = 12,
                    PrimaryEnemy = "raiders", SecondaryEnemy = "hounds", StalkerName = "Jackal Raiders",
                    DisruptorName = "EMP Storm Cell", DisruptorShort = "EMP Cell", DisruptorKind = "emp", DisruptorMaxHp = 56,
                    WaveName = "Superstorm Convergence",
                    RotatingDisasters = new[] { "ashfall", "heatwave", "flood", "quake" },
                    SkyLight = new RgbColor(0.80f, 0.80f, 0.78f), SkyDark = new RgbColor(0.11f, 0.12f, 0.15f),
                    PineCol = new RgbColor(0.26f, 0.32f, 0.28f),
                }
            },
            {
                "aliens", new ScenarioDef
                {
                    Id = "aliens", Name = "Starfall Invasion", ShortLabel = "Alien Invasion", Category = "Aliens",
                    WeatherWord = "Ion Drift", WeatherNoun = "orbital plasma static",
                    Summary = "Silver scout saucers sweep the ruins while Alien Troopers, Hover Drones, and Harvester Tripods descend.",
                    ExposureLabel = "Static", ParticleMode = "rad", HazardMult = 1.04f, PowerBonus = 13,
                    PrimaryEnemy = "aliens_trooper", SecondaryEnemy = "aliens_drone", StalkerName = "Recon Drones",
                    DisruptorName = "Alien Signal Jammer", DisruptorShort = "Signal Jammer", DisruptorKind = "jammer", DisruptorMaxHp = 68,
                    WaveName = "Orbital Harvester Sweep",
                    SkyLight = new RgbColor(0.70f, 0.80f, 0.84f), SkyDark = new RgbColor(0.07f, 0.12f, 0.16f),
                    PineCol = new RgbColor(0.18f, 0.30f, 0.28f),
                }
            },
        };

        public static readonly string[] ScenarioOrder = { "zombies", "monsters", "disasters", "aliens" };

        public static string ResolveScenarioId(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                if (Scenarios.ContainsKey(id)) return id;
                string mapped;
                if (LegacyScenarioMap.TryGetValue(id, out mapped)) return mapped;
            }
            return "zombies";
        }

        public static readonly Dictionary<string, MapDef> Maps = new Dictionary<string, MapDef>
        {
            { "sunken_basin", new MapDef { Id = "sunken_basin", Name = "Sunken Basin", ShortLabel = "Caldera Ruins", Desc = "Bowl-shaped caldera rising east toward Signal Peak.", WaterLevel = -0.65f, DefaultYaw = -0.45f, DefaultPitch = 0.72f, DefaultDist = 78f } },
            { "iron_gorge", new MapDef { Id = "iron_gorge", Name = "Iron Gorge", ShortLabel = "Split Canyon", Desc = "Steep river canyon dividing West Slums and East Highlands.", WaterLevel = -1.65f, DefaultYaw = -0.25f, DefaultPitch = 0.74f, DefaultDist = 82f } },
            { "shattered_causeway", new MapDef { Id = "shattered_causeway", Name = "Shattered Causeway", ShortLabel = "Flooded Islands", Desc = "Five rocky islands linked by raised causeways.", WaterLevel = 0.0f, DefaultYaw = -0.46f, DefaultPitch = 0.72f, DefaultDist = 82f } },
            { "twin_ridges", new MapDef { Id = "twin_ridges", Name = "Twin Ridges", ShortLabel = "High Spines", Desc = "Two parallel ridges flanking an ash valley east to Signal Peak.", WaterLevel = -1.1f, DefaultYaw = -0.42f, DefaultPitch = 0.70f, DefaultDist = 80f } },
        };

        public static readonly string[] MapOrder = { "sunken_basin", "iron_gorge", "shattered_causeway", "twin_ridges" };

        public static readonly PhaseDef[] Phases =
        {
            new PhaseDef { Id = 1, StartDay = 1, EndDay = 20, Name = "Phase I - The Shattering", SalvageMult = 1.0f, DangerAdd = 4, WeatherCount = 3, FoodDrain = 15 },
            new PhaseDef { Id = 2, StartDay = 21, EndDay = 45, Name = "Phase II - The Long Scarcity", SalvageMult = 0.78f, DangerAdd = 14, WeatherCount = 4, FoodDrain = 18 },
            new PhaseDef { Id = 3, StartDay = 46, EndDay = 75, Name = "Phase III - The Deep Collapse", SalvageMult = 0.62f, DangerAdd = 24, WeatherCount = 5, FoodDrain = 21 },
            new PhaseDef { Id = 4, StartDay = 76, EndDay = 100, Name = "Phase IV - The Convergence", SalvageMult = 0.52f, DangerAdd = 30, WeatherCount = 6, FoodDrain = 24 },
        };

        public static readonly NodeTemplateDef[] NodePool =
        {
            new NodeTemplateDef { Name = "St. Jude Clinic", Type = "Clinic", Salvage = 58, Danger = 36, Shelter = 72, MedRich = true },
            new NodeTemplateDef { Name = "Line 4 Metro", Type = "Metro Depot", Salvage = 66, Danger = 42, Shelter = 78 },
            new NodeTemplateDef { Name = "North Relay", Type = "Radio Relay", Salvage = 42, Danger = 30, Shelter = 60 },
            new NodeTemplateDef { Name = "Kestrel Overpass", Type = "Overpass", Salvage = 54, Danger = 58, Shelter = 32 },
            new NodeTemplateDef { Name = "Glass Conservatory", Type = "Greenhouse", Salvage = 64, Danger = 26, Shelter = 54, FoodRich = true },
            new NodeTemplateDef { Name = "Alder Row", Type = "Suburb", Salvage = 68, Danger = 40, Shelter = 58 },
            new NodeTemplateDef { Name = "Civic Archive", Type = "Library", Salvage = 48, Danger = 24, Shelter = 68 },
            new NodeTemplateDef { Name = "Mercer Cistern", Type = "Water Tower", Salvage = 56, Danger = 38, Shelter = 48, FoodRich = true },
            new NodeTemplateDef { Name = "Switchyard Nine", Type = "Rail Yard", Salvage = 78, Danger = 62, Shelter = 40 },
            new NodeTemplateDef { Name = "Subzero Vault", Type = "Cold Storage", Salvage = 84, Danger = 52, Shelter = 64, FoodRich = true },
            new NodeTemplateDef { Name = "Basalt Quarry", Type = "Quarry", Salvage = 50, Danger = 56, Shelter = 44 },
            new NodeTemplateDef { Name = "Harbor Berth B", Type = "Ferry Dock", Salvage = 74, Danger = 50, Shelter = 42 },
            new NodeTemplateDef { Name = "Comet Diner", Type = "Diner", Salvage = 60, Danger = 44, Shelter = 52, FoodRich = true },
            new NodeTemplateDef { Name = "Kepler Dome", Type = "Observatory", Salvage = 46, Danger = 28, Shelter = 70 },
        };

        public static readonly NodeTemplateDef SanctuaryNode = new NodeTemplateDef
        {
            Name = "Signal Peak", Type = "Sanctuary", Salvage = 65, Danger = 22, Shelter = 88, FoodRich = true, MedRich = true, IsSanctuary = true
        };

        public static readonly Dictionary<string, FactionDef> Factions = new Dictionary<string, FactionDef>
        {
            { "hearth", new FactionDef { Id = "hearth", Name = "The Hearthkeepers", ShortLabel = "Hearth", Motto = "Keep one fire lit for every neighbor.", Color = new RgbColor(0.24f, 0.72f, 0.40f) } },
            { "exchange", new FactionDef { Id = "exchange", Name = "The Iron Exchange", ShortLabel = "Exchange", Motto = "Fair weight, honest scrap, open roads.", Color = new RgbColor(0.20f, 0.74f, 0.76f) } },
            { "jackals", new FactionDef { Id = "jackals", Name = "The Ash Jackals", ShortLabel = "Jackals", Motto = "Take the toll or lose the street.", Color = new RgbColor(0.84f, 0.24f, 0.22f) } },
            { "free", new FactionDef { Id = "free", Name = "Free Drifters", ShortLabel = "Free", Motto = "Owe no banner; trust the horizon.", Color = new RgbColor(0.86f, 0.64f, 0.24f) } },
        };

        public static readonly Dictionary<string, WatcherPowerDef> WatcherPowers = new Dictionary<string, WatcherPowerDef>
        {
            { "cache", new WatcherPowerDef { Id = "cache", Label = "Staged Cache", Cost = 3, Duration = 5 } },
            { "beacon", new WatcherPowerDef { Id = "beacon", Label = "Radio Beacon", Cost = 2, Duration = 3 } },
            { "power", new WatcherPowerDef { Id = "power", Label = "Power Grid", Cost = 3, Duration = 3 } },
            { "warning", new WatcherPowerDef { Id = "warning", Label = "Warning Omen", Cost = 2, Duration = 2 } },
            { "seal", new WatcherPowerDef { Id = "seal", Label = "Seal Route", Cost = 3, Duration = 3 } },
            { "winds", new WatcherPowerDef { Id = "winds", Label = "Shift Winds", Cost = 4, Duration = 0, Cooldown = 4 } },
            { "whisper", new WatcherPowerDef { Id = "whisper", Label = "Whisper Omen", Cost = 2, Duration = 3 } },
            { "decoy", new WatcherPowerDef { Id = "decoy", Label = "Distant Decoy", Cost = 2, Duration = 2 } },
            { "mirage", new WatcherPowerDef { Id = "mirage", Label = "Flicker Mirage", Cost = 2, Duration = 2 } },
            { "mend", new WatcherPowerDef { Id = "mend", Label = "Mend Relay", Cost = 3, Duration = 2 } },
            { "stabilize", new WatcherPowerDef { Id = "stabilize", Label = "Stabilize Anchor", Cost = 4, Duration = 1 } },
        };

        public static readonly BuildOrderStepDef[] BuildOrder =
        {
            new BuildOrderStepDef { Key = "campfire", MaxLevel = 3, Label = "Campfire Hearth" },
            new BuildOrderStepDef { Key = "tents", MaxLevel = 4, Label = "Shelter Tent" },
            new BuildOrderStepDef { Key = "barricades", MaxLevel = 4, Label = "Timber Barricade" },
            new BuildOrderStepDef { Key = "garden", MaxLevel = 3, Label = "Garden Bed" },
            new BuildOrderStepDef { Key = "market", MaxLevel = 1, Label = "Barter Post" },
            new BuildOrderStepDef { Key = "workshop", MaxLevel = 2, Label = "Scrap Workshop" },
            new BuildOrderStepDef { Key = "watchtower", MaxLevel = 1, Label = "Guard Watchtower" },
        };

        public static readonly TownBuildingPlotDef[] TownBuildingPlots =
        {
            new TownBuildingPlotDef { Id = "ne_apt", Name = "NE Apartments", X = 14.0f, Z = -12.4f, W = 7.2f, H = 6.2f, D = 5.4f },
            new TownBuildingPlotDef { Id = "nw_gas", Name = "NW Gas Station", X = -23.5f, Z = -12.2f, W = 6.8f, H = 3.6f, D = 5.2f },
            new TownBuildingPlotDef { Id = "sw_row", Name = "SW Row House", X = -13.5f, Z = 13.0f, W = 6.6f, H = 3.8f, D = 4.6f },
            new TownBuildingPlotDef { Id = "se_shop", Name = "SE Storefront", X = 13.8f, Z = 12.6f, W = 6.2f, H = 2.8f, D = 4.2f },
            new TownBuildingPlotDef { Id = "ne_depot", Name = "East Warehouse", X = 24.8f, Z = -11.0f, W = 7.0f, H = 4.2f, D = 5.6f },
        };

        public static readonly Dictionary<string, BuildingTypeDef> BuildingTypes = new Dictionary<string, BuildingTypeDef>
        {
            { "clinic", new BuildingTypeDef { Id = "clinic", Name = "Field Clinic", ShortLabel = "Clinic", CostInf = 1, SpecGroup = "sanctuary", Color = new RgbColor(0.22f, 0.82f, 0.56f), Desc = "Heals +8 HP/day & halves exposure for occupants." } },
            { "armory", new BuildingTypeDef { Id = "armory", Name = "Armory", ShortLabel = "Armory", CostInf = 1, SpecGroup = "fortress", Color = new RgbColor(0.95f, 0.48f, 0.16f), Desc = "Upgrades defender gear (+25% combat power)." } },
            { "solar", new BuildingTypeDef { Id = "solar", Name = "Solar & Water Plant", ShortLabel = "Solar", CostInf = 1, SpecGroup = "hub", Color = new RgbColor(0.22f, 0.72f, 0.96f), Desc = "Passive town power & -50% storm exposure." } },
            { "foundry", new BuildingTypeDef { Id = "foundry", Name = "Scrap Foundry", ShortLabel = "Foundry", CostInf = 1, SpecGroup = "fortress", Color = new RgbColor(0.96f, 0.72f, 0.22f), Desc = "+6 salvage/day & stronger barricades." } },
            { "shrine", new BuildingTypeDef { Id = "shrine", Name = "Watcher Shrine", ShortLabel = "Shrine", CostInf = 1, SpecGroup = "sanctuary", Color = new RgbColor(0.76f, 0.52f, 0.98f), Desc = "+1 Influence/2 days, +4 Faith/day & +4% Tether/day." } },
        };

        public static readonly FaithArcDef FaithSkeptical = new FaithArcDef { Id = "skeptical", Label = "Skeptical", SalvageBonus = 0.10f, HeedBonus = -0.10f, MoraleOnOmen = 0, EpilogueTag = "The Defiant Survivor" };
        public static readonly FaithArcDef FaithSeeker = new FaithArcDef { Id = "seeker", Label = "Seeker", SalvageBonus = 0.0f, HeedBonus = 0.0f, MoraleOnOmen = 2, EpilogueTag = "The Quiet Witness" };
        public static readonly FaithArcDef FaithDevout = new FaithArcDef { Id = "devout", Label = "Awakened", SalvageBonus = 0.0f, HeedBonus = 0.15f, MoraleOnOmen = 4, EpilogueTag = "The Prophet's Road" };

        public static readonly string[] FirstNames =
        {
            "Mara", "Tomas", "Nadia", "Ibrahim", "Hana", "Devon", "Celine", "Soren",
            "Priya", "Gideon", "Linh", "Orson", "Tessa", "Milo", "Keiko", "Rafa",
            "Elena", "Darius", "Yara", "Jonah", "Sabine", "Bram", "Amina", "Caleb",
            "Noemi", "Victor", "Freya", "Tariq", "Ines", "Owen", "Jun", "Maren"
        };

        public static readonly string[] LastNames =
        {
            "Vega", "Halstead", "Okafor", "Sato", "Kowalski", "Benson", "Rahim", "Delgado",
            "Lind", "Patel", "Mercer", "Cho", "Navarro", "Kerr", "Mendez", "Solis",
            "Bauer", "Haddad", "Tran", "Volkov", "Reyes", "Farrow", "Dahl", "Nouri"
        };

        public static readonly RoleDef[] Roles =
        {
            new RoleDef { Role = "Field Medic", Food = 2, Meds = 3, Gear = 2, EmpathyBias = 20, BraveryBias = 0, CuriosityBias = -5, TrustBias = 10, CoatColor = new RgbColor(0.82f, 0.86f, 0.83f) },
            new RoleDef { Role = "Surveyor", Food = 2, Meds = 1, Gear = 3, EmpathyBias = 0, BraveryBias = 10, CuriosityBias = 22, TrustBias = 0, CoatColor = new RgbColor(0.52f, 0.46f, 0.34f) },
            new RoleDef { Role = "Scavenger", Food = 3, Meds = 1, Gear = 2, EmpathyBias = -14, BraveryBias = 12, CuriosityBias = 10, TrustBias = -16, CoatColor = new RgbColor(0.42f, 0.36f, 0.32f) },
            new RoleDef { Role = "Signal Tech", Food = 2, Meds = 1, Gear = 3, EmpathyBias = 5, BraveryBias = -5, CuriosityBias = 18, TrustBias = 5, CoatColor = new RgbColor(0.26f, 0.42f, 0.52f) },
            new RoleDef { Role = "Ex-Firefighter", Food = 2, Meds = 2, Gear = 3, EmpathyBias = 16, BraveryBias = 20, CuriosityBias = 0, TrustBias = 8, CoatColor = new RgbColor(0.72f, 0.46f, 0.20f) },
            new RoleDef { Role = "Archivist", Food = 2, Meds = 1, Gear = 1, EmpathyBias = 12, BraveryBias = -10, CuriosityBias = 16, TrustBias = 12, CoatColor = new RgbColor(0.48f, 0.40f, 0.34f) },
            new RoleDef { Role = "Drifter", Food = 3, Meds = 0, Gear = 2, EmpathyBias = -24, BraveryBias = 14, CuriosityBias = 8, TrustBias = -22, CoatColor = new RgbColor(0.36f, 0.28f, 0.28f) },
            new RoleDef { Role = "Courier", Food = 3, Meds = 1, Gear = 2, EmpathyBias = 6, BraveryBias = 10, CuriosityBias = 14, TrustBias = 0, CoatColor = new RgbColor(0.28f, 0.50f, 0.54f) },
            new RoleDef { Role = "Mechanic", Food = 2, Meds = 1, Gear = 4, EmpathyBias = 4, BraveryBias = 6, CuriosityBias = 8, TrustBias = -4, CoatColor = new RgbColor(0.30f, 0.38f, 0.48f) },
            new RoleDef { Role = "Botanist", Food = 3, Meds = 2, Gear = 1, EmpathyBias = 18, BraveryBias = -6, CuriosityBias = 14, TrustBias = 12, CoatColor = new RgbColor(0.36f, 0.52f, 0.34f) },
        };

        public static readonly string[] HeroEpithets =
        {
            "the Lantern-Keeper", "the Cartographer", "the Quiet Witness", "the Bridge-Mender",
            "the Night Courier", "the Unyielding", "the Signal-Seeker", "the Second-Chance"
        };

        public static readonly string[] HeroBackstories =
        {
            "Spent the first week pulling neighbors out of a flooded stairwell and still carries their apartment keys.",
            "Was cataloging emergency maps for the city library when the sky darkened and kept the habit.",
            "Lost a radio station crew on Day 0, yet still tunes a cracked receiver every dusk for a reply.",
            "Worked night-shift triage before the collapse and refuses to leave a bandage beside a stranger.",
            "Fixed coastal weather buoys for a living; now reads wind shifts and warning lamps like handwriting.",
            "Walked forty miles out of the refinery belt with a compass, half a thermos, and pure grit."
        };

        public static readonly string[] HeroQuirks =
        {
            "Leaves chalk arrows on every doorway they clear.",
            "Counts heartbeats aloud whenever a storm rolls in.",
            "Keeps a battered paperback tucked beneath their pack strap.",
            "Tests a stranger's lantern before trusting their smile.",
            "Whistles three flat notes before entering silent tunnels.",
            "Sketches the horizon at dusk even when hands shake."
        };

        public static readonly Dictionary<string, PersonalityDef> Personalities = new Dictionary<string, PersonalityDef>
        {
            { "stoic", new PersonalityDef { Id = "stoic", Name = "Stoic", Tagline = "Calm under siege, speaks plainly.", Voice = "measured" } },
            { "optimist", new PersonalityDef { Id = "optimist", Name = "Optimist", Tagline = "Keeps fires and morale burning bright.", Voice = "warm" } },
            { "cynic", new PersonalityDef { Id = "cynic", Name = "Cynic", Tagline = "Doubts omens, trusts hard scrap.", Voice = "dry" } },
            { "hothead", new PersonalityDef { Id = "hothead", Name = "Hothead", Tagline = "First to the gate when threats howl.", Voice = "fierce" } },
            { "tinkerer", new PersonalityDef { Id = "tinkerer", Name = "Tinkerer", Tagline = "Fixes radios, gates, and broken hopes.", Voice = "curious" } },
            { "caretaker", new PersonalityDef { Id = "caretaker", Name = "Caretaker", Tagline = "Patches wounds and checks every bunk.", Voice = "gentle" } },
            { "hustler", new PersonalityDef { Id = "hustler", Name = "Hustler", Tagline = "Knows the scrap price of every rumor.", Voice = "sly" } },
            { "loner", new PersonalityDef { Id = "loner", Name = "Loner", Tagline = "Prefers quiet watchtowers and lone roads.", Voice = "sparse" } },
        };

        public static readonly string[] PersonalityIds = { "stoic", "optimist", "cynic", "hothead", "tinkerer", "caretaker", "hustler", "loner" };

        public static readonly Dictionary<string, EnemyArchetypeDef[]> EnemyPersonalities = new Dictionary<string, EnemyArchetypeDef[]>
        {
            {
                "hounds", new[]
                {
                    new EnemyArchetypeDef { Species = "hounds", Id = "flanker", Name = "Pack Flanker", Speed = 1.24f, Aggression = 0.78f, LootBias = 0.1f, CoverBias = 0.1f, LightFear = 0.18f, FleeHpPct = 0.25f, PreferredRange = 1.8f, Desc = "Circles wide to cut off stragglers before lunging." },
                    new EnemyArchetypeDef { Species = "hounds", Id = "alpha", Name = "Alpha Stalker", Speed = 1.12f, Aggression = 0.92f, LootBias = 0.0f, CoverBias = 0.0f, LightFear = 0.10f, FleeHpPct = 0.14f, PreferredRange = 1.6f, Desc = "Howls to rally the pack, then charges straight in." },
                    new EnemyArchetypeDef { Species = "hounds", Id = "scavenger_cur", Name = "Feral Cur", Speed = 1.16f, Aggression = 0.56f, LootBias = 0.4f, CoverBias = 0.2f, LightFear = 0.35f, FleeHpPct = 0.38f, PreferredRange = 2.2f, Desc = "Skittish hunter that snaps at the weak and bolts early." },
                }
            },
            {
                "raiders", new[]
                {
                    new EnemyArchetypeDef { Species = "raiders", Id = "looter", Name = "Scrap Looter", Speed = 1.08f, Aggression = 0.55f, LootBias = 0.90f, CoverBias = 0.35f, LightFear = 0.0f, FleeHpPct = 0.30f, PreferredRange = 3.0f, Desc = "Dashes for unlocked supply crates and flees once loaded." },
                    new EnemyArchetypeDef { Species = "raiders", Id = "gunner", Name = "Rifleman", Speed = 0.96f, Aggression = 0.76f, LootBias = 0.15f, CoverBias = 0.90f, LightFear = 0.0f, FleeHpPct = 0.24f, PreferredRange = 14.0f, Desc = "Hugs concrete barriers and suppresses survivors from afar." },
                    new EnemyArchetypeDef { Species = "raiders", Id = "cutthroat", Name = "Cutthroat", Speed = 1.14f, Aggression = 0.94f, LootBias = 0.20f, CoverBias = 0.20f, LightFear = 0.0f, FleeHpPct = 0.16f, PreferredRange = 1.8f, Desc = "Flanks fast through side streets to cleave up close." },
                }
            },
            {
                "stalkers", new[]
                {
                    new EnemyArchetypeDef { Species = "stalkers", Id = "ambusher", Name = "Shadow Ambusher", Speed = 1.18f, Aggression = 0.85f, LootBias = 0.0f, CoverBias = 0.70f, LightFear = 0.85f, FleeHpPct = 0.22f, PreferredRange = 2.0f, Desc = "Crouches in dark alleys; recoils harshly from bright lamps." },
                    new EnemyArchetypeDef { Species = "stalkers", Id = "night_prowler", Name = "Alley Prowler", Speed = 1.22f, Aggression = 0.74f, LootBias = 0.0f, CoverBias = 0.65f, LightFear = 0.75f, FleeHpPct = 0.28f, PreferredRange = 2.2f, Desc = "Slips past cover edges and pounces when light fails." },
                    new EnemyArchetypeDef { Species = "stalkers", Id = "blight_fiend", Name = "Blight Fiend", Speed = 1.04f, Aggression = 0.90f, LootBias = 0.0f, CoverBias = 0.45f, LightFear = 0.55f, FleeHpPct = 0.15f, PreferredRange = 2.0f, Desc = "Spore-warped stalker that resists flare light longer." },
                }
            },
            {
                "zombies", new[]
                {
                    new EnemyArchetypeDef { Species = "zombies", Id = "wall_clawer", Name = "Barricade Clawer", Speed = 0.94f, Aggression = 0.86f, LootBias = 0.0f, CoverBias = 0.0f, LightFear = 0.0f, FleeHpPct = 0f, PreferredRange = 1.5f, Desc = "Hurls itself against timber walls without fear." },
                    new EnemyArchetypeDef { Species = "zombies", Id = "sprinter", Name = "Rabid Sprinter", Speed = 1.25f, Aggression = 0.95f, LootBias = 0.0f, CoverBias = 0.0f, LightFear = 0.0f, FleeHpPct = 0f, PreferredRange = 1.5f, Desc = "Bursts into frantic sprints the moment it spots prey." },
                    new EnemyArchetypeDef { Species = "zombies", Id = "shambler", Name = "Relentless Shambler", Speed = 0.88f, Aggression = 0.80f, LootBias = 0.0f, CoverBias = 0.0f, LightFear = 0.0f, FleeHpPct = 0f, PreferredRange = 1.6f, Desc = "Slow, numb, and unstoppable." },
                }
            },
            {
                "monsters", new[]
                {
                    new EnemyArchetypeDef { Species = "monsters", Id = "juggernaut", Name = "Rift Juggernaut", Speed = 0.92f, Aggression = 0.92f, LootBias = 0.0f, CoverBias = 0.0f, LightFear = 0.0f, FleeHpPct = 0.08f, PreferredRange = 2.5f, Desc = "Roars shockwaves before bull-charging the avenue." },
                    new EnemyArchetypeDef { Species = "monsters", Id = "berserker", Name = "Apex Berserker", Speed = 1.10f, Aggression = 0.98f, LootBias = 0.0f, CoverBias = 0.0f, LightFear = 0.0f, FleeHpPct = 0.05f, PreferredRange = 2.2f, Desc = "Frenzied predator that slams the nearest target." },
                    new EnemyArchetypeDef { Species = "monsters", Id = "stalking_titan", Name = "Ruin Titan", Speed = 0.98f, Aggression = 0.84f, LootBias = 0.0f, CoverBias = 0.1f, LightFear = 0.0f, FleeHpPct = 0.12f, PreferredRange = 2.6f, Desc = "Territorial brute guarding approaches with slams." },
                }
            },
            {
                "aliens_trooper", new[]
                {
                    new EnemyArchetypeDef { Species = "aliens_trooper", Id = "vanguard", Name = "Plasma Vanguard", Speed = 1.04f, Aggression = 0.86f, LootBias = 0.0f, CoverBias = 0.65f, LightFear = 0.0f, FleeHpPct = 0.12f, PreferredRange = 13.0f, Desc = "Strafes and fires knockback plasma bursts." },
                    new EnemyArchetypeDef { Species = "aliens_trooper", Id = "harvester", Name = "Beam Harvester", Speed = 1.12f, Aggression = 0.78f, LootBias = 0.2f, CoverBias = 0.40f, LightFear = 0.0f, FleeHpPct = 0.18f, PreferredRange = 10.5f, Desc = "Hunts isolated survivors near signal jammers." },
                }
            },
            {
                "aliens_drone", new[]
                {
                    new EnemyArchetypeDef { Species = "aliens_drone", Id = "scanner", Name = "Recon Scanner", Speed = 1.32f, Aggression = 0.68f, LootBias = 0.0f, CoverBias = 0.0f, LightFear = 0.0f, FleeHpPct = 0.25f, PreferredRange = 8.5f, Desc = "Hovers swiftly sweeping targets with scan beams." },
                    new EnemyArchetypeDef { Species = "aliens_drone", Id = "suppressor", Name = "Static Suppressor", Speed = 1.24f, Aggression = 0.82f, LootBias = 0.0f, CoverBias = 0.0f, LightFear = 0.0f, FleeHpPct = 0.15f, PreferredRange = 11.0f, Desc = "Disrupts Watcher Tether with crackling ion pulses." },
                }
            },
            {
                "aliens_tripod", new[]
                {
                    new EnemyArchetypeDef { Species = "aliens_tripod", Id = "overlord", Name = "Orbital Harvester", Speed = 0.78f, Aggression = 0.98f, LootBias = 0.0f, CoverBias = 0.0f, LightFear = 0.0f, FleeHpPct = 0f, PreferredRange = 12.0f, Desc = "Towering 3-legged walker with orbital lance beams." },
                }
            },
        };

        public static readonly Dictionary<string, string> DeathCauses = new Dictionary<string, string>
        {
            { "starvation", "starvation in the long dark" },
            { "exposure", "relentless environmental exposure" },
            { "raid", "wounds from a desperate ambush" },
            { "hazard", "a collapsing ruin during the storm" },
            { "infection", "untreated injuries and fever" },
        };

        public static RgbColor GetSurvivorCoat(string role)
        {
            for (int i = 0; i < Roles.Length; i++)
            {
                if (Roles[i].Role == role) return Roles[i].CoatColor;
            }
            return new RgbColor(0.34f, 0.42f, 0.48f);
        }

        public static PhaseDef GetPhase(int day)
        {
            for (int i = 0; i < Phases.Length; i++)
            {
                if (day >= Phases[i].StartDay && day <= Phases[i].EndDay) return Phases[i];
            }
            return Phases[Phases.Length - 1];
        }

        public static string FormatGameClock(float mins)
        {
            int mTotal = (((int)Math.Floor(mins)) % 1440 + 1440) % 1440;
            int h24 = mTotal / 60;
            int mm = mTotal % 60;
            string suffix = h24 >= 12 ? "PM" : "AM";
            int h12 = h24 % 12;
            if (h12 == 0) h12 = 12;
            return h12.ToString("00") + ":" + mm.ToString("00") + " " + suffix;
        }

        public static TimeOfDayBand GetTimeOfDayBand(float mins)
        {
            float h = ((((mins % 1440f) + 1440f) % 1440f) / 60f);
            if (h >= 5f && h < 8f)
            {
                return new TimeOfDayBand { Id = "dawn", Label = "Dawn", TimeWord = "early morning", NightFactor = SimMath.Clamp((8f - h) / 6f, 0.12f, 0.48f) };
            }
            if (h >= 8f && h < 17f)
            {
                return new TimeOfDayBand { Id = "day", Label = "Day", TimeWord = h < 12f ? "morning" : "afternoon", NightFactor = 0.0f };
            }
            if (h >= 17f && h < 20f)
            {
                return new TimeOfDayBand { Id = "dusk", Label = "Dusk", TimeWord = "dusk", NightFactor = SimMath.Clamp((h - 17f) / 3.2f, 0.15f, 0.78f) };
            }
            return new TimeOfDayBand { Id = "night", Label = "Night", TimeWord = h >= 20f ? "late night" : "midnight", NightFactor = 0.96f };
        }
    }
}
