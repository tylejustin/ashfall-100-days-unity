using System;
using System.Collections.Generic;

namespace Ashfall.Sim
{
    public struct VerletJoint
    {
        public float X;
        public float Y;
        public float Z;
        public float Px;
        public float Py;
        public float Pz;

        public VerletJoint(float x, float y, float z, float vx, float vy, float vz, float dtInit)
        {
            X = x;
            Y = y;
            Z = z;
            Px = x - vx * dtInit;
            Py = y - vy * dtInit;
            Pz = z - vz * dtInit;
        }
    }

    public sealed class RagdollInstance
    {
        public string Id;
        public string OwnerId;
        public bool IsEnemy;
        public bool IsHero;
        public string Kind;
        public bool Fatal;
        public float Scale;
        public RgbColor BodyColor;
        public RgbColor LimbColor;
        public RgbColor HeadColor;
        public RgbColor BootColor;
        public RgbColor AccentColor;
        public bool HasAccent;
        public VerletJoint[] Joints;
        public float Age;
        public bool BouncedWall;
        public float Alpha = 1.0f;
        public bool Recovering;
        public float GetUpT;
        public bool Recovered;
        public bool Expired;
        public float RestX;
        public float RestZ;
    }

    /// <summary>
    /// 8-joint Verlet articulated ragdoll physics with wall/vehicle bounce and knockdown recovery.
    /// Port of src/sim/ragdoll.js.
    /// </summary>
    public sealed class RagdollSystem
    {
        private const float Gravity = -19.5f;
        private const float AirDrag = 0.985f;
        private const float GroundY = 0.09f;
        private const float GroundRest = 0.24f;
        private const float GroundFric = 0.76f;
        private const float WallRest = 0.38f;

        private static readonly int[] BoneA = { 0, 1, 1, 1, 0, 7, 7, 0, 3, 5 };
        private static readonly int[] BoneB = { 1, 2, 3, 4, 7, 5, 6, 2, 4, 6 };
        private static readonly float[] BoneRest = { 0.56f, 0.38f, 0.62f, 0.62f, 0.44f, 0.46f, 0.46f, 0.92f, 0.55f, 0.30f };
        private static readonly float[] BoneStiff = { 1.0f, 1.0f, 0.92f, 0.92f, 1.0f, 0.95f, 0.95f, 0.55f, 0.16f, 0.25f };

        public readonly List<RagdollInstance> Items = new List<RagdollInstance>();
        private int _seq = 1;

        public void Clear()
        {
            Items.Clear();
        }

        public bool HasActiveForOwner(string ownerId)
        {
            if (string.IsNullOrEmpty(ownerId)) return false;
            for (int i = 0; i < Items.Count; i++)
            {
                RagdollInstance r = Items[i];
                if (r.OwnerId == ownerId && !r.Recovered && !r.Expired) return true;
            }
            return false;
        }

        private static void AssignPalette(RagdollInstance rd, bool isEnemy, string kind, Person person)
        {
            if (isEnemy)
            {
                if (kind == "zombies")
                {
                    rd.BodyColor = new RgbColor(0.30f, 0.29f, 0.26f);
                    rd.LimbColor = new RgbColor(0.46f, 0.54f, 0.44f);
                    rd.HeadColor = new RgbColor(0.52f, 0.60f, 0.50f);
                    rd.BootColor = new RgbColor(0.16f, 0.14f, 0.13f);
                }
                else if (kind == "monsters")
                {
                    rd.BodyColor = new RgbColor(0.24f, 0.14f, 0.26f);
                    rd.LimbColor = new RgbColor(0.34f, 0.20f, 0.36f);
                    rd.HeadColor = new RgbColor(0.44f, 0.22f, 0.38f);
                    rd.BootColor = new RgbColor(0.14f, 0.10f, 0.16f);
                }
                else if (kind == "aliens_trooper")
                {
                    rd.BodyColor = new RgbColor(0.22f, 0.28f, 0.34f);
                    rd.LimbColor = new RgbColor(0.18f, 0.24f, 0.30f);
                    rd.HeadColor = new RgbColor(0.52f, 0.62f, 0.60f);
                    rd.BootColor = new RgbColor(0.14f, 0.18f, 0.22f);
                    rd.AccentColor = new RgbColor(0.20f, 0.94f, 0.88f);
                    rd.HasAccent = true;
                }
                else if (kind == "aliens_drone")
                {
                    rd.BodyColor = new RgbColor(0.46f, 0.52f, 0.58f);
                    rd.LimbColor = new RgbColor(0.26f, 0.32f, 0.38f);
                    rd.HeadColor = new RgbColor(0.20f, 0.94f, 0.72f);
                    rd.BootColor = new RgbColor(0.20f, 0.24f, 0.28f);
                }
                else if (kind == "aliens_tripod")
                {
                    rd.BodyColor = new RgbColor(0.28f, 0.32f, 0.38f);
                    rd.LimbColor = new RgbColor(0.20f, 0.24f, 0.28f);
                    rd.HeadColor = new RgbColor(0.18f, 0.88f, 0.96f);
                    rd.BootColor = new RgbColor(0.14f, 0.16f, 0.20f);
                }
                else if (kind == "hounds")
                {
                    rd.BodyColor = new RgbColor(0.30f, 0.22f, 0.20f);
                    rd.LimbColor = new RgbColor(0.20f, 0.15f, 0.13f);
                    rd.HeadColor = new RgbColor(0.18f, 0.14f, 0.12f);
                    rd.BootColor = new RgbColor(0.12f, 0.10f, 0.09f);
                }
                else if (kind == "stalkers")
                {
                    rd.BodyColor = new RgbColor(0.20f, 0.24f, 0.28f);
                    rd.LimbColor = new RgbColor(0.16f, 0.20f, 0.24f);
                    rd.HeadColor = new RgbColor(0.30f, 0.36f, 0.40f);
                    rd.BootColor = new RgbColor(0.11f, 0.12f, 0.14f);
                }
                else
                {
                    rd.BodyColor = new RgbColor(0.26f, 0.20f, 0.19f);
                    rd.LimbColor = new RgbColor(0.18f, 0.18f, 0.21f);
                    rd.HeadColor = new RgbColor(0.74f, 0.20f, 0.18f);
                    rd.BootColor = new RgbColor(0.12f, 0.11f, 0.11f);
                }
            }
            else
            {
                bool hero = person != null && person.IsHero;
                rd.IsHero = hero;
                rd.BodyColor = hero ? new RgbColor(0.22f, 0.30f, 0.39f) : GameData.GetSurvivorCoat(person != null ? person.Role : "");
                rd.LimbColor = new RgbColor(0.18f, 0.20f, 0.24f);
                rd.HeadColor = new RgbColor(0.78f, 0.60f, 0.47f);
                rd.BootColor = new RgbColor(0.14f, 0.12f, 0.10f);
                rd.AccentColor = hero ? new RgbColor(0.96f, 0.68f, 0.20f) : new RgbColor(0.34f, 0.68f, 0.62f);
                rd.HasAccent = true;
            }
        }

