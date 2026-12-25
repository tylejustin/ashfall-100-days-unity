using System;
using System.Collections.Generic;
using System.IO;
using Ashfall.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Ashfall.Runtime
{
    public class AshfallGameController : MonoBehaviour
    {
        public AshfallVisualConfig visualConfig;
        public IsometricCameraRig cameraRig;
        public Light sunLight;
        public string initialScenarioId = "zombies";

        public WorldState World { get; private set; }
        public TownPhysicsWorld PhysicsWorld { get; private set; }
        public RagdollSystem Ragdolls { get; private set; }
        public DistrictBuildResult CurrentDistrict { get; private set; }
        public readonly List<EnemyAgentState> LiveEnemies = new List<EnemyAgentState>();
        public string LastToast { get; private set; }
        public float ToastTimer { get; private set; }

        private UrpMaterialLibrary _mats;
        private Transform _worldRoot;
        private Transform _actorsRoot;
        private Transform _ragdollsRoot;
        private readonly Dictionary<string, CharacterActorView> _survivorViews = new Dictionary<string, CharacterActorView>();
        private readonly Dictionary<string, CharacterActorView> _enemyViews = new Dictionary<string, CharacterActorView>();
        private readonly Dictionary<string, VerletRagdollView> _ragdollViews = new Dictionary<string, VerletRagdollView>();
        private float _saucerPhase;
        private float _combatTick;

        private string SavePath
        {
            get { return Path.Combine(Application.persistentDataPath, "ashfall_unity_save.json"); }
        }

        private void Awake()
        {
            _mats = new UrpMaterialLibrary();
            Ragdolls = new RagdollSystem();
            if (cameraRig == null) cameraRig = UnityEngine.Object.FindFirstObjectByType<IsometricCameraRig>();
            if (sunLight == null) sunLight = UnityEngine.Object.FindFirstObjectByType<Light>();
            if (cameraRig != null && visualConfig != null) cameraRig.ApplyConfig(visualConfig);

            _worldRoot = new GameObject("WorldRoot").transform;
            _worldRoot.SetParent(transform, false);
            _actorsRoot = new GameObject("ActorsRoot").transform;
            _actorsRoot.SetParent(transform, false);
            _ragdollsRoot = new GameObject("RagdollsRoot").transform;
            _ragdollsRoot.SetParent(transform, false);
        }

        private void Start()
        {
            StartNewRun(initialScenarioId);
        }

        private void OnDestroy()
        {
            ClearSceneObjects();
            if (_mats != null) _mats.DisposeAll();
        }

        public void ShowToast(string msg, float duration = 3.0f)
        {
            LastToast = msg;
            ToastTimer = duration;
            Debug.Log("[Ashfall] " + msg);
        }

        private void ClearSceneObjects()
        {
            foreach (var kv in _survivorViews)
            {
                if (kv.Value != null) Destroy(kv.Value.gameObject);
            }
            _survivorViews.Clear();

            foreach (var kv in _enemyViews)
            {
                if (kv.Value != null) Destroy(kv.Value.gameObject);
            }
            _enemyViews.Clear();

            foreach (var kv in _ragdollViews)
            {
                kv.Value.Destroy();
            }
            _ragdollViews.Clear();
            LiveEnemies.Clear();
            if (Ragdolls != null) Ragdolls.Clear();

            if (CurrentDistrict != null && CurrentDistrict.Root != null)
            {
                Destroy(CurrentDistrict.Root);
            }
            CurrentDistrict = null;
        }

        public void StartNewRun(string scenarioId)
        {
            ClearSceneObjects();
            string sc = string.IsNullOrEmpty(scenarioId) ? "zombies" : GameData.ResolveScenarioId(scenarioId);
            World = AshfallEngine.CreateGame(sc, null, "sunken_basin");
            if (sc == "aliens")
            {
                // Ensure starting Alien invasion feels unmistakable on frame 1
                TownNode startNode = GetActiveNode();
                if (startNode.Disruptor == null) WatcherThreatSystem.SpawnDisruptor(World, startNode);
            }
            RebuildDistrictAndActors();
            ShowToast("Started " + World.Scenario.Name + " (" + World.Scenario.Category + ") - Seed " + World.Seed);
        }

        public TownNode GetActiveNode()
        {
            if (World == null || World.Nodes.Count == 0) return null;
            return World.Nodes[SimMath.ClampInt(World.SelectedNodeId, 0, World.Nodes.Count - 1)];
        }

        private void RebuildDistrictAndActors()
        {
            TownNode node = GetActiveNode();
            if (node == null) return;

            if (CurrentDistrict != null && CurrentDistrict.Root != null) Destroy(CurrentDistrict.Root);
            CurrentDistrict = DistrictBuilder.Build(node, World, _mats, visualConfig, _worldRoot);
            PhysicsWorld = CurrentDistrict.PhysicsWorld;

            // Rebuild survivors currently in the viewed district
            foreach (var kv in _survivorViews)
            {
                if (kv.Value != null) Destroy(kv.Value.gameObject);
            }
            _survivorViews.Clear();

            List<Person> occ = World.GetOccupants(node.Id);
            for (int i = 0; i < occ.Count; i++)
            {
                Person p = occ[i];
                SimVec2 free = PhysicsWorld.FindNearestFreePoint(p.Pose.X, p.Pose.Z, 0.44f, 0f, 0f);
                p.Pose.X = free.x;
                p.Pose.Z = free.z;
                var go = new GameObject();
                go.transform.SetParent(_actorsRoot, false);
                var view = go.AddComponent<CharacterActorView>();
                view.InitializeSurvivor(p, _mats, visualConfig);
                view.UpdatePose(p.Pose.X, p.Pose.Z, p.Pose.Yaw, p.Pose.Mode, false, 0f);
                _survivorViews[p.Id] = view;
            }

            SyncEnemiesFromNode(node);
            UpdateAtmosphere(0f);
        }

        private void SyncEnemiesFromNode(TownNode node)
        {
            foreach (var kv in _enemyViews)
            {
                if (kv.Value != null) Destroy(kv.Value.gameObject);
            }
            _enemyViews.Clear();
            LiveEnemies.Clear();

            for (int s = 0; s < node.Enemies.Count; s++)
            {
                EnemySquad sq = node.Enemies[s];
                SimVec2 sp = TownSpots.EnemySpawns[s % TownSpots.EnemySpawns.Length];
                for (int c = 0; c < Math.Min(3, sq.Count); c++)
                {
                    float ox = (c - 1) * 1.4f;
                    SimVec2 free = PhysicsWorld.FindNearestFreePoint(sp.x * 0.52f + ox, sp.z * 0.52f + c * 0.9f, 0.45f, 0f, 0f);
                    var agent = new EnemyAgentState
                    {
                        Id = sq.Id + "_a" + c,
                        SquadId = sq.Id,
                        Kind = sq.Kind,
                        PersonalityId = sq.PersonalityId,
                        PersonalityName = sq.PersonalityName,
                        X = free.x,
                        Z = free.z,
                        Hp = Mathf.Max(12f, sq.Hp / Math.Max(1, sq.Count)),
                        MaxHp = Mathf.Max(12f, sq.MaxHp / Math.Max(1, sq.Count)),
                        State = "approach",
                    };
                    LiveEnemies.Add(agent);
                    var go = new GameObject();
                    go.transform.SetParent(_actorsRoot, false);
                    var view = go.AddComponent<CharacterActorView>();
                    view.InitializeEnemy(agent, _mats, visualConfig);
                    view.UpdatePose(agent.X, agent.Z, agent.Yaw, agent.State, false, 0f);
                    _enemyViews[agent.Id] = view;
                }
            }
        }

        public void SetSimSpeed(float speed)
        {
            if (World == null) return;
            World.Paused = false;
            World.SimSpeed = SimMath.Clamp(speed, 1f, 4f);
            ShowToast("Speed: " + World.SimSpeed.ToString("0") + "x", 1.5f);
        }

        public void TogglePause()
        {
            if (World == null) return;
            World.Paused = !World.Paused;
            ShowToast(World.Paused ? "Paused" : "Resumed", 1.4f);
        }

        public void CastWatcherPower(string powerId)
        {
            if (World == null) return;
            string msg;
            bool ok = AshfallEngine.ApplyWatcherPower(World, powerId, World.SelectedNodeId, out msg);
            if (ok && (powerId == "stabilize" || powerId == "power")) RebuildDistrictAndActors();
            ShowToast(msg);
        }

        public void ResolveCrossroad(string optionKey)
        {
            if (World == null) return;
            CrossroadOption chosen;
            if (GoalsEngine.ResolveGoalCrossroad(World, optionKey, out chosen))
            {
                ShowToast("Crossroad decided: " + chosen.Label);
            }
        }

        public void SpawnDemoRaid()
        {
            TownNode node = GetActiveNode();
            if (World == null || node == null) return;
            string kind = World.Scenario.Id == "aliens"
                ? (UnityEngine.Random.value < 0.35f ? "aliens_tripod" : "aliens_trooper")
                : World.Scenario.PrimaryEnemy;
            node.Enemies.Clear();
            AshfallEngine.SpawnEnemySquad(World, node, kind, 2);
            if (node.Disruptor == null) WatcherThreatSystem.SpawnDisruptor(World, node);
            RebuildDistrictAndActors();
            ShowToast("Threat manifested: " + kind + " + Disruptor!");
        }

        public void TriggerDemoRagdoll()
        {
            if (World == null || PhysicsWorld == null) return;
            if (LiveEnemies.Count > 0)
            {
                EnemyAgentState e = LiveEnemies[0];
                e.Hp = 0f;
                KillEnemyAgent(e, 6.5f, 2.2f);
                ShowToast("Spawned tumbling wall-bounce ragdoll!");
            }
            else
            {
                Person hero = World.GetHero();
                if (hero != null && !Ragdolls.HasActiveForOwner(hero.Id))
                {
                    hero.Pose.KnockedDown = true;
                    Ragdolls.Spawn(hero.Id, hero.Pose.X, 0.14f, hero.Pose.Z, hero.Pose.Yaw, 4.8f, 4.0f, 1.5f, false, null, hero, false);
                    ShowToast(hero.ShortName + " knocked down (recovering in 1.6s)!");
                }
            }
        }

        public void TriggerDemoCrossroad()
        {
            if (World == null) return;
            Person hero = World.GetHero();
            if (hero != null && hero.OriginGoal != null && hero.OriginGoal.Crossroad != null)
            {
                World.PendingCrossroad = new PendingCrossroadState
                {
                    GoalId = hero.OriginGoal.Id,
                    Title = hero.OriginGoal.Title,
                    NodeId = hero.NodeId,
                    Prompt = hero.OriginGoal.Crossroad.Prompt,
                    OptionA = hero.OriginGoal.Crossroad.OptionA,
                    OptionB = hero.OriginGoal.Crossroad.OptionB,
                    OpenedDay = World.Day,
                };
                ShowToast("Chapter 2 Moral Crossroad triggered!");
            }
        }

        public void SaveGame()
        {
            if (World == null) return;
            WorldSnapshot snap = WorldSaveCodec.ToSnapshot(World);
            string json = JsonUtility.ToJson(snap, true);
            File.WriteAllText(SavePath, json);
            ShowToast("Saved to " + SavePath);
        }

        public void LoadGame()
        {
            if (!File.Exists(SavePath)) { ShowToast("No save file found yet."); return; }
            string json = File.ReadAllText(SavePath);
            WorldSnapshot snap = JsonUtility.FromJson<WorldSnapshot>(json);
            WorldState loaded = WorldSaveCodec.FromSnapshot(snap);
            if (loaded != null)
            {
                World = loaded;
                RebuildDistrictAndActors();
                ShowToast("Loaded Day " + World.Day + " (" + World.Scenario.Name + ").");
            }
        }

        private void KillEnemyAgent(EnemyAgentState e, float vx, float vz)
        {
            e.Dead = true;
            Ragdolls.Spawn(e.Id, e.X, 0.14f, e.Z, e.Yaw, vx, 3.8f, vz, true, e.Kind, null, true);
            CharacterActorView view;
            if (_enemyViews.TryGetValue(e.Id, out view))
            {
                Destroy(view.gameObject);
                _enemyViews.Remove(e.Id);
            }
            World.Stats.EnemiesDefeated++;
            TownNode node = GetActiveNode();
            if (node != null)
            {
                bool anyLeft = false;
                for (int i = 0; i < LiveEnemies.Count; i++)
                {
                    if (!LiveEnemies[i].Dead && LiveEnemies[i].SquadId == e.SquadId) anyLeft = true;
                }
                if (!anyLeft) node.Enemies.RemoveAll(sq => sq.Id == e.SquadId);
            }
        }

        private void Update()
        {
            if (ToastTimer > 0f) ToastTimer -= Time.unscaledDeltaTime;
            if (World == null || PhysicsWorld == null) return;

            HandleSelectionAndHotkeys();
            float dt = Time.deltaTime;
            _saucerPhase += dt;

            var hooks = new SimEventCallbacks
            {
                OnDisruptorDestroyed = n => { RebuildDistrictAndActors(); ShowToast("Disruptor shattered! +14% Tether"); },
                OnTetherSevered = () => { AshfallEngine.FinishStory(World, false, "tether_severed"); ShowToast("Tether Severed!"); },
                OnQuake = n =>
                {
                    if (cameraRig != null) cameraRig.TriggerShake(0.45f, 0.7f);
                    ShowToast("Seismic Quake tremor!", 2.2f);
                },
                OnOrbitalSweep = n =>
                {
                    if (cameraRig != null) cameraRig.TriggerShake(0.30f, 0.45f);
                    ShowToast("Alien Orbital Sweep!", 2.0f);
                }
            };

            AshfallEngine.TickRealTime(World, dt, PhysicsWorld, hooks);
            StepSurvivors(dt);
            StepEnemies(dt);
            StepRagdolls(dt);
            UpdateAtmosphere(dt);
        }

        private void HandleSelectionAndHotkeys()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.spaceKey.wasPressedThisFrame) TogglePause();
                if (kb.digit1Key.wasPressedThisFrame) SetSimSpeed(1f);
                if (kb.digit2Key.wasPressedThisFrame) SetSimSpeed(2f);
                if (kb.digit3Key.wasPressedThisFrame) SetSimSpeed(4f);
            }
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                RaycastSelect(mouse.position.ReadValue());
            }
