using System;
using Ashfall.Sim;
using UnityEngine;

namespace Ashfall.Runtime
{
    /// <summary>
    /// Stylized 1:6.5 procedural articulated humanoid/enemy character rig with optional prefab override,
    /// hollow golden Hero ring (hidden when resting/sleeping), and smooth state animations.
    /// </summary>
    public class CharacterActorView : MonoBehaviour
    {
        public string ActorId;
        public bool IsEnemy;
        public bool IsHero;
        public string Kind;

        private Transform _bodyRoot;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _leftLeg;
        private Transform _rightLeg;
        private GameObject _heroRing;
        private float _animPhase;

        public void InitializeSurvivor(Person person, UrpMaterialLibrary mats, AshfallVisualConfig cfg)
        {
            ActorId = person.Id;
            IsEnemy = false;
            IsHero = person.IsHero;
            Kind = person.Role;
            name = (person.IsHero ? "Hero_" : "NPC_") + person.ShortName;
            _animPhase = UnityEngine.Random.Range(0f, 6.28f);

            var cap = gameObject.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 0.95f, 0f);
            cap.radius = 0.45f;
            cap.height = 1.9f;

            GameObject overridePrefab = cfg != null ? (person.IsHero ? cfg.heroPrefab : cfg.survivorPrefab) : null;
            if (overridePrefab != null)
            {
                GameObject inst = Instantiate(overridePrefab, transform, false);
                _bodyRoot = inst.transform;
            }
            else
            {
                RgbColor coatRgb = person.IsHero ? new RgbColor(0.22f, 0.30f, 0.39f) : GameData.GetSurvivorCoat(person.Role);
                Color coat = new Color(coatRgb.r, coatRgb.g, coatRgb.b);
                Color accent = person.IsHero ? new Color(0.96f, 0.68f, 0.20f) : new Color(0.34f, 0.68f, 0.62f);
                BuildArticulatedHumanoid(coat, new Color(0.18f, 0.20f, 0.24f), new Color(0.80f, 0.62f, 0.49f), accent, 1.0f, mats, false);
            }

            if (person.IsHero)
            {
                var ringMb = new MeshBucketBuilder();
                ringMb.AddHollowRing(new Vector3(0f, 0.14f, 0f), 0.66f, 0.80f, 0.04f, 22, new Color(0.98f, 0.78f, 0.24f));
                _heroRing = ringMb.BuildObject("HeroRing", mats, transform, true, false);
            }
        }

        public void InitializeEnemy(EnemyAgentState agent, UrpMaterialLibrary mats, AshfallVisualConfig cfg)
        {
            ActorId = agent.Id;
            IsEnemy = true;
            IsHero = false;
            Kind = agent.Kind;
            name = "Enemy_" + agent.Kind + "_" + agent.Id;
            _animPhase = UnityEngine.Random.Range(0f, 6.28f);

            var cap = gameObject.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, agent.Kind == "aliens_tripod" ? 2.1f : 0.9f, 0f);
            cap.radius = agent.Kind == "aliens_tripod" ? 0.9f : 0.45f;
            cap.height = agent.Kind == "aliens_tripod" ? 4.2f : 1.8f;

            GameObject overridePrefab = cfg != null ? cfg.GetEnemyPrefab(agent.Kind) : null;
            if (overridePrefab != null)
            {
                GameObject inst = Instantiate(overridePrefab, transform, false);
                _bodyRoot = inst.transform;
                return;
            }

            if (agent.Kind == "aliens_drone")
            {
                var root = new GameObject("BodyRoot").transform;
                root.SetParent(transform, false);
                _bodyRoot = root;
                var mb = new MeshBucketBuilder();
                mb.AddCylinder(new Vector3(0f, 1.9f, 0f), 0.56f, 0.42f, 0.28f, 10, new Color(0.46f, 0.52f, 0.58f));
                mb.AddBox(new Vector3(0f, 1.96f, 0.44f), new Vector3(0.28f, 0.16f, 0.14f), new Color(0.18f, 0.96f, 0.78f));
                mb.AddHollowRing(new Vector3(0f, 1.72f, 0f), 0.26f, 0.44f, 0.05f, 10, new Color(0.20f, 0.96f, 0.88f));
                mb.BuildObject("DroneMesh", mats, root, false, true);
                return;
            }

