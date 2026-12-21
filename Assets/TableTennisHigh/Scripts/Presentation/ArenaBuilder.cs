using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static TableTennisHigh.TerrainFactory;

namespace TableTennisHigh
{
    /// <summary>Builds the three natural arenas (Meadow Club, Coastal Links, Alpine Pines) at runtime:
    /// sculpted heightfield terrain, CC0 Poly Haven HDRI skies, new ocean/lake water, Blender props and living turf courts.</summary>
    public static class ArenaBuilder
    {
        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);
        static Color H(string hex) => Hex(hex);

        static Transform Node(Transform parent, string name, Vector3 pos = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            return go.transform;
        }

        static GameObject Box(Transform p, string name, Vector3 pos, Vector3 size, Material m, Vector3? euler = null, bool shadows = true, bool receive = true)
        {
            return MeshFactory.Box(name, p, pos, size, m, euler.HasValue ? Quaternion.Euler(euler.Value) : (Quaternion?)null, shadows, receive);
        }

        static GameObject Place(Transform parent, string model, Dictionary<string, Material> map, Vector3 pos, float yaw, float scale = 1f, bool castShadows = true)
        {
            var prefab = Resources.Load<GameObject>("Models/" + model);
            if (prefab == null) { Debug.LogWarning("[Arena] missing model " + model); return null; }
            // Empty wrapper carries placement; the imported FBX root keeps its baked axis-fix rotation.
            var wrapper = new GameObject(model);
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.localPosition = pos;
            wrapper.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            wrapper.transform.localScale = Vector3.one * scale;
            var go = UnityEngine.Object.Instantiate(prefab, wrapper.transform);
            go.name = model + "_mesh";
            foreach (var r in wrapper.GetComponentsInChildren<Renderer>(true))
            {
                MatLib.RemapRenderer(r, map);
                r.receiveShadows = true;
                r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            return wrapper;
        }

        static GameObject PlaceNonUniform(Transform parent, string model, Dictionary<string, Material> map, Vector3 pos, float yaw, Vector3 scale, bool castShadows = true)
        {
            var w = Place(parent, model, map, pos, yaw, 1f, castShadows);
            if (w != null) w.transform.localScale = scale;
            return w;
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var r = FindDeep(t.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }

        static ReflectionProbe AddProbe(Transform parent, Vector3 pos, float size, int resolution = 256, float farClip = 140f)
        {
            var go = Node(parent, "ReflectionProbe", pos);
            var rp = go.gameObject.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Realtime;
            rp.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            rp.resolution = resolution;
            rp.size = new Vector3(size, size, size);
            rp.nearClipPlane = 0.25f;
            rp.farClipPlane = farClip;
            rp.clearFlags = ReflectionProbeClearFlags.Skybox;
            rp.intensity = 1.0f;
            rp.boxProjection = false;
            rp.hdr = true;
            return rp;
        }

        static void AddSunAndFill(Transform root, ArenaDef def, out Vector3 sunToward)
        {
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(root, false);
            Vector3 keyDir = def.KeySunToward;
            sunToward = def.SunDiscToward;
            sunGo.transform.rotation = Quaternion.LookRotation(-keyDir, Vector3.up);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = def.sunColor;
            sun.intensity = def.sunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = def.shadowStrength;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.45f;
            sun.shadowNearPlane = 0.2f;

            // soft sky fill from camera-left/above — opens shadows without flattening the scene
            var fillGo = new GameObject("SkyFill");
            fillGo.transform.SetParent(root, false);
            fillGo.transform.rotation = Quaternion.Euler(34f, 28f, 0f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = def.fillColor;
            fill.intensity = def.fillIntensity;
            fill.shadows = LightShadows.None;

            // dedicated soft light over the table so ball/paddles always read clearly
            var keyGo = new GameObject("TableKey");
            keyGo.transform.SetParent(root, false);
            keyGo.transform.localPosition = new Vector3(0.4f, 5.0f, -2.2f);
            keyGo.transform.LookAt(new Vector3(0f, 0.85f, 0.15f), Vector3.up);
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Spot;
            key.color = Color.Lerp(Color.white, def.sunColor, 0.45f);
            key.intensity = 17f;
            key.range = 16f;
            key.spotAngle = 58f;
            key.innerSpotAngle = 38f;
            key.shadows = LightShadows.None;
        }

        /// <summary>Additive sun glow billboard placed far along the sun direction (depth-tested so it peeks through silhouettes).</summary>
        static GameObject AddSunGlow(Transform root, Vector3 sunToward, float size, Color col, float intensity = 1f)
        {
            var mat = new Material(MatLib.Sh("GlowParticle"));
            mat.SetTexture("_MainTex", MatLib.Tex("fx_glow"));
            mat.SetFloat("_Intensity", intensity);
            mat.SetFloat("_Additive", 1f);
            mat.SetColor("_Color", col);
            Vector3 eye = new Vector3(0f, 1.64f, -2.99f);
            Vector3 pos = eye + sunToward.normalized * 330f;
            var go = MeshFactory.Quad("SunGlow", root, pos, size, size, mat);
            go.transform.rotation = Quaternion.LookRotation((pos - eye).normalized, Vector3.up);
            var mr = go.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            return go;
        }

        static ParticleSystem MakeDrifters(Transform parent, string name, Vector3 center, Vector3 boxSize, float rate, float sizeMin, float sizeMax, float lifeMin, float lifeMax, Color a, Color b, float speed, float alpha = 0.55f, string tex = "fx_glow", float rise = 0.03f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.prewarm = true; main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.CeilToInt(rate * lifeMax * 1.4f) + 8;
            main.gravityModifier = rise;
            var em = ps.emission; em.enabled = true; em.rateOverTime = rate;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = boxSize; sh.randomDirectionAmount = 0.7f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alpha, 0.2f), new GradientAlphaKey(alpha * 0.85f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.5f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.4f)));
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.28f; noise.frequency = 0.35f; noise.scrollSpeed = 0.22f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(MatLib.Sh("GlowParticle"));
            mat.SetTexture("_MainTex", MatLib.Tex(tex));
            mat.SetFloat("_Intensity", 1f);
            mat.SetFloat("_Additive", 0f);
            mat.SetColor("_Color", Color.white);
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        /// <summary>Chimney / fire smoke: soft grey puffs rising and spreading with the breeze.</summary>
        static ParticleSystem MakeSmoke(Transform parent, string name, Vector3 pos, float rate, float sizeMin, float sizeMax, Color col, float alpha = 0.42f, float riseSpeed = 0.55f, float life = 6.5f, float windX = 0.35f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.prewarm = true; main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.8f, life * 1.15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = new ParticleSystem.MinMaxGradient(col, Color.Lerp(col, Color.white, 0.25f));
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.CeilToInt(rate * life * 1.25f) + 6;
            main.gravityModifier = -0.012f;
            var em = ps.emission; em.enabled = true; em.rateOverTime = rate;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 7f; sh.radius = 0.16f;
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(windX * 0.6f, windX * 1.5f);
            vel.y = new ParticleSystem.MinMaxCurve(riseSpeed * 0.75f, riseSpeed * 1.2f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.18f);
            var colL = ps.colorOverLifetime; colL.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alpha, 0.12f), new GradientAlphaKey(alpha * 0.62f, 0.55f), new GradientAlphaKey(0f, 1f) });
            colL.color = grad;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.35f), new Keyframe(0.35f, 1.0f), new Keyframe(1f, 2.3f)));
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.22f; noise.frequency = 0.22f; noise.scrollSpeed = 0.15f; noise.quality = ParticleSystemNoiseQuality.Low;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(MatLib.Sh("GlowParticle"));
            mat.SetTexture("_MainTex", MatLib.Tex("fx_glow"));
            mat.SetFloat("_Intensity", 1f);
            mat.SetFloat("_Additive", 0f);
            mat.SetColor("_Color", Color.white);
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        static ParticleSystem MakeConfetti(Transform parent, Vector3 pos, Vector3 boxSize, Color a, Color b)
        {
            var go = new GameObject("Confetti");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.8f, 5.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 3.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.055f, 0.11f);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1400;
            main.gravityModifier = 0.35f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var em = ps.emission; em.enabled = false; em.rateOverTime = 0f;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = boxSize; sh.randomDirectionAmount = 0.8f;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-4f, 4f); rot.y = new ParticleSystem.MinMaxCurve(-4f, 4f); rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.7f; noise.frequency = 0.4f; noise.scrollSpeed = 0.5f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.03f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(MatLib.Sh("GlowParticle"));
            mat.SetTexture("_MainTex", MatLib.White);
            mat.SetFloat("_Intensity", 1f);
            mat.SetFloat("_Additive", 0f);
            mat.SetColor("_Color", Color.white);
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        // ------------------------------------------------------------------
        // shared base pieces
        // ------------------------------------------------------------------
        static Material SkyMat(ArenaDef def)
        {
            return MatLib.SkyPanorama(def.id, def.sky, def.skyExposure, def.skyRotation, def.skyTint,
                def.skySaturation, def.fogColor, def.hazeStrength, def.hazeStart, def.hazeEnd);
        }

        static float CourtDist(float x, float z, float hx, float z0, float z1)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(x) - hx);
            float dz = Mathf.Max(0f, Mathf.Max(z0 - z, z - z1));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static float RectDist(float x, float z, float x0, float x1, float z0, float z1)
        {
            float dx = Mathf.Max(0f, Mathf.Max(x0 - x, x - x1));
            float dz = Mathf.Max(0f, Mathf.Max(z0 - z, z - z1));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static ArenaInstance NewInst(ArenaDef def)
        {
            return new ArenaInstance
            {
                def = def, menuCamPos = def.menuCamPos, menuCamTarget = def.menuCamTarget, menuFov = def.menuFov,
                introCamPos = def.introCamPos, introCamTarget = def.introCamTarget, introFov = def.introFov
            };
        }

        static void Finish(ArenaInstance inst, ArenaDef def)
        {
            inst.fogColor = def.fogColor; inst.fogDensity = def.fogDensity;
            inst.ambientSky = def.ambientSky; inst.ambientEq = def.ambientEquator; inst.ambientGround = def.ambientGround; inst.ambientIntensity = def.ambientIntensity;
            inst.bloom = def.bloom; inst.exposure = def.exposure; inst.saturation = def.saturation; inst.contrast = def.contrast; inst.vignette = def.vignette;
            inst.wbTemp = def.wbTemp; inst.wbTint = def.wbTint; inst.grain = def.grain;
            inst.shadowGain = def.shadowGain; inst.midGain = def.midGain; inst.highGain = def.highGain;
        }

        /// <summary>Mown turf court built from the terrain shader (world-space UVs) so stripes + detail stay crisp.</summary>
        static void AddTurfCourt(Transform root, string key, Material mat, Color tint)
        {
            var spec = new Spec
            {
                xMin = -6.3f, xMax = 6.3f, zMin = -7.6f, zMax = 8.1f, nx = 12, nz = 14,
                height = (x, z) => 0f,
                tint = (x, z, h) => tint,
                rockWeight = null, shade = null
            };
            TerrainFactory.Build("TurfCourt", root, spec, mat, false, true);
        }

        static void AddCourtEdging(Transform root, Dictionary<string, Material> props)
        {
            var edge = props["WoodDark"];
            Box(root, "CourtEdgeL", new Vector3(-4.65f, -0.015f, 0.25f), new Vector3(0.12f, 0.07f, 14.34f), edge, null, false, true);
            Box(root, "CourtEdgeR", new Vector3(4.65f, -0.015f, 0.25f), new Vector3(0.12f, 0.07f, 14.34f), edge, null, false, true);
            Box(root, "CourtEdgeB", new Vector3(0f, -0.015f, 7.41f), new Vector3(9.42f, 0.07f, 0.12f), edge, null, false, true);
            Box(root, "CourtEdgeF", new Vector3(0f, -0.015f, -6.91f), new Vector3(9.42f, 0.07f, 0.12f), edge, null, false, true);
        }

        /// <summary>Radial island / sea-stack terrain mesh rising from the seabed.</summary>
        static GameObject AddIsland(Transform root, string name, Vector3 center, float radius, float topY, float baseY, float seed, Material mat,
            Color rockCol, Color grassCol, float grassLine = 0.55f, float flatTop = 0f, int res = 44, float spike = 0.35f)
        {
            float cx = center.x, cz = center.z;
            float cxOff = seed * 13.7f, czOff = seed * 7.1f;
            Func<float, float, float> hf = (x, z) =>
            {
                float dx = (x - cx) / radius, dz = (z - cz) / radius;
                float r = Mathf.Sqrt(dx * dx + dz * dz);
                if (r > 1.12f) return baseY;
                float ang = Mathf.Atan2(dz, dx);
                float wob = 1f + spike * 0.55f * (ValueNoise(Mathf.Cos(ang) * 2.2f + seed * 3.1f, Mathf.Sin(ang) * 2.2f + seed) - 0.5f) * 2f + 0.18f * Mathf.Sin(ang * 3f + seed);
                float rr = Mathf.Clamp01(r / Mathf.Max(0.35f, wob));
                float prof = 1f - Mathf.SmoothStep(0.18f, 1.0f, rr);
                float n = Fbm(x * 0.35f + cxOff, z * 0.35f + czOff, 3);
                float h = baseY + (topY - baseY) * prof;
                h += (n - 0.5f) * (topY - baseY) * spike * Mathf.Clamp01(rr * 2.2f) * (1f - Mathf.SmoothStep(0.55f, 1f, rr));
                if (flatTop > 0f && rr < flatTop)
                {
                    float k = Smooth(0f, flatTop, rr);
                    h = Mathf.Lerp(topY + 0.05f, h, k);
                }
                return h;
            };
            float peak = Mathf.Max(0.01f, topY - baseY);
            var spec = new Spec
            {
                xMin = cx - radius * 1.15f, xMax = cx + radius * 1.15f, zMin = cz - radius * 1.15f, zMax = cz + radius * 1.15f, nx = res, nz = res,
                height = hf,
                tint = (x, z, h) =>
                {
                    float t = Mathf.Clamp01((h - baseY) / peak);
                    float n = Fbm(x * 0.5f + cxOff, z * 0.5f + czOff, 3);
                    Color rock = Mix(rockCol, Mix(rockCol, Color.white, 0.25f), n);
                    rock = Mix(rock, rockCol * 0.62f, Smooth(0.15f, 0f, t));
                    Color g = Mix(grassCol, grassCol * 0.82f, n);
                    float gk = Smooth(grassLine - 0.12f, grassLine + 0.14f, t + (n - 0.5f) * 0.22f);
                    return Mix(rock, g, gk);
                },
                rockWeight = (x, z, h) => 1f - Smooth(grassLine - 0.1f, grassLine + 0.15f, (h - baseY) / peak + (Fbm(x * 0.5f + cxOff, z * 0.5f + czOff, 3) - 0.5f) * 0.2f),
            };
            return TerrainFactory.Build(name, root, spec, mat, false, true);
        }

        static void AddFoamRing(Transform root, ArenaRuntime rt, Vector3 pos, float size, float phase = 0f, float speed = 0.9f, float alpha = 0.85f)
        {
            var mat = new Material(MatLib.Glow("foam_ring", Color.white, 1f, false, "foam_ring"));
            mat.SetColor("_Color", new Color(1f, 0.97f, 0.92f, alpha));
            var go = MeshFactory.Quad("FoamRing", root, pos, size, size, mat, Quaternion.Euler(90f, 0f, 0f));
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            rt.foams.Add(new ArenaRuntime.Foam { t = go.transform, mat = mat, basePos = pos, baseScale = new Vector3(size, size, 1f), speed = speed, phase = phase, alpha = alpha });
        }

        // ------------------------------------------------------------------
        // living details: gulls & eagles + butterflies
        // ------------------------------------------------------------------
        static Mesh birdWing, birdBody, bfWing;

        static Mesh BirdWingMesh()
        {
            if (birdWing != null) return birdWing;
            var m = new Mesh { name = "BirdWing" };
            Vector3[] v = {
                new Vector3(0f, 0f, -0.24f), new Vector3(0f, 0f, 0.28f), new Vector3(0.42f, 0.04f, 0.30f),
                new Vector3(0.86f, 0.02f, 0.12f), new Vector3(0.62f, 0.05f, -0.06f), new Vector3(0.92f, 0f, -0.21f),
                new Vector3(0.30f, 0.03f, -0.26f)
            };
            m.vertices = v;
            m.triangles = new[] { 0, 2, 1, 0, 6, 2, 6, 4, 2, 2, 4, 3, 4, 5, 3, 6, 5, 4 };
            var cols = new Color[v.Length]; for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            m.colors = cols; m.RecalculateBounds();
            birdWing = m; return m;
        }

        static Mesh BirdBodyMesh()
        {
            if (birdBody != null) return birdBody;
            var m = new Mesh { name = "BirdBody" };
            Vector3[] v = {
                new Vector3(0f, 0.0f, 0.34f), new Vector3(-0.075f, 0f, 0.03f), new Vector3(0f, 0.06f, 0.0f), new Vector3(0.075f, 0f, 0.03f),
                new Vector3(-0.045f, 0f, -0.38f), new Vector3(0.045f, 0f, -0.38f), new Vector3(0f, -0.05f, 0.0f)
            };
            m.vertices = v;
            m.triangles = new[] { 0, 2, 1, 0, 3, 2, 1, 2, 4, 2, 3, 5, 2, 5, 4, 0, 1, 6, 0, 6, 3, 1, 4, 6, 3, 6, 5, 4, 5, 6 };
            var cols = new Color[v.Length]; for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            m.colors = cols; m.RecalculateBounds();
            birdBody = m; return m;
        }

        static ArenaRuntime.Bird AddBird(Transform root, ArenaRuntime rt, string name, Vector3 center, float radius, float height, float speed, float phase, float scale, Color col, float flapSpeed = 7f, float bank = 12f)
        {
            var mat = MatLib.Glow("bird_" + ColorUtility.ToHtmlStringRGB(col), col, 1f, false);
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var body = MeshFactory.RawMesh("Body", go.transform, BirdBodyMesh(), mat, Vector3.zero, null, Vector3.one * scale, false, false);
            var wl = MeshFactory.RawMesh("WingL", go.transform, BirdWingMesh(), mat, new Vector3(0.04f * scale, 0.015f * scale, 0f), null, Vector3.one * scale, false, false);
            var wr = MeshFactory.RawMesh("WingR", go.transform, BirdWingMesh(), mat, new Vector3(-0.04f * scale, 0.015f * scale, 0f), null, new Vector3(-scale, scale, scale), false, false);
            var b = new ArenaRuntime.Bird
            {
                root = go.transform, body = body.transform, wingL = wl.transform, wingR = wr.transform,
                center = center, radius = radius, height = height, speed = speed, phase = phase, bank = bank, flapSpeed = flapSpeed, flapPhase = phase * 1.7f
            };
            rt.birds.Add(b);
            return b;
        }

        static Mesh ButterflyWingMesh()
        {
            if (bfWing != null) return bfWing;
            var m = new Mesh { name = "ButterflyWing" };
            Vector3[] v = { new Vector3(0f, 0f, -0.075f), new Vector3(0f, 0f, 0.075f), new Vector3(0.135f, 0f, 0.095f), new Vector3(0.155f, 0f, -0.085f), new Vector3(0.07f, 0f, -0.085f) };
            m.vertices = v;
            m.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4 };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.RecalculateBounds();
            bfWing = m; return m;
        }

        static void AddButterflies(Transform root, ArenaRuntime rt, Vector3[] spots, int perSpot, int seed)
        {
            var rnd = new System.Random(seed);
            string[] keys = { "bf_white", "bf_yellow", "bf_orange", "bf_blue" };
            Color[] cols = { new Color(0.98f, 0.97f, 0.92f), new Color(1.0f, 0.86f, 0.30f), new Color(1.0f, 0.56f, 0.22f), new Color(0.60f, 0.74f, 1.0f) };
            var mats = new Material[keys.Length];
            for (int k = 0; k < keys.Length; k++) mats[k] = MatLib.DoubleSided(keys[k], cols[k], 0.22f);
            for (int s = 0; s < spots.Length; s++)
            {
                for (int i = 0; i < perSpot; i++)
                {
                    var mat = mats[rnd.Next(mats.Length)];
                    var go = new GameObject("Butterfly");
                    go.transform.SetParent(root, false);
                    go.transform.localPosition = spots[s];
                    var wl = MeshFactory.RawMesh("WingL", go.transform, ButterflyWingMesh(), mat, Vector3.zero, null, Vector3.one, false, false);
                    var wr = MeshFactory.RawMesh("WingR", go.transform, ButterflyWingMesh(), mat, Vector3.zero, null, new Vector3(-1f, 1f, 1f), false, false);
                    rt.actors.Add(new ArenaRuntime.Actor
                    {
                        t = go.transform, wingL = wl.transform, wingR = wr.transform, origin = spots[s] + new Vector3(0f, 0.25f, 0f),
                        range = 0.55f + 0.45f * (float)rnd.NextDouble(), speed = 0.028f + 0.03f * (float)rnd.NextDouble(), phase = (float)rnd.NextDouble(),
                        height = 0.26f, flapSpeed = 15f + 7f * (float)rnd.NextDouble()
                    });
                }
            }
        }

        // ==================================================================
        // 1. MEADOW CLUB — sunlit English parkland garden
        // ==================================================================
        // ---------------- meadow terrain ----------------
        static float MeadowH(float x, float z)
        {
            float dc = CourtDist(x, z, 10.8f, -12f, 11.8f);
            float blend = Smooth(0f, 34f, dc);
            float n1 = Fbm(x * 0.0075f + 3.1f, z * 0.0072f + 7.7f, 4);
            float n2 = Fbm(x * 0.026f + 11f, z * 0.023f + 4f, 3);
            // rolling Surrey hills rising gently behind the garden, a far ridge for depth
            float rise = Smooth(36f, 150f, z) * 11f + Smooth(120f, 320f, z) * 21f;
            float side = Smooth(70f, 190f, Mathf.Abs(x)) * (8f + 12f * n1);
            float far = (n1 - 0.44f) * 12f + (n2 - 0.5f) * 2.2f + rise + side;
            // keep a soft shallow valley open in the centre distance so hills layer
            far -= Smooth(48f, 150f, z) * 4.5f * Mathf.Exp(-(x * x) / 1500f);
            float near = -0.04f + (Fbm(x * 0.055f + 7f, z * 0.05f + 2f, 3) - 0.5f) * 0.55f * Smooth(1f, 9f, CourtDist(x, z, 6.5f, -9f, 9.4f));
            return Mathf.Lerp(near, -0.04f + far, blend);
        }

        static Color MeadowTint(float x, float z, float h)
        {
            float n = Fbm(x * 0.06f, z * 0.06f, 3);
            Color lawnA = H("5A8A3A"), lawnB = H("7CA349"), lawnC = H("93AE55");
            Color lawn = Mix(lawnA, lawnB, n);
            lawn = Mix(lawn, lawnC, Smooth(0.52f, 0.86f, Fbm(x * 0.021f + 5f, z * 0.019f + 9f, 3)) * 0.75f);
            // warm dry grass highlights in sunlit sweeps
            lawn = Mix(lawn, H("A6AA58"), Smooth(0.62f, 0.9f, Fbm(x * 0.045f + 21f, z * 0.04f + 3f, 2)) * 0.35f);
            float d = CourtDist(x, z, 10.8f, -12f, 11.8f);
            float far = Smooth(26f, 64f, d);
            if (far > 0.01f)
            {
                // rotated patchwork fields with soft hedgerow boundaries
                float rx = x * 0.94f + z * 0.34f, rz = -x * 0.34f + z * 0.94f;
                float cs = 36f;
                float fx = rx / cs, fz = rz / cs;
                float jx = fx + (ValueNoise(fx * 0.7f + 3f, fz * 0.7f + 7f) - 0.5f) * 0.5f;
                float jz = fz + (ValueNoise(fx * 0.7f + 13f, fz * 0.7f + 17f) - 0.5f) * 0.5f;
                int cx = Mathf.FloorToInt(jx), cz = Mathf.FloorToInt(jz);
                float rnd = Hash2(cx, cz);
                Color[] pal = { H("67923F"), H("BAA252"), H("56823A"), H("95A64C"), H("4A7335"), H("C8AE5A"), H("759B46"), H("A5904A"), H("82A04A") };
                Color field = pal[(int)(rnd * pal.Length) % pal.Length];
                field = Mix(field, Mix(H("456F34"), H("B29C52"), Fbm(x * 0.02f + 4f, z * 0.02f + 8f, 2)), 0.30f);
                float bx = Mathf.Min(jx - cx, 1f - (jx - cx)), bz = Mathf.Min(jz - cz, 1f - (jz - cz));
                float hedge = 1f - Smooth(0.030f, 0.085f, Mathf.Min(bx, bz));
                // hedgerows broken with gaps (gateways / trees)
                hedge *= Smooth(0.32f, 0.46f, ValueNoise(rx * 0.06f + 2f, rz * 0.06f + 5f));
                field = Mix(field, H("3C5C2E"), hedge * 0.78f);
                lawn = Mix(lawn, field, far);
            }
            float distF = Smooth(120f, 320f, d) * 0.30f;
            lawn = Mix(lawn, H("93ACAA"), distF);
            return lawn;
        }

        static ArenaInstance BuildMeadow(Transform root, ArenaDef def, ArenaRuntime rt)
        {
            var inst = NewInst(def);
            inst.skyMat = SkyMat(def);
            AddSunAndFill(root, def, out Vector3 sunToward);
            var props = MatLib.PropMatMap(def.id);

            // --- terrain: sunlit Surrey parkland with rolling hills + field patchwork
            var meadowMat = MatLib.Terrain("meadow:terrain", "detail_soft", "detail_rock", 0.71f, 0.115f, 0.075f, 0.85f, 0.16f, 0.10f, 1f, 0.07f, 0.95f, 0.95f);
            TerrainFactory.Build("MeadowTerrain", root, new Spec
            {
                xMin = -200f, xMax = 200f, zMin = -70f, zMax = 330f, nx = 150, nz = 150,
                height = MeadowH, tint = (x, z, h) => MeadowTint(x, z, h)
            }, meadowMat, false, true);

            // --- mown turf court + timber edging
            var turfMat = MatLib.Terrain("meadow:turf", "turf_court", "detail_rock", 0.74f, 0.112f, 0.08f, 1.0f, 0.05f, 0.22f, 1f, 0.07f, 0.95f, 0.95f);
            AddTurfCourt(root, "meadow", turfMat, Hex("6E944A"));
            AddCourtEdging(root, props);

            // --- garden walls: layered hedges behind (gap for the rose arch) & along the sides
            for (int i = 0; i < 9; i++)
            {
                if (i == 2) continue; // arch opening
                float x = -9.6f + i * 2.4f;
                Place(root, "hedge", props, new Vector3(x, 0f, 9.55f), 0f, 1.0f + 0.03f * ((i * 5) % 3), true);
            }
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 4; i++)
                    Place(root, "hedge", props, new Vector3(s * 7.35f, 0f, -0.6f + i * 2.45f), 90f, 0.98f, i < 2);

            // white picket fence framing the court sides
            for (int s = -1; s <= 1; s += 2)
            {
                Place(root, "fence_picket", props, new Vector3(s * 5.08f, 0f, 1.15f), 90f, 1.0f, true);
                Place(root, "fence_picket", props, new Vector3(s * 5.08f, 0f, 4.08f), 90f, 1.0f, false);
            }

            // --- rose arch set into the hedge gap
            Place(root, "rose_arch", props, new Vector3(-4.8f, 0f, 9.55f), 0f, 1.0f, true);

            // --- mature trees framing the court
            Place(root, "tree_oak", props, new Vector3(-9.6f, MeadowH(-9.6f, 12.4f), 12.4f), 25f, 1.04f, true);
            Place(root, "tree_oak_b", props, new Vector3(16.2f, MeadowH(16.2f, 19.6f), 19.6f), 140f, 0.88f, true);
            Place(root, "tree_oak", props, new Vector3(-2.4f, MeadowH(-2.4f, 28.5f), 28.5f), 70f, 1.02f, true);
            Place(root, "tree_oak_b", props, new Vector3(-18.5f, MeadowH(-18.5f, 22f), 22f), 200f, 1.14f, false);
            Place(root, "tree_oak", props, new Vector3(20.5f, MeadowH(20.5f, 24.5f), 24.5f), 310f, 1.10f, false);
            Place(root, "tree_birch", props, new Vector3(-9.9f, MeadowH(-9.9f, 7.4f), 7.4f), 55f, 0.98f, true);
            Place(root, "tree_birch", props, new Vector3(6.9f, MeadowH(6.9f, 9.2f), 9.2f), 190f, 0.86f, true);
            Place(root, "tree_gold", props, new Vector3(-12.8f, MeadowH(-12.8f, 6.4f), 6.4f), 120f, 1.0f, true);
            Place(root, "tree_gold", props, new Vector3(14.2f, MeadowH(14.2f, 9.8f), 9.8f), 220f, 0.9f, false);
            Place(root, "tree_birch", props, new Vector3(-8.4f, 0f, 1.8f), 280f, 0.88f, true);
            Place(root, "tree_birch", props, new Vector3(9.0f, 0f, 0.6f), 40f, 0.9f, true);

            // --- far tree lines / parkland oaks scattered across the hills
            var rnd = new System.Random(77);
            for (int i = 0; i < 36; i++)
            {
                float ang = Mathf.Lerp(-1.15f, 1.15f, (i + (float)rnd.NextDouble()) / 36f);
                float dist = 46f + (float)rnd.NextDouble() * 120f;
                float x = Mathf.Sin(ang) * dist * 1.25f, z = 8f + Mathf.Cos(ang) * dist;
                if (Mathf.Abs(x) < 15f && z < 36f) continue;
                float y = MeadowH(x, z);
                string mdl = (i % 4 == 0) ? "tree_gold" : ((i % 3 == 0) ? "tree_birch" : "tree_oak");
                Place(root, mdl, props, new Vector3(x, y - 0.15f, z), i * 67f, 0.85f + 0.32f * (float)rnd.NextDouble(), false);
            }

            // --- white gazebo in the right-hand garden + classic garden furniture
            Place(root, "pavilion", props, new Vector3(9.6f, MeadowH(9.6f, 15.6f) - 0.02f, 15.6f), -24f, 1.04f, true);
            Place(root, "bench", props, new Vector3(6.15f, 0f, 2.25f), -90f, 1.0f, true);
            Place(root, "bench", props, new Vector3(-6.15f, 0f, 2.25f), 90f, 1.0f, true);
            RoundTable(root, props, new Vector3(-8.6f, 0f, 5.4f));
            Place(root, "parasol", props, new Vector3(-8.6f, 0f, 5.4f), 18f, 1.0f, true);
            Place(root, "deck_chair", props, new Vector3(-9.55f, 0f, 4.55f), 62f, 1.0f, true);
            Place(root, "deck_chair", props, new Vector3(-7.7f, 0f, 4.75f), 108f, 1.0f, true);
            Place(root, "lamp_post", props, new Vector3(-5.55f, 0f, 6.55f), 0f, 0.95f, true);
            Place(root, "lamp_post", props, new Vector3(5.55f, 0f, 6.55f), 0f, 0.95f, true);
            Place(root, "signpost", props, new Vector3(4.25f, 0f, 8.42f), 0f, 1.0f, true);
            Place(root, "rocks", props, new Vector3(-7.4f, 0f, 7.5f), 30f, 0.55f, false);
            Place(root, "rocks", props, new Vector3(7.8f, 0f, 6.6f), 170f, 0.45f, false);
            Place(root, "birdbath", props, new Vector3(-6.1f, 0f, 8.25f), 0f, 1.0f, true);

            // --- flowering borders in drifts along the hedge base, arch and fence lines
            MeadowFlowers(root, props);

            // --- tufts & small details
            Vector3[] tufts = { new Vector3(-8.2f, 0f, 6.4f), new Vector3(-5.5f, 0f, 0.1f), new Vector3(5.45f, 0f, 0.1f), new Vector3(5.5f, 0f, 5.9f), new Vector3(-5.5f, 0f, 5.95f), new Vector3(8.4f, 0f, 11.8f), new Vector3(-8.6f, 0f, 11.4f), new Vector3(6.9f, 0f, 7.9f) };
            for (int i = 0; i < tufts.Length; i++) Place(root, "grass_tuft", props, new Vector3(tufts[i].x, MeadowH(tufts[i].x, tufts[i].z), tufts[i].z), i * 51f, 0.95f + 0.1f * (i % 3), false);

            // --- butterflies over the flower borders
            AddButterflies(root, rt, new[] {
                new Vector3(-4.5f, 0.78f, 8.4f), new Vector3(-7.2f, 0.82f, 8.6f), new Vector3(2.4f, 0.78f, 8.4f), new Vector3(5.2f, 0.78f, 6.2f),
                new Vector3(-5.0f, 0.72f, 2.8f), new Vector3(5.0f, 0.74f, 4.8f), new Vector3(1.2f, 0.8f, 8.5f)
            }, 2, 31);
            // --- atmosphere: drifting pollen + petals, sunlit dust, confetti, probe
            MakeDrifters(root, "PollenDrift", new Vector3(0f, 2.6f, 4.5f), new Vector3(24f, 5f, 20f), 10f, 0.035f, 0.085f, 7f, 12f, new Color(1f, 0.96f, 0.78f, 1f), new Color(1f, 1f, 0.94f, 1f), 0.22f, 0.55f);
            MakeDrifters(root, "PetalDrift", new Vector3(-3f, 3.4f, 6f), new Vector3(20f, 4f, 14f), 3.2f, 0.05f, 0.10f, 8f, 13f, new Color(1f, 0.82f, 0.86f, 1f), new Color(1f, 0.94f, 0.88f, 1f), 0.35f, 0.75f, "fx_glow");
            rt.confetti = MakeConfetti(root, new Vector3(0f, 5.6f, 1.8f), new Vector3(11f, 0.5f, 9f), new Color(0.99f, 0.84f, 0.40f), new Color(0.98f, 0.96f, 0.88f));
            rt.probe = AddProbe(root, new Vector3(0f, 1.6f, 0.4f), 34f, 256, 120f);
            Finish(inst, def);
            return inst;
        }

        static void RoundTable(Transform root, Dictionary<string, Material> props, Vector3 pos)
        {
            MeshFactory.Cylinder("CafeTableTop", root, pos + new Vector3(0f, 0.74f, 0f), 0.78f, 0.045f, props["WoodNatural"], null, true, 10);
            MeshFactory.Cylinder("CafeTableLeg", root, pos + new Vector3(0f, 0.37f, 0f), 0.07f, 0.72f, props["MetalDark"], null, true, 10);
            MeshFactory.Cylinder("CafeTableBase", root, pos + new Vector3(0f, 0.025f, 0f), 0.46f, 0.05f, props["MetalDark"], null, true, 10);
        }

        /// <summary>Lush flower borders in front of the back hedge, around the arch and along the fence lines.</summary>
        static void MeadowFlowers(Transform root, Dictionary<string, Material> props)
        {
            string[] tall = { "flower_lupin", "flower_lupin_pink", "flower_daisy", "flower_poppy", "flower_buttercup", "flower_lupin" };
            string[] low = { "flower_daisy", "flower_poppy", "flower_buttercup" };
            // main drift along the back hedge, skipping the arch opening (-6.1..-3.5)
            for (int i = 0; i < 26; i++)
            {
                float x = -9.3f + i * 0.74f;
                if (x > -6.1f && x < -3.5f) continue;
                float z = 8.5f + 0.16f * Mathf.Sin(i * 1.9f) + 0.14f * ((i % 3) * 0.5f);
                // tall spires behind, low blooms in front
                if (i % 3 == 0) { Place(root, tall[(i / 3) % 2], props, new Vector3(x + 0.1f, 0f, 9.06f), i * 53f, 0.94f + 0.1f * (i % 2), false); continue; }
                if (i % 3 == 1) { Place(root, low[(i / 3) % low.Length], props, new Vector3(x, 0f, z), i * 47f, 1.0f + 0.1f * ((i * 7) % 3), false); }
                else { Place(root, "flower_lupin_pink", props, new Vector3(x, 0f, 8.95f), i * 41f, 0.82f, false); }
                if (i % 2 == 0) Place(root, low[(i + 1) % low.Length], props, new Vector3(x + 0.25f, 0f, 8.32f), i * 29f, 0.86f, false);
            }
            // arch-side rose clusters (compact & floriferous)
            Place(root, "flower_rose", props, new Vector3(-6.7f, 0f, 9.05f), 20f, 0.62f, false);
            Place(root, "flower_lupin", props, new Vector3(-3.35f, 0f, 9.08f), 80f, 1.08f, false);
            Place(root, "flower_daisy", props, new Vector3(-6.2f, 0f, 8.35f), 40f, 1.0f, false);
            Place(root, "flower_poppy", props, new Vector3(-3.45f, 0f, 8.4f), 70f, 1.0f, false);
            // side borders along picket fences
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 7; i++)
                {
                    float z = 6.55f - i * 0.92f;
                    string m = (i % 3 == 0) ? tall[(i / 3 + (s > 0 ? 1 : 0)) % 2] : low[(i + (s > 0 ? 1 : 0)) % low.Length];
                    Place(root, m, props, new Vector3(s * (4.98f + 0.07f * (i % 2)), 0f, z), i * 57f + s * 20f, 0.9f + 0.08f * (i % 2), false);
                    if (i % 2 == 0) Place(root, low[(i + 2) % low.Length], props, new Vector3(s * 5.42f, 0f, z - 0.35f), i * 31f, 0.82f, false);
                }
                // side beds beyond the fences near benches
                Place(root, "flower_rose", props, new Vector3(s * 6.35f, 0f, 0.45f), 25f, 0.62f, false);
                Place(root, "flower_lupin_pink", props, new Vector3(s * 6.45f, 0f, 3.55f), 80f, 0.98f, false);
                Place(root, "flower_daisy", props, new Vector3(s * 6.95f, 0f, 1.5f), 15f, 1.0f, false);
                Place(root, "flower_buttercup", props, new Vector3(s * 6.6f, 0f, 2.4f), 65f, 1.0f, false);
                Place(root, "flower_poppy", props, new Vector3(s * 5.75f, 0f, 6.35f), 15f, 1.0f, false);
            }
            // wildflower drift in the meadow beyond the arch
            for (int i = 0; i < 16; i++)
            {
                float x = -7.4f + i * 0.56f + 0.4f * Mathf.Sin(i * 2.3f);
                float z = 12.2f + 0.5f * Mathf.Sin(i * 1.3f + 1f) + (i % 3) * 0.75f;
                Place(root, tall[(i * 2 + 1) % tall.Length], props, new Vector3(x, MeadowH(x, z), z), i * 61f, 0.9f + 0.14f * (i % 3), false);
            }
        }

        // ==================================================================
        // 2. COASTAL LINKS — Cornish clifftop at golden hour
        // ==================================================================
        const float CoastSeaY = -7.4f;

        static float CoastEdgeZ(float x)
        {
            float e = 10.1f + 0.22f * Mathf.Sin(x * 0.25f);
            if (x > 3f) { float t = x - 3f; e = 10.1f - 0.9f * t - 0.03f * t * t; }
            if (x < -16f) e = 10.1f + 0.5f * (-x - 16f);
            return e;
        }

        /// <summary>Approximate perpendicular seaward distance from the cliff line (+ = out to sea).</summary>
        static float CoastSeaDist(float x, float z)
        {
            float d = z - CoastEdgeZ(x);
            float diag = Mathf.Clamp01((x - 3f) / 4f) * (1f - Smooth(-16f, -24f, x));
            float slopeLen = Mathf.Lerp(1f, 1.6f, diag);
            return d / slopeLen;
        }

        // cove beach waterline curve S(x) (z of the waterline)
        static float CoveShoreZ(float x)
        {
            if (x <= 46f) return 82f + 0.014f * (x - 18f) * (x - 18f);
            float t = x - 46f;
            return 82f + 0.014f * 784f - 1.75f * t - 0.042f * t * t;
        }

        static float CoastCoveH(float x, float z)
        {
            float dc = z - CoveShoreZ(x);
            float wob = (Fbm(x * 0.055f + 3f, z * 0.055f + 9f, 3) - 0.5f) * 2.6f;
            dc += wob * Smooth(-2f, 7f, dc) * 0.7f;
            float h;
            if (dc < -16f) return -12.5f;
            if (dc < 0f) return Mathf.Lerp(-10.2f, CoastSeaY - 0.18f, Smooth(-16f, 0f, dc));
            if (dc < 12f) h = Mathf.Lerp(CoastSeaY - 0.18f, -5.0f, Smooth(0f, 1f, dc / 12f));
            else if (dc < 18f) h = Mathf.Lerp(-5.0f, -3.7f, Smooth(0f, 1f, (dc - 12f) / 6f));
            else
            {
                float t = Mathf.Clamp01((dc - 18f) / 34f);
                h = Mathf.Lerp(-3.7f, 1.7f, 1f - Mathf.Pow(1f - t, 1.6f));
                h += (Fbm(x * 0.035f + 8f, z * 0.035f + 2f, 4) - 0.45f) * 4.0f * t;
                float headR = Smooth(60f, 96f, x) * Smooth(-8f, 10f, dc);
                h += headR * (4.6f + 3.0f * Fbm(x * 0.022f + 4f, z * 0.022f + 11f, 3));
                h += Smooth(72f, 130f, z) * 1.6f;
            }
            // rocky knoll on the left arm of the cove
            float leftArm = Mathf.Exp(-((x - 2.5f) * (x - 2.5f) / 32f + (z - 82f) * (z - 82f) / 70f));
            h += leftArm * 4.4f;
            return h;
        }

        static float CoastH(float x, float z)
        {
            // main headland under the court
            float d = CoastSeaDist(x, z);
            float dc = CourtDist(x, z, 6.7f, -9.5f, 8.9f);
            float und = (Fbm(x * 0.06f + 2f, z * 0.055f + 5f, 3) - 0.5f) * 1.0f;
            float lawn = -0.04f + und * Smooth(1.2f, 9f, dc);
            lawn += Smooth(-20f, -60f, x) * (1.3f + 1.2f * Fbm(x * 0.045f + 3f, z * 0.045f + 7f, 3));
            float hMain;
            if (d <= 0.25f) hMain = lawn;
            else if (d < 4.6f)
            {
                float t = Mathf.Clamp01((d - 0.25f) / 4.35f);
                float st = t * t * (3f - 2f * t);
                float ledges = (Ridged(x * 0.33f + 5f, z * 0.33f + t * 1.7f + 2f, 3) - 0.5f) * 1.15f * Mathf.Sin(t * Mathf.PI);
                float strata = Mathf.Sin(t * 17f + Fbm(x * 0.3f, z * 0.3f, 2) * 5f) * 0.16f * Mathf.Sin(t * Mathf.PI);
                hMain = Mathf.Lerp(lawn, -7.75f, st) + ledges + strata;
            }
            else
            {
                float t = Mathf.Clamp01((d - 4.6f) / 10f);
                hMain = Mathf.Lerp(-7.75f, -10.6f, t) + (Fbm(x * 0.25f, z * 0.25f, 2) - 0.5f) * 0.7f;
            }
            // cove landmass across the bay
            float hCove = (z > 24f && x > -16f) ? CoastCoveH(x, z) : -14f;
            return Mathf.Max(hMain, hCove);
        }

        static float CoastSlope(float x, float z)
        {
            float e = 0.7f;
            float gx = (CoastH(x + e, z) - CoastH(x - e, z)) / (2f * e);
            float gz = (CoastH(x, z + e) - CoastH(x, z - e)) / (2f * e);
            return 1f / Mathf.Sqrt(1f + gx * gx + gz * gz);
        }

        static Color CoastRock(float x, float z, float h, float n)
        {
            float band = h * 1.35f + n * 2.4f + Mathf.Sin(x * 0.11f + z * 0.07f) * 0.8f;
            float s = 0.5f + 0.5f * Mathf.Sin(band);
            Color a = H("82695A"), b = H("A98E72"), c = H("544740"), dk = H("63574E");
            Color r = Mix(a, b, Smooth(0.25f, 0.85f, s));
            r = Mix(r, c, Smooth(0.55f, 0.95f, 1f - s) * 0.55f);
            r = Mix(r, dk, Smooth(0.4f, 0.95f, Fbm(x * 0.2f + 2f, z * 0.2f + 6f, 2)) * 0.45f);
            float wet = 1f - Smooth(CoastSeaY + 0.2f, CoastSeaY + 1.6f, h);
            return Mix(r, H("3C3532"), wet * 0.55f);
        }

        static Color CoastTint(float x, float z, float h)
        {
            float n = Fbm(x * 0.075f + 9f, z * 0.07f + 4f, 3);
            float n2 = Fbm(x * 0.12f + 4f, z * 0.11f + 8f, 3);
            float slope = CoastSlope(x, z);
            float d = CoastSeaDist(x, z);
            bool coveLand = (z > 34f && x > -8f && CoastCoveH(x, z) >= h - 0.05f && h > CoastSeaY - 2.2f);

            // 1. plateau lawn (wind-burnished links grass)
            Color lawnA = H("5A8238"), lawnB = H("789848"), lawnDry = H("989C52");
            Color col = Mix(lawnA, lawnB, n);
            col = Mix(col, lawnDry, Smooth(0.5f, 0.88f, Fbm(x * 0.04f + 21f, z * 0.04f + 3f, 3)) * 0.55f);
            col = Mix(col, H("688644"), Smooth(0.55f, 0.9f, Fbm(x * 0.12f + 2f, z * 0.1f + 6f, 2)) * 0.35f);

            if (coveLand)
            {
                Color sand = Mix(H("E8D2A4"), H("D8BE8C"), n2);
                Color wetSand = H("B09672");
                Color duneGrass = Mix(H("6F9044"), H("8DA250"), n2);
                Color hill = Mix(H("54803A"), H("729848"), n2);
                bool leftArm = x < 9.5f && z < 92f;
                if (leftArm)
                {
                    col = CoastRock(x, z, h, n);
                    float cap = Smooth(CoastSeaY + 2.4f, CoastSeaY + 3.6f, h + (n - 0.5f) * 1.2f) * Smooth(0.5f, 0.8f, slope + 0.1f);
                    col = Mix(col, Mix(H("668C42"), H("849C4C"), n), cap);
                }
                else
                {
                    float wet = 1f - Smooth(CoastSeaY + 0.02f, CoastSeaY + 0.5f, h);
                    float rockK = Smooth(0.84f, 0.66f, slope + (Fbm(x * 0.1f, z * 0.1f, 2) - 0.5f) * 0.1f);
                    if (h < -4.95f && h > CoastSeaY - 0.25f)
                    {
                        col = Mix(sand, wetSand, wet * 0.8f);
                    }
                    else if (h <= CoastSeaY - 0.25f)
                    {
                        col = Mix(wetSand, H("5E7A74"), Smooth(CoastSeaY - 0.25f, CoastSeaY - 1.8f, h));
                    }
                    else
                    {
                        float gk = Smooth(-5.05f, -4.25f, h + (n2 - 0.5f) * 1.1f);
                        col = Mix(Mix(sand, wetSand, 0.12f), duneGrass, gk);
                        col = Mix(col, hill, Smooth(-4.0f, -1.6f, h + (n2 - 0.5f) * 2.0f));
                        col = Mix(col, H("9BA356"), Smooth(0.58f, 0.88f, Fbm(x * 0.035f + 13f, z * 0.035f + 5f, 2)) * 0.35f);
                        col = Mix(col, CoastRock(x, z, h, n), rockK * gk);
                    }
                }
                float distK = Smooth(95f, 135f, z) * 0.14f;
                col = Mix(col, H("D9B79B"), distK);
                return col;
            }

            // 2. main cliff face + shore + sea bed
            if (d > 0.35f || h < -0.35f)
            {
                Color rock = CoastRock(x, z, h, n);
                float lip = Smooth(CoastSeaY + 1.2f, -0.4f, h) * Smooth(2.6f, 0.2f, d) * Smooth(0.55f, 0.8f, slope);
                Color grassy = Mix(H("869848"), rock, Smooth(0.35f, 0.9f, 1f - slope));
                rock = Mix(rock, grassy, lip * 0.75f);
                rock = Mix(rock, H("4A5654"), Smooth(CoastSeaY - 0.4f, CoastSeaY - 2.4f, h) * 0.7f);
                return rock;
            }
            col = Mix(col, H("8F9850"), (1f - Smooth(-1.6f, 0.6f, d)) * 0.45f);
            return col;
        }

        static Material CoastTerrainMat(string key)
        {
            return MatLib.Terrain(key, "detail_soft", "detail_rock", 0.78f, 0.13f, 0.095f, 0.85f, 0.14f, 0.18f, 1f, 0.07f, 0.95f, 0.95f);
        }

        static ArenaInstance BuildCoast(Transform root, ArenaDef def, ArenaRuntime rt)
        {
            var inst = NewInst(def);
            inst.skyMat = SkyMat(def);
            AddSunAndFill(root, def, out Vector3 sunToward);
            var props = MatLib.PropMatMap(def.id);
            float seaY = def.seaLevel;

            // --- terrain: headland cliff, open sea, cove beach + far headlands (one continuous heightfield)
            var terrainMat = CoastTerrainMat("coast:terrain");
            TerrainFactory.Build("CoastTerrain", root, new Spec
            {
                xMin = -120f, xMax = 150f, zMin = -40f, zMax = 132f, nx = 190, nz = 122,
                height = CoastH, tint = (x, z, h) => CoastTint(x, z, h),
                rockWeight = (x, z, h) =>
                {
                    float slope = CoastSlope(x, z);
                    float rw = Smooth(0.86f, 0.68f, slope);
                    if (h < CoastSeaY + 0.2f) rw = Mathf.Max(rw, 0.6f);
                    // keep sand soft
                    float sx = CoveShoreZ(x);
                    float dc = z - sx;
                    if (x > 9.5f && dc > -1f && dc < 13.5f && h > CoastSeaY - 0.4f && h < -4.9f) rw *= 0.25f;
                    return rw;
                }
            }, terrainMat, false, true);

            // --- mown turf court + edging
            var turfMat = MatLib.Terrain("coast:turf", "turf_court", "detail_rock", 0.78f, 0.112f, 0.08f, 1.0f, 0.05f, 0.22f, 1f, 0.07f, 0.95f, 0.95f);
            AddTurfCourt(root, "coast", turfMat, Hex("6E944A"));
            AddCourtEdging(root, props);

            // --- ocean: layered sunset water with sun glitter path, whitecaps & cove surf
            var oceanMat = MatLib.Ocean("coast",
                C(0.008f, 0.075f, 0.19f), C(0.05f, 0.46f, 0.52f), C(0.12f, 0.34f, 0.74f), C(0.96f, 0.58f, 0.34f), C(0.98f, 0.66f, 0.44f),
                C(1.0f, 0.80f, 0.48f), C(0.98f, 0.95f, 0.90f), -sunToward, new Vector2(24f, 24f),
                1f, 1f, 0.64f, 12f, 185f, 1.05f, 0.30f, 79f, 22f, 70f, 130f, 1.0f, 1.25f);
            MeshFactory.FromMesh("Ocean", root, MeshFactory.OceanMesh(1500f, 940f, 170, 112), oceanMat, new Vector3(0f, seaY, 320f), null, null, false, false);
            rt.oceanMat = oceanMat; rt.oceanBaseY = seaY;

            // --- rail fence + marram grasses + rocks along the clifftop rim
            for (int i = 0; i < 6; i++)
            {
                float x = -12f + i * 3.0f;
                Place(root, "fence_rail", props, new Vector3(x, 0f, 8.82f), ((i % 2 == 0) ? 1.5f : -1.5f), 1.0f, i >= 1 && i <= 5);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Place(root, "fence_rail", props, new Vector3(s * 5.12f, 0f, 1.15f), 90f, 1.0f, true);
                Place(root, "fence_rail", props, new Vector3(s * 5.12f, 0f, 4.08f), 90f, 1.0f, s < 0);
            }
            var rnd = new System.Random(41);
            for (int i = 26; i >= 0; i--)
            {
                float x = -14f + (float)rnd.NextDouble() * 20f;
                float e = CoastEdgeZ(x);
                float z = e - 0.35f - (float)rnd.NextDouble() * 1.15f;
                if (z < 7.8f) z = 7.8f + (float)rnd.NextDouble() * 0.6f;
                if (x > -8.2f && x < -5.0f && z > 7.0f) continue; // keep signpost spot clear
                float sc = 0.8f + (float)rnd.NextDouble() * 0.7f;
                Place(root, "grass_tuft", props, new Vector3(x, CoastH(x, z) - 0.02f, z), (float)rnd.NextDouble() * 360f, sc, false);
            }
            Place(root, "rocks", props, new Vector3(-7.9f, CoastH(-7.9f, 9.2f), 9.2f), 25f, 1.05f, true);
            Place(root, "rocks", props, new Vector3(-11.8f, CoastH(-11.8f, 8.6f), 8.6f), 260f, 1.15f, false);
            Place(root, "rocks", props, new Vector3(6.0f, CoastH(6.0f, 7.0f), 7.0f), 150f, 0.85f, false);

            // --- coastal wildflowers tucked beside the court, fence & benches
            CoastFlowers(root, props);

            // --- wind-sculpted trees on the left headland + right corner
            Place(root, "tree_pine", props, new Vector3(-14.9f, CoastH(-14.9f, 4.6f) - 0.05f, 4.6f), 30f, 1.02f, true);
            Place(root, "tree_pine_b", props, new Vector3(-20.5f, CoastH(-20.5f, 7.6f) - 0.1f, 7.6f), 140f, 0.9f, true);
            Place(root, "tree_pine", props, new Vector3(-27.0f, CoastH(-27.0f, 10.6f) - 0.1f, 10.6f), 250f, 1.08f, true);
            Place(root, "tree_pine", props, new Vector3(7.45f, CoastH(7.45f, 0.8f) - 0.04f, 0.8f), 70f, 0.84f, true);
            Place(root, "tree_gold", props, new Vector3(-14.2f, CoastH(-14.2f, 8.4f) - 0.05f, 8.4f), 15f, 0.72f, true);
            Place(root, "bench", props, new Vector3(6.25f, 0f, 2.6f), -90f, 1.0f);
            Place(root, "bench", props, new Vector3(-6.25f, 0f, 2.6f), 90f, 1.0f);
            RoundTable(root, props, new Vector3(-8.9f, 0f, 4.6f));
            Place(root, "parasol", props, new Vector3(-8.9f, 0f, 4.6f), 42f, 1.0f, true);
            Place(root, "deck_chair", props, new Vector3(-9.8f, 0f, 3.85f), 58f, 1.0f, true);
            Place(root, "deck_chair", props, new Vector3(-8.0f, 0f, 4.0f), 105f, 1.0f, true);
            Place(root, "signpost", props, new Vector3(-6.7f, CoastH(-6.7f, 7.9f), 7.9f), 14f, 0.98f, true);

            // --- lighthouse islet + sea stacks across the bay + foam rings
            var islandMat = MatLib.Terrain("coast:rock", "detail_soft", "detail_rock", 0.78f, 0.12f, 0.10f, 0.85f, 0.16f, 0.20f, 1f, 0.08f, 0.95f, 0.95f);
            AddIsland(root, "LighthouseIslet", new Vector3(-20f, 0f, 66f), 11.6f, seaY + 3.15f, seaY - 2.6f, 3.7f, islandMat,
                H("79685B"), H("648C44"), 0.64f, 0.30f, 46, 0.52f);
            AddFoamRing(root, rt, new Vector3(-20f, seaY + 0.05f, 66f), 29f, 0.3f, 0.7f, 0.85f);
            Place(root, "lighthouse", props, new Vector3(-20f, seaY + 3.10f, 66f), 16f, 1.02f, true);

            // sea stacks in the bay
            AddIsland(root, "SeaStackA", new Vector3(-34.5f, 0f, 82f), 4.8f, seaY + 5.0f, seaY - 2.2f, 8.3f, islandMat, H("6A5C54"), H("628444"), 0.80f, 0f, 30, 0.62f);
            AddFoamRing(root, rt, new Vector3(-34.5f, seaY + 0.05f, 82f), 14.2f, 1.7f, 0.85f, 0.8f);
            AddIsland(root, "SeaStackB", new Vector3(52f, 0f, 96f), 5.4f, seaY + 6.4f, seaY - 2.2f, 4.4f, islandMat, H("6E6056"), H("628444"), 0.76f, 0f, 28, 0.56f);
            AddFoamRing(root, rt, new Vector3(52f, seaY + 0.05f, 96f), 15.5f, 2.9f, 0.8f, 0.75f);

            // --- sailboats heeling across the bay
            var boat1 = Place(root, "sailboat", props, new Vector3(7.5f, seaY - 0.02f, 88f), -38f, 1.7f, true);
            var boat2 = Place(root, "sailboat_b", props, new Vector3(29f, seaY - 0.02f, 91f), 148f, 1.35f, true);
            var boat3 = Place(root, "sailboat", props, new Vector3(-40f, seaY - 0.02f, 110f), 26f, 1.35f, false);
            if (boat1 != null) rt.bobs.Add(new ArenaRuntime.Bob { t = boat1.transform, basePos = boat1.transform.localPosition, yaw0 = -38f, amp = 0.14f, speed = 0.85f, phase = 0.4f, rollAmp = 4.5f, rollSpeed = 0.72f, pitchAmp = 1.5f });
            if (boat2 != null) rt.bobs.Add(new ArenaRuntime.Bob { t = boat2.transform, basePos = boat2.transform.localPosition, yaw0 = 148f, amp = 0.14f, speed = 0.7f, phase = 2.1f, rollAmp = 4.0f, rollSpeed = 0.62f, pitchAmp = 1.2f });
            if (boat3 != null) rt.bobs.Add(new ArenaRuntime.Bob { t = boat3.transform, basePos = boat3.transform.localPosition, yaw0 = 26f, amp = 0.12f, speed = 0.9f, phase = 4.2f, rollAmp = 3.6f, rollSpeed = 0.8f, pitchAmp = 1.2f });

            // cove beach huts + far pines on the headland
            float[,] huts = { { 15.6f, 92.2f, -14f }, { 20.8f, 93.9f, -3f }, { 26.0f, 96.2f, 7f } };
            for (int i = 0; i < huts.GetLength(0); i++)
                Place(root, "beach_hut", props, new Vector3(huts[i, 0], CoastH(huts[i, 0], huts[i, 1]), huts[i, 1]), huts[i, 2], 1.5f, false);
            float[,] farPines = { { 58f, 103f, 0.9f }, { 66f, 92f, 1.05f }, { 75f, 84f, 0.95f }, { 84f, 96f, 1.1f }, { 54f, 121f, 0.8f }, { 95f, 109f, 1.05f }, { 70f, 115f, 0.9f }, { 103f, 94f, 1.0f }, { 39f, 123f, 0.75f }, { 80f, 106f, 1.0f } };
            for (int i = 0; i < farPines.GetLength(0); i++)
            {
                float px = farPines[i, 0], pz = farPines[i, 1];
                Place(root, i % 3 == 1 ? "tree_pine_b" : "tree_pine", props, new Vector3(px, CoastH(px, pz) - 0.12f, pz), i * 53f, farPines[i, 2], false);
            }

            // --- gulls wheeling over the bay and around the lighthouse
            Color gullCol = new Color(0.97f, 0.96f, 0.93f, 1f);
            float[,] gullCfg = {
                { 6f, 26f, 50f, 22f, 2.2f, 0.22f, 0.2f, 1.6f }, { 6f, 28f, 50f, 15f, 3.0f, 0.26f, 2.1f, 1.35f }, { -16f, 22f, 52f, 13f, 1.8f, 0.24f, 4.0f, 1.5f },
                { -16f, 24f, 52f, 17f, 1.2f, 0.20f, 1.1f, 1.25f }, { 24f, 20f, 62f, 18f, 2.6f, 0.21f, 3.3f, 1.5f }, { 24f, 21f, 62f, 11f, 3.4f, 0.27f, 5.2f, 1.2f },
                { 0f, 34f, 80f, 30f, 3.8f, 0.15f, 0.7f, 1.7f }, { -30f, 30f, 74f, 20f, 3.0f, 0.18f, 2.6f, 1.45f }, { 38f, 26f, 74f, 16f, 2.0f, 0.23f, 4.6f, 1.3f }
            };
            for (int i = 0; i < gullCfg.GetLength(0); i++)
                AddBird(root, rt, "Gull" + i, new Vector3(gullCfg[i, 0], gullCfg[i, 1], gullCfg[i, 2]), gullCfg[i, 3], gullCfg[i, 4], gullCfg[i, 5], gullCfg[i, 6], gullCfg[i, 7], gullCol, 6.2f + (i % 3) * 0.6f, 12f);
            AddButterflies(root, rt, new[] {
                new Vector3(-3.8f, 0.78f, 8.5f), new Vector3(2.0f, 0.78f, 8.45f), new Vector3(5.6f, 0.78f, 6.0f), new Vector3(-4.9f, 0.74f, 2.9f), new Vector3(5.0f, 0.74f, 3.8f)
            }, 2, 47);
            // --- golden-hour atmosphere
            AddSunGlow(root, sunToward, 74f, new Color(1f, 0.78f, 0.48f, 1f), 0.9f);
            MakeDrifters(root, "SeaSpray", new Vector3(22f, seaY + 1.3f, 86f), new Vector3(36f, 2.2f, 12f), 9f, 0.9f, 2.2f, 5f, 8f, new Color(1f, 0.93f, 0.86f, 1f), new Color(1f, 0.98f, 0.94f, 1f), 0.3f, 0.20f);
            MakeDrifters(root, "GoldenPollen", new Vector3(0f, 2.4f, 4.5f), new Vector3(22f, 4.5f, 16f), 8f, 0.03f, 0.075f, 7f, 11f, new Color(1f, 0.90f, 0.62f, 1f), new Color(1f, 0.96f, 0.82f, 1f), 0.24f, 0.55f);
            rt.confetti = MakeConfetti(root, new Vector3(0f, 5.6f, 1.8f), new Vector3(11f, 0.5f, 9f), new Color(0.99f, 0.82f, 0.38f), new Color(0.95f, 0.97f, 0.93f));
            rt.probe = AddProbe(root, new Vector3(0f, 1.6f, 0.4f), 36f, 256, 170f);
            Finish(inst, def);
            return inst;
        }

        static void CoastFlowers(Transform root, Dictionary<string, Material> props)
        {
            string[] fl = { "flower_poppy", "flower_daisy", "flower_lupin_pink", "flower_buttercup", "flower_lupin", "flower_poppy" };
            // back rim drifts (left of the signpost area)
            for (int i = 0; i < 10; i++)
            {
                float x = 4.5f - i * 1.0f;
                float z = Mathf.Min(9.25f, CoastEdgeZ(x) - 0.55f) - 0.1f * (i % 2);
                Place(root, fl[i % fl.Length], props, new Vector3(x, CoastH(x, z), z), i * 49f, 0.84f + 0.1f * (i % 3), false);
            }
            // right corner along the cliff curve
            for (int i = 0; i < 5; i++)
            {
                float x = 5.35f + i * 0.42f;
                float z = 8.1f - i * 0.72f;
                if (z > CoastEdgeZ(x) - 0.5f) z = CoastEdgeZ(x) - 0.6f;
                Place(root, fl[(i + 2) % fl.Length], props, new Vector3(x, CoastH(x, z), z), i * 66f, 0.82f, false);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    float z = 6.3f - i * 1.15f;
                    Place(root, fl[(i + (s > 0 ? 1 : 3)) % fl.Length], props, new Vector3(s * (5.15f + 0.12f * (i % 2)), 0f, z), i * 53f, 0.86f, false);
                }
                Place(root, "flower_daisy", props, new Vector3(s * 6.55f, 0f, 1.25f), 20f, 0.95f, false);
                Place(root, "flower_poppy", props, new Vector3(s * 6.65f, 0f, 3.55f), 70f, 0.95f, false);
                Place(root, "flower_lupin_pink", props, new Vector3(s * 6.2f, 0f, 0.55f), 35f, 0.92f, false);
            }
        }

        // ==================================================================
        // 3. ALPINE PINES — Canadian Rockies clearing with lake + peaks
        // ==================================================================
        const float AlpineLakeY = -6.8f;

        static float LakeDist(float x, float z) // normalised elliptical distance from lake centre (1 = shore)
        {
            float dx = (x - 10f) / 86f, dz = (z - 86f) / 40f;
            float r = Mathf.Sqrt(dx * dx + dz * dz);
            float ang = Mathf.Atan2(dz, dx);
            r += 0.10f * Mathf.Sin(ang * 3f + 0.8f) + 0.06f * Mathf.Sin(ang * 5f + 2.6f) + (Fbm(Mathf.Cos(ang) * 2f + 5f, Mathf.Sin(ang) * 2f + 9f, 2) - 0.5f) * 0.16f;
            return r;
        }

        static float AlpineH(float x, float z)
        {
            float dcCourt = CourtDist(x, z, 10.5f, -11f, 9.2f);
            float dcCabin = RectDist(x, z, 5.2f, 16.8f, 5.0f, 19.0f);
            float dcFlat = Mathf.Min(dcCourt, dcCabin);
            float flat = 1f - Smooth(0f, 8.5f, dcFlat);
            // rolling meadow knoll around the clearing
            float meadow = -0.04f + (Fbm(x * 0.032f + 2f, z * 0.03f + 5f, 3) - 0.5f) * 1.9f * Smooth(4f, 18f, dcFlat);
            float h = meadow;
            // the clearing falls away behind the court into a broad valley with a turquoise lake
            float drop = Smooth(10f, 29f, z) * 6.1f;
            h -= drop * (1f - flat);
            float ld = LakeDist(x, z);
            h -= 8.6f * Smooth(1.22f, 0.66f, ld);
            // forested valley flanks rising left and right
            float flank = Smooth(34f, 150f, Mathf.Abs(x - 8f)) * (5f + 20f * Fbm(x * 0.012f + 7f, z * 0.012f + 3f, 3)) * Smooth(8f, 64f, z);
            flank *= 1f - 0.6f * Mathf.Clamp01(1f - ld);
            h += flank * 0.5f;
            // Rockies: jagged snow-capped peaks rising behind the far shore of the lake
            if (z > 150f)
            {
                float mz = Smooth(165f, 318f, z);
                float ridge = Ridged(x * 0.0062f + 1.3f, z * 0.0068f + 2.1f, 5);
                float ridge2 = Ridged(x * 0.0145f + 8.1f, z * 0.012f + 4.3f, 4);
                float saddle = Mathf.Exp(-((x - 2f) * (x - 2f)) / 6200f);
                float peaks = (ridge * 155f + ridge2 * 40f + 32f) * mz;
                peaks *= (1f - 0.62f * saddle * Smooth(0.15f, 0.75f, mz));
                // a second, higher distant range peeks between the near summits
                float farRange = Smooth(262f, 392f, z) * (Ridged(x * 0.0042f + 4.4f, z * 0.005f + 9.9f, 4) * 138f + 34f) * (1f - 0.30f * saddle);
                h += Mathf.Max(peaks, farRange * 0.95f);
            }
            // keep the clearing & cabin shelf level
            return Mathf.Lerp(h, -0.04f, flat);
        }

        static float AlpineSlope(float x, float z)
        {
            float e = 0.8f;
            float gx = (AlpineH(x + e, z) - AlpineH(x - e, z)) / (2f * e);
            float gz = (AlpineH(x, z + e) - AlpineH(x, z - e)) / (2f * e);
            return 1f / Mathf.Sqrt(1f + gx * gx + gz * gz);
        }

        static Color AlpineTint(float x, float z, float h)
        {
            float n = Fbm(x * 0.06f + 3f, z * 0.055f + 8f, 3);
            float n2 = Fbm(x * 0.12f + 11f, z * 0.11f + 2f, 3);
            float slope = AlpineSlope(x, z);
            float ld = LakeDist(x, z);
            // 1. meadow grass & deep pine-forest floor around the lake
            Color grassMeadow = Mix(H("52803A"), H("72964A"), n);
            grassMeadow = Mix(grassMeadow, H("8E9C52"), Smooth(0.55f, 0.88f, Fbm(x * 0.04f + 5f, z * 0.04f + 1f, 3)) * 0.45f);
            Color forestFloor = Mix(H("2C4E2F"), H("3F6238"), n2);
            float forestK = Smooth(1.95f, 1.12f, ld) * Smooth(22f, 42f, z) + Smooth(40f, 110f, Mathf.Abs(x - 8f)) * Smooth(10f, 46f, z) * 0.75f;
            forestK *= 1f - Smooth(4f, 18f, h);
            forestK = Mathf.Clamp01(forestK);
            Color col = Mix(grassMeadow, forestFloor, forestK);

            // 2. pebbly lake shore + shallow bed
            float shoreK = 1f - Smooth(0.93f, 1.07f, ld + (n2 - 0.5f) * 0.06f);
            if (shoreK > 0.01f)
            {
                Color shore = Mix(H("BFA986"), H("9E8C6E"), n2);
                if (h < AlpineLakeY - 0.1f) shore = Mix(shore, H("2A666E"), Smooth(AlpineLakeY - 0.1f, AlpineLakeY - 0.9f, h));
                col = Mix(col, shore, shoreK);
            }

            // 3. rock on steep slopes and high alpine ground
            float rockK = Smooth(0.88f, 0.70f, slope + (n2 - 0.5f) * 0.08f);
            rockK = Mathf.Max(rockK, Smooth(8f, 26f, h + (n - 0.5f) * 8f));
            Color rock = Mix(H("7A787F"), H("A29C9B"), n);
            rock = Mix(rock, H("56545D"), Smooth(0.5f, 0.9f, Fbm(x * 0.08f + 4f, z * 0.08f + 7f, 2)) * 0.55f);
            rock = Mix(rock, H("B09A90"), Smooth(36f, 92f, h) * 0.42f);
            col = Mix(col, rock, rockK);

            // 4. snow caps
            float snowLine = 36f + (Fbm(x * 0.02f + 9f, z * 0.02f + 3f, 3) - 0.45f) * 20f + (1f - slope) * 16f;
            float snowK = Smooth(snowLine - 3f, snowLine + 8f, h + (n - 0.5f) * 5f);
            Color snow = Mix(H("F8FAFF"), H("D2E0F2"), n);
            col = Mix(col, snow, snowK);

            // 5. gentle aerial perspective for far peaks
            float distK = Smooth(190f, 400f, z) * (0.04f + 0.16f * Smooth(40f, 110f, h));
            col = Mix(col, H("A3BEDC"), distK);
            return col;
        }

        static ArenaInstance BuildAlpine(Transform root, ArenaDef def, ArenaRuntime rt)
        {
            var inst = NewInst(def);
            inst.skyMat = SkyMat(def);
            AddSunAndFill(root, def, out Vector3 sunToward);
            var props = MatLib.PropMatMap(def.id);

            // --- terrain: clearing, forested valley, turquoise lake basin & snow-capped Rockies
            var terrainMat = MatLib.Terrain("alpine:terrain", "detail_soft", "detail_rock", 0.66f, 0.115f, 0.055f, 0.72f, 0.15f, 0.08f, 1f, 0.07f, 0.95f, 0.95f);
            TerrainFactory.Build("AlpineTerrain", root, new Spec
            {
                xMin = -360f, xMax = 360f, zMin = -60f, zMax = 420f, nx = 210, nz = 170,
                height = AlpineH, tint = (x, z, h) => AlpineTint(x, z, h),
                rockWeight = (x, z, h) =>
                {
                    float slope = AlpineSlope(x, z);
                    float rw = Smooth(0.88f, 0.7f, slope);
                    rw = Mathf.Max(rw, Smooth(8f, 28f, h));
                    return rw;
                }
            }, terrainMat, false, true);

            // --- mown turf court + edging
            var turfMat = MatLib.Terrain("alpine:turf", "turf_court", "detail_rock", 0.68f, 0.112f, 0.08f, 1.0f, 0.05f, 0.22f, 1f, 0.07f, 0.95f, 0.95f);
            AddTurfCourt(root, "alpine", turfMat, Hex("6E944A"));
            AddCourtEdging(root, props);

            // --- turquoise alpine lake
            var lakeMat = MatLib.Ocean("alpine:lake",
                C(0.008f, 0.25f, 0.36f), C(0.02f, 0.56f, 0.60f), C(0.10f, 0.34f, 0.78f), C(0.42f, 0.68f, 0.93f), def.fogColor,
                C(1f, 0.95f, 0.82f), C(0.92f, 0.97f, 1f), -sunToward, new Vector2(-400f, 8f),
                1f, 0.85f, 0.06f, 3.0f, 150f, 0f, 0.03f, 0f, 10f, -400f, -200f, 1f, 1.25f);
            MeshFactory.FromMesh("AlpineLake", root, MeshFactory.OceanMesh(204f, 104f, 66, 42), lakeMat, new Vector3(10f, AlpineLakeY, 86f), null, null, false, false);
            rt.oceanMat = lakeMat; rt.oceanBaseY = AlpineLakeY;

            // --- pine forest: near framing pines, flank forest, far slopes
            AlpineForest(root, props);

            // --- split-rail fences along court sides & back-left/right
            for (int s = -1; s <= 1; s += 2)
            {
                Place(root, "fence_rail", props, new Vector3(s * 5.14f, 0f, 1.15f), 90f, 1.0f, true);
                Place(root, "fence_rail", props, new Vector3(s * 5.14f, 0f, 4.08f), 90f, 1.0f, false);
            }
            Place(root, "fence_rail", props, new Vector3(-6.2f, 0f, 8.3f), 0f, 1.0f, true);
            Place(root, "fence_rail", props, new Vector3(-3.2f, 0f, 8.3f), 0f, 1.0f, false);
            Place(root, "fence_rail", props, new Vector3(6.2f, 0f, 8.3f), 0f, 1.0f, true);
            Place(root, "fence_rail", props, new Vector3(9.2f, 0f, 8.3f), 0f, 1.0f, false);

            // --- log cabin with warm windows, chimney smoke & firewood
            var cabin = Place(root, "cabin", props, new Vector3(11.3f, AlpineH(11.3f, 15.6f) - 0.02f, 15.6f), -28f, 1.02f, true);
            var cabinLight = new GameObject("CabinWindowGlow");
            cabinLight.transform.SetParent(root, false);
            cabinLight.transform.localPosition = new Vector3(9.4f, 1.95f, 12.9f);
            var cl = cabinLight.AddComponent<Light>();
            cl.type = LightType.Point; cl.color = new Color(1f, 0.68f, 0.34f); cl.intensity = 3.6f; cl.range = 7.5f; cl.shadows = LightShadows.None;
            Transform smokeAnchor = cabin != null ? FindDeep(cabin.transform, "SmokeAnchor") : null;
            Vector3 smokePos = smokeAnchor != null ? smokeAnchor.position : new Vector3(10.1f, 5.6f, 16.0f);
            if (smokeAnchor == null) Debug.LogWarning("[Arena] cabin SmokeAnchor not found, using fallback position");
            MakeSmoke(root, "ChimneySmoke", smokePos, 14f, 0.34f, 0.62f, new Color(0.88f, 0.89f, 0.92f), 0.50f, 0.62f, 7.5f, 0.42f);
            Place(root, "firewood", props, new Vector3(7.3f, AlpineH(7.3f, 11.4f), 11.4f), 62f, 0.95f, true);

            // --- wildflower drifts, rocks, grass
            AlpineFlowers(root, props);

            // --- furniture & camp details
            Place(root, "bench", props, new Vector3(6.4f, 0f, 2.35f), -90f, 1.0f, true);
            Place(root, "bench", props, new Vector3(-6.2f, 0f, 2.35f), 90f, 1.0f, true);
            Place(root, "lamp_post", props, new Vector3(-5.55f, 0f, 6.6f), 0f, 0.95f, true);
            Place(root, "lamp_post", props, new Vector3(5.55f, 0f, 6.6f), 0f, 0.95f, true);
            Place(root, "signpost", props, new Vector3(4.25f, 0f, 8.35f), 0f, 1.0f, true);
            Place(root, "rocks", props, new Vector3(-6.9f, AlpineH(-6.9f, 7.25f), 7.25f), 20f, 0.85f, true);
            Place(root, "rocks", props, new Vector3(6.9f, AlpineH(6.9f, 7.55f), 7.55f), 190f, 0.72f, true);
            Place(root, "rocks", props, new Vector3(-8.4f, 0f, 5.2f), 80f, 0.6f, false);
            Vector3[] tufts = { new Vector3(-8.0f, 0f, 8.9f), new Vector3(-5.55f, 0f, 0.2f), new Vector3(5.55f, 0f, 0.2f), new Vector3(-5.6f, 0f, 5.9f), new Vector3(5.6f, 0f, 5.9f), new Vector3(11.4f, 0f, 8.6f), new Vector3(-10.9f, 0f, 5.4f), new Vector3(-11.5f, 0f, 9.8f) };
            for (int i = 0; i < tufts.Length; i++) Place(root, "grass_tuft", props, new Vector3(tufts[i].x, AlpineH(tufts[i].x, tufts[i].z), tufts[i].z), i * 63f, 1.0f + 0.12f * (i % 3), false);

            // --- eagles soaring above the lake + butterflies over the wildflowers
            Color eagleCol = new Color(0.17f, 0.14f, 0.12f, 1f);
            AddBird(root, rt, "Eagle0", new Vector3(6f, 28f, 88f), 32f, 7f, 0.13f, 0.4f, 2.6f, eagleCol, 3.6f, 10f);
            AddBird(root, rt, "Eagle1", new Vector3(4f, 24f, 80f), 22f, 5f, 0.17f, 2.2f, 2.1f, eagleCol, 4.1f, 10f);
            AddBird(root, rt, "Eagle2", new Vector3(18f, 30f, 96f), 38f, 9f, 0.11f, 4.1f, 2.9f, eagleCol, 3.3f, 10f);
            AddBird(root, rt, "Eagle3", new Vector3(-8f, 22f, 70f), 18f, 4f, 0.19f, 5.3f, 1.9f, eagleCol, 4.4f, 10f);
            AddButterflies(root, rt, new[] {
                new Vector3(-4.2f, 0.78f, 8.45f), new Vector3(3.2f, 0.78f, 8.45f), new Vector3(-5.2f, 0.74f, 6.0f), new Vector3(5.4f, 0.74f, 4.6f), new Vector3(-7.2f, 0.76f, 3.2f)
            }, 2, 59);
            // --- atmosphere: clear mountain light, drifting motes, valley mist wisps, confetti, probe
            MakeDrifters(root, "MountainMotes", new Vector3(0f, 2.6f, 4.5f), new Vector3(24f, 5f, 18f), 8f, 0.03f, 0.075f, 7f, 12f, new Color(1f, 0.98f, 0.90f, 1f), new Color(1f, 1f, 0.96f, 1f), 0.2f, 0.5f);
            MakeDrifters(root, "ValleyMist", new Vector3(10f, AlpineLakeY + 1.6f, 86f), new Vector3(130f, 1.8f, 36f), 3.5f, 7f, 14f, 10f, 16f, new Color(0.88f, 0.94f, 1f, 1f), new Color(0.98f, 0.99f, 1f, 1f), 0.2f, 0.13f);
            rt.confetti = MakeConfetti(root, new Vector3(0f, 5.6f, 1.8f), new Vector3(11f, 0.5f, 9f), new Color(0.99f, 0.84f, 0.40f), new Color(0.98f, 0.96f, 0.88f));
            rt.probe = AddProbe(root, new Vector3(0f, 1.6f, 0.4f), 36f, 256, 170f);
            Finish(inst, def);
            return inst;
        }

        static void AlpineForest(Transform root, Dictionary<string, Material> props)
        {
            // hand-placed framing pines (near, casting shadows)
            float[,] nearPines =
            {
                { -13.6f, 13.4f, 0.84f, 20f }, { 16.4f, 11.2f, 0.80f, 140f }, { -16.4f, 17.8f, 1.0f, 75f }, { 20.4f, 17.6f, 0.96f, 220f },
                { -18.4f, 6.2f, 1.04f, 30f }, { 19.2f, 5.0f, 0.96f, 200f }, { -12.8f, 23.0f, 0.9f, 110f }, { 23.6f, 23.5f, 0.9f, 300f },
                { -18.4f, 24.5f, 1.08f, 60f }, { 15.0f, -3.8f, 0.92f, 90f }, { -13.8f, -4.6f, 0.96f, 270f }, { -24.5f, 14.2f, 1.10f, 160f },
                { 26.4f, 12.0f, 1.05f, 10f }, { -22.8f, 26.5f, 1.12f, 45f }, { 29.5f, 27.0f, 1.08f, 130f }
            };
            for (int i = 0; i < nearPines.GetLength(0); i++)
            {
                float px = nearPines[i, 0], pz = nearPines[i, 1];
                Place(root, i % 3 == 1 ? "tree_pine_b" : "tree_pine", props, new Vector3(px, AlpineH(px, pz) - 0.08f, pz), nearPines[i, 3], nearPines[i, 2], px * px + (pz - 4f) * (pz - 4f) < 700f);
            }
            Place(root, "tree_gold", props, new Vector3(-14.2f, AlpineH(-14.2f, 14.6f) - 0.05f, 14.6f), 30f, 0.64f, true);
            Place(root, "tree_birch", props, new Vector3(-11.9f, AlpineH(-11.9f, 10.8f), 10.8f), 120f, 0.74f, true);

            // mid-distance forest belts flanking the valley (no shadows), keeping the central lake + peak vista open
            var rnd = new System.Random(1234);
            int placed = 0, tries = 0;
            while (placed < 78 && tries < 900)
            {
                tries++;
                float x = (float)(rnd.NextDouble() * 2 - 1) * 112f + 8f;
                float z = 24f + (float)rnd.NextDouble() * 118f;
                if (RectDist(x, z, 5.2f, 16.8f, 5.0f, 19.0f) < 5f) continue;
                if (z < 22f && Mathf.Abs(x) < 12f) continue;
                if (Mathf.Abs(x - 1f) < 0.32f * (z + 4f)) continue; // central vista corridor
                float ld = LakeDist(x, z);
                if (ld < 1.20f) continue;
                float y = AlpineH(x, z);
                if (y > 9f || z > 146f) continue;
                if (y < -5.5f && ld < 1.45f) continue;
                if (ld < 1.12f) continue;
                float sc = (0.95f + (float)rnd.NextDouble() * 0.5f) * (1f + Mathf.Clamp01((z - 40f) / 150f) * 0.3f);
                bool far = z > 66f || Mathf.Abs(x - 8f) > 62f;
                string mdl = (placed % 7 == 3) ? "tree_gold" : (far ? "tree_pine_far" : ((placed % 3 == 0) ? "tree_pine_b" : "tree_pine"));
                if (placed % 7 == 3) { sc *= 0.72f; if (Mathf.Abs(x - 1f) < 0.42f * (z + 4f)) continue; }
                Place(root, mdl, props, new Vector3(x, y - 0.15f, z), (float)rnd.NextDouble() * 360f, sc, false);
                placed++;
            }
            // pines along the far shore of the lake (dark silhouettes against the peaks) + valley floor
            placed = 0; tries = 0;
            while (placed < 58 && tries < 800)
            {
                tries++;
                float x = (float)(rnd.NextDouble() * 2 - 1) * 120f + 8f;
                float z = 116f + (float)rnd.NextDouble() * 44f;
                float ld = LakeDist(x, z);
                if (ld < 1.14f || ld > 1.85f) continue;
                float y = AlpineH(x, z);
                if (y > 4f || y < -6.4f) continue;
                float sc = 1.05f + (float)rnd.NextDouble() * 0.7f;
                Place(root, placed % 3 == 0 ? "tree_pine_far" : "tree_pine", props, new Vector3(x, y - 0.25f, z), (float)rnd.NextDouble() * 360f, sc, false);
                placed++;
            }
        }

        static void AlpineFlowers(Transform root, Dictionary<string, Material> props)
        {
            string[] fl = { "flower_lupin", "flower_poppy", "flower_daisy", "flower_lupin_pink", "flower_buttercup", "flower_lupin" };
            string[] low = { "flower_daisy", "flower_poppy", "flower_buttercup" };
            for (int i = 0; i < 22; i++)
            {
                float x = -8.9f + i * 0.86f;
                if (Mathf.Abs(x) < 1.2f) continue; // open centre vista
                float z = 8.45f + 0.16f * Mathf.Sin(i * 1.4f) + 0.1f * (i % 2);
                if (x > 3.9f && x < 5.4f) continue;
                if (i % 3 == 0) { Place(root, "flower_lupin", props, new Vector3(x + 0.25f, AlpineH(x + 0.25f, 9.15f), 9.15f), i * 71f, 0.98f, false); continue; }
                Place(root, i % 3 == 1 ? low[(i / 3) % low.Length] : fl[(i + 3) % fl.Length], props, new Vector3(x, AlpineH(x, z), z), i * 42f, 0.88f + 0.1f * (i % 3), false);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 5; i++)
                {
                    float z = 6.25f - i * 1.2f;
                    string m = (i % 2 == 0) ? low[(i / 2 + (s > 0 ? 1 : 0)) % low.Length] : fl[(i + (s > 0 ? 3 : 1)) % fl.Length];
                    Place(root, m, props, new Vector3(s * (5.05f + 0.06f * i), 0f, z), i * 58f + s * 15f, 0.86f, false);
                }
                Place(root, "flower_lupin", props, new Vector3(s * 6.55f, 0f, 1.45f), 30f, 0.95f, false);
                Place(root, "flower_daisy", props, new Vector3(s * 6.7f, 0f, 3.55f), 95f, 0.95f, false);
                Place(root, "flower_poppy", props, new Vector3(s * 6.1f, 0f, 0.65f), 55f, 0.95f, false);
            }
            // wildflower meadow drifts beyond the fence (left & right of vista)
            for (int i = 0; i < 26; i++)
            {
                float x = -14f + i * 1.05f + 0.6f * Mathf.Sin(i * 2.1f);
                if (Mathf.Abs(x) < 2.2f) continue;
                float z = 10.9f + 1.1f * Mathf.Sin(i * 1.6f + 0.5f) + (i % 3) * 0.75f;
                if (x > 6.0f && z > 9.5f) continue; // keep cabin shelf clear
                Place(root, i % 2 == 0 ? low[(i / 2) % low.Length] : fl[(i + 1) % fl.Length], props, new Vector3(x, AlpineH(x, z), z), i * 67f, 0.9f + 0.16f * (i % 3), false);
            }
        }

        public static Dictionary<string, ArenaInstance> BuildAll(Transform parent)
        {
            var result = new Dictionary<string, ArenaInstance>();
            foreach (var def in GameData.Arenas)
            {
                var root = new GameObject("Arena_" + def.id);
                root.transform.SetParent(parent, false);
                var rt = root.AddComponent<ArenaRuntime>();
                ArenaInstance inst;
                if (def.id == "meadow") inst = BuildMeadow(root.transform, def, rt);
                else if (def.id == "coast") inst = BuildCoast(root.transform, def, rt);
                else inst = BuildAlpine(root.transform, def, rt);
                inst.rt = rt;
                inst.root = root;
                root.SetActive(false);
                result[def.id] = inst;
                Debug.Log($"[Arena] built {def.id} renderers={root.GetComponentsInChildren<Renderer>(true).Length} lights={root.GetComponentsInChildren<Light>(true).Length}");
            }
            return result;
        }
    }
}
