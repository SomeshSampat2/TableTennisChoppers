using System.Collections.Generic;
using UnityEngine;

namespace TableTennisHigh
{
    public class ArenaInstance
    {
        public ArenaDef def;
        public GameObject root;
        public ArenaRuntime rt;
        public Material skyMat;
        public Color fogColor;
        public float fogDensity;
        public Color ambientSky, ambientEq, ambientGround;
        public float ambientIntensity = 1.0f;
        public float bloom = 0.2f, exposure = 0.15f, saturation = 8f, contrast = 10f, vignette = 0.12f;
        public Vector3 menuCamPos, menuCamTarget, introCamPos, introCamTarget;
        public float menuFov = 40f, introFov = 50f;
        // v2.2 colour grading
        public float wbTemp = 0f, wbTint = 0f, grain = 0.03f;
        public Color shadowGain = new Color(1f, 1f, 1f), midGain = new Color(1f, 1f, 1f), highGain = new Color(1f, 1f, 1f);
    }

    public class ArenaRuntime : MonoBehaviour
    {
        public struct Spin { public Transform t; public Vector3 axis; public float speed; }
        public class Bob
        {
            public Transform t;
            public Vector3 basePos, baseEuler;
            public float amp, speed, phase;
            public float rollAmp, rollSpeed, pitchAmp = 0f;
            public Vector3 drift;       // slow world drift per second
            public float yaw0;
        }
        public class Foam
        {
            public Transform t;
            public Material mat;
            public Vector3 basePos, baseScale;
            public float speed, phase, alpha;
        }
        public class Bird
        {
            public Transform root, body, wingL, wingR;
            public Vector3 center;
            public float radius, height, speed, phase, bank, flapSpeed, flapPhase;
        }
        public class Actor { public Transform t, wingL, wingR; public Vector3 origin; public float range, speed, phase, height = 0.32f, flapSpeed = 16f; }
        public List<Spin> spins = new List<Spin>();
        public List<Bob> bobs = new List<Bob>();
        public List<Foam> foams = new List<Foam>();
        public List<Bird> birds = new List<Bird>();
        public List<Actor> actors = new List<Actor>(); // butterflies / fluttering specks
        public ReflectionProbe probe;
        public ParticleSystem confetti;
        public ParticleSystem ambientParticles;
        public Material oceanMat;
        public float oceanBaseY;
        int probeDelay = -1;

        public void Activate()
        {
            gameObject.SetActive(true);
            if (probe != null) { probe.enabled = true; probeDelay = 6; }
            if (ambientParticles != null && !ambientParticles.isPlaying) ambientParticles.Play();
        }

        public void BurstConfetti(int count)
        {
            if (confetti == null) return;
            var em = confetti.emission;
            em.enabled = true;
            confetti.Emit(count);
            em.enabled = false;
        }