            if (agent.Kind == "aliens_tripod")
            {
                var root = new GameObject("BodyRoot").transform;
                root.SetParent(transform, false);
                _bodyRoot = root;
                var mb = new MeshBucketBuilder();
                mb.AddCylinder(new Vector3(0f, 3.0f, 0f), 0.95f, 0.65f, 1.15f, 10, new Color(0.28f, 0.32f, 0.38f));
                mb.AddBox(new Vector3(0f, 3.45f, 0.78f), new Vector3(0.48f, 0.26f, 0.22f), new Color(0.18f, 0.92f, 0.98f));
                mb.BuildObject("TripodBody", mats, root, false, true);
                for (int i = 0; i < 3; i++)
                {
                    float a = (i / 3f) * Mathf.PI * 2f;
                    var legMb = new MeshBucketBuilder();
                    legMb.AddBox(new Vector3(Mathf.Cos(a) * 0.7f, 1.55f, Mathf.Sin(a) * 0.7f), new Vector3(0.20f, 3.1f, 0.20f), new Color(0.20f, 0.24f, 0.28f), 0f, Mathf.Sin(a) * 0.18f, -Mathf.Cos(a) * 0.18f);
                    legMb.BuildObject("Leg_" + i, mats, root, false, true);
                }
                return;
            }

            if (agent.Kind == "hounds")
            {
                var root = new GameObject("BodyRoot").transform;
                root.SetParent(transform, false);
                _bodyRoot = root;
                var mb = new MeshBucketBuilder();
                mb.AddBox(new Vector3(0f, 0.56f, 0f), new Vector3(0.38f, 0.34f, 0.92f), new Color(0.30f, 0.22f, 0.20f));
                mb.AddBox(new Vector3(0f, 0.68f, 0.54f), new Vector3(0.28f, 0.26f, 0.34f), new Color(0.22f, 0.16f, 0.14f));
                mb.BuildObject("HoundMesh", mats, root, false, true);
                return;
            }

