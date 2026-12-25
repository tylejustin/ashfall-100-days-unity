using System;
using System.Collections.Generic;

namespace Ashfall.Sim
{
    public enum ColliderShape
    {
        Aabb,
        Obb,
        Circle
    }

    public sealed class SimCollider
    {
        public ColliderShape Shape;
        public float X1;
        public float Z1;
        public float X2;
        public float Z2;
        public float Cx;
        public float Cz;
        public float Hw;
        public float Hd;
        public float RotY;
        public float CosR;
        public float SinR;
        public float Radius;
        public string Tag;
        public bool Solid = true;

        public static SimCollider MakeAabb(float x1, float z1, float x2, float z2, string tag = "building", bool solid = true)
        {
            return new SimCollider
            {
                Shape = ColliderShape.Aabb,
                X1 = Math.Min(x1, x2),
                Z1 = Math.Min(z1, z2),
                X2 = Math.Max(x1, x2),
                Z2 = Math.Max(z1, z2),
                Tag = tag,
                Solid = solid,
            };
        }

        public static SimCollider MakeObb(float cx, float cz, float width, float depth, float rotY = 0f, string tag = "vehicle", bool solid = true)
        {
            float hw = width * 0.5f;
            float hd = depth * 0.5f;
            float cosR = (float)Math.Cos(rotY);
            float sinR = (float)Math.Sin(rotY);
            float extX = Math.Abs(cosR) * hw + Math.Abs(sinR) * hd;
            float extZ = Math.Abs(sinR) * hw + Math.Abs(cosR) * hd;
            return new SimCollider
            {
                Shape = ColliderShape.Obb,
                Cx = cx,
                Cz = cz,
                Hw = hw,
                Hd = hd,
                RotY = rotY,
                CosR = cosR,
                SinR = sinR,
                X1 = cx - extX,
                Z1 = cz - extZ,
                X2 = cx + extX,
                Z2 = cz + extZ,
                Tag = tag,
                Solid = solid,
            };
        }

        public static SimCollider MakeCircle(float cx, float cz, float r, string tag = "prop", bool solid = true)
        {
            return new SimCollider
            {
                Shape = ColliderShape.Circle,
                Cx = cx,
                Cz = cz,
                Radius = r,
                X1 = cx - r,
                Z1 = cz - r,
                X2 = cx + r,
                Z2 = cz + r,
                Tag = tag,
                Solid = solid,
            };
        }
    }

    public struct MoveResolution
    {
        public float X;
        public float Z;
        public bool Hit;
        public float Nx;
        public float Nz;
        public string HitTag;
    }

    public static class TownSpots
    {
        public static readonly SimVec2 Campfire = new SimVec2(0.0f, 0.4f);
        public static readonly SimVec2 BenchWest = new SimVec2(-2.35f, 0.4f);
        public static readonly SimVec2 BenchEast = new SimVec2(2.35f, 0.4f);
        public static readonly SimVec2 Garden = new SimVec2(6.2f, 4.8f);
        public static readonly SimVec2 Workshop = new SimVec2(-6.8f, 5.4f);
        public static readonly SimVec2 Market = new SimVec2(6.8f, -2.2f);
        public static readonly SimVec2 Watchtower = new SimVec2(6.2f, -6.8f);

        public static readonly SimVec3[] Tents =
        {
            new SimVec3(-4.8f, (float)(Math.PI * 0.5), -7.8f),
            new SimVec3(-4.8f, (float)(Math.PI * 0.5), -10.8f),
            new SimVec3(-5.4f, (float)Math.PI, 8.6f),
            new SimVec3(5.4f, (float)Math.PI, 8.6f),
        };

        public static readonly SimVec3[] Barricades =
        {
            new SimVec3(0.0f, 0.0f, 14.5f),
            new SimVec3(-14.5f, (float)(Math.PI * 0.5), 0.0f),
            new SimVec3(14.5f, (float)(Math.PI * 0.5), 0.0f),
            new SimVec3(0.0f, 0.0f, -14.5f),
        };

        public static readonly SimVec2[] Scavenge =
        {
            new SimVec2(-8.5f, -4.5f), new SimVec2(9.2f, -7.2f), new SimVec2(10.5f, 6.8f),
            new SimVec2(-9.2f, 8.8f), new SimVec2(-21.5f, -6.5f), new SimVec2(21.0f, 8.2f),
            new SimVec2(-34.0f, -18.5f), new SimVec2(35.0f, -19.0f), new SimVec2(-33.5f, 20.5f), new SimVec2(34.5f, 19.5f),
        };