#else
            if (Input.GetKeyDown(KeyCode.Space)) TogglePause();
            if (Input.GetKeyDown(KeyCode.Alpha1)) SetSimSpeed(1f);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SetSimSpeed(2f);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SetSimSpeed(4f);
            if (Input.GetMouseButtonDown(0) && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                RaycastSelect(Input.mousePosition);
            }
#endif
        }

        private void RaycastSelect(Vector2 screenPos)
        {
            if (cameraRig == null) return;
            Ray ray = cameraRig.CameraRef.ScreenPointToRay(screenPos);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, 200f))
            {
                CharacterActorView view = hit.collider.GetComponentInParent<CharacterActorView>();
                if (view != null && !view.IsEnemy)
                {
                    World.SelectedPersonId = view.ActorId;
                    Person p = World.GetPerson(view.ActorId);
                    if (p != null) ShowToast("Selected: " + p.Name + " (" + p.Role + ")", 1.6f);
                }
            }
        }

        private void StepSurvivors(float dt)
        {
            if (World.Paused || World.Ended) return;
            TownNode node = GetActiveNode();
            List<Person> occ = World.GetOccupants(node.Id);
            var poses = new List<ActorRuntimePose>(occ.Count);
            float moveSpd = (visualConfig != null ? visualConfig.actorMoveSpeed : 3.8f) * Mathf.Min(2.4f, World.SimSpeed);

            for (int i = 0; i < occ.Count; i++)
            {
                Person p = occ[i];
                ActorRuntimePose pose = p.Pose;
                poses.Add(pose);

                if (!pose.KnockedDown && pose.Path != null && pose.Path.Count > 0)
                {
                    SimVec2 wp = pose.Path[0];
                    float dx = wp.x - pose.X;
                    float dz = wp.z - pose.Z;
                    float d = SimMath.Hypot(dx, dz);
                    if (d < 0.25f)
                    {
                        pose.Path.RemoveAt(0);
                    }
                    else
                    {
                        float step = Mathf.Min(d, moveSpd * dt);
                        float nx = pose.X + (dx / d) * step;
                        float nz = pose.Z + (dz / d) * step;
                        string ignore = pose.Mode == "sleep" ? "tent" : null;
                        MoveResolution mr = PhysicsWorld.ResolveCircleMove(nx, nz, 0.40f, 4, ignore);
                        pose.X = mr.X;
                        pose.Z = mr.Z;
                        pose.Yaw = Mathf.Atan2(dx, dz);
                    }
                }
            }

            PhysicsWorld.SeparateActors(poses, 0.80f);

            for (int i = 0; i < occ.Count; i++)
            {
                Person p = occ[i];
                CharacterActorView view;
                if (_survivorViews.TryGetValue(p.Id, out view))
                {
                    string renderMode = (p.Pose.Path != null && p.Pose.Path.Count > 0) ? "walk" : p.Pose.Mode;
                    view.UpdatePose(p.Pose.X, p.Pose.Z, p.Pose.Yaw, renderMode, Ragdolls.HasActiveForOwner(p.Id), dt);
                }
            }
        }

        private void StepEnemies(float dt)
        {
            if (World.Paused || World.Ended) return;
            _combatTick += dt * World.SimSpeed;
            bool allowAttack = false;
            if (_combatTick >= 0.8f) { _combatTick = 0f; allowAttack = true; }

            TownNode node = GetActiveNode();
            List<Person> occ = World.GetOccupants(node.Id);
            float baseSpd = (visualConfig != null ? visualConfig.enemyMoveSpeed : 2.6f) * Mathf.Min(2.2f, World.SimSpeed);

            for (int i = LiveEnemies.Count - 1; i >= 0; i--)
            {
                EnemyAgentState e = LiveEnemies[i];
                if (e.Dead) { LiveEnemies.RemoveAt(i); continue; }
                e.AttackCooldown = Mathf.Max(0f, e.AttackCooldown - dt);

                Person target = occ.Count > 0 ? occ[i % occ.Count] : null;
                if (target != null)
                {
                    float dx = target.Pose.X - e.X;
                    float dz = target.Pose.Z - e.Z;
                    float dist = SimMath.Hypot(dx, dz);
                    e.Yaw = Mathf.Atan2(dx, dz);

                    // Species-authentic behavior
                    bool avoidsLight = (e.Kind == "stalkers") && (node.Settlement.Campfire > 0) && SimMath.Hypot(e.X, e.Z) < 6.8f;
                    float range = (e.Kind == "aliens_trooper" || e.Kind == "aliens_drone" || e.Kind == "aliens_tripod") ? 8.5f : 2.1f;

                    if (avoidsLight)
                    {
                        float outD = Mathf.Max(0.1f, SimMath.Hypot(e.X, e.Z));
                        MoveResolution mr = PhysicsWorld.ResolveCircleMove(e.X + (e.X / outD) * baseSpd * dt, e.Z + (e.Z / outD) * baseSpd * dt, 0.42f);
                        e.X = mr.X; e.Z = mr.Z; e.State = "flank";
                    }
                    else if (dist > range)
                    {
                        float spd = e.Kind == "aliens_drone" ? baseSpd * 1.25f : (e.Kind == "aliens_tripod" ? baseSpd * 0.72f : baseSpd);
                        MoveResolution mr = PhysicsWorld.ResolveCircleMove(e.X + (dx / dist) * spd * dt, e.Z + (dz / dist) * spd * dt, 0.42f);
                        e.X = mr.X; e.Z = mr.Z;
                        e.State = e.Kind == "aliens_drone" ? "hover" : "approach";
                    }
                    else
                    {
                        e.State = e.Kind == "zombies" ? "claw_wall" : "combat";
                        if (allowAttack && e.AttackCooldown <= 0f)
                        {
                            e.AttackCooldown = 1.6f;
                            // Town defender damages enemy back
                            e.Hp -= (7f + target.Gear * 2.5f + node.Settlement.Watchtower * 4f);
                            if (e.Hp <= 0f)
                            {
                                float nx = (dist > 0.05f ? -dx / dist : 1f);
                                float nz = (dist > 0.05f ? -dz / dist : 0.4f);
                                KillEnemyAgent(e, nx * 6.0f, nz * 6.0f);
                                continue;
                            }
                            // Heavy monsters/aliens can trigger non-lethal knockdown!
                            bool heavy = (e.Kind == "monsters" || e.Kind == "aliens_tripod" || e.Kind == "aliens_trooper");
                            if (heavy && !target.Pose.KnockedDown && !Ragdolls.HasActiveForOwner(target.Id) && UnityEngine.Random.value < 0.25f)
                            {
                                target.Pose.KnockedDown = true;
                                Ragdolls.Spawn(target.Id, target.Pose.X, 0.14f, target.Pose.Z, target.Pose.Yaw, (dx / Mathf.Max(0.1f, dist)) * 4.5f, 3.6f, (dz / Mathf.Max(0.1f, dist)) * 4.5f, false, null, target, false);
                                if (cameraRig != null) cameraRig.TriggerShake(0.22f, 0.25f);
                            }
                        }
                    }
                }

                CharacterActorView view;
                if (_enemyViews.TryGetValue(e.Id, out view))
                {
                    view.UpdatePose(e.X, e.Z, e.Yaw, e.State, false, dt);
                }
            }
        }

        private void StepRagdolls(float dt)
        {
            Ragdolls.Step(dt, PhysicsWorld, recovered =>
            {
                Person p = World.GetPerson(recovered.OwnerId);
                if (p != null)
                {
                    SimVec2 free = PhysicsWorld.FindNearestFreePoint(recovered.RestX, recovered.RestZ, 0.44f, 0f, 0f);
                    p.Pose.X = free.x;
                    p.Pose.Z = free.z;
                    p.Pose.KnockedDown = false;
                }
            });

            var aliveIds = new HashSet<string>();
            for (int i = 0; i < Ragdolls.Items.Count; i++)
            {
                RagdollInstance rd = Ragdolls.Items[i];
                aliveIds.Add(rd.Id);
                VerletRagdollView v;
                if (!_ragdollViews.TryGetValue(rd.Id, out v))
                {
                    v = new VerletRagdollView(rd, _mats, _ragdollsRoot);
                    _ragdollViews[rd.Id] = v;
                }
                else
                {
                    v.Sync(rd);
                }
            }

            var toRemove = new List<string>();
            foreach (var kv in _ragdollViews)
            {
                if (!aliveIds.Contains(kv.Key)) toRemove.Add(kv.Key);
            }
            for (int i = 0; i < toRemove.Count; i++)
            {
                _ragdollViews[toRemove[i]].Destroy();
                _ragdollViews.Remove(toRemove[i]);
            }
        }

        private void UpdateAtmosphere(float dt)
        {
            TimeOfDayBand band = GameData.GetTimeOfDayBand(World.GameMinutes);
            float night = band.NightFactor;
            Color daySky = visualConfig != null ? visualConfig.GetScenarioSky(World.Scenario.Id) : new Color(0.56f, 0.62f, 0.56f);
            Color nightSky = new Color(0.06f, 0.08f, 0.12f);
            Color sky = Color.Lerp(daySky, nightSky, night);

            if (cameraRig != null)
            {
                cameraRig.CameraRef.backgroundColor = sky;
            }
            RenderSettings.ambientLight = Color.Lerp(new Color(0.60f, 0.62f, 0.66f), new Color(0.18f, 0.22f, 0.30f), night);

            if (sunLight != null)
            {
                float sunAngle = Mathf.Lerp(52f, 14f, night);
                sunLight.transform.rotation = Quaternion.Euler(sunAngle, -35f, 0f);
                sunLight.intensity = Mathf.Lerp(1.25f, 0.28f, night);
                sunLight.color = Color.Lerp(new Color(1.0f, 0.96f, 0.88f), new Color(0.52f, 0.64f, 0.90f), night);
            }

            if (CurrentDistrict != null)
            {
                if (CurrentDistrict.CampfireLight != null)
                {
                    CurrentDistrict.CampfireLight.intensity = 2.2f + Mathf.Sin(Time.time * 9f) * 0.4f + night * 1.4f;
                }
                if (CurrentDistrict.DisruptorBeam != null)
                {
                    float pulse = 0.85f + Mathf.Sin(Time.time * 5.2f) * 0.25f;
                    CurrentDistrict.DisruptorBeam.transform.localScale = new Vector3(pulse, 1f, pulse);
                }
                for (int i = 0; i < CurrentDistrict.SaucerTransforms.Count; i++)
                {
                    float r = 15f + i * 9f;
                    float a = _saucerPhase * (0.18f + i * 0.05f) + i * 2.1f;
                    Transform t = CurrentDistrict.SaucerTransforms[i];
                    t.localPosition = new Vector3(Mathf.Cos(a) * r, 13.5f + i * 1.8f + Mathf.Sin(_saucerPhase * 1.6f + i) * 0.45f, Mathf.Sin(a) * r * 0.85f);
                }
            }
        }
    }
}