            // Humanoid enemies (zombies, monsters, raiders, stalkers, aliens_trooper)
            Color body = agent.Kind == "zombies" ? new Color(0.34f, 0.42f, 0.34f)
                : agent.Kind == "monsters" ? new Color(0.28f, 0.14f, 0.30f)
                : agent.Kind == "aliens_trooper" ? new Color(0.20f, 0.28f, 0.36f)
                : agent.Kind == "stalkers" ? new Color(0.18f, 0.22f, 0.26f)
                : new Color(0.38f, 0.22f, 0.20f);
            Color skin = agent.Kind == "zombies" ? new Color(0.50f, 0.58f, 0.48f)
                : agent.Kind == "aliens_trooper" ? new Color(0.46f, 0.60f, 0.62f)
                : agent.Kind == "monsters" ? new Color(0.44f, 0.20f, 0.38f)
                : new Color(0.68f, 0.50f, 0.40f);
            Color acc = agent.Kind == "aliens_trooper" ? new Color(0.18f, 0.94f, 0.92f) : new Color(0.86f, 0.24f, 0.22f);
            float scale = agent.Kind == "monsters" ? 1.38f : 1.0f;
            BuildArticulatedHumanoid(body, new Color(0.15f, 0.16f, 0.19f), skin, acc, scale, mats, true);
        }

        private void BuildArticulatedHumanoid(Color coat, Color pants, Color skin, Color accent, float scale, UrpMaterialLibrary mats, bool enemy)
        {
            var root = new GameObject("BodyRoot").transform;
            root.SetParent(transform, false);
            root.localScale = Vector3.one * scale;
            _bodyRoot = root;

            var torsoMb = new MeshBucketBuilder();
            torsoMb.AddBox(new Vector3(0f, 1.08f, 0f), new Vector3(0.46f, 0.58f, 0.26f), coat); // torso
            torsoMb.AddBox(new Vector3(0f, 1.56f, 0f), new Vector3(0.28f, 0.30f, 0.28f), skin); // head
            torsoMb.AddBox(new Vector3(0f, 1.72f, -0.02f), new Vector3(0.30f, 0.10f, 0.30f), enemy ? accent * 0.7f : new Color(0.18f, 0.14f, 0.12f)); // cap/hair
            torsoMb.AddBox(new Vector3(0f, 1.12f, -0.18f), new Vector3(0.32f, 0.38f, 0.14f), enemy ? accent : coat * 0.75f); // backpack/spine
            torsoMb.AddBox(new Vector3(0f, 1.36f, 0.13f), new Vector3(0.24f, 0.08f, 0.06f), accent); // scarf/badge
            torsoMb.BuildObject("Torso", mats, root, false, true);

            _leftArm = CreateLimb("LeftArm", new Vector3(-0.30f, 1.32f, 0f), new Vector3(0.14f, 0.52f, 0.14f), coat * 0.92f, skin, mats, root);
            _rightArm = CreateLimb("RightArm", new Vector3(0.30f, 1.32f, 0f), new Vector3(0.14f, 0.52f, 0.14f), coat * 0.92f, skin, mats, root);
            _leftLeg = CreateLimb("LeftLeg", new Vector3(-0.12f, 0.78f, 0f), new Vector3(0.16f, 0.72f, 0.16f), pants, new Color(0.12f, 0.10f, 0.09f), mats, root);
            _rightLeg = CreateLimb("RightLeg", new Vector3(0.12f, 0.78f, 0f), new Vector3(0.16f, 0.72f, 0.16f), pants, new Color(0.12f, 0.10f, 0.09f), mats, root);
        }

        private static Transform CreateLimb(string name, Vector3 pivotLocal, Vector3 size, Color mainCol, Color tipCol, UrpMaterialLibrary mats, Transform parent)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pivotLocal;
            var mb = new MeshBucketBuilder();
            mb.AddBox(new Vector3(0f, -size.y * 0.5f, 0f), size, mainCol);
            mb.AddBox(new Vector3(0f, -size.y, 0.03f), new Vector3(size.x * 0.95f, 0.12f, size.z * 1.25f), tipCol);
            mb.BuildObject("Mesh", mats, pivot, false, true);
            return pivot;
        }

        public void UpdatePose(float x, float z, float yawRad, string mode, bool hiddenByRagdoll, float dt)
        {
            transform.position = new Vector3(x, 0.12f, z);
            transform.rotation = Quaternion.Euler(0f, -yawRad * Mathf.Rad2Deg, 0f);
            if (_bodyRoot != null) _bodyRoot.gameObject.SetActive(!hiddenByRagdoll);

            // Hide hollow Hero ring while resting/sleeping or knocked down
            if (_heroRing != null)
            {
                bool showRing = !hiddenByRagdoll && mode != "rest" && mode != "sleep";
                _heroRing.SetActive(showRing);
            }
            if (hiddenByRagdoll || _bodyRoot == null) return;

            _animPhase += dt * (mode == "run" || mode == "charge" ? 11f : (mode == "combat" ? 9f : 5.5f));
            float s = Mathf.Sin(_animPhase);

            if (mode == "sleep")
            {
                _bodyRoot.localPosition = new Vector3(0f, 0.25f, 0f);
                _bodyRoot.localRotation = Quaternion.Euler(-88f, 0f, 0f);
                SetLimbAngles(0f, 0f, 0f, 0f);
            }
            else if (mode == "rest")
            {
                _bodyRoot.localPosition = new Vector3(0f, -0.22f, 0f);
                _bodyRoot.localRotation = Quaternion.identity;
                SetLimbAngles(18f, 18f, -68f, -68f);
            }
            else if (mode == "walk" || mode == "run" || mode == "approach" || mode == "flank" || mode == "charge")
            {
                float amp = (mode == "run" || mode == "charge") ? 36f : 22f;
                _bodyRoot.localPosition = new Vector3(0f, Mathf.Abs(s) * 0.06f, 0f);
                _bodyRoot.localRotation = Quaternion.Euler(mode == "charge" ? 12f : 3f, 0f, 0f);
                SetLimbAngles(s * amp, -s * amp, -s * amp, s * amp);
            }
            else if (mode == "combat" || mode == "build" || mode == "work" || mode == "claw_wall")
            {
                _bodyRoot.localPosition = Vector3.zero;
                _bodyRoot.localRotation = Quaternion.Euler(6f, 0f, 0f);
                SetLimbAngles(-52f + s * 28f, -35f - s * 24f, 6f, -6f);
            }
            else if (Kind == "aliens_drone" || mode == "hover")
            {
                _bodyRoot.localPosition = new Vector3(0f, Mathf.Sin(_animPhase * 0.7f) * 0.24f, 0f);
                _bodyRoot.localRotation = Quaternion.Euler(0f, _animPhase * 15f, 0f);
            }
            else
            {
                _bodyRoot.localPosition = new Vector3(0f, Mathf.Sin(_animPhase * 0.4f) * 0.025f, 0f);
                _bodyRoot.localRotation = Quaternion.identity;
                SetLimbAngles(s * 4f, -s * 4f, 0f, 0f);
            }
        }

        private void SetLimbAngles(float la, float ra, float ll, float rl)
        {
            if (_leftArm != null) _leftArm.localRotation = Quaternion.Euler(la, 0f, 0f);
            if (_rightArm != null) _rightArm.localRotation = Quaternion.Euler(ra, 0f, 0f);
            if (_leftLeg != null) _leftLeg.localRotation = Quaternion.Euler(ll, 0f, 0f);
            if (_rightLeg != null) _rightLeg.localRotation = Quaternion.Euler(rl, 0f, 0f);
        }
    }

    /// <summary>
    /// Renders an active 8-joint Verlet RagdollInstance cleanly in URP using capsule bone transforms.
    /// </summary>
    public class VerletRagdollView
    {
        public readonly GameObject Root;
        private readonly Transform[] _bones = new Transform[7];
        private readonly Transform _head;
        private readonly Material _bodyMat;
        private readonly Material _limbMat;
        private readonly Material _headMat;

        private static readonly int[] PairA = { 0, 1, 1, 0, 7, 7, 0 };
        private static readonly int[] PairB = { 1, 3, 4, 7, 5, 6, 2 };

        public VerletRagdollView(RagdollInstance rd, UrpMaterialLibrary mats, Transform parent)
        {
            Root = new GameObject("Ragdoll_" + rd.Id);
            if (parent != null) Root.transform.SetParent(parent, false);

            _bodyMat = mats.CreateUniqueTransparent(new Color(rd.BodyColor.r, rd.BodyColor.g, rd.BodyColor.b), 1f, false);
            _limbMat = mats.CreateUniqueTransparent(new Color(rd.LimbColor.r, rd.LimbColor.g, rd.LimbColor.b), 1f, false);
            _headMat = mats.CreateUniqueTransparent(new Color(rd.HeadColor.r, rd.HeadColor.g, rd.HeadColor.b), 1f, false);

            for (int i = 0; i < _bones.Length; i++)
            {
                GameObject prim = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                prim.name = "Bone_" + i;
                Collider col = prim.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.Destroy(col);
                prim.transform.SetParent(Root.transform, false);
                Renderer ren = prim.GetComponent<Renderer>();
                ren.sharedMaterial = (i == 0) ? _bodyMat : _limbMat;
                _bones[i] = prim.transform;
            }

            GameObject headGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            headGo.name = "Head";
            Collider hc = headGo.GetComponent<Collider>();
            if (hc != null) UnityEngine.Object.Destroy(hc);
            headGo.transform.SetParent(Root.transform, false);
            headGo.transform.localScale = Vector3.one * 0.30f;
            headGo.GetComponent<Renderer>().sharedMaterial = _headMat;
            _head = headGo.transform;

            Sync(rd);
        }

        public void Sync(RagdollInstance rd)
        {
            VerletJoint[] j = rd.Joints;
            for (int i = 0; i < _bones.Length; i++)
            {
                Vector3 a = new Vector3(j[PairA[i]].X, j[PairA[i]].Y, j[PairA[i]].Z);
                Vector3 b = new Vector3(j[PairB[i]].X, j[PairB[i]].Y, j[PairB[i]].Z);
                Vector3 dir = b - a;
                float len = Mathf.Max(0.05f, dir.magnitude);
                _bones[i].position = (a + b) * 0.5f;
                _bones[i].up = dir / len;
                float rad = (i == 0) ? 0.24f : (i == 6 ? 0.10f : 0.14f);
                _bones[i].localScale = new Vector3(rad, len * 0.55f, rad);
            }
            _head.position = new Vector3(j[2].X, j[2].Y, j[2].Z);
            SetAlpha(_bodyMat, rd.Alpha);
            SetAlpha(_limbMat, rd.Alpha);
            SetAlpha(_headMat, rd.Alpha);
        }

        private static void SetAlpha(Material m, float alpha)
        {
            if (m == null) return;
            Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
            c.a = alpha;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            else m.color = c;
        }

        public void Destroy()
        {
            if (Root != null) UnityEngine.Object.Destroy(Root);
        }
    }
}