        public static readonly SimVec2[] EnemySpawns =
        {
            new SimVec2(-44.0f, 1.4f), new SimVec2(44.0f, -1.4f), new SimVec2(1.4f, 44.0f), new SimVec2(-1.4f, -44.0f),
        };

        public static readonly SimVec2[] Lamps =
        {
            new SimVec2(-4.2f, -4.2f), new SimVec2(4.2f, 4.2f), new SimVec2(-4.2f, 4.2f), new SimVec2(4.2f, -4.2f),
            new SimVec2(-16.0f, -3.9f), new SimVec2(16.0f, -3.9f), new SimVec2(-3.9f, 16.0f), new SimVec2(3.9f, -16.0f),
        };
    }

    /// <summary>
    /// Spatial-hashed solid collider engine and baked 56x56 grid A* pathfinder.
    /// Exact C# port of src/sim/townPhysics.js for zero-phasing physics.
    /// </summary>
    public sealed class TownPhysicsWorld
    {
        private const float GridMin = -56f;
        private const float GridMax = 56f;
        private const float GridCell = 2.0f;
        private const int GridSize = 56;

        public readonly List<SimCollider> Colliders;
        public readonly float CellSize;
        private readonly Dictionary<int, List<SimCollider>> _buckets = new Dictionary<int, List<SimCollider>>();
        private readonly HashSet<SimCollider> _querySeen = new HashSet<SimCollider>();
        private readonly List<SimCollider> _queryOut = new List<SimCollider>(32);
        private byte[] _grid;

        public TownPhysicsWorld(IList<SimCollider> colliders, float cellSize = 4.0f)
        {
            Colliders = new List<SimCollider>();
            CellSize = cellSize;
            if (colliders != null)
            {
                for (int i = 0; i < colliders.Count; i++)
                {
                    if (colliders[i] != null && colliders[i].Solid)
                    {
                        Colliders.Add(colliders[i]);
                    }
                }
            }
            BuildHash();
        }

        private static int HashKey(int gx, int gz)
        {
            return (gx + 512) * 2048 + (gz + 512);
        }

        private void BuildHash()
        {
            float cs = CellSize;
            for (int i = 0; i < Colliders.Count; i++)
            {
                SimCollider c = Colliders[i];
                int gx0 = (int)Math.Floor(c.X1 / cs);
                int gx1 = (int)Math.Floor(c.X2 / cs);
                int gz0 = (int)Math.Floor(c.Z1 / cs);
                int gz1 = (int)Math.Floor(c.Z2 / cs);
                for (int gx = gx0; gx <= gx1; gx++)
                {
                    for (int gz = gz0; gz <= gz1; gz++)
                    {
                        int k = HashKey(gx, gz);
                        List<SimCollider> list;
                        if (!_buckets.TryGetValue(k, out list))
                        {
                            list = new List<SimCollider>(4);
                            _buckets[k] = list;
                        }
                        list.Add(c);
                    }
                }
            }
        }

        private List<SimCollider> QueryNearInternal(float x, float z, float r)
        {
            float cs = CellSize;
            int gx0 = (int)Math.Floor((x - r) / cs);
            int gx1 = (int)Math.Floor((x + r) / cs);
            int gz0 = (int)Math.Floor((z - r) / cs);
            int gz1 = (int)Math.Floor((z + r) / cs);
            _querySeen.Clear();
            _queryOut.Clear();
            for (int gx = gx0; gx <= gx1; gx++)
            {
                for (int gz = gz0; gz <= gz1; gz++)
                {
                    List<SimCollider> list;
                    if (!_buckets.TryGetValue(HashKey(gx, gz), out list)) continue;
                    for (int i = 0; i < list.Count; i++)
                    {
                        SimCollider c = list[i];
                        if (_querySeen.Add(c)) _queryOut.Add(c);
                    }
                }
            }
            return _queryOut;
        }

        public List<SimCollider> QueryNear(float x, float z, float r)
        {
            return new List<SimCollider>(QueryNearInternal(x, z, r));
        }

