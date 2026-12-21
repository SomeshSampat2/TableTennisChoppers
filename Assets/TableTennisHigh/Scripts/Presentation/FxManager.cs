using System.Collections.Generic;
using UnityEngine;

namespace TableTennisHigh
{
    /// <summary>Natural, tasteful impact FX: chalk dust, soft motion sparks, gentle table rings and a warm smash flash.</summary>
    public class FxManager : MonoBehaviour
    {
        ParticleSystem burst;      // additive soft sparks
        ParticleSystem chalk;      // alpha-blended chalk/dust
        ParticleSystem dust;       // low table dust
        Camera mainCam;
        readonly List<RingFx> rings = new List<RingFx>();
        readonly List<FlashFx> flashes = new List<FlashFx>();

        class RingFx
        {
            public Transform t;
            public MeshRenderer mr;
            public float t01, dur, startS, endS, alpha;
            public bool active, billboard, flat;
            public Color color;
        }
        class FlashFx
        {
            public Light light;
            public float t, dur, intensity;
            public bool active;
        }

        static Mesh quadMesh;
        static Mesh QuadMesh
        {
            get
            {
                if (quadMesh != null) return quadMesh;
                quadMesh = new Mesh { name = "FxQuad" };
                quadMesh.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(0.5f, -0.5f, 0) };
                quadMesh.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
                quadMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                quadMesh.RecalculateNormals();
                return quadMesh;
            }
        }

