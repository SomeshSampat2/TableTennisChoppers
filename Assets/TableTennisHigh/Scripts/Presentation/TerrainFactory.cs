using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TableTennisHigh
{
    /// <summary>Deterministic procedural terrain meshes (heightfield grids with vertex tint + detail-region weights)
    /// and small noise helpers used to sculpt the natural arenas at runtime.</summary>
    public static class TerrainFactory
    {
        public class Spec
        {
            public float xMin = -100f, xMax = 100f, zMin = -100f, zMax = 100f;
            public int nx = 120, nz = 120;
            public Func<float, float, float> height;
            public Func<float, float, float, Color> tint;      // authored in sRGB, stored linear
            public Func<float, float, float, float> rockWeight; // 0 soft detail .. 1 hard rock detail
            public Func<float, float, float, float> shade;      // extra baked lighting 0.6..1.15
        }

        // ------------------------------------------------------------------
        // noise helpers
        // ------------------------------------------------------------------
        public static float Hash(float x, float y)
        {
            float h = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }

        public static float Hash2(int x, int y)
        {
            unchecked
            {
                uint n = (uint)(x * 374761393 + y * 668265263);
                n = (n ^ (n >> 13)) * 1274126177u;
                n ^= n >> 16;
                return (n & 0x00FFFFFF) / 16777215f;
            }
        }

        public static float ValueNoise(float x, float y)
        {
            float xi = Mathf.Floor(x), yi = Mathf.Floor(y);
            float xf = x - xi, yf = y - yi;
            float u = xf * xf * (3f - 2f * xf), v = yf * yf * (3f - 2f * yf);
            int ix = (int)xi, iy = (int)yi;
            float a = Hash2(ix, iy), b = Hash2(ix + 1, iy), c = Hash2(ix, iy + 1), d = Hash2(ix + 1, iy + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        public static float Fbm(float x, float y, int oct = 4, float lac = 2.03f, float gain = 0.5f)
        {
            float amp = 0.45f, sum = 0f, norm = 0f;
            for (int i = 0; i < oct; i++)
            {
                sum += ValueNoise(x, y) * amp; norm += amp;
                x = x * lac + 17.3f; y = y * lac + 9.1f; amp *= gain;
            }
            return sum / norm;
        }

        public static float Ridged(float x, float y, int oct = 4, float lac = 2.07f, float gain = 0.5f)
        {
            float amp = 0.5f, sum = 0f, norm = 0f;
            for (int i = 0; i < oct; i++)
            {
                float n = 1f - Mathf.Abs(ValueNoise(x, y) * 2f - 1f);
                sum += n * n * amp; norm += amp;
                x = x * lac + 11.7f; y = y * lac + 5.3f; amp *= gain;
            }
            return sum / norm;
        }

        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h.StartsWith("#") ? h : "#" + h, out var c);
            return c;
        }

        public static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, Mathf.Clamp01(t));

        // ------------------------------------------------------------------
        // mesh builder
        // ------------------------------------------------------------------
        public static GameObject Build(string name, Transform parent, Spec spec, Material mat, bool castShadows = false, bool receive = true)
        {
            int nx = spec.nx, nz = spec.nz;
            int vc = (nx + 1) * (nz + 1);
            var verts = new Vector3[vc];
            var norms = new Vector3[vc];
            var uvs = new Vector2[vc];
            var uv2s = new Vector2[vc];
            var cols = new Color[vc];
            var heights = new float[vc];

            float dx = (spec.xMax - spec.xMin) / nx, dz = (spec.zMax - spec.zMin) / nz;
            for (int iz = 0; iz <= nz; iz++)
            {
                float z = spec.zMin + iz * dz;
                for (int ix = 0; ix <= nx; ix++)
                {
                    float x = spec.xMin + ix * dx;
                    int i = iz * (nx + 1) + ix;
                    float h = spec.height(x, z);
                    heights[i] = h;
                    verts[i] = new Vector3(x, h, z);
                    uvs[i] = new Vector2(x, z);
                    Color c = spec.tint(x, z, h);
                    if (spec.shade != null) { float s = spec.shade(x, z, h); c.r *= s; c.g *= s; c.b *= s; }
                    cols[i] = new Color(c.r, c.g, c.b, 1f).linear;
                    float rw = spec.rockWeight != null ? Mathf.Clamp01(spec.rockWeight(x, z, h)) : 0f;
                    uv2s[i] = new Vector2(rw, 0f);
                }
            }
            // normals from height field (smooth, accurate)
            for (int iz = 0; iz <= nz; iz++)
            {
                for (int ix = 0; ix <= nx; ix++)
                {
                    int i = iz * (nx + 1) + ix;
                    float hl = heights[iz * (nx + 1) + Mathf.Max(0, ix - 1)];
                    float hr = heights[iz * (nx + 1) + Mathf.Min(nx, ix + 1)];
                    float hd = heights[Mathf.Max(0, iz - 1) * (nx + 1) + ix];
                    float hu = heights[Mathf.Min(nz, iz + 1) * (nx + 1) + ix];
                    Vector3 n = new Vector3((hl - hr) / (2f * dx), 1f, (hd - hu) / (2f * dz));
                    norms[i] = n.normalized;
                }
            }
            var tris = new int[nx * nz * 6];
            int ti = 0;
            for (int iz = 0; iz < nz; iz++)
            {
                for (int ix = 0; ix < nx; ix++)
                {
                    int a = iz * (nx + 1) + ix, b = a + 1, c = a + (nx + 1), d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            }
            var mesh = new Mesh { name = name };
            if (vc > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = verts; mesh.normals = norms; mesh.uv = uvs; mesh.uv2 = uv2s; mesh.colors = cols; mesh.triangles = tris;
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = receive;
            return go;
        }
    }
}