        private static bool ResolveVsCollider(float x, float z, float r, SimCollider c, out MoveResolution res)
        {
            res = default(MoveResolution);
            if (c.Shape == ColliderShape.Circle)
            {
                float dx = x - c.Cx;
                float dz = z - c.Cz;
                float d = SimMath.Hypot(dx, dz);
                float minD = r + c.Radius;
                if (d >= minD) return false;
                if (d < 1e-4f)
                {
                    res = new MoveResolution { X = c.Cx + minD, Z = c.Cz, Hit = true, Nx = 1f, Nz = 0f, HitTag = c.Tag };
                    return true;
                }
                float nx = dx / d, nz = dz / d;
                res = new MoveResolution { X = c.Cx + nx * minD, Z = c.Cz + nz * minD, Hit = true, Nx = nx, Nz = nz, HitTag = c.Tag };
                return true;
            }

            if (c.Shape == ColliderShape.Aabb)
            {
                float cx = SimMath.Clamp(x, c.X1, c.X2);
                float cz = SimMath.Clamp(z, c.Z1, c.Z2);
                float dx = x - cx;
                float dz = z - cz;
                float dSq = dx * dx + dz * dz;
                if (dSq >= r * r) return false;
                if (dSq < 1e-8f)
                {
                    float dLeft = x - c.X1;
                    float dRight = c.X2 - x;
                    float dTop = z - c.Z1;
                    float dBot = c.Z2 - z;
                    float minA = Math.Min(Math.Min(dLeft, dRight), Math.Min(dTop, dBot));
                    if (minA == dLeft) res = new MoveResolution { X = c.X1 - r, Z = z, Hit = true, Nx = -1f, Nz = 0f, HitTag = c.Tag };
                    else if (minA == dRight) res = new MoveResolution { X = c.X2 + r, Z = z, Hit = true, Nx = 1f, Nz = 0f, HitTag = c.Tag };
                    else if (minA == dTop) res = new MoveResolution { X = x, Z = c.Z1 - r, Hit = true, Nx = 0f, Nz = -1f, HitTag = c.Tag };
                    else res = new MoveResolution { X = x, Z = c.Z2 + r, Hit = true, Nx = 0f, Nz = 1f, HitTag = c.Tag };
                    return true;
                }
                float d = (float)Math.Sqrt(dSq);
                float nx = dx / d, nz = dz / d;
                res = new MoveResolution { X = cx + nx * r, Z = cz + nz * r, Hit = true, Nx = nx, Nz = nz, HitTag = c.Tag };
                return true;
            }

            // OBB: world -> local (matching Three.js/JS rotY convention)
            float odx = x - c.Cx;
            float odz = z - c.Cz;
            float lx = odx * c.CosR - odz * c.SinR;
            float lz = odx * c.SinR + odz * c.CosR;
            float clx = SimMath.Clamp(lx, -c.Hw, c.Hw);
            float clz = SimMath.Clamp(lz, -c.Hd, c.Hd);
            float ldx = lx - clx;
            float ldz = lz - clz;
            float odSq = ldx * ldx + ldz * ldz;
            if (odSq >= r * r) return false;
            float nlx = 0f, nlz = 0f, outLx = lx, outLz = lz;
            if (odSq < 1e-8f)
            {
                float dl = lx + c.Hw;
                float dr = c.Hw - lx;
                float dt = lz + c.Hd;
                float db = c.Hd - lz;
                float m = Math.Min(Math.Min(dl, dr), Math.Min(dt, db));
                if (m == dl) { nlx = -1f; outLx = -c.Hw - r; }
                else if (m == dr) { nlx = 1f; outLx = c.Hw + r; }
                else if (m == dt) { nlz = -1f; outLz = -c.Hd - r; }
                else { nlz = 1f; outLz = c.Hd + r; }
            }
            else
            {
                float d = (float)Math.Sqrt(odSq);
                nlx = ldx / d;
                nlz = ldz / d;
                outLx = clx + nlx * r;
                outLz = clz + nlz * r;
            }
            float wx = c.Cx + outLx * c.CosR + outLz * c.SinR;
            float wz = c.Cz - outLx * c.SinR + outLz * c.CosR;
            float wnx = nlx * c.CosR + nlz * c.SinR;
            float wnz = -nlx * c.SinR + nlz * c.CosR;
            res = new MoveResolution { X = wx, Z = wz, Hit = true, Nx = wnx, Nz = wnz, HitTag = c.Tag };
            return true;
        }

        private static bool IsIgnored(string tag, string ignoreTag)
        {
            return !string.IsNullOrEmpty(ignoreTag) && tag == ignoreTag;
        }