        public void Init()
        {
            mainCam = Camera.main;
            burst = MakeBurst("BurstFx", true, 500, "fx_glow", 1.6f);
            chalk = MakeBurst("ChalkFx", false, 400, "fx_glow", 1.0f);
            dust = MakeBurst("DustFx", false, 500, "fx_glow", 1.0f);
            for (int i = 0; i < 12; i++)
            {
                var go = new GameObject("RingFx" + i);
                go.transform.SetParent(transform, false);
                var mr = go.AddComponent<MeshRenderer>();
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = QuadMesh;
                var mat = new Material(MatLib.Sh("GlowParticle"));
                mat.SetTexture("_MainTex", MatLib.Tex("fx_ring"));
                mat.SetFloat("_Intensity", 1.0f);
                mat.SetFloat("_Additive", 0f);
                mat.SetColor("_Color", Color.white);
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                go.SetActive(false);
                rings.Add(new RingFx { t = go.transform, mr = mr });
            }
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject("FlashLight" + i);
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point; l.range = 4.5f; l.intensity = 0f; l.shadows = LightShadows.None;
                go.SetActive(false);
                flashes.Add(new FlashFx { light = l });
            }
        }

        ParticleSystem MakeBurst(string name, bool additive, int max, string tex, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false; main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.startLifetime = 0.4f; main.startSpeed = 0f; main.startSize = 0.06f;
            main.gravityModifier = 0.35f;
            var em = ps.emission; em.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.3f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 1f), new Keyframe(1f, 0.25f)));
            var r = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(MatLib.Sh("GlowParticle"));
            mat.SetTexture("_MainTex", MatLib.Tex(tex));
            mat.SetFloat("_Intensity", intensity);
            mat.SetFloat("_Additive", additive ? 1f : 0f);
            mat.SetColor("_Color", Color.white);
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        public void HitBurst(Vector3 pos, Color color, float size = 1f, int count = 16, float speed = 2.6f)
        {
            if (burst == null) return;
            float sp = speed * 0.62f;
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                dir.z *= 0.55f; dir.y = Mathf.Abs(dir.y) * 0.55f + Random.Range(-0.15f, 0.35f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + Random.insideUnitSphere * 0.025f,
                    velocity = dir.normalized * Random.Range(sp * 0.35f, sp) + Vector3.forward * 0.35f,
                    startColor = new Color(color.r, color.g, color.b, 0.85f),
                    startSize = Random.Range(0.025f, 0.060f) * size,
                    startLifetime = Random.Range(0.18f, 0.36f)
                };
                burst.Emit(ep, 1);
            }
            // soft chalk puff at contact
            if (chalk != null)
            {
                for (int i = 0; i < Mathf.Max(4, count / 3); i++)
                {
                    Vector2 r = Random.insideUnitCircle;
                    var ep = new ParticleSystem.EmitParams
                    {
                        position = pos + new Vector3(r.x, r.y, r.x) * 0.02f,
                        velocity = new Vector3(r.x, Mathf.Abs(r.y) * 0.5f + 0.2f, r.x * 0.5f) * 0.45f,
                        startColor = new Color(0.96f, 0.95f, 0.90f, 0.34f),
                        startSize = Random.Range(0.05f, 0.10f) * size,
                        startLifetime = Random.Range(0.25f, 0.48f)
                    };
                    chalk.Emit(ep, 1);
                }
            }
        }

        /// <summary>Directional brushing burst used to sell topspin (sparks up/forward) and chop (sparks down/through).</summary>
        public void DirectionalBurst(Vector3 pos, Color color, Vector3 dir, int count, float speed, float size = 1f)
        {
            if (burst == null) return;
            if (dir.sqrMagnitude < 1e-5f) dir = Vector3.forward;
            dir.Normalize();
            Vector3 sideAxis = Vector3.Cross(dir, Vector3.up);
            if (sideAxis.sqrMagnitude < 1e-4f) sideAxis = Vector3.right;
            sideAxis.Normalize();
            Vector3 upAxis = Vector3.Cross(sideAxis, dir).normalized;
            for (int i = 0; i < count; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                float spread = Random.Range(0.15f, 0.7f);
                Vector3 cone = (dir + (sideAxis * Mathf.Cos(a) + upAxis * Mathf.Sin(a)) * spread).normalized;
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + Random.insideUnitSphere * 0.022f,
                    velocity = cone * Random.Range(speed * 0.40f, speed) + dir * 0.25f,
                    startColor = new Color(color.r, color.g, color.b, 0.92f),
                    startSize = Random.Range(0.022f, 0.052f) * size,
                    startLifetime = Random.Range(0.18f, 0.34f)
                };
                burst.Emit(ep, 1);
            }
        }

        public void SmashBurst(Vector3 pos, Color color)
        {
            HitBurst(pos, new Color(1f, 0.86f, 0.55f), 1.35f, 24, 3.4f);
            HitBurst(pos, Color.white, 1.0f, 12, 1.8f);
        }

        public void Dust(Vector3 pos, Color color, float size = 0.6f)
        {
            if (dust == null) return;
            for (int i = 0; i < 7; i++)
            {
                Vector2 r = Random.insideUnitCircle;
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + new Vector3(r.x * 0.05f, 0.015f, r.y * 0.05f),
                    velocity = new Vector3(r.x * 0.55f * size, Random.Range(0.15f, 0.45f) * size, r.y * 0.55f * size),
                    startColor = new Color(color.r, color.g, color.b, 0.34f),
                    startSize = Random.Range(0.035f, 0.085f) * size,
                    startLifetime = Random.Range(0.28f, 0.55f)
                };
                dust.Emit(ep, 1);
            }
        }

        public void ShockRing(Vector3 pos, Color color, float startSize, float endSize, float dur, bool billboard = true, bool flat = false, Quaternion? rot = null)
        {
            RingFx r = null;
            for (int i = 0; i < rings.Count; i++) if (!rings[i].active) { r = rings[i]; break; }
            if (r == null) r = rings[0];
            r.active = true; r.t01 = 0f; r.dur = dur; r.startS = startSize; r.endS = endSize; r.billboard = billboard; r.flat = flat; r.color = color;
            r.alpha = color.a;
            r.t.gameObject.SetActive(true);
            r.t.position = pos;
            r.t.rotation = rot ?? Quaternion.identity;
            r.t.localScale = Vector3.one * startSize; // never render one frame at the default 1 m quad size
            r.mr.sharedMaterial.SetColor("_Color", color);
        }

        public void FlashLight(Vector3 pos, Color color, float intensity, float dur = 0.22f)
        {
            FlashFx f = null;
            for (int i = 0; i < flashes.Count; i++) if (!flashes[i].active) { f = flashes[i]; break; }
            if (f == null) f = flashes[0];
            f.active = true; f.t = 0; f.dur = dur; f.intensity = intensity * 0.45f;
            f.light.transform.position = pos + Vector3.up * 0.25f;
            f.light.color = color; f.light.intensity = f.intensity;
            f.light.gameObject.SetActive(true);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (mainCam == null) mainCam = Camera.main;
            for (int i = 0; i < rings.Count; i++)
            {
                var r = rings[i];
                if (!r.active) continue;
                r.t01 += dt / Mathf.Max(0.01f, r.dur);
                float u = Mathf.Clamp01(r.t01);
                float e = 1f - Mathf.Pow(1f - u, 2.4f);
                float s = Mathf.Lerp(r.startS, r.endS, e);
                r.t.localScale = new Vector3(s, s, s);
                if (r.billboard && mainCam != null) r.t.rotation = mainCam.transform.rotation;
                else if (r.flat) r.t.rotation = Quaternion.Euler(90f, 0f, 0f);
                var c = r.color; c.a = r.alpha * (1f - u) * (1f - u * 0.3f);
                r.mr.sharedMaterial.SetColor("_Color", c);
                if (u >= 1f) { r.active = false; r.t.gameObject.SetActive(false); }
            }
            for (int i = 0; i < flashes.Count; i++)
            {
                var f = flashes[i];
                if (!f.active) continue;
                f.t += dt;
                float u = Mathf.Clamp01(f.t / f.dur);
                f.light.intensity = f.intensity * (1f - u) * (1f - u);
                if (u >= 1f) { f.active = false; f.light.gameObject.SetActive(false); }
            }
        }
    }
}