        void Update()
        {
            if (probeDelay > 0)
            {
                probeDelay--;
                if (probeDelay == 5 && probe != null)
                {
                    probe.RenderProbe();
                    probe.enabled = false;
                }
            }
            float t = Time.time;
            float dt = Time.deltaTime;
            for (int i = 0; i < spins.Count; i++)
            {
                var s = spins[i];
                if (s.t != null) s.t.Rotate(s.axis, s.speed * dt, Space.Self);
            }
            for (int i = 0; i < bobs.Count; i++)
            {
                var b = bobs[i];
                if (b.t == null) continue;
                float ph = t * b.speed + b.phase;
                Vector3 p = b.basePos + Vector3.up * (b.amp * Mathf.Sin(ph)) + b.drift * t;
                b.t.localPosition = p;
                if (b.rollAmp != 0f || b.pitchAmp != 0f)
                {
                    float rp = t * b.rollSpeed + b.phase * 0.7f;
                    b.t.localRotation = Quaternion.Euler(0f, b.yaw0, 0f)
                        * Quaternion.Euler(b.pitchAmp * Mathf.Sin(rp * 0.8f + 1.3f), 0f, b.rollAmp * Mathf.Sin(rp));
                }
            }
            float wave = oceanMat != null ? Mathf.Sin(t * 1.05f) * 0.04f : 0f;
            for (int i = 0; i < foams.Count; i++)
            {
                var f = foams[i];
                if (f.t == null) continue;
                float k = 1f + 0.055f * Mathf.Sin(t * f.speed + f.phase) + 0.02f * Mathf.Sin(t * f.speed * 2.3f + f.phase * 1.7f);
                f.t.localScale = new Vector3(f.baseScale.x * k, f.baseScale.y * k, f.baseScale.z);
                if (f.mat != null)
                {
                    float a = f.alpha * (0.72f + 0.28f * Mathf.Sin(t * f.speed * 0.8f + f.phase + 1.2f));
                    f.mat.SetColor("_Color", new Color(1f, 0.96f, 0.90f, a));
                }
            }
            for (int i = 0; i < birds.Count; i++)
            {
                var b = birds[i];
                if (b.root == null) continue;
                float a = t * b.speed + b.phase;
                float x = b.center.x + Mathf.Cos(a) * b.radius + Mathf.Sin(a * 0.37f + b.phase) * b.radius * 0.22f;
                float z = b.center.z + Mathf.Sin(a) * b.radius * 0.62f;
                float y = b.center.y + b.height * Mathf.Sin(a * 0.53f + b.phase * 1.7f) + 0.25f * Mathf.Sin(t * 0.9f + b.phase);
                b.root.position = new Vector3(x, y, z);
                // heading tangent to the orbit
                Vector3 vel = new Vector3(-Mathf.Sin(a) * b.radius + Mathf.Cos(a * 0.37f + b.phase) * b.radius * 0.08f, 0f, Mathf.Cos(a) * b.radius * 0.62f);
                b.root.rotation = Quaternion.LookRotation(vel.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, -b.bank * 0.25f * Mathf.Cos(a));
                float flap = Mathf.Sin(t * b.flapSpeed + b.flapPhase + Mathf.Sin(a * 2f) * 0.6f);
                float glide = Mathf.SmoothStep(0.1f, 0.75f, Mathf.Sin(t * 0.33f + b.phase * 2.3f) * 0.5f + 0.5f);
                float ang = Mathf.Lerp(12f, 46f, (flap * 0.5f + 0.5f)) * glide + 6f;
                if (b.wingL != null) b.wingL.localRotation = Quaternion.Euler(0f, 0f, ang);
                if (b.wingR != null) b.wingR.localRotation = Quaternion.Euler(0f, 0f, -ang);
            }
            for (int i = 0; i < actors.Count; i++)
            {
                var a = actors[i];
                if (a.t == null) continue;
                float u = (t * a.speed + a.phase) % 1f;
                float wob = Mathf.Sin(u * 15.1f + a.phase * 2f);
                Vector3 p = a.origin + new Vector3(
                    Mathf.Sin(u * 6.283f + a.phase * 3f) * a.range + wob * a.range * 0.28f,
                    Mathf.Sin(u * 12.57f + a.phase) * a.height + 0.10f * Mathf.Sin(u * 23f + a.phase),
                    Mathf.Sin(u * 9.42f + a.phase * 1.7f) * a.range * 0.75f + Mathf.Cos(u * 12.9f) * a.range * 0.2f);
                Vector3 prev = a.t.position;
                a.t.position = p;
                Vector3 d = p - prev;
                if (d.sqrMagnitude > 1e-8f)
                {
                    Vector3 flat = new Vector3(d.x, 0f, d.z);
                    if (flat.sqrMagnitude > 1e-8f) a.t.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, 14f * Mathf.Sin(t * 7f + a.phase));
                }
                float flap = Mathf.Abs(Mathf.Sin(t * a.flapSpeed + a.phase * 5f));
                float fold = Mathf.Lerp(0.22f, 1.0f, flap);
                if (a.wingL != null) a.wingL.localScale = new Vector3(fold, 1f, 1f);
                if (a.wingR != null) a.wingR.localScale = new Vector3(-fold, 1f, 1f);
            }
        }
    }

    public class TableInstance
    {
        public GameObject root;
        readonly List<Transform> nets = new List<Transform>();
        readonly List<Vector3> netPos = new List<Vector3>();
        readonly List<Quaternion> netRot = new List<Quaternion>();
        readonly List<Renderer> renderers = new List<Renderer>();
        readonly List<string[]> origNames = new List<string[]>();
        float ripple = 0f;
        float ripplePhase = 0f;

        static string CleanName(string n)
        {
            if (string.IsNullOrEmpty(n)) return "";
            n = n.Replace(" (Instance)", "").Trim();
            int dot = n.IndexOf('.');
            if (dot > 0) n = n.Substring(0, dot);
            return n;
        }

        public void Setup(GameObject tableGo)
        {
            root = tableGo;
            nets.Clear(); netPos.Clear(); netRot.Clear(); renderers.Clear(); origNames.Clear();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "NetMesh")
                {
                    nets.Add(t);
                    netPos.Add(t.localPosition);
                    netRot.Add(t.localRotation);
                }
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                renderers.Add(r);
                var mats = r.sharedMaterials;
                var names = new string[mats.Length];
                for (int i = 0; i < mats.Length; i++) names[i] = mats[i] != null ? CleanName(mats[i].name) : "";
                origNames.Add(names);
            }
            Debug.Log("[Table] nets=" + nets.Count + " renderers=" + renderers.Count + " children=" + root.transform.childCount);
        }

        public void ApplyArena(string arenaId)
        {
            var map = MatLib.TableMatMap(arenaId);
            for (int ri = 0; ri < renderers.Count; ri++)
            {
                var r = renderers[ri];
                if (r == null) continue;
                var cur = r.sharedMaterials;
                var names = origNames[ri];
                for (int j = 0; j < cur.Length && j < names.Length; j++)
                {
                    string key = names[j];
                    if (map.TryGetValue(key, out var m)) cur[j] = m;
                    else Debug.LogWarning("[Table] no material for slot '" + key + "' on " + r.name);
                }
                r.sharedMaterials = cur;
                r.receiveShadows = true;
                bool isNet = r.name == "NetMesh";
                r.shadowCastingMode = isNet ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

        public void Ripple(float strength = 1f) { ripple = Mathf.Max(ripple, strength); ripplePhase = 0f; }

        public void Tick(float dt)
        {
            if (ripple > 0.0005f)
            {
                ripple = Mathf.MoveTowards(ripple, 0f, dt * 2.1f);
                ripplePhase += dt * 34f;
                float env = ripple * Mathf.Exp(-1.6f * (1f - ripple)) * Mathf.Sin(ripplePhase);
                float w = env * 0.085f;
                for (int i = 0; i < nets.Count; i++)
                {
                    var t = nets[i];
                    t.localPosition = netPos[i] + new Vector3(0f, 0f, w * 0.055f);
                    t.localRotation = netRot[i] * Quaternion.Euler(w * 15f, 0f, w * 4.5f);
                }
            }
            else if (ripple != 0f)
            {
                ripple = 0f;
                for (int i = 0; i < nets.Count; i++)
                {
                    nets[i].localPosition = netPos[i];
                    nets[i].localRotation = netRot[i];
                }
            }
        }
    }
}