        public RagdollInstance Spawn(
            string ownerId,
            float x, float y, float z, float yaw,
            float vx, float vy, float vz,
            bool isEnemy, string kind, Person person,
            bool fatal, float scale = 1.25f)
        {
            float cy = (float)Math.Cos(yaw);
            float sy = (float)Math.Sin(yaw);
            float spin = isEnemy ? 1.3f : 1.15f;
            float dtInit = 1f / 60f;

            Func<float, float, float, float, float, float, VerletJoint> makeW = (lx, ly, lz, ivx, ivy, ivz) =>
                new VerletJoint(x + lx * cy + lz * sy, y + ly, z - lx * sy + lz * cy, ivx, ivy, ivz, dtInit);

            var joints = new VerletJoint[8];
            joints[0] = makeW(0f, 0.88f, 0f, vx * 0.92f, vy * 0.85f, vz * 0.92f);          // pelvis
            joints[1] = makeW(0f, 1.44f, 0f, vx * spin, vy * 1.10f, vz * spin);             // chest
            joints[2] = makeW(0f, 1.82f, 0.02f, vx * (spin + 0.25f), vy * 1.25f, vz * (spin + 0.25f)); // head
            joints[3] = makeW(-0.34f, 1.06f, 0.08f, vx * 1.2f + 0.6f, vy * 1.15f, vz * 1.1f - 0.5f);   // lHand
            joints[4] = makeW(0.34f, 1.06f, 0.08f, vx * 1.2f - 0.6f, vy * 1.15f, vz * 1.1f + 0.5f);    // rHand
            joints[5] = makeW(-0.15f, 0.12f, 0.04f, vx * 0.35f, vy * 0.45f, vz * 0.35f);    // lFoot
            joints[6] = makeW(0.15f, 0.12f, -0.04f, vx * 0.35f, vy * 0.45f, vz * 0.35f);    // rFoot
            joints[7] = makeW(0f, 0.48f, 0.08f, vx * 0.65f, vy * 0.60f, vz * 0.65f);        // kneeMid

            var rd = new RagdollInstance
            {
                Id = "rd_" + (_seq++),
                OwnerId = ownerId,
                IsEnemy = isEnemy,
                Kind = kind ?? "raiders",
                Fatal = fatal,
                Scale = scale,
                Joints = joints,
                RestX = x,
                RestZ = z,
            };
            AssignPalette(rd, isEnemy, rd.Kind, person);
            Items.Add(rd);
            while (Items.Count > 14) Items.RemoveAt(0);
            return rd;
        }

