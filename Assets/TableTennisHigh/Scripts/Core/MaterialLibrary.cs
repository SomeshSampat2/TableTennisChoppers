using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TableTennisHigh
{
    public static class MatLib
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Shader> shaderCache = new Dictionary<string, Shader>();
        static Texture2D whiteTex;

        public static void Init()
        {
            cache.Clear();
            texCache.Clear();
            shaderCache.Clear();
        }

        public static Texture2D Tex(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (texCache.TryGetValue(name, out var t)) return t;
            t = Resources.Load<Texture2D>("Textures/" + name);
            if (t == null) Debug.LogWarning("[MatLib] Missing texture: " + name);
            texCache[name] = t;
            return t;
        }

        public static Sprite Sprite(string path) => Resources.Load<Sprite>("Sprites/" + path);

        public static Texture2D White
        {
            get
            {
                if (whiteTex == null)
                {
                    whiteTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    whiteTex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
                    whiteTex.Apply();
                }
                return whiteTex;
            }
        }

        public static Shader Sh(string name)
        {
            if (shaderCache.TryGetValue(name, out var s)) return s;
            s = Resources.Load<Shader>("Shaders/TTH" + name);
            if (s == null) s = Shader.Find("TTH/" + name);
            if (s == null) Debug.LogWarning("[MatLib] Missing shader: TTH/" + name);
            shaderCache[name] = s;
            return s;
        }

        static Shader LitShader => Shader.Find("Universal Render Pipeline/Lit");

        public static Material Lit(string key, Color color, float smoothness = 0.4f, float metallic = 0f,
            string baseTex = null, string normalTex = null, string emissionTex = null, Color? emission = null,
            float emissionIntensity = 1f, Vector2? tiling = null, float normalScale = 1f, Texture wrapTex = null)
        {
            if (cache.TryGetValue("lit:" + key, out var m)) return m;
            m = new Material(LitShader);
            m.name = key;
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 1f);
            m.SetFloat("_Cull", 2f);
            m.SetFloat("_WorkflowMode", 1f);
            if (baseTex != null)
            {
                var t = Tex(baseTex);
                if (t != null) { m.SetTexture("_BaseMap", t); }
            }
            if (wrapTex != null) { m.SetTexture("_BaseMap", wrapTex); }
            if (tiling.HasValue) m.mainTextureScale = tiling.Value;
            if (normalTex != null)
            {
                var n = Tex(normalTex);
                if (n != null)
                {
                    m.SetTexture("_BumpMap", n);
                    m.SetFloat("_BumpScale", normalScale);
                    m.EnableKeyword("_NORMALMAP");
                }
            }
            if (emission.HasValue || emissionTex != null)
            {
                Color e = emission ?? Color.white;
                m.SetColor("_EmissionColor", e * emissionIntensity);
                if (emissionTex != null)
                {
                    var et = Tex(emissionTex);
                    if (et != null) m.SetTexture("_EmissionMap", et);
                }
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            cache["lit:" + key] = m;
            return m;
        }

        public static Material DoubleSided(string key, Color color, float smoothness = 0.35f, string baseTex = null, string normalTex = null, Vector2? tiling = null, float normalScale = 1f)
        {
            if (cache.TryGetValue("ds:" + key, out var m)) return m;
            m = Lit("ds:" + key, color, smoothness, 0f, baseTex, normalTex, null, null, 1f, tiling, normalScale);
            m.SetFloat("_Cull", 0f);
            m.doubleSidedGI = true;
            cache.Remove("lit:ds:" + key);
            cache["ds:" + key] = m;
            return m;
        }

        public static Material Cutout(string key, Color color, string baseTex, float smoothness = 0.16f, float cutoff = 0.36f, float alphaBoost = 1f)
        {
            if (cache.TryGetValue("cut:" + key, out var m)) return m;
            m = new Material(LitShader);
            m.name = key;
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 1f);
            m.SetFloat("_Cull", 0f);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", cutoff);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_WorkflowMode", 1f);
            m.SetOverrideTag("RenderType", "TransparentCutout");
            var t = Tex(baseTex);
            if (t != null) { m.SetTexture("_BaseMap", t); }
            m.SetFloat("_AlphaBoost", alphaBoost);
            m.renderQueue = 2450;
            m.doubleSidedGI = true;
            cache["cut:" + key] = m;
            return m;
        }


        public static Material GroundLook(string key, string baseTex, Vector2 tiling, Color tint, float brightness)
        {
            if (cache.TryGetValue("ground:" + key, out var m)) return m;
            m = new Material(Sh("Ground"));
            m.name = "ground_" + key;
            var t = Tex(baseTex);
            if (t != null) m.SetTexture("_BaseMap", t);
            m.SetTextureScale("_BaseMap", tiling);
            m.SetColor("_Color", tint);
            m.SetFloat("_Brightness", brightness);
            cache["ground:" + key] = m;
            return m;
        }

        public static Material Terrain(string key, string baseTex, string rockTex = "rock_diffuse", float brightness = 1f,
            float detailScale = 0.13f, float rockDetailScale = 0.085f, float detailStrength = 0.72f, float macroStrength = 0.20f,
            float detailSaturation = 0.35f, float shadowStrength = 1f, float sunWrap = 0.06f, float ambientBoost = 1f, float sunBoost = 1f)
        {
            string k = "ter:" + key;
            if (cache.TryGetValue(k, out var m)) return m;
            m = new Material(Sh("Terrain"));
            m.name = "ter_" + key;
            var t = Tex(baseTex);
            if (t != null) m.SetTexture("_BaseMap", t);
            var rt = Tex(rockTex);
            if (rt != null) m.SetTexture("_RockMap", rt);
            m.SetColor("_Color", Color.white);
            m.SetFloat("_Brightness", brightness);
            m.SetFloat("_DetailScale", detailScale);
            m.SetFloat("_RockDetailScale", rockDetailScale);
            m.SetFloat("_DetailStrength", detailStrength);
            m.SetFloat("_MacroScale", 0.021f);
            m.SetFloat("_MacroStrength", macroStrength);
            m.SetFloat("_DetailSaturation", detailSaturation);
            m.SetFloat("_ShadowStrength", shadowStrength);
            m.SetFloat("_SunWrap", sunWrap);
            m.SetFloat("_AmbientBoost", ambientBoost);
            m.SetFloat("_SunBoost", sunBoost);
            cache[k] = m;
            return m;
        }

        public static Material Foliage(string key, Color color, string baseTex, float cutoff = 0.34f, float gain = 1f,
            float wind = 0.06f, float windHeight = 0.09f, float windSpeed = 1.25f, float translucency = 0.5f,
            float ambientBoost = 1.1f, float sunBoost = 1f, float shadowStrength = 1f, float gradHeight = 0f, float gradDark = 0f)
        {
            string k = "fol:" + key;
            if (cache.TryGetValue(k, out var m)) return m;
            m = new Material(Sh("Foliage"));
            m.name = "fol_" + key;
            m.SetColor("_Color", color);
            m.SetFloat("_Cutoff", cutoff);
            m.SetFloat("_Gain", gain);
            m.SetFloat("_Wind", wind);
            m.SetFloat("_WindHeight", windHeight);
            m.SetFloat("_WindSpeed", windSpeed);
            m.SetFloat("_Translucency", translucency);
            m.SetFloat("_AmbientBoost", ambientBoost);
            m.SetFloat("_SunBoost", sunBoost);
            m.SetFloat("_ShadowStrength", shadowStrength);
            m.SetFloat("_GradHeight", gradHeight);
            m.SetFloat("_GradDark", gradDark);
            var t = Tex(baseTex);
            if (t != null) m.SetTexture("_BaseMap", t);
            cache[k] = m;
            return m;
        }

        public static Material Emissive(string key, Color color, float intensity = 2f, float smoothness = 0.4f)
        {
            return Lit("emit:" + key, color * 0.45f, smoothness, 0f, null, null, null, color, intensity);
        }

        public static Material SkyPanorama(string key, string hdrName, float exposure, float rotation, Color tint,
            float saturation = 1.1f, Color? hazeColor = null, float hazeStrength = 0.9f, float hazeStart = 8f, float hazeEnd = -1f)
        {
            if (cache.TryGetValue("sky:" + key, out var m)) return m;
            m = new Material(Sh("PanoramaSky"));
            m.name = "sky_" + key;
            var t = Tex(hdrName);
            if (t != null) m.SetTexture("_MainTex", t);
            m.SetFloat("_Exposure", exposure);
            m.SetFloat("_Rotation", rotation);
            m.SetColor("_Tint", tint);
            m.SetFloat("_Shoulder", 0.95f);
            m.SetFloat("_Compress", 1.06f);
            m.SetFloat("_Saturation", saturation);
            m.SetColor("_HazeColor", hazeColor ?? new Color(0.80f, 0.85f, 0.90f, 1f));
            m.SetFloat("_HazeStrength", hazeStrength);
            m.SetFloat("_HazeStart", hazeStart);
            m.SetFloat("_HazeEnd", hazeEnd);
            m.SetFloat("_GroundFade", 0.85f);
            cache["sky:" + key] = m;
            return m;
        }

        public static Material Ocean(string key, Color deep, Color shallow, Color zenith, Color horizon, Color fogHorizon, Color sun, Color foam,
            Vector3 sunDir, Vector3 coveCenter, float waveScale = 1f, float waveSpeed = 1f, float waveAmp = 0.55f, float chop = 7f,
            float glintPower = 220f, float shoreFoam = 1f, float foamAmount = 0.35f, float shoreZ = 34f, float shoreRange = 22f,
            float coveStartZ = 16f, float coveEndZ = 120f, float exposure = 1f, float specStrength = 1f)
        {
            if (cache.TryGetValue("ocean:" + key, out var m)) return m;
            m = new Material(Sh("Ocean"));
            m.name = "ocean_" + key;
            m.SetColor("_DeepColor", deep);
            m.SetColor("_ShallowColor", shallow);
            m.SetColor("_ZenithColor", zenith);
            m.SetColor("_HorizonColor", horizon);
            m.SetColor("_FogHorizon", fogHorizon);
            m.SetColor("_SunColor", sun);
            m.SetColor("_FoamColor", foam);
            m.SetVector("_SunDir", sunDir.normalized);
            m.SetFloat("_WaveScale", waveScale);
            m.SetFloat("_WaveSpeed", waveSpeed);
            m.SetFloat("_WaveAmp", waveAmp);
            m.SetFloat("_Chop", chop);
            m.SetFloat("_GlintPower", glintPower);
            m.SetFloat("_SpecStrength", specStrength);
            m.SetFloat("_Exposure", exposure);
            m.SetFloat("_ShoreZ", shoreZ);
            m.SetFloat("_ShoreRange", shoreRange);
            m.SetFloat("_ShoreX", coveCenter.x);
            m.SetFloat("_ShoreWidth", coveCenter.y);
            m.SetFloat("_ShoreFoam", shoreFoam);
            m.SetFloat("_FoamAmount", foamAmount);
            m.SetFloat("_DeepShallowZ0", coveStartZ);
            m.SetFloat("_DeepShallowZ1", coveEndZ);
            cache["ocean:" + key] = m;
            return m;
        }

        public static Material Glow(string key, Color color, float intensity, bool additive, string texture = null, float tiling = 1f)
        {
            if (cache.TryGetValue("glow:" + key, out var m)) return m;
            m = new Material(Sh("GlowParticle"));
            m.SetTexture("_MainTex", texture != null ? Tex(texture) : White);
            m.SetColor("_Color", color);
            m.SetFloat("_Intensity", intensity);
            m.SetFloat("_Additive", additive ? 1f : 0f);
            m.SetTextureScale("_MainTex", new Vector2(tiling, tiling));
            cache["glow:" + key] = m;
            return m;
        }

        public static Material GlowSprite(string key, Color color, float intensity, bool additive)
        {
            return Glow(key, color, intensity, additive, "fx_glow", 1f);
        }

        static string ColKey(Color c) => ColorUtility.ToHtmlStringRGBA(c);

        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h.StartsWith("#") ? h : "#" + h, out var c);
            return c;
        }

        // ------------------------------------------------------------------
        // Paddles
        // ------------------------------------------------------------------
        public static Material PaddleMat(string slot, PaddleDef def)
        {
            string key = "pd:" + def.id + ":" + slot;
            if (cache.TryGetValue(key, out var m)) return m;
            switch (slot)
            {
                case "RubberFront":
                    m = Lit(key, Color.white, 0.52f, 0.0f, def.texture, "rubber_normal", null, null, 1f, new Vector2(1, 1), 0.85f);
                    break;
                case "RubberBack":
                    m = Lit(key, Color.white, 0.56f, 0.0f, def.backTexture, "rubber_normal", null, null, 1f, new Vector2(1, 1), 0.85f);
                    break;
                case "BladeWood":
                    m = Lit(key, Color.white, 0.46f, 0.0f, "wood_blade", "wood_blade_normal", null, null, 1f, new Vector2(1, 1), 0.75f);
                    break;
                case "HandleWood":
                    m = Lit(key, Color.Lerp(Color.white, def.handle, 0.58f) * 1.06f, 0.48f, 0.0f, "wood_handle", "wood_handle_normal", null, null, 1f, new Vector2(1, 1), 0.65f);
                    break;
                case "HandleAccent":
                    m = Lit(key, def.accent * 0.85f, 0.56f, 0.45f, null, null, null, null, 1f);
                    break;
                case "HandleDark":
                    m = Lit(key, new Color(0.055f, 0.060f, 0.062f), 0.46f, 0.10f);
                    break;
                default:
                    m = Lit(key, Color.gray, 0.4f);
                    break;
            }
            cache[key] = m;
            return m;
        }

        public static Dictionary<string, Material> PaddleMatMap(PaddleDef def)
        {
            var map = new Dictionary<string, Material>();
            foreach (var slot in new[] { "RubberFront", "RubberBack", "BladeWood", "HandleWood", "HandleAccent", "HandleDark" })
                map[slot] = PaddleMat(slot, def);
            return map;
        }

        public static Material Resolve(Dictionary<string, Material> map, Material source, Material fallback)
        {
            if (source != null)
            {
                string n = source.name.Replace(" (Instance)", "").Trim();
                int dot = n.IndexOf('.');
                if (dot > 0) n = n.Substring(0, dot);
                if (map.TryGetValue(n, out var m)) return m;
                foreach (var kv in map)
                    if (n.StartsWith(kv.Key)) return kv.Value;
            }
            return fallback;
        }

        public static void RemapRenderer(Renderer r, Dictionary<string, Material> map, Material fallback = null)
        {
            if (r == null) return;
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = Resolve(map, mats[i], fallback ?? mats[i]);
            r.sharedMaterials = mats;
        }

        // ------------------------------------------------------------------
        // Table
        // ------------------------------------------------------------------
        public static Dictionary<string, Material> TableMatMap(string arenaId)
        {
            var def = GameData.GetArena(arenaId);
            var map = new Dictionary<string, Material>();
            // crisp championship-blue surface, subtly warmed per venue
            Color topTint = arenaId == "coast" ? new Color(0.97f, 1.0f, 0.99f) : (arenaId == "alpine" ? new Color(0.97f, 0.995f, 1.02f) : Color.white);
            // Clone the URP/Lit table surface so its GPU texture state is freshly bound (runtime-built materials otherwise keep a stale binding in player builds).
            map["TableTop"] = new Material(Lit("court_surface_v3:" + arenaId, topTint, 0.58f, 0.02f, "table_top", "table_top_normal", null, null, 1f, new Vector2(1, 1), 0.55f));
            map["TableFrame"] = Lit("tbl_frame", new Color(0.055f, 0.070f, 0.064f), 0.55f, 0.55f);
            map["Metal"] = Lit("tbl_metal", new Color(0.58f, 0.60f, 0.58f), 0.74f, 0.90f);
            map["Chrome"] = Lit("tbl_chrome", new Color(0.86f, 0.87f, 0.86f), 0.88f, 1.0f);
            map["RubberDark"] = Lit("tbl_rubber", new Color(0.025f, 0.026f, 0.028f), 0.22f, 0f);
            map["Accent"] = Lit("tbl_accent", new Color(0.88f, 0.68f, 0.32f), 0.64f, 0.78f);
            map["ApronPlate"] = Lit("tbl_plate", Color.white, 0.46f, 0.12f, "table_apron_plate");
            map["NetCord"] = Lit("tbl_netcord", new Color(0.15f, 0.22f, 0.18f), 0.34f, 0.0f, "canvas_linen", "canvas_linen_normal", null, null, 1f, new Vector2(5f, 5f), 0.7f);
            map["NetTape"] = Lit("tbl_tape", Color.white, 0.36f, 0.0f, "net_tape_canvas", "canvas_linen_normal", null, null, 1f, new Vector2(1f, 1f), 0.45f);
            map["NetTapePlain"] = Lit("tbl_tapeplain", new Color(0.94f, 0.92f, 0.86f), 0.32f, 0.0f, "canvas_linen", "canvas_linen_normal", null, null, 1f, new Vector2(3f, 3f), 0.4f);
            return map;
        }

        // ------------------------------------------------------------------
        // Cloth / sails / canopies (double-sided URP Lit with gentle backlit emission)
        // ------------------------------------------------------------------
        public static Material Cloth(string key, Color color, string baseTex = "sail_cloth", float emission = 0.26f, float smoothness = 0.28f, Vector2? tiling = null)
        {
            if (cache.TryGetValue("cloth:" + key, out var m)) return m;
            m = new Material(LitShader);
            m.name = "cloth_" + key;
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Surface", 0f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 1f);
            m.SetFloat("_Cull", 0f);
            m.SetFloat("_WorkflowMode", 1f);
            if (baseTex != null)
            {
                var t = Tex(baseTex);
                if (t != null) m.SetTexture("_BaseMap", t);
            }
            if (tiling.HasValue) m.mainTextureScale = tiling.Value;
            if (emission > 0f)
            {
                m.SetColor("_EmissionColor", new Color(color.r * emission, color.g * emission, color.b * emission, 1f));
                m.EnableKeyword("_EMISSION");
            }
            m.doubleSidedGI = true;
            cache["cloth:" + key] = m;
            return m;
        }

        // ------------------------------------------------------------------
        // Nature props
        // ------------------------------------------------------------------
        public static Dictionary<string, Material> PropMatMap(string arenaId)
        {
            var map = new Dictionary<string, Material>();
            // ---- bark & foliage (URP foliage shader: real lighting, shadows, wind, translucency)
            map["BarkOak"] = Lit("prop_barkoak", Color.white, 0.16f, 0f, "bark_oak", "bark_oak_normal", null, null, 1f, new Vector2(1f, 1f), 0.95f);
            map["BarkBirch"] = Lit("prop_barkbirch", new Color(0.96f, 0.94f, 0.90f), 0.22f, 0f, "bark_birch", null, null, null, 1f, new Vector2(1f, 1f), 0.5f);
            map["BarkPine"] = Lit("prop_barkpine", new Color(0.82f, 0.74f, 0.66f), 0.16f, 0f, "bark_pine", "bark_pine_normal", null, null, 1f, new Vector2(1f, 1f), 0.95f);
            map["LeavesOak"] = Foliage("oak", new Color(0.50f, 0.64f, 0.47f), "leaf_oak", 0.30f, 0.98f, 0.105f, 0.085f, 1.25f, 0.40f, 0.95f, 0.88f, 1.0f);
            map["LeavesBirch"] = Foliage("birch", new Color(0.54f, 0.66f, 0.50f), "leaf_birch", 0.30f, 0.96f, 0.13f, 0.085f, 1.35f, 0.40f, 0.95f, 0.88f, 1.0f);
            map["LeavesGold"] = Foliage("gold", new Color(0.66f, 0.60f, 0.52f), "leaf_gold", 0.30f, 0.96f, 0.105f, 0.085f, 1.25f, 0.40f, 0.95f, 0.88f, 1.0f);
            map["LeavesPine"] = Foliage("pine", new Color(0.48f, 0.66f, 0.52f), "pine_needles", 0.24f, 0.95f, 0.055f, 0.060f, 1.15f, 0.32f, 1.0f, 0.95f, 1.0f);
            map["GrassBlade"] = Foliage("grassblade", new Color(0.56f, 0.64f, 0.35f), null, 0.10f, 1.18f, 0.13f, 0.9f, 1.5f, 0.42f, 0.95f, 0.92f, 1.0f, 0.95f, 0.42f);
            map["HedgeLeaf"] = Lit("prop_hedge", Color.white, 0.18f, 0f, "hedge_leaf", "hedge_leaf_normal", null, null, 1f, new Vector2(1, 1), 1.15f);

            // ---- timber & metal
            map["WoodNatural"] = Lit("prop_woodnat", Color.white, 0.30f, 0f, "wood_natural", "wood_natural_normal", null, null, 1f, new Vector2(1f, 1f), 0.7f);
            map["WoodDark"] = Lit("prop_wooddark", new Color(0.54f, 0.44f, 0.36f), 0.28f, 0f, "wood_natural", "wood_natural_normal", null, null, 1f, new Vector2(1f, 1f), 0.8f);
            map["DeckWood"] = Lit("prop_deckwood", new Color(0.90f, 0.75f, 0.54f), 0.34f, 0f, "wood_natural", "wood_natural_normal", null, null, 1f, new Vector2(1f, 1f), 0.6f);
            map["MastWood"] = Lit("prop_mastwood", new Color(0.88f, 0.84f, 0.78f), 0.5f, 0.2f);
            map["MetalDark"] = Lit("prop_metaldark", new Color(0.055f, 0.060f, 0.056f), 0.52f, 0.55f);
            map["MetalWire"] = Lit("prop_metalwire", new Color(0.45f, 0.47f, 0.45f), 0.55f, 0.75f);
            map["Rope"] = Lit("prop_rope", new Color(0.62f, 0.52f, 0.36f), 0.15f);

            // ---- painted structures
            map["PavilionWhite"] = Lit("prop_pavwhite", new Color(0.92f, 0.90f, 0.83f), 0.36f);
            map["FenceWhite"] = Lit("prop_fencewhite", new Color(0.94f, 0.92f, 0.86f), 0.30f, 0f, "canvas_linen", "canvas_linen_normal", null, null, 1f, new Vector2(2, 2), 0.3f);
            map["RoofSlate"] = Lit("prop_roof", new Color(0.30f, 0.35f, 0.36f), 0.38f, 0.10f, "rock_diffuse", "rock_normal", null, null, 1f, new Vector2(2.5f, 2.5f), 0.45f);
            map["RoofSlateLight"] = Lit("prop_roofl", new Color(0.42f, 0.48f, 0.48f), 0.42f, 0.14f);
            map["RoofCabin"] = Lit("prop_roofcabin", new Color(0.44f, 0.17f, 0.12f), 0.42f, 0.22f);
            map["LighthouseWhite"] = Lit("prop_lhwhite", new Color(0.95f, 0.94f, 0.90f), 0.38f);
            map["LighthouseRed"] = Lit("prop_lhred", new Color(0.80f, 0.20f, 0.15f), 0.40f);
            map["Stone"] = Lit("prop_stone", new Color(0.82f, 0.80f, 0.76f), 0.18f, 0f, "rock_diffuse", "rock_normal", null, null, 1f, new Vector2(1.6f, 1.6f), 0.85f);
            map["Rock"] = Lit("prop_rock", new Color(0.86f, 0.84f, 0.80f), 0.16f, 0f, "rock_diffuse", "rock_normal", null, null, 1f, new Vector2(1, 1), 0.95f);
            map["SignBoard"] = Lit("prop_signboard", Color.white, 0.42f, 0.05f, "sign_board");
            map["PathGravel"] = Lit("prop_pathgravel", new Color(0.86f, 0.78f, 0.64f), 0.10f, 0f, "rock_diffuse", "rock_normal", null, null, 1f, new Vector2(4f, 4f), 0.7f);
            map["WaterStill"] = Lit("prop_waterstill", new Color(0.52f, 0.76f, 0.86f), 0.92f, 0.08f);

            // ---- glowing bits
            map["WindowGlow"] = Lit("prop_windglow", new Color(1.0f, 0.80f, 0.46f), 0.35f, 0f, null, null, null, new Color(1.0f, 0.66f, 0.28f), 1.5f);
            map["LampGlass"] = Lit("prop_lampglass", new Color(0.98f, 0.90f, 0.70f), 0.25f, 0f, null, null, null, new Color(1.0f, 0.76f, 0.42f), 1.1f);

            // ---- flowers & foliage blobs
            Material Pet(string k, string hex, float em = 0.20f) { var c = Hex(hex); return Lit("petal_" + k, c, 0.34f, 0f, null, null, null, c, em); }
            map["PetalRed"] = Pet("red", "D9342A");
            map["PetalOrange"] = Pet("orange", "F26A24");
            map["PetalYellow"] = Pet("yellow", "FFC92C");
            map["PetalWhite"] = Pet("white", "F7F2E6");
            map["PetalPink"] = Pet("pink", "F47FA8");
            map["PetalRose"] = Pet("rose", "E8547E");
            map["PetalPurple"] = Pet("purple", "7C4AC8");
            map["PetalLilac"] = Pet("lilac", "B58CE2");
            map["PetalCream"] = Pet("cream", "F7E8CA");
            map["FlowerCenter"] = Pet("center", "FFB01E", 0.28f);
            map["FlowerCenterDark"] = Lit("petal_centerdark", Hex("2C2230"), 0.5f);
            map["LeafGreen"] = Lit("petal_leafgreen", Hex("427E30"), 0.26f);
            map["Stem"] = Lit("petal_stem", Hex("33622A"), 0.24f);

            // ---- boats, sails, beach huts, canopies
            map["BoatHullWhite"] = Lit("prop_hullwhite", Hex("F0EEE6"), 0.42f, 0.04f);
            map["BoatHullNavy"] = Lit("prop_hullnavy", Hex("1C3452"), 0.40f, 0.05f);
            map["BoatCabin"] = Lit("prop_boatcabin", Hex("EDE8DC"), 0.40f, 0.03f);
            map["BoatStripeNavy"] = Lit("prop_stripnavy", Hex("1A3050"), 0.40f, 0.05f);
            map["BoatStripeRed"] = Lit("prop_stripered", Hex("B4342A"), 0.40f, 0.04f);
            map["FlagRed"] = Cloth("flag_red", Hex("D43A2A"), "canvas_linen", 0.3f, 0.25f, new Vector2(1, 1));
            map["SailMain"] = Cloth("sail_main", new Color(1f, 0.975f, 0.93f), "sail_cloth", 0.36f, 0.28f, new Vector2(1.6f, 1.6f));
            map["SailJib"] = Cloth("sail_jib", new Color(1f, 0.985f, 0.95f), "sail_cloth", 0.40f, 0.28f, new Vector2(1.4f, 1.4f));
            map["SailCoral"] = Cloth("sail_coral", new Color(0.95f, 0.50f, 0.34f), "sail_cloth", 0.34f, 0.28f, new Vector2(1.6f, 1.6f));
            map["CanopyCream"] = Cloth("canopy_cream", Hex("F3EAD3"), "canvas_linen", 0.18f, 0.26f, new Vector2(2, 2));
            map["CanopyGreen"] = Cloth("canopy_green", Hex("1F6050"), "canvas_linen", 0.10f, 0.26f, new Vector2(2, 2));
            map["CanopyCoral"] = Cloth("canopy_coral", Hex("E8685A"), "canvas_linen", 0.16f, 0.26f, new Vector2(2, 2));
            map["BeachHutCream"] = Lit("prop_hutcream", Hex("F2EAD6"), 0.34f);
            map["BeachHutCoral"] = Lit("prop_hutcoral", Hex("E4604E"), 0.36f);
            map["BeachHutTeal"] = Lit("prop_hutteal", Hex("2E8C96"), 0.36f);
            map["SailWhite"] = Cloth("sail_white", Hex("F2EEE2"), "canvas_linen", 0.22f, 0.28f, new Vector2(2, 2));
            return map;
        }
    }
}