        public MoveResolution ResolveCircleMove(float x, float z, float radius = 0.42f, int passes = 4, string ignoreTag = null)
        {
            float cx = SimMath.Clamp(x, -52.5f, 52.5f);
            float cz = SimMath.Clamp(z, -52.5f, 52.5f);
            bool hit = false;
            float lastNx = 0f, lastNz = 0f;
            string hitTag = null;

            for (int pass = 0; pass < passes; pass++)
            {
                List<SimCollider> near = QueryNearInternal(cx, cz, radius + 0.15f);
                bool moved = false;
                for (int i = 0; i < near.Count; i++)
                {
                    SimCollider c = near[i];
                    if (IsIgnored(c.Tag, ignoreTag)) continue;
                    MoveResolution res;
                    if (ResolveVsCollider(cx, cz, radius, c, out res))
                    {
                        cx = SimMath.Clamp(res.X, -52.5f, 52.5f);
                        cz = SimMath.Clamp(res.Z, -52.5f, 52.5f);
                        hit = true;
                        moved = true;
                        lastNx = res.Nx;
                        lastNz = res.Nz;
                        hitTag = res.HitTag;
                    }
                }
                if (!moved) break;
            }
            return new MoveResolution { X = cx, Z = cz, Hit = hit, Nx = lastNx, Nz = lastNz, HitTag = hitTag };
        }

        public bool IsPointFree(float x, float z, float radius = 0.42f, string ignoreTag = null)
        {
            if (Math.Abs(x) > 52.5f || Math.Abs(z) > 52.5f) return false;
            List<SimCollider> near = QueryNearInternal(x, z, radius + 0.05f);
            for (int i = 0; i < near.Count; i++)
            {
                SimCollider c = near[i];
                if (IsIgnored(c.Tag, ignoreTag)) continue;
                MoveResolution ignored;
                if (ResolveVsCollider(x, z, radius, c, out ignored)) return false;
            }
            return true;
        }

        public SimVec2 FindNearestFreePoint(float tx, float tz, float radius = 0.44f, float preferX = 0f, float preferZ = 0f, string ignoreTag = null)
        {
            if (IsPointFree(tx, tz, radius, ignoreTag)) return new SimVec2(tx, tz);
            double prefAng = Math.Atan2(preferZ - tz, preferX - tx);
            for (float dist = 0.65f; dist <= 8.5f; dist += 0.55f)
            {
                for (int ai = 0; ai < 16; ai++)
                {
                    int sign = (ai % 2 == 0) ? 1 : -1;
                    int step = (ai + 1) / 2;
                    double ang = prefAng + sign * (step * Math.PI / 8.0);
                    float px = SimMath.Clamp(tx + (float)Math.Cos(ang) * dist, -51.5f, 51.5f);
                    float pz = SimMath.Clamp(tz + (float)Math.Sin(ang) * dist, -51.5f, 51.5f);
                    if (IsPointFree(px, pz, radius, ignoreTag)) return new SimVec2(px, pz);
                }
            }
            MoveResolution pushed = ResolveCircleMove(tx, tz, radius, 4, ignoreTag);
            return new SimVec2(pushed.X, pushed.Z);
        }

        public bool SegmentFree(float x0, float z0, float x1, float z1, float radius = 0.36f)
        {
            float d = SimMath.Hypot(x1 - x0, z1 - z0);
            int steps = Math.Max(2, (int)Math.Ceiling(d / 0.85f));
            for (int i = 1; i < steps; i++)
            {
                float t = (float)i / steps;
                if (!IsPointFree(SimMath.Lerp(x0, x1, t), SimMath.Lerp(z0, z1, t), radius)) return false;
            }
            return true;
        }

        public void SeparateActors(IList<ActorRuntimePose> actors, float minSep = 0.78f)
        {
            int n = actors.Count;
            for (int i = 0; i < n; i++)
            {
                ActorRuntimePose a = actors[i];
                if (a == null || a.Mode == "sleep" || a.KnockedDown) continue;
                for (int j = i + 1; j < n; j++)
                {
                    ActorRuntimePose b = actors[j];
                    if (b == null || b.Mode == "sleep" || b.KnockedDown) continue;
                    float dx = b.X - a.X;
                    float dz = b.Z - a.Z;
                    float d = SimMath.Hypot(dx, dz);
                    if (d < minSep)
                    {
                        float nx = d > 1e-4f ? dx / d : (float)Math.Cos(i * 1.9);
                        float nz = d > 1e-4f ? dz / d : (float)Math.Sin(i * 1.9);
                        float push = (minSep - d) * 0.5f;
                        if (!a.BenchSeated)
                        {
                            MoveResolution ra = ResolveCircleMove(a.X - nx * push, a.Z - nz * push, 0.38f, 2);
                            a.X = ra.X; a.Z = ra.Z;
                        }
                        if (!b.BenchSeated)
                        {
                            MoveResolution rb = ResolveCircleMove(b.X + nx * push, b.Z + nz * push, 0.38f, 2);
                            b.X = rb.X; b.Z = rb.Z;
                        }
                    }
                }
            }
        }