        public static void StepOne(RagdollInstance rd, float rawDt, TownPhysicsWorld physicsWorld)
        {
            if (rd == null || rd.Expired || rd.Recovered) return;
            float dt = SimMath.Clamp(rawDt, 0.001f, 0.04f);
            rd.Age += dt;
            float dtSq = dt * dt;
            VerletJoint[] j = rd.Joints;

            if (!rd.Fatal && rd.Age >= 1.6f)
            {
                rd.Recovering = true;
                rd.GetUpT = SimMath.Clamp((rd.Age - 1.6f) / 0.55f, 0f, 1f);
                float pelX = j[0].X;
                float pelZ = j[0].Z;
                rd.RestX = pelX;
                rd.RestZ = pelZ;
                float t = rd.GetUpT;
                j[0].Y = SimMath.Lerp(j[0].Y, 0.90f, t * 0.35f);
                j[1].X = SimMath.Lerp(j[1].X, pelX, t * 0.42f);
                j[1].Z = SimMath.Lerp(j[1].Z, pelZ, t * 0.42f);
                j[1].Y = SimMath.Lerp(j[1].Y, 1.44f, t * 0.35f);
                j[2].X = SimMath.Lerp(j[2].X, pelX, t * 0.45f);
                j[2].Z = SimMath.Lerp(j[2].Z, pelZ, t * 0.45f);
                j[2].Y = SimMath.Lerp(j[2].Y, 1.82f, t * 0.35f);
                if (t >= 1f) rd.Recovered = true;
                return;
            }

            // Verlet integration
            for (int i = 0; i < j.Length; i++)
            {
                float vx = (j[i].X - j[i].Px) * AirDrag;
                float vy = (j[i].Y - j[i].Py) * AirDrag;
                float vz = (j[i].Z - j[i].Pz) * AirDrag;
                j[i].Px = j[i].X;
                j[i].Py = j[i].Y;
                j[i].Pz = j[i].Z;
                j[i].X += vx;
                j[i].Y += vy + Gravity * dtSq;
                j[i].Z += vz;
            }

            // Constraint relaxation + wall/vehicle bounce + ground friction
            for (int iter = 0; iter < 5; iter++)
            {
                for (int bi = 0; bi < BoneA.Length; bi++)
                {
                    int ia = BoneA[bi], ib = BoneB[bi];
                    float dx = j[ib].X - j[ia].X;
                    float dy = j[ib].Y - j[ia].Y;
                    float dz = j[ib].Z - j[ia].Z;
                    float d = SimMath.Hypot3(dx, dy, dz);
                    if (d < 1e-4f) d = 1e-4f;
                    float rest = BoneRest[bi];
                    if (bi >= 8 && d >= rest) continue;
                    float diff = ((d - rest) / d) * 0.5f * BoneStiff[bi];
                    j[ia].X += dx * diff; j[ia].Y += dy * diff; j[ia].Z += dz * diff;
                    j[ib].X -= dx * diff; j[ib].Y -= dy * diff; j[ib].Z -= dz * diff;
                }

                for (int i = 0; i < j.Length; i++)
                {
                    if (j[i].Y < GroundY)
                    {
                        float vx = j[i].X - j[i].Px;
                        float vy = j[i].Y - j[i].Py;
                        float vz = j[i].Z - j[i].Pz;
                        j[i].Y = GroundY;
                        j[i].Py = GroundY + vy * GroundRest;
                        j[i].Px = j[i].X - vx * GroundFric;
                        j[i].Pz = j[i].Z - vz * GroundFric;
                    }

                    if (physicsWorld != null && j[i].Y < 2.8f)
                    {
                        MoveResolution hit = physicsWorld.ResolveCircleMove(j[i].X, j[i].Z, 0.18f, 2);
                        if (hit.Hit)
                        {
                            float vx = j[i].X - j[i].Px;
                            float vz = j[i].Z - j[i].Pz;
                            j[i].X = hit.X;
                            j[i].Z = hit.Z;
                            float dot = vx * hit.Nx + vz * hit.Nz;
                            if (dot < 0f)
                            {
                                float rx = vx - (1f + WallRest) * dot * hit.Nx;
                                float rz = vz - (1f + WallRest) * dot * hit.Nz;
                                j[i].Px = j[i].X - rx;
                                j[i].Pz = j[i].Z - rz;
                            }
                            else
                            {
                                j[i].Px = j[i].X;
                                j[i].Pz = j[i].Z;
                            }
                            rd.BouncedWall = true;
                        }
                    }
                }
            }

            rd.RestX = j[0].X;
            rd.RestZ = j[0].Z;

            if (rd.Fatal)
            {
                if (rd.Age >= 3.4f) rd.Alpha = SimMath.Clamp((4.2f - rd.Age) / 0.8f, 0f, 1f);
                if (rd.Age >= 4.2f) rd.Expired = true;
            }
        }

        public void Step(float dt, TownPhysicsWorld physicsWorld, Action<RagdollInstance> onRecovered = null)
        {
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                RagdollInstance rd = Items[i];
                StepOne(rd, dt, physicsWorld);
                if (rd.Recovered)
                {
                    if (onRecovered != null) onRecovered(rd);
                    Items.RemoveAt(i);
                }
                else if (rd.Expired)
                {
                    Items.RemoveAt(i);
                }
            }
        }
    }
}
