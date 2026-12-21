using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TableTennisHigh.EditorTools
{
    public class TTHAssetPostprocessor : AssetPostprocessor
    {
        static bool IsRepeatTex(string f)
        {
            return f.StartsWith("ground_") || f.StartsWith("turf_") || f.StartsWith("bark_") || f.StartsWith("canvas_") ||
                   f.StartsWith("wood_natural") || f.StartsWith("rock_") || f.StartsWith("hedge_") || f == "table_top_normal" ||
                   f.StartsWith("detail_") || f.StartsWith("sail_");
        }

        void OnPreprocessTexture()
        {
            string p = assetPath.Replace("\\", "/");
            if (p.Contains("/TableTennisHigh/Icons/"))
            {
                // Launcher / adaptive icon source layers: lossless, clamped, no mipmaps, keep alpha.
                var ii = (TextureImporter)assetImporter;
                ii.textureType = TextureImporterType.Default;
                ii.sRGBTexture = true;
                ii.alphaIsTransparency = true;
                ii.alphaSource = TextureImporterAlphaSource.FromInput;
                ii.mipmapEnabled = false;
                ii.wrapMode = TextureWrapMode.Clamp;
                ii.filterMode = FilterMode.Bilinear;
                ii.textureCompression = TextureImporterCompression.Uncompressed;
                ii.maxTextureSize = 2048;
                ii.npotScale = TextureImporterNPOTScale.None;
                return;
            }
            if (p.Contains("/Resources/Sprites/"))
            {
                var ti = (TextureImporter)assetImporter;
                string file = Path.GetFileNameWithoutExtension(p);
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.sRGBTexture = true;
                ti.filterMode = FilterMode.Bilinear;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.maxTextureSize = 2048;
                ti.spritePixelsPerUnit = 100f;
                ti.wrapMode = TextureWrapMode.Clamp;
                Vector4 border = Vector4.zero;
                if (file.StartsWith("ui_btn_") || file.StartsWith("ui_card") || file.StartsWith("ui_outline")) border = Vector4.one * 36;
                else if (file.StartsWith("ui_chip")) border = Vector4.one * 28;
                else if (file.StartsWith("ui_bar_")) border = Vector4.one * 10;
                else if (file == "ui_pill") border = Vector4.one * 48;
                else if (file.StartsWith("ui_stroke_r"))
                {
                    int r; int.TryParse(file.Substring("ui_stroke_r".Length), out r); border = Vector4.one * Mathf.Min(60, r + 8);
                }
                else if (file.StartsWith("ui_r"))
                {
                    int r; int.TryParse(file.Substring("ui_r".Length), out r); border = Vector4.one * Mathf.Min(60, r + 8);
                }
                ti.spriteBorder = border;
                if (file == "ui_shadow") ti.spriteBorder = Vector4.one * 72;
                return;
            }
            if (p.Contains("/Resources/Textures/"))
            {
                var ti = (TextureImporter)assetImporter;
                string file = Path.GetFileNameWithoutExtension(p);
                string ext = Path.GetExtension(p).ToLower();
                bool hdr = file.StartsWith("sky_") || ext == ".hdr" || ext == ".exr";
                bool normal = file.EndsWith("_normal") || file.Contains("_nor");
                bool alpha = file.StartsWith("leaf_") || file.StartsWith("pine_") || file.StartsWith("fx_") || file.StartsWith("foam_") || file.StartsWith("sun_");
                ti.maxTextureSize = 4096;
                ti.anisoLevel = 8;
                ti.mipmapEnabled = true;
                ti.filterMode = FilterMode.Bilinear;
                if (hdr)
                {
                    ti.textureType = TextureImporterType.Default;
                    ti.sRGBTexture = false;
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                    ti.maxTextureSize = 4096;
                    ti.alphaSource = TextureImporterAlphaSource.None;
                }
                else if (normal)
                {
                    ti.textureType = TextureImporterType.NormalMap;
                    ti.sRGBTexture = false;
                    ti.wrapMode = IsRepeatTex(file) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                }
                else
                {
                    ti.textureType = TextureImporterType.Default;
                    ti.sRGBTexture = true;
                    ti.wrapMode = IsRepeatTex(file) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                    ti.alphaIsTransparency = alpha;
                    ti.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                }
                return;
            }
        }

        void OnPreprocessAudio()
        {
            string p = assetPath.Replace("\\", "/");
            if (!p.Contains("/Resources/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            string file = Path.GetFileNameWithoutExtension(p);
            var s = ai.defaultSampleSettings;
            if (file.StartsWith("amb_") || file.StartsWith("music_"))
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.72f;
            }
            else
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.ADPCM;
                s.quality = 0.8f;
            }
            ai.defaultSampleSettings = s;
            ai.forceToMono = false;
            ai.loadInBackground = file.StartsWith("amb_") || file.StartsWith("music_");
        }

        void OnPreprocessModel()
        {
            string p = assetPath.Replace("\\", "/");
            if (!p.Contains("/Resources/Models/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importBlendShapes = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.isReadable = false;
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.CalculateMikk;
            mi.generateSecondaryUV = false;
        }
    }

    public static class TTHBuilder
    {
        const string Root = "Assets/TableTennisHigh";
        const string ScenePath = "Assets/Scenes/Main.unity";

        public static void BuildAll()
        {
            Debug.Log("[TTHBuilder] ===== BuildAll =====");
            Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.Refresh();
            SetupPlayerSettings();
            bool skipReimport = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-tthnoreimport") >= 0;
            if (skipReimport) { AssetDatabase.Refresh(); Debug.Log("[TTHBuilder] re-import skipped (fast code iteration)"); }
            else ReimportResources();
            SetupPipeline();
            CreatePostProfile();
            CreateScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TTHBuilder] ===== BuildAll complete =====");
        }

        static void SetupPlayerSettings()
        {
            PlayerSettings.companyName = "Innovate Labs";
            PlayerSettings.productName = "Table Tennis Choppers";
            PlayerSettings.bundleVersion = "1.0.0";            // Play Store versionName
            PlayerSettings.Android.bundleVersionCode = 100;    // Play Store versionCode
            PlayerSettings.colorSpace = ColorSpace.Linear;
            try
            {
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
                PlayerSettings.allowedAutorotateToPortrait = false;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                PlayerSettings.allowedAutorotateToLandscapeLeft = true;
                PlayerSettings.allowedAutorotateToLandscapeRight = true;
            }
            catch (System.Exception e) { Debug.LogWarning("[TTHBuilder] orientation: " + e.Message); }
            try { PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.innovatelabs.tabletennischoppers"); } catch { }
            try { PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.innovatelabs.tabletennischoppers"); } catch { }
            try { PlayerSettings.SplashScreen.show = false; } catch { }
            try
            {
                PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
                PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.blitType = AndroidBlitType.Auto;
            }
            catch (System.Exception e) { Debug.LogWarning("[TTHBuilder] android settings: " + e.Message); }
            SetupAppIcons();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Applies the store icon (TableTennisHigh/Icons/) as the generic icon and as the Android
        /// adaptive icon (blurred blue backdrop + rounded art badge) for every density slot, so launchers
        /// never fall back to a Unity placeholder.</summary>
        static void SetupAppIcons()
        {
            var legacy = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Icons/app_icon_512.png");
            if (legacy == null) legacy = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Resources/Textures/app_icon_512.png");
            try
            {
                if (legacy != null) PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { legacy });
                else Debug.LogWarning("[TTHBuilder] app_icon_512 missing");
            }
            catch (System.Exception e) { Debug.LogWarning("[TTHBuilder] icon (generic): " + e.Message); }

            // Android 8.0+ (minSdk 26) always uses the adaptive icon; Legacy/Round slots are obsolete in Unity 6.
            try
            {
                NamedBuildTarget android = NamedBuildTarget.Android;
                var bg = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Icons/app_icon_adaptive_bg_432.png");
                var fg = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Icons/app_icon_adaptive_fg_432.png");
                if (bg != null && fg != null)
                {
                    var slots = PlayerSettings.GetPlatformIcons(android, AndroidPlatformIconKind.Adaptive);
                    for (int i = 0; i < slots.Length; i++) { slots[i].SetTexture(bg, 0); slots[i].SetTexture(fg, 1); }
                    PlayerSettings.SetPlatformIcons(android, AndroidPlatformIconKind.Adaptive, slots);
                    Debug.Log("[TTHBuilder] Android adaptive icons set: slots=" + slots.Length + " layers=" + (slots.Length > 0 ? slots[0].maxLayerCount : 0));
                }
                else Debug.LogWarning("[TTHBuilder] adaptive icon layers missing");
            }
            catch (System.Exception e) { Debug.LogWarning("[TTHBuilder] icon (Android adaptive): " + e.Message); }
            // Android 8.0+ (minSdk 26) always uses the adaptive icon; the legacy Round slot is obsolete in Unity 6.
        }

        /// <summary>Re-imports just the texture resources (fast asset-rule iteration without a full build).</summary>
        public static void ReimportTextures()
        {
            AssetDatabase.Refresh();
            int n = 0;
            foreach (var f in Directory.GetFiles(Root + "/Resources/Textures", "*", SearchOption.TopDirectoryOnly))
            {
                if (f.EndsWith(".meta")) continue;
                string ap = f.Replace("\\", "/");
                if (AssetImporter.GetAtPath(ap) != null) { AssetDatabase.ImportAsset(ap, ImportAssetOptions.ForceUpdate); n++; }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[TTHBuilder] textures re-imported: " + n);
        }

        static void ReimportResources()
        {
            string[] dirs = { Root + "/Resources/Textures", Root + "/Resources/Sprites", Root + "/Resources/Audio", Root + "/Resources/Models", Root + "/Resources/Fonts", Root + "/Resources/Shaders" };
            int n = 0;
            foreach (var d in dirs)
            {
                if (!Directory.Exists(d)) continue;
                foreach (var f in Directory.GetFiles(d, "*", SearchOption.AllDirectories))
                {
                    if (f.EndsWith(".meta")) continue;
                    string ap = f.Replace("\\", "/");
                    var imp = AssetImporter.GetAtPath(ap);
                    if (imp != null)
                    {
                        AssetDatabase.ImportAsset(ap, ImportAssetOptions.ForceUpdate);
                        n++;
                    }
                }
            }
            Debug.Log("[TTHBuilder] re-imported " + n + " resource files");
        }

        static void SetupPipeline()
        {
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (rp == null) { Debug.LogError("[TTHBuilder] PC_RPAsset missing"); return; }
            GraphicsSettings.defaultRenderPipeline = rp;
            int levels = QualitySettings.names.Length;
            for (int i = 0; i < levels; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = rp;
                QualitySettings.vSyncCount = 1;
                QualitySettings.antiAliasing = 0;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            }
            QualitySettings.SetQualityLevel(Mathf.Min(levels - 1, 1), false);
            try
            {
                var so = new SerializedObject(rp);
                SetProp(so, "m_RequireDepthTexture", true);
                SetProp(so, "m_RequireOpaqueTexture", false);
                SetProp(so, "m_SupportsHDR", true);
                SetProp(so, "m_AdditionalLightsPerObjectLimit", 8);
                SetProp(so, "m_SoftShadowsSupported", true);
                SetProp(so, "m_MainLightShadowmapResolution", 2048);
                SetProp(so, "m_AdditionalLightsShadowmapResolution", 1024);
                SetProp(so, "m_ShadowDistance", 55f);
                SetProp(so, "m_ShadowCascadeCount", 3);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rp);
            }
            catch (System.Exception e) { Debug.LogWarning("[TTHBuilder] rp tweak: " + e.Message); }
            try
            {
                var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
                if (rd != null)
                {
                    rd.rendererFeatures.Clear();
                    EditorUtility.SetDirty(rd);
                    var so2 = new SerializedObject(rd);
                    var feats = so2.FindProperty("m_RendererFeatures");
                    if (feats != null) feats.ClearArray();
                    SetProp(so2, "m_RenderingMode", 0);
                    so2.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(rd);
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[TTHBuilder] renderer tweak: " + e.Message); }
            Debug.Log("[TTHBuilder] Pipeline set: " + (GraphicsSettings.defaultRenderPipeline != null) + " qualityLevels=" + levels);
        }

        static void SetProp(SerializedObject so, string name, object val)
        {
            var p = so.FindProperty(name);
            if (p == null) return;
            if (val is bool b) p.boolValue = b;
            else if (val is int i) p.intValue = i;
            else if (val is float f) p.floatValue = f;
        }

        static void CreatePostProfile()
        {
            string path = Root + "/Resources/TTHPostProfile.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var ca = ScriptableObject.CreateInstance<ColorAdjustments>();
            ca.name = "ColorAdjustments";
            ca.postExposure.Override(0.15f); ca.contrast.Override(10f); ca.saturation.Override(8f); ca.colorFilter.Override(Color.white); ca.hueShift.Override(0f);
            AddComp(profile, ca);

            var vg = ScriptableObject.CreateInstance<Vignette>();
            vg.name = "Vignette";
            vg.intensity.Override(0.12f); vg.smoothness.Override(0.45f); vg.rounded.Override(false); vg.color.Override(Color.black);
            AddComp(profile, vg);

            var wb = ScriptableObject.CreateInstance<WhiteBalance>();
            wb.name = "WhiteBalance";
            wb.temperature.Override(0f); wb.tint.Override(0f);
            AddComp(profile, wb);

            var grain = ScriptableObject.CreateInstance<FilmGrain>();
            grain.name = "FilmGrain";
            grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.07f); grain.response.Override(0.8f);
            AddComp(profile, grain);

            var tm = ScriptableObject.CreateInstance<Tonemapping>();
            tm.name = "Tonemapping";
            tm.mode.Override(TonemappingMode.ACES);
            AddComp(profile, tm);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            Debug.Log("[TTHBuilder] Post profile created with " + profile.components.Count + " components");
        }

        static void AddComp(VolumeProfile profile, VolumeComponent c)
        {
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            profile.components.Add(c);
            AssetDatabase.AddObjectToAsset(c, profile);
        }

        static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("GameApp");
            go.AddComponent<GameApp>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[TTHBuilder] Scene saved: " + ScenePath);
        }

        public static void BuildMac()
        {
            BuildAll();
            BuildPlayerMac();
        }

        /// <summary>Fast code-only iteration build: skips asset re-import and scene rebuild.</summary>
        public static void BuildMacFast()
        {
            AssetDatabase.Refresh();
            BuildPlayerMac();
        }

        static void BuildPlayerMac()
        {
            Directory.CreateDirectory("Builds/Mac");
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Mac/TableTennisChoppers.app",
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[TTHBuilder] Mac build result=" + report.summary.result + " size=" + report.summary.totalSize + " errors=" + report.summary.totalErrors);
        }

        // ------------------------------------------------------------------
        // Play Store release signing — upload key lives in gitignored Keystore/
        // ------------------------------------------------------------------
        const string ReleaseKeystorePath = "Keystore/tabletennischoppers-upload.keystore";
        const string ReleaseCredsPath = "Keystore/creds.txt";
        const string ReleaseKeyAlias = "tabletennischoppers";

        static void ApplyReleaseSigning()
        {
            // Secrets stay out of ProjectSettings.asset and version control: the keystore and
            // creds.txt ("storePass|keyPass") are read at build time from the gitignored Keystore/.
            string fullKs = Path.GetFullPath(ReleaseKeystorePath);
            if (!File.Exists(fullKs) || !File.Exists(ReleaseCredsPath))
                throw new System.Exception("Release signing material missing: " + ReleaseKeystorePath + " and " + ReleaseCredsPath + " are required (see the keystoreAlises repo).");
            var parts = File.ReadAllText(ReleaseCredsPath).Trim().Split('|');
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = fullKs;
            PlayerSettings.Android.keystorePass = parts[0];
            PlayerSettings.Android.keyaliasName = ReleaseKeyAlias;
            PlayerSettings.Android.keyaliasPass = parts.Length > 1 ? parts[1] : parts[0];
            Debug.Log("[TTHBuilder] Signing with upload keystore: " + ReleaseKeystorePath + " alias=" + ReleaseKeyAlias);
        }

        /// <summary>Signed Play Store release APK (versionName 1.0.0, versionCode 100, com.innovatelabs.tabletennischoppers).
        /// Unity -batchmode -nographics -projectPath . -buildTarget Android -executeMethod TableTennisHigh.EditorTools.TTHBuilder.BuildAndroidRelease -quit</summary>
        public static void BuildAndroidRelease() { BuildAndroidReleaseInternal(false); }

        /// <summary>Signed Play Store release AAB (same upload key, version and package as the release APK).</summary>
        public static void BuildAndroidReleaseBundle() { BuildAndroidReleaseInternal(true); }

        static void BuildAndroidReleaseInternal(bool appBundle)
        {
            SetupPlayerSettings();
            ApplyReleaseSigning();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = appBundle;
            Directory.CreateDirectory("Builds/Android");
            string ext = appBundle ? "aab" : "apk";
            string outPath = "Builds/Android/TableTennisChoppers-" + PlayerSettings.bundleVersion + "-release." + ext;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-buildOutput") outPath = args[i + 1];
            var opts = new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = outPath, target = BuildTarget.Android, options = BuildOptions.None };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[TTHBuilder] Release " + ext.ToUpper() + " result=" + report.summary.result + " size=" + report.summary.totalSize + " errors=" + report.summary.totalErrors + " -> " + outPath);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception("Release " + ext.ToUpper() + " build failed: " + report.summary.result + " errors=" + report.summary.totalErrors);
        }

        public static void BuildAndroid()
        {
            Directory.CreateDirectory("Builds/Android");
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Android/TableTennisChoppers.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[TTHBuilder] Android build result=" + report.summary.result + " size=" + report.summary.totalSize + " errors=" + report.summary.totalErrors);
        }

        public static void DumpInfo()
        {
            foreach (var path in new[] { "Assets/TableTennisHigh/Resources/Models/table.fbx", "Assets/TableTennisHigh/Resources/Models/paddle.fbx", "Assets/TableTennisHigh/Resources/Models/tree_oak.fbx", "Assets/TableTennisHigh/Resources/Models/bench.fbx" })
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) { Debug.Log("[Dump] missing " + path); continue; }
                Debug.Log("[Dump] " + path + " rootScale=" + go.transform.localScale + " rot=" + go.transform.localEulerAngles);
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                {
                    var mf = t.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        var m = mf.sharedMesh;
                        var mr = t.GetComponent<MeshRenderer>();
                        Debug.Log("[Dump]   " + t.name + " localScale=" + t.localScale + " rot=" + t.localEulerAngles + " pos=" + t.localPosition + " meshBounds=" + m.bounds + " subMats=" + (mr != null ? string.Join(",", System.Array.ConvertAll(mr.sharedMaterials, x => x != null ? x.name : "null")) : ""));
                    }
                }
            }
        }
    }
}