        private byte[] EnsureGrid()
        {
            if (_grid != null) return _grid;
            byte[] g = new byte[GridSize * GridSize];
            for (int gz = 0; gz < GridSize; gz++)
            {
                float wz = GridMin + (gz + 0.5f) * GridCell;
                for (int gx = 0; gx < GridSize; gx++)
                {
                    float wx = GridMin + (gx + 0.5f) * GridCell;
                    if (!IsPointFree(wx, wz, 0.52f)) g[gz * GridSize + gx] = 1;
                }
            }
            _grid = g;
            return g;
        }

        private static void NearestWalkableCell(int gx, int gz, byte[] grid, out int ox, out int oz)
        {
            int cgx = SimMath.ClampInt(gx, 0, GridSize - 1);
            int cgz = SimMath.ClampInt(gz, 0, GridSize - 1);
            if (grid[cgz * GridSize + cgx] == 0) { ox = cgx; oz = cgz; return; }
            for (int r = 1; r <= 6; r++)
            {
                for (int dz = -r; dz <= r; dz++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Abs(dx) != r && Math.Abs(dz) != r) continue;
                        int nx = cgx + dx, nz = cgz + dz;
                        if (nx >= 0 && nx < GridSize && nz >= 0 && nz < GridSize && grid[nz * GridSize + nx] == 0)
                        {
                            ox = nx; oz = nz; return;
                        }
                    }
                }
            }
            ox = cgx; oz = cgz;
        }

        public List<SimVec2> ComputeGridPath(float x0, float z0, float x1, float z1, int maxIter = 340)
        {
            SimVec2 freeGoal = FindNearestFreePoint(x1, z1, 0.42f, x0, z0);
            if (SegmentFree(x0, z0, freeGoal.x, freeGoal.z, 0.36f))
            {
                return new List<SimVec2> { freeGoal };
            }

            byte[] grid = EnsureGrid();
            int sRawX = (int)Math.Floor((x0 - GridMin) / GridCell);
            int sRawZ = (int)Math.Floor((z0 - GridMin) / GridCell);
            int eRawX = (int)Math.Floor((freeGoal.x - GridMin) / GridCell);
            int eRawZ = (int)Math.Floor((freeGoal.z - GridMin) / GridCell);
            int sx, sz, ex, ez;
            NearestWalkableCell(sRawX, sRawZ, grid, out sx, out sz);
            NearestWalkableCell(eRawX, eRawZ, grid, out ex, out ez);
            if (sx == ex && sz == ez) return new List<SimVec2> { freeGoal };

            int startIdx = sz * GridSize + sx;
            int goalIdx = ez * GridSize + ex;
            int total = GridSize * GridSize;
            float[] gScore = new float[total];
            int[] cameFrom = new int[total];
            byte[] closed = new byte[total];
            for (int i = 0; i < total; i++) { gScore[i] = 1e9f; cameFrom[i] = -1; }
            gScore[startIdx] = 0f;

            var openIdx = new List<int>(64) { startIdx };
            var openF = new List<float>(64) { SimMath.Hypot(ex - sx, ez - sz) };
            int[] dxs = { 1, -1, 0, 0, 1, -1, 1, -1 };
            int[] dzs = { 0, 0, 1, -1, 1, 1, -1, -1 };
            float[] costs = { 1f, 1f, 1f, 1f, 1.414f, 1.414f, 1.414f, 1.414f };

            int bestIdx = startIdx;
            float bestH = SimMath.Hypot(ex - sx, ez - sz);
            int iter = 0;

            while (openIdx.Count > 0 && iter++ < maxIter)
            {
                int bi = 0;
                for (int i = 1; i < openF.Count; i++)
                {
                    if (openF[i] < openF[bi]) bi = i;
                }
                int cur = openIdx[bi];
                openIdx.RemoveAt(bi);
                openF.RemoveAt(bi);
                if (closed[cur] != 0) continue;
                closed[cur] = 1;

                int cx = cur % GridSize;
                int cz = cur / GridSize;
                float hCur = SimMath.Hypot(ex - cx, ez - cz);
                if (hCur < bestH) { bestH = hCur; bestIdx = cur; }
                if (cur == goalIdx) { bestIdx = goalIdx; break; }

                for (int di = 0; di < 8; di++)
                {
                    int dx = dxs[di], dz = dzs[di];
                    int nx = cx + dx, nz = cz + dz;
                    if (nx < 0 || nx >= GridSize || nz < 0 || nz >= GridSize) continue;
                    int nIdx = nz * GridSize + nx;
                    if (closed[nIdx] != 0 || grid[nIdx] != 0) continue;
                    if (dx != 0 && dz != 0 && (grid[cz * GridSize + nx] != 0 || grid[nz * GridSize + cx] != 0)) continue;
                    float tg = gScore[cur] + costs[di];
                    if (tg < gScore[nIdx])
                    {
                        gScore[nIdx] = tg;
                        cameFrom[nIdx] = cur;
                        openIdx.Add(nIdx);
                        openF.Add(tg + SimMath.Hypot(ex - nx, ez - nz));
                    }
                }
            }

            var raw = new List<SimVec2>();
            int walk = bestIdx;
            while (walk != -1 && walk != startIdx)
            {
                int gx = walk % GridSize;
                int gz = walk / GridSize;
                raw.Add(new SimVec2(GridMin + (gx + 0.5f) * GridCell, GridMin + (gz + 0.5f) * GridCell));
                walk = cameFrom[walk];
            }
            raw.Reverse();
            if (raw.Count == 0 || bestIdx == goalIdx) raw.Add(freeGoal);

            // String-pull smoothing
            var smooth = new List<SimVec2>();
            float ax = x0, az = z0;
            int idx = 0;
            while (idx < raw.Count)
            {
                int far = idx;
                for (int j = raw.Count - 1; j > idx; j--)
                {
                    if (SegmentFree(ax, az, raw[j].x, raw[j].z, 0.36f)) { far = j; break; }
                }
                smooth.Add(raw[far]);
                ax = raw[far].x;
                az = raw[far].z;
                idx = far + 1;
            }
            return smooth;
        }

        /// <summary>
        /// Single source of truth for the playable St. Jude Clinic district colliders
        /// shared identically by headless tests and Unity DistrictBuilder (>= 95 colliders).
        /// </summary>
        public static List<SimCollider> BuildClinicDistrictDefaultColliders(TownNode node)
        {
            var list = new List<SimCollider>(128);
            SettlementCounts st = node != null && node.Settlement != null ? node.Settlement : new SettlementCounts { Campfire = 1, Tents = 1 };

            // 1. Flagship NW Clinic landmark
            list.Add(SimCollider.MakeAabb(-16.2f, -16.2f, -6.8f, -6.8f, "building"));

            // 2. Five neighborhood repurposable buildings + outer block buildings + shipping containers
            list.Add(SimCollider.MakeObb(14.0f, -12.4f, 7.2f, 5.4f, 0f, "building"));      // NE Apartments
            list.Add(SimCollider.MakeObb(24.8f, -11.0f, 7.0f, 5.6f, (float)(Math.PI * 0.5), "building")); // East Warehouse
            list.Add(SimCollider.MakeObb(23.2f, -17.5f, 5.8f, 2.6f, 0.05f, "building"));    // Container A
            list.Add(SimCollider.MakeObb(29.0f, -17.2f, 5.4f, 2.6f, -0.08f, "building"));   // Container B
            list.Add(SimCollider.MakeAabb(-27.0f, -14.9f, -20.0f, -9.5f, "building"));      // NW Gas Station
            list.Add(SimCollider.MakeCircle(-26.5f, -5.8f, 0.32f, "prop"));
            list.Add(SimCollider.MakeCircle(-20.5f, -5.8f, 0.32f, "prop"));
            list.Add(SimCollider.MakeAabb(-25.18f, -6.52f, -24.42f, -5.88f, "prop"));
            list.Add(SimCollider.MakeAabb(-22.58f, -6.52f, -21.82f, -5.88f, "prop"));
            list.Add(SimCollider.MakeObb(-13.5f, 13.0f, 6.6f, 4.6f, 0.05f, "building"));    // SW Row House
            list.Add(SimCollider.MakeObb(-24.0f, 13.2f, 6.8f, 5.8f, (float)(-Math.PI * 0.5), "building")); // SW Garage
            list.Add(SimCollider.MakeObb(13.8f, 12.6f, 6.2f, 4.2f, -0.06f, "building"));    // SE Storefront
            list.Add(SimCollider.MakeObb(24.8f, 13.2f, 7.4f, 5.4f, (float)Math.PI, "building")); // SE Depot

            // 3. Six realistic vehicles (including car_3 yellow school bus at (1.9, -18.5))
            list.Add(SimCollider.MakeObb(-8.5f, -2.0f, 2.26f, 4.84f, 0.08f, "vehicle")); // Ambulance
            list.Add(SimCollider.MakeObb(9.6f, 1.9f, 2.16f, 4.64f, (float)Math.PI + 0.14f, "vehicle")); // Pickup
            list.Add(SimCollider.MakeObb(-2.0f, 13.8f, 2.06f, 4.24f, (float)(Math.PI * 0.5) - 0.14f, "vehicle")); // Sedan
            list.Add(SimCollider.MakeObb(1.9f, -18.5f, 2.60f, 7.80f, 0.05f, "vehicle")); // car_3 School Bus
            list.Add(SimCollider.MakeObb(-21.0f, 1.9f, 2.16f, 4.64f, (float)(Math.PI * 0.5) + 0.22f, "vehicle")); // West Pickup
            list.Add(SimCollider.MakeObb(22.0f, -1.9f, 2.06f, 4.24f, (float)(-Math.PI * 0.5) - 0.10f, "vehicle")); // East Sedan

            // 4. Scavenge crates + drums
            for (int i = 0; i < TownSpots.Scavenge.Length; i++)
            {
                SimVec2 sp = TownSpots.Scavenge[i];
                list.Add(SimCollider.MakeObb(sp.x, sp.z, 1.25f, 1.05f, i * 0.4f, "prop"));
                list.Add(SimCollider.MakeCircle(sp.x + 0.92f, sp.z - 0.32f, 0.34f, "prop"));
            }

            // 5. Concrete jersey barriers
            list.Add(SimCollider.MakeObb(-17.2f, 2.5f, 2.7f, 0.58f, 0.12f, "prop"));
            list.Add(SimCollider.MakeObb(17.4f, -2.4f, 2.7f, 0.58f, -0.18f, "prop"));
            list.Add(SimCollider.MakeObb(2.4f, 24.0f, 2.7f, 0.58f, (float)(Math.PI * 0.5), "prop"));
            list.Add(SimCollider.MakeObb(-2.4f, -24.5f, 2.7f, 0.58f, (float)(Math.PI * 0.5), "prop"));

            // 6. Utility poles & street lamps
            float[] poles = { -42f, -26f, -12f, 12f, 26f, 42f };
            for (int i = 0; i < poles.Length; i++)
            {
                list.Add(SimCollider.MakeCircle(poles[i], -3.9f, 0.24f, "prop"));
            }
            for (int i = 0; i < TownSpots.Lamps.Length; i++)
            {
                list.Add(SimCollider.MakeCircle(TownSpots.Lamps[i].x, TownSpots.Lamps[i].z, 0.22f, "prop"));
            }

            // 7. Settlement structures matching node.Settlement
            if (st.Campfire >= 1)
            {
                list.Add(SimCollider.MakeCircle(TownSpots.Campfire.x, TownSpots.Campfire.z, 1.45f, "campfire"));
            }
            for (int i = 0; i < Math.Min(4, st.Tents); i++)
            {
                SimVec3 tp = TownSpots.Tents[i];
                list.Add(SimCollider.MakeObb(tp.x, tp.z, 2.25f, 2.45f, tp.y, "tent"));
            }
            for (int i = 0; i < Math.Min(4, st.Barricades); i++)
            {
                SimVec3 bp = TownSpots.Barricades[i];
                list.Add(SimCollider.MakeObb(bp.x, bp.z, 6.3f, 0.92f, bp.y, "barricade"));
            }
            for (int i = 0; i < Math.Min(3, st.Garden); i++)
            {
                float gx = TownSpots.Garden.x + (i == 2 ? 2.5f : 0f);
                float gz = TownSpots.Garden.z + (i % 2) * 2.2f;
                list.Add(SimCollider.MakeAabb(gx - 1.18f, gz - 0.76f, gx + 1.18f, gz + 0.76f, "prop"));
            }
            if (st.Garden >= 1)
            {
                list.Add(SimCollider.MakeCircle(TownSpots.Garden.x - 1.6f, TownSpots.Garden.z, 0.44f, "prop"));
            }
            if (st.Workshop >= 1)
            {
                list.Add(SimCollider.MakeAabb(TownSpots.Workshop.x - 1.55f, TownSpots.Workshop.z - 0.82f, TownSpots.Workshop.x + 1.55f, TownSpots.Workshop.z + 0.82f, "prop"));
            }
            if (st.Watchtower >= 1)
            {
                float[,] legOff = { { -0.95f, -0.95f }, { 0.95f, -0.95f }, { -0.95f, 0.95f }, { 0.95f, 0.95f } };
                for (int i = 0; i < 4; i++)
                {
                    list.Add(SimCollider.MakeCircle(TownSpots.Watchtower.x + legOff[i, 0], TownSpots.Watchtower.z + legOff[i, 1], 0.24f, "watchtower"));
                }
            }
            if (st.Market >= 1)
            {
                list.Add(SimCollider.MakeAabb(TownSpots.Market.x - 1.5f, TownSpots.Market.z - 0.85f, TownSpots.Market.x + 1.5f, TownSpots.Market.z + 0.85f, "prop"));
            }

            // 8. Outer dense city skyline / perimeter industrial blocks (32 buildings forming urban silhouette)
            float[,] outerBlocks =
            {
                { -38f, -38f, 9f, 7f }, { -22f, -38f, 10f, 6.5f }, { -11f, -38f, 7.5f, 6f }, { 12f, -38f, 8f, 6.5f }, { 24f, -38f, 10f, 7f }, { 39f, -38f, 9f, 6.5f },
                { -38f, 38f, 9f, 7f },  { -22f, 38f, 10f, 6.5f },  { -11f, 38f, 7.5f, 6f },  { 12f, 38f, 8f, 6.5f },  { 24f, 38f, 10f, 7f },  { 39f, 38f, 9f, 6.5f },
                { -44f, -20f, 6.5f, 10f }, { -44f, -10f, 6f, 6.5f }, { -44f, 12f, 6.5f, 8f }, { -44f, 24f, 7f, 8.5f },
                { 44f, -20f, 6.5f, 10f },  { 44f, -10f, 6f, 6.5f },  { 44f, 12f, 6.5f, 8f },  { 44f, 24f, 7f, 8.5f },
                { -34f, -21f, 5.5f, 5f }, { 34f, -21f, 5.5f, 5f }, { -34f, 21f, 5.5f, 5f }, { 34f, 21f, 5.5f, 5f },
                { -15f, -22f, 5.5f, 4.5f }, { 15f, -22f, 5.5f, 4.5f }, { -15f, 22f, 5.5f, 4.5f }, { 15f, 22f, 5.5f, 4.5f },
            };
            for (int i = 0; i < outerBlocks.GetLength(0); i++)
            {
                float bx = outerBlocks[i, 0], bz = outerBlocks[i, 1], bw = outerBlocks[i, 2], bd = outerBlocks[i, 3];
                list.Add(SimCollider.MakeAabb(bx - bw * 0.5f, bz - bd * 0.5f, bx + bw * 0.5f, bz + bd * 0.5f, "building"));
            }

            // 9. Triage tents & oxygen tanks in NW Clinic lot
            list.Add(SimCollider.MakeObb(-22.0f, -20.5f, 4.2f, 3.0f, 0.1f, "tent"));
            list.Add(SimCollider.MakeCircle(-17.8f, -14.2f, 0.48f, "prop"));
            list.Add(SimCollider.MakeCircle(-17.8f, -12.8f, 0.48f, "prop"));

            // 10. Corner pine trees (16 trees)
            float[,] trees =
            {
                { -18.8f, -19.2f }, { 18.8f, -19.2f }, { -18.8f, 19.2f }, { 18.8f, 19.2f },
                { -31.5f, -14.5f }, { 31.5f, -14.5f }, { -31.5f, 14.5f }, { 31.5f, 14.5f },
                { -29.0f, -31.0f }, { 29.0f, -31.0f }, { -29.0f, 31.0f }, { 29.0f, 31.0f },
                { -49.0f, -6.5f }, { 49.0f, 6.5f }, { -6.5f, -49.0f }, { 6.5f, 49.0f },
            };
            for (int i = 0; i < trees.GetLength(0); i++)
            {
                list.Add(SimCollider.MakeCircle(trees[i, 0], trees[i, 1], 0.48f, "tree"));
            }

            // 11. Active Disruptor plinth if present
            if (node != null && node.Disruptor != null && node.Disruptor.Hp > 0f)
            {
                list.Add(SimCollider.MakeCircle(node.Disruptor.Wx, node.Disruptor.Wz, 1.35f, "disruptor"));
            }

            return list;
        }
    }
}
