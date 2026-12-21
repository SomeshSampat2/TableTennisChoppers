using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TableTennisHigh
{
    public static class MeshFactory
    {
        static Mesh cube, cylinder, sphere, quad;
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        public static void ClearCache()
        {
            cache.Clear();
            cube = cylinder = sphere = quad = null;
        }

        public static GameObject Node(string name, Transform parent, Vector3 localPos = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform c in go.transform) SetLayerRecursive(c.gameObject, layer);
        }

        public static GameObject FromMesh(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Quaternion? rot = null, Vector3? scale = null,
            bool shadows = true, bool receive = true, int layer = 0)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale ?? Vector3.one;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = receive;
            if (layer != 0) go.layer = layer;
            return go;
        }

        public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, Quaternion? rot = null, bool shadows = true, bool receive = true, int layer = 0)
        {
            if (cube == null) cube = BuildCube();
            return FromMesh(name, parent, cube, mat, pos, rot, size, shadows, receive, layer);
        }

        public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, Vector3 euler, bool shadows = true, bool receive = true, int layer = 0)
        {
            return Box(name, parent, pos, size, mat, Quaternion.Euler(euler), shadows, receive, layer);
        }

        public static GameObject Cylinder(string name, Transform parent, Vector3 pos, float diameter, float height, Material mat, Quaternion? rot = null, bool shadows = true, int layer = 0)
        {
            if (cylinder == null) cylinder = BuildCylinder(28);
            return FromMesh(name, parent, cylinder, mat, pos, rot, new Vector3(diameter, height, diameter), shadows, true, layer);
        }

        public static GameObject Sphere(string name, Transform parent, Vector3 pos, float diameter, Material mat, bool shadows = false, int layer = 0)
        {
            if (sphere == null) sphere = BuildSphere(18, 12);
            return FromMesh(name, parent, sphere, mat, pos, null, Vector3.one * diameter, shadows, true, layer);
        }

        /// <summary>Unit quad in XY plane, default normal facing -Z. Scale (w,h,1) or use rotation.</summary>
        public static GameObject Quad(string name, Transform parent, Vector3 pos, float width, float height, Material mat, Quaternion? rot = null, bool shadows = false, int layer = 0)
        {
            if (quad == null) quad = BuildQuad();
            return FromMesh(name, parent, quad, mat, pos, rot, new Vector3(width, height, 1f), shadows, false, layer);
        }

        public static GameObject Sign(string name, Transform parent, Vector3 pos, float width, float height, Material mat, Vector3 euler = default, int layer = 0)
        {
            return Quad(name, parent, pos, width, height, mat, Quaternion.Euler(euler), false, layer);
        }

        // ------------------------------------------------------------------
        // basic meshes
        // ------------------------------------------------------------------
        static Mesh BuildCube()
        {
            var m = new Mesh { name = "TTHCube" };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            void Face(Vector3 origin, Vector3 right, Vector3 up, Vector3 normal)
            {
                int i = v.Count;
                v.Add(origin); v.Add(origin + up); v.Add(origin + up + right); v.Add(origin + right);
                for (int k = 0; k < 4; k++) n.Add(normal);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
                // ensure clockwise winding when viewed from outside (normal = cross(v1-v0, v2-v0) in Unity convention)
                Vector3 nn = Vector3.Cross(v[i + 1] - v[i], v[i + 2] - v[i]);
                if (Vector3.Dot(nn, normal) > 0) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
                else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
            }
            // Unity front faces use clockwise winding -> normal = cross(v1-v0, v2-v0) actually points opposite? We test via Dot and swap to make cross match normal.
            Face(new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(1, 0, 0), new Vector3(0, -1, 0), Vector3.forward);
            Face(new Vector3(0.5f, 0.5f, -0.5f), new Vector3(-1, 0, 0), new Vector3(0, -1, 0), Vector3.back);
            Face(new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(1, 0, 0), new Vector3(0, 0, 1), Vector3.up);
            Face(new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(1, 0, 0), new Vector3(0, 0, -1), Vector3.down);
            Face(new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(0, 0, -1), new Vector3(0, 1, 0), Vector3.left);
            Face(new Vector3(0.5f, -0.5f, -0.5f), new Vector3(0, 0, 1), new Vector3(0, 1, 0), Vector3.right);
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        static Mesh BuildCylinder(int seg)
        {
            var m = new Mesh { name = "TTHCylinder" };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            float r = 0.5f, h = 0.5f;
            for (int i = 0; i <= seg; i++)
            {
                float a = 2 * Mathf.PI * i / seg;
                float cx = Mathf.Cos(a), sz = Mathf.Sin(a);
                v.Add(new Vector3(cx * r, -h, sz * r)); n.Add(new Vector3(cx, 0, sz)); uv.Add(new Vector2((float)i / seg, 0));
                v.Add(new Vector3(cx * r, h, sz * r)); n.Add(new Vector3(cx, 0, sz)); uv.Add(new Vector2((float)i / seg, 1));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                t.Add(a); t.Add(b); t.Add(d); t.Add(a); t.Add(d); t.Add(c);
            }
            // caps
            for (int cap = 0; cap < 2; cap++)
            {
                float y = cap == 0 ? -h : h; Vector3 nn = cap == 0 ? Vector3.down : Vector3.up;
                int center = v.Count;
                v.Add(new Vector3(0, y, 0)); n.Add(nn); uv.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i <= seg; i++)
                {
                    float a = 2 * Mathf.PI * i / seg;
                    v.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r)); n.Add(nn);
                    uv.Add(new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f));
                }
                for (int i = 0; i < seg; i++)
                {
                    if (cap == 1) { t.Add(center); t.Add(center + 1 + i); t.Add(center + 2 + i); }
                    else { t.Add(center); t.Add(center + 2 + i); t.Add(center + 1 + i); }
                }
            }
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        static Mesh BuildSphere(int lon, int lat)
        {
            var m = new Mesh { name = "TTHSphere" };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int y = 0; y <= lat; y++)
            {
                float phi = Mathf.PI * y / lat;
                for (int x = 0; x <= lon; x++)
                {
                    float th = 2 * Mathf.PI * x / lon;
                    Vector3 p = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th)) * 0.5f;
                    v.Add(p); n.Add(p.normalized); uv.Add(new Vector2((float)x / lon, 1f - (float)y / lat));
                }
            }
            for (int y = 0; y < lat; y++)
            {
                for (int x = 0; x < lon; x++)
                {
                    int a = y * (lon + 1) + x, b = a + lon + 1;
                    t.Add(a); t.Add(a + 1); t.Add(b); t.Add(a + 1); t.Add(b + 1); t.Add(b);
                }
            }
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        static Mesh BuildQuad()
        {
            var m = new Mesh { name = "TTHQuad" };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(0.5f, -0.5f, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            // (0,1,2): Cross(TL-BL, TR-BL) = Y x (X+Y) = -Z, so the geometric front face matches the -Z normal
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            return m;
        }

        public static Mesh SphereMesh
        {
            get { if (sphere == null) sphere = BuildSphere(20, 14); return sphere; }
        }

        public static Mesh CubeMesh
        {
            get { if (cube == null) cube = BuildCube(); return cube; }
        }

        public static Mesh Torus(float R, float r, int segMajor = 48, int segMinor = 10)
        {
            string key = $"torus:{R:F2}:{r:F2}:{segMajor}:{segMinor}";
            if (cache.TryGetValue(key, out var m)) return m;
            m = new Mesh { name = "Torus" };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= segMajor; i++)
            {
                float a = 2 * Mathf.PI * i / segMajor;
                Vector3 center = new Vector3(Mathf.Cos(a) * R, Mathf.Sin(a) * R, 0);
                Vector3 outDir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                for (int j = 0; j <= segMinor; j++)
                {
                    float b = 2 * Mathf.PI * j / segMinor;
                    Vector3 normal = outDir * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    v.Add(center + normal * r); n.Add(normal);
                    uv.Add(new Vector2((float)i / segMajor, (float)j / segMinor));
                }
            }
            int stride = segMinor + 1;
            for (int i = 0; i < segMajor; i++)
            {
                for (int j = 0; j < segMinor; j++)
                {
                    int a = i * stride + j, b = (i + 1) * stride + j, c = (i + 1) * stride + j + 1, d = i * stride + j + 1;
                    t.Add(a); t.Add(c); t.Add(b); t.Add(a); t.Add(d); t.Add(c);
                }
            }
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            cache[key] = m;
            return m;
        }

        public static GameObject TorusObj(string name, Transform parent, Vector3 pos, float R, float r, Material mat, Quaternion? rot = null, int segMajor = 56, int segMinor = 10, bool shadows = false)
        {
            return FromMesh(name, parent, Torus(R, r, segMajor, segMinor), mat, pos, rot, null, shadows, false);
        }

        /// <summary>Volumetric beam cone from local source to local target.</summary>
        public static GameObject Beam(string name, Transform parent, Vector3 source, Vector3 target, float rTop, float rBottom, Material mat, int seg = 28)
        {
            Vector3 d = target - source;
            float len = d.magnitude;
            if (len < 0.01f) return null;
            string key = $"beam:{rTop:F2}:{rBottom:F2}:{seg}";
            if (!cache.TryGetValue(key, out var mesh))
            {
                mesh = new Mesh { name = "Beam" };
                var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
                for (int i = 0; i <= seg; i++)
                {
                    float a = 2 * Mathf.PI * i / seg;
                    float cx = Mathf.Cos(a), sz = Mathf.Sin(a);
                    v.Add(new Vector3(cx * rTop, sz * rTop, 0)); n.Add(new Vector3(cx, sz, 0)); uv.Add(new Vector2((float)i / seg, 0));
                    v.Add(new Vector3(cx * rBottom, sz * rBottom, 1)); n.Add(new Vector3(cx, sz, 0)); uv.Add(new Vector2((float)i / seg, 1));
                }
                for (int i = 0; i < seg; i++)
                {
                    int a = i * 2, b = a + 1, c = a + 2, e = a + 3;
                    t.Add(a); t.Add(b); t.Add(e); t.Add(a); t.Add(e); t.Add(c);
                }
                mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
                mesh.RecalculateBounds();
                cache[key] = mesh;
            }
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = source;
            go.transform.localRotation = Quaternion.LookRotation(d.normalized, Vector3.up);
            go.transform.localScale = new Vector3(1, 1, len);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        public static Mesh OceanMesh(float width, float depth, int nx = 96, int nz = 56)
        {
            var m = new Mesh { name = "Ocean" };
            m.indexFormat = IndexFormat.UInt32;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int z = 0; z <= nz; z++)
            {
                for (int x = 0; x <= nx; x++)
                {
                    float fx = (float)x / nx, fz = (float)z / nz;
                    v.Add(new Vector3((fx - 0.5f) * width, 0, (fz - 0.5f) * depth));
                    uv.Add(new Vector2(fx, fz)); n.Add(Vector3.up);
                }
            }
            int stride = nx + 1;
            for (int z = 0; z < nz; z++)
            {
                for (int x = 0; x < nx; x++)
                {
                    int a = z * stride + x, b = a + 1, c = a + stride, d = c + 1;
                    // winding for +Y facing normal
                    t.Add(a); t.Add(c); t.Add(b); t.Add(b); t.Add(c); t.Add(d);
                }
            }
            m.SetVertices(v); m.SetUVs(0, uv); m.SetNormals(n); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            Vector3 nn = Vector3.Cross(v[cIndex(t, 0, 1)] - v[cIndex(t, 0, 0)], v[cIndex(t, 0, 2)] - v[cIndex(t, 0, 0)]);
            if (nn.y < 0)
            {
                var arr = m.triangles;
                for (int i = 0; i < arr.Length; i += 3) { int tmp = arr[i + 1]; arr[i + 1] = arr[i + 2]; arr[i + 2] = tmp; }
                m.triangles = arr;
            }
            return m;
        }

        static int cIndex(List<int> t, int tri, int corner) => t[tri * 3 + corner];

        /// <summary>Creates a mesh from arbitrary vertices (for custom shapes).</summary>
        public static GameObject RawMesh(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Quaternion? rot = null, Vector3? scale = null, bool shadows = true, bool receive = true)
        {
            return FromMesh(name, parent, mesh, mat, pos, rot, scale, shadows, receive);
        }
    }

    /// <summary>Accumulates vertex-colored low-poly spectators into a single mesh for TTH/Crowd.</summary>
    public class CrowdBuilder
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> norms = new List<Vector3>();
        readonly List<Color> cols = new List<Color>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> tris = new List<int>();

        void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
        {
            Vector3 nn = Vector3.Cross(b - a, c - a).normalized;
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            for (int k = 0; k < 4; k++) { norms.Add(nn); cols.Add(col); uvs.Add(Vector2.zero); }
            // check winding against provided normal order: choose order so cross(b-a, c-a) equals outward; caller passes CCW as seen from outside in Unity's left-hand convention handled by test
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2); tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }

        void AddBox(Vector3 center, Quaternion rot, Vector3 size, Color topCol, Color sideCol)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => center + rot * new Vector3(x * h.x, y * h.y, z * h.z);
            // +Z, -Z, +X, -X, +Y (each ordered so cross(b-a, c-a) points outward)
            AddQuad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), sideCol);
            AddQuad(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), sideCol * 0.8f);
            AddQuad(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), sideCol * 0.92f);
            AddQuad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), sideCol * 0.8f);
            AddQuad(P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1), topCol);
        }

        void AddHead(Vector3 center, float radius, Color col)
        {
            // low-poly octahedron head (8 tris), good enough at stadium distance
            Vector3 top = center + Vector3.up * radius, bottom = center - Vector3.up * radius;
            Vector3[] eq = { center + Vector3.right * radius, center + Vector3.forward * radius, center + Vector3.left * radius, center + Vector3.back * radius };
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = eq[i], b = eq[(i + 1) % 4];
                int k = verts.Count;
                verts.Add(top); verts.Add(a); verts.Add(b);
                Vector3 nn = Vector3.Cross(a - top, b - top).normalized;
                for (int q = 0; q < 3; q++) { norms.Add(nn); cols.Add(col); uvs.Add(Vector2.zero); }
                // ensure outward: top triangles should have normal roughly +Y & outward; check against centroid
                if (Vector3.Dot(nn, (top + a + b) / 3 - center) < 0)
                {
                    (verts[k + 1], verts[k + 2]) = (verts[k + 2], verts[k + 1]);
                    norms[k] = norms[k + 1] = norms[k + 2] = -nn;
                }
                tris.Add(k); tris.Add(k + 1); tris.Add(k + 2);
                k = verts.Count;
                verts.Add(bottom); verts.Add(b); verts.Add(a);
                nn = Vector3.Cross(b - bottom, a - bottom).normalized;
                for (int q = 0; q < 3; q++) { norms.Add(nn); cols.Add(col * 0.85f); uvs.Add(Vector2.zero); }
                if (Vector3.Dot(nn, (bottom + a + b) / 3 - center) < 0)
                {
                    (verts[k + 1], verts[k + 2]) = (verts[k + 2], verts[k + 1]);
                    norms[k] = norms[k + 1] = norms[k + 2] = -nn;
                }
                tris.Add(k); tris.Add(k + 1); tris.Add(k + 2);
            }
        }

        public void AddPerson(Vector3 groundPos, float yaw, Color shirt, Color pants, Color skin, float scale = 1f, bool raisedArm = false, bool flipWinding = false)
        {
            Quaternion rot = Quaternion.Euler(0, yaw, 0);
            // seat base + torso
            AddBox(groundPos + Vector3.up * (0.18f * scale), rot, new Vector3(0.46f, 0.34f, 0.32f) * scale, pants * 0.85f, pants * 0.7f);
            AddBox(groundPos + Vector3.up * (0.58f * scale), rot, new Vector3(0.44f, 0.50f, 0.28f) * scale, shirt, shirt * 0.82f);
            AddHead(groundPos + Vector3.up * (0.98f * scale), 0.16f * scale, skin);
            if (raisedArm)
            {
                // one arm raised holding a glow stick (bright shirt-tinted color)
                AddBox(groundPos + rot * new Vector3(0.24f, 0.78f, 0.05f) * scale, rot * Quaternion.Euler(0, 0, -18), new Vector3(0.11f, 0.52f, 0.11f) * scale, shirt, shirt * 0.8f);
                AddBox(groundPos + rot * new Vector3(0.33f, 1.10f, 0.06f) * scale, rot * Quaternion.Euler(0, 0, -18), new Vector3(0.06f, 0.28f, 0.06f) * scale, new Color(1f, 0.85f, 0.3f), new Color(1f, 0.8f, 0.25f));
            }
            else
            {
                // resting arms
                AddBox(groundPos + rot * new Vector3(0.27f, 0.52f, 0.08f) * scale, rot * Quaternion.Euler(12, 0, 0), new Vector3(0.10f, 0.42f, 0.12f) * scale, skin, shirt * 0.8f);
                AddBox(groundPos + rot * new Vector3(-0.27f, 0.52f, 0.08f) * scale, rot * Quaternion.Euler(12, 0, 0), new Vector3(0.10f, 0.42f, 0.12f) * scale, skin, shirt * 0.8f);
            }
        }

        public Mesh Build(bool flipAll = false)
        {
            var m = new Mesh { name = "Crowd" };
            m.indexFormat = IndexFormat.UInt32;
            if (flipAll)
            {
                for (int i = 0; i < tris.Count; i += 3) { int tmp = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = tmp; }
                for (int i = 0; i < norms.Count; i++) norms[i] = -norms[i];
            }
            m.SetVertices(verts); m.SetNormals(norms); m.SetColors(cols); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
