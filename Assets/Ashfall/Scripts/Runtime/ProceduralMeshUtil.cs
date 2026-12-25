using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashfall.Runtime
{
    /// <summary>
    /// Accumulates boxes, cylinders, cones, pitched roofs, and hollow rings grouped by quantized Color32
    /// into a single multi-submesh Mesh + Material[] pair for crisp URP lighting and low draw calls.
    /// </summary>
    public class MeshBucketBuilder
    {
        private readonly List<Vector3> _verts = new List<Vector3>(2048);
        private readonly List<Vector3> _norms = new List<Vector3>(2048);
        private readonly List<int> _bucketOrder = new List<int>(24);
        private readonly Dictionary<int, List<int>> _subTris = new Dictionary<int, List<int>>();
        private readonly Dictionary<int, Color> _bucketColor = new Dictionary<int, Color>();

        private List<int> GetBucket(Color color)
        {
            int r = Mathf.Clamp(Mathf.RoundToInt(color.r * 255f / 8f) * 8, 0, 255);
            int g = Mathf.Clamp(Mathf.RoundToInt(color.g * 255f / 8f) * 8, 0, 255);
            int b = Mathf.Clamp(Mathf.RoundToInt(color.b * 255f / 8f) * 8, 0, 255);
            int key = (r << 16) | (g << 8) | b;
            List<int> list;
            if (!_subTris.TryGetValue(key, out list))
            {
                list = new List<int>(256);
                _subTris[key] = list;
                _bucketOrder.Add(key);
                _bucketColor[key] = new Color(r / 255f, g / 255f, b / 255f, 1f);
            }
            return list;
        }

        private void AddQuad(List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            int start = _verts.Count;
            _verts.Add(a); _verts.Add(b); _verts.Add(c); _verts.Add(d);
            _norms.Add(n); _norms.Add(n); _norms.Add(n); _norms.Add(n);
            tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
            tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
        }

        private void AddTri(List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 n)
        {
            int start = _verts.Count;
            _verts.Add(a); _verts.Add(b); _verts.Add(c);
            _norms.Add(n); _norms.Add(n); _norms.Add(n);
            tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
        }

        public void AddBox(Vector3 center, Vector3 size, Color color, float yawRad = 0f, float pitchRad = 0f, float rollRad = 0f)
        {
            List<int> tris = GetBucket(color);
            Quaternion rot = Quaternion.Euler(pitchRad * Mathf.Rad2Deg, -yawRad * Mathf.Rad2Deg, rollRad * Mathf.Rad2Deg);
            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;

            Vector3 p0 = center + rot * new Vector3(-hx, -hy, -hz);
            Vector3 p1 = center + rot * new Vector3(hx, -hy, -hz);
            Vector3 p2 = center + rot * new Vector3(hx, hy, -hz);
            Vector3 p3 = center + rot * new Vector3(-hx, hy, -hz);
            Vector3 p4 = center + rot * new Vector3(-hx, -hy, hz);
            Vector3 p5 = center + rot * new Vector3(hx, -hy, hz);
            Vector3 p6 = center + rot * new Vector3(hx, hy, hz);
            Vector3 p7 = center + rot * new Vector3(-hx, hy, hz);

            AddQuad(tris, p0, p3, p2, p1, rot * Vector3.back);
            AddQuad(tris, p5, p6, p7, p4, rot * Vector3.forward);
            AddQuad(tris, p4, p7, p3, p0, rot * Vector3.left);
            AddQuad(tris, p1, p2, p6, p5, rot * Vector3.right);
            AddQuad(tris, p3, p7, p6, p2, rot * Vector3.up);
            AddQuad(tris, p4, p0, p1, p5, rot * Vector3.down);
        }

        public void AddPitchedRoof(Vector3 baseCenter, float w, float h, float d, Color color, float yawRad = 0f)
        {
            List<int> tris = GetBucket(color);
            Quaternion rot = Quaternion.Euler(0f, -yawRad * Mathf.Rad2Deg, 0f);
            float hx = w * 0.5f, hz = d * 0.5f;
            Vector3 fl = baseCenter + rot * new Vector3(-hx, 0f, hz);
            Vector3 fr = baseCenter + rot * new Vector3(hx, 0f, hz);
            Vector3 bl = baseCenter + rot * new Vector3(-hx, 0f, -hz);
            Vector3 br = baseCenter + rot * new Vector3(hx, 0f, -hz);
            Vector3 tf = baseCenter + rot * new Vector3(0f, h, hz);
            Vector3 tb = baseCenter + rot * new Vector3(0f, h, -hz);

            AddTri(tris, fl, tf, fr, rot * Vector3.forward);
            AddTri(tris, br, tb, bl, rot * Vector3.back);
            Vector3 nL = Vector3.Cross(bl - fl, tf - fl).normalized;
            Vector3 nR = Vector3.Cross(fr - br, tb - br).normalized;
            AddQuad(tris, fl, bl, tb, tf, nL);
            AddQuad(tris, br, fr, tf, tb, nR);
        }

        public void AddCylinder(Vector3 baseCenter, float rBot, float rTop, float height, int segs, Color color)
        {
            List<int> tris = GetBucket(color);
            float step = Mathf.PI * 2f / segs;
            Vector3 topC = new Vector3(baseCenter.x, baseCenter.y + height, baseCenter.z);
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * step;
                float a1 = (i + 1) * step;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);
                Vector3 b0 = new Vector3(baseCenter.x + c0 * rBot, baseCenter.y, baseCenter.z + s0 * rBot);
                Vector3 b1 = new Vector3(baseCenter.x + c1 * rBot, baseCenter.y, baseCenter.z + s1 * rBot);
                Vector3 t0 = new Vector3(baseCenter.x + c0 * rTop, baseCenter.y + height, baseCenter.z + s0 * rTop);
                Vector3 t1 = new Vector3(baseCenter.x + c1 * rTop, baseCenter.y + height, baseCenter.z + s1 * rTop);
                Vector3 n = new Vector3((c0 + c1) * 0.5f, 0.1f, (s0 + s1) * 0.5f).normalized;
                AddQuad(tris, b0, t0, t1, b1, n);
                if (rTop > 0.01f) AddTri(tris, topC, t1, t0, Vector3.up);
            }
        }

        public void AddCone(Vector3 baseCenter, float radius, float height, int segs, Color color)
        {
            AddCylinder(baseCenter, radius, 0.01f, height, segs, color);
        }

        public void AddHollowRing(Vector3 center, float innerR, float outerR, float thickness, int segs, Color color)
        {
            List<int> tris = GetBucket(color);
            float step = Mathf.PI * 2f / segs;
            float hy = thickness * 0.5f;
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * step;
                float a1 = (i + 1) * step;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);
                Vector3 ti0 = new Vector3(center.x + c0 * innerR, center.y + hy, center.z + s0 * innerR);
                Vector3 ti1 = new Vector3(center.x + c1 * innerR, center.y + hy, center.z + s1 * innerR);
                Vector3 to0 = new Vector3(center.x + c0 * outerR, center.y + hy, center.z + s0 * outerR);
                Vector3 to1 = new Vector3(center.x + c1 * outerR, center.y + hy, center.z + s1 * outerR);
                AddQuad(tris, ti0, to0, to1, ti1, Vector3.up);
                Vector3 bi0 = new Vector3(ti0.x, center.y - hy, ti0.z);
                Vector3 bi1 = new Vector3(ti1.x, center.y - hy, ti1.z);
                Vector3 bo0 = new Vector3(to0.x, center.y - hy, to0.z);
                Vector3 bo1 = new Vector3(to1.x, center.y - hy, to1.z);
                AddQuad(tris, bi1, bo1, bo0, bi0, Vector3.down);
            }
        }

        public GameObject BuildObject(string name, UrpMaterialLibrary mats, Transform parent, bool unlit = false, bool castShadows = true)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            if (_verts.Count == 0) return go;

            var mesh = new Mesh();
            mesh.name = name + "_Mesh";
            if (_verts.Count > 65500) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(_verts);
            mesh.SetNormals(_norms);
            mesh.subMeshCount = _bucketOrder.Count;

            var matArr = new Material[_bucketOrder.Count];
            for (int i = 0; i < _bucketOrder.Count; i++)
            {
                int key = _bucketOrder[i];
                mesh.SetTriangles(_subTris[key], i);
                Color c = _bucketColor[key];
                matArr[i] = unlit ? mats.GetUnlit(c) : mats.GetLit(c);
            }
            mesh.RecalculateBounds();

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = matArr;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }
    }
}
