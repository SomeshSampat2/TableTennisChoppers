using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace TableTennisHigh
{
    public class GameApp : MonoBehaviour
    {
        public static GameApp I;
        public enum AppState { Menu, Playing }
        public AppState state = AppState.Menu;

        // world
        public Camera cam;
        public CameraRig camRig;
        public PostFXController post;
        public FxManager fx;
        public AudioManager audioMgr;
        public MatchController match;
        public Dictionary<string, ArenaInstance> arenas;
        public ArenaInstance currentArena;
        public TableInstance table;
        public FirstPersonRig playerRig;
        public OpponentPaddleRig oppRig;
        public Transform ballT;
        public TrailRenderer ballTrail;
        public MeshRenderer ballRenderer;
        // menu diorama gear (paddles + ball resting on the table — no characters anywhere)
        public GameObject menuDisplay;
        Transform menuPaddleP, menuPaddleO;
        GameObject menuBallGo;

        // ui
        public Canvas canvas;
        public MainMenuUI menuUI;
        public MatchHUD hud;
        // flow
        public OpponentDef currentOpp;
        public string currentArenaId = "";
        string previewOppId = "";
        bool forcePreview = false;
        public bool paused = false;
        public bool autoPlayMode = false;
        public bool muteAudio = false; // automated tests/captures always run silently; -tthmute also forces silence
        public float debugSpeed = 1f;
        public MenuScreen currentScreen = MenuScreen.Main;
        MatchResult autoMatchResult;

        readonly Dictionary<string, string> args = new Dictionary<string, string>();
        string shotMode = "", shotDir = "";
        float shotDelay = 4.5f;

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            ParseArgs();
            // Keep automated capture/test runs completely silent so they never disturb anyone nearby.
            AudioListener.volume = muteAudio ? 0f : 1f;
            AudioListener.pause = muteAudio;
            MatLib.Init();
            MeshFactory.ClearCache();
            SaveData.Load();
            UIFonts.Init();

            var am = new GameObject("AudioManager");
            am.transform.SetParent(transform, false);
            audioMgr = am.AddComponent<AudioManager>();
            audioMgr.Init();

            // camera
            var cgo = new GameObject("MainCamera");
            cgo.tag = "MainCamera";
            cgo.transform.SetParent(transform, false);
            cam = cgo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            // LDR post pipeline avoids an HDR tonemap/bloom artifact on Metal while keeping natural daytime colour.
            cam.allowHDR = false;
            cgo.AddComponent<AudioListener>();
            var cdata = cgo.AddComponent<UniversalAdditionalCameraData>();
            cdata.renderPostProcessing = true;
            cdata.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cdata.antialiasingQuality = AntialiasingQuality.High;
            cdata.renderShadows = true;
            cdata.requiresDepthTexture = true;
            camRig = cgo.AddComponent<CameraRig>();
            camRig.Init(cam);
            post = cgo.AddComponent<PostFXController>();
            post.Init();
            fx = cgo.AddComponent<FxManager>();
            fx.Init();

            // world
            arenas = ArenaBuilder.BuildAll(transform);
            var tablePrefab = Resources.Load<GameObject>("Models/table");
            var tableGo = Instantiate(tablePrefab);
            tableGo.name = "Table";
            tableGo.transform.SetParent(transform, false);
            table = new TableInstance();
            table.Setup(tableGo);

            // first-person player rig + floating rival paddle rig (only paddles are visible)
            var pgo = new GameObject("PlayerRig");
            pgo.transform.SetParent(transform, false);
            playerRig = pgo.AddComponent<FirstPersonRig>();
            playerRig.Init(cam);
            camRig.playerRig = playerRig;

            var ogo = new GameObject("OpponentRig");
            ogo.transform.SetParent(transform, false);
            oppRig = ogo.AddComponent<OpponentPaddleRig>();
            oppRig.Init();

            BuildBall();

            // menu diorama paddles laid on the table
            menuDisplay = new GameObject("MenuDisplay");
            menuDisplay.transform.SetParent(transform, false);
            var ballPrefab = Resources.Load<GameObject>("Models/ball");
            menuBallGo = Instantiate(ballPrefab);
            menuBallGo.name = "MenuBall";
            menuBallGo.transform.SetParent(menuDisplay.transform, false);
            foreach (var r in menuBallGo.GetComponentsInChildren<Renderer>(true)) { var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = MatLib.Lit("ballmat", Color.white, 0.38f, 0f, "ball"); r.sharedMaterials = mats; r.shadowCastingMode = ShadowCastingMode.On; }
            menuBallGo.transform.localPosition = new Vector3(0.05f, 0.760f + 0.028f, -0.08f);
            menuBallGo.transform.localScale = Vector3.one * 1.15f;

            match = gameObject.AddComponent<MatchController>();
            match.Init(playerRig, oppRig, table, fx, camRig, post, ballT, ballTrail, ballRenderer);
            match.onPoint = (w, title, sub) => { hud?.OnPoint(w, title, sub); };
            match.onNotice = (title, sub) => { hud?.OnNotice(title, sub); };
            match.onSmallNote = (text) => { hud?.OnSmallNote(text); };
            match.onScoreChanged = () => { if (hud != null && state == AppState.Playing) hud.UpdateHUD(match); };
            match.onMatchEnd = (res) => { autoMatchResult = res; hud?.OnMatchEnd(res); };

            BuildUI();
            Debug.Log("[GameApp] Awake complete. scene ready.");
        }

        void BuildUI()
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            es.transform.SetParent(transform, false);
            var cgo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(transform, false);
            canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = cgo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            menuUI = cgo.AddComponent<MainMenuUI>();
            menuUI.Init(this);
            hud = cgo.AddComponent<MatchHUD>();
            hud.Init(this, match);
        }

        void BuildBall()
        {
            var prefab = Resources.Load<GameObject>("Models/ball");
            var go = Instantiate(prefab);
            go.name = "Ball";
            go.transform.SetParent(transform, false);
            ballRenderer = go.GetComponentInChildren<MeshRenderer>();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = MatLib.Lit("ballmat", Color.white, 0.38f, 0f, "ball");
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.On;
            }
            ballT = go.transform;
            ballT.localScale = Vector3.one * 1.20f;
            ballTrail = go.AddComponent<TrailRenderer>();
            ballTrail.time = 0.20f;
            ballTrail.minVertexDistance = 0.022f;
            ballTrail.widthMultiplier = 0.072f;
            ballTrail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.45f, 0.62f), new Keyframe(1f, 0.02f));
            ballTrail.alignment = LineAlignment.View;
            ballTrail.textureMode = LineTextureMode.Stretch;
            ballTrail.shadowCastingMode = ShadowCastingMode.Off;
            ballTrail.receiveShadows = false;
            ballTrail.material = MatLib.Glow("balltrail_mat", new Color(1f, 0.97f, 0.90f), 0.85f, false, "fx_glow");
            ballTrail.startColor = new Color(1f, 0.97f, 0.90f, 0.8f);
            ballTrail.endColor = new Color(1f, 0.97f, 0.90f, 0f);
            ballTrail.emitting = false;
            go.SetActive(false);
        }

        // ==================================================================
        // menu diorama paddles
        // ==================================================================
        void SetupMenuDisplay(OpponentDef opp)
        {
            if (menuPaddleP != null) Destroy(menuPaddleP.gameObject);
            if (menuPaddleO != null) Destroy(menuPaddleO.gameObject);
            var pdef = GameData.Paddles[Mathf.Clamp(SaveData.D.equippedPaddle, 0, GameData.Paddles.Length - 1)];
            var odef = opp != null ? opp.Paddle : GameData.Paddles[1];
            menuPaddleP = PaddleModelFactory.Create(menuDisplay.transform, pdef);
            menuPaddleP.name = "MenuPlayerPaddle";
            menuPaddleP.localPosition = new Vector3(-0.30f, 0.7685f, -0.38f);
            menuPaddleP.localRotation = Quaternion.Euler(0f, 180f + 24f, 0f) * Quaternion.Euler(90f, 0f, 0f);
            menuPaddleP.localScale = Vector3.one * 1.14f;
            foreach (var r in menuPaddleP.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
            menuPaddleO = PaddleModelFactory.Create(menuDisplay.transform, odef);
            menuPaddleO.name = "MenuOpponentPaddle";
            menuPaddleO.localPosition = new Vector3(0.28f, 0.7685f, 0.10f);
            menuPaddleO.localRotation = Quaternion.Euler(0f, 20f, 0f) * Quaternion.Euler(90f, 0f, 0f);
            menuPaddleO.localScale = Vector3.one * 1.10f;
            foreach (var r in menuPaddleO.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
            if (menuBallGo != null) menuBallGo.transform.localPosition = new Vector3(0.08f, 0.760f + 0.028f, -0.10f);
        }

        // ==================================================================
        // args
        // ==================================================================
        void ParseArgs()
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length; i++)
            {
                if (!a[i].StartsWith("-tth")) continue;
                string key = a[i].Substring(4);
                string val = "1";
                int eq = key.IndexOf('=');
                if (eq >= 0) { val = key.Substring(eq + 1); key = key.Substring(0, eq); }
                else if (i + 1 < a.Length && !a[i + 1].StartsWith("-")) { val = a[++i]; }
                args[key.ToLower()] = val;
            }
            args.TryGetValue("shot", out shotMode);
            args.TryGetValue("out", out shotDir);
            if (args.TryGetValue("delay", out var d)) float.TryParse(d, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out shotDelay);
            if (args.TryGetValue("speed", out var sp)) float.TryParse(sp, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out debugSpeed);
            if (args.TryGetValue("auto", out var au)) autoPlayMode = au == "1" || au == "true";
            if (args.TryGetValue("reset", out var rs) && rs == "1") SaveData.ResetAll();
            if (args.ContainsKey("mute")) muteAudio = true;
            if (string.IsNullOrEmpty(shotMode)) shotMode = "";
            if (!string.IsNullOrEmpty(shotMode)) muteAudio = true; // all -tthshot test/capture modes are silent
        }

        string Arg(string k, string def = null) => args.TryGetValue(k, out var v) ? v : def;

        // ==================================================================
        // start / menu flow
        // ==================================================================
        void Start()
        {
            EnterMenu(MenuScreen.Main);
            if (!string.IsNullOrEmpty(shotMode)) StartCoroutine(ShotRoutine());
        }

        void EnterMenu(MenuScreen screen)
        {
            state = AppState.Menu;
            paused = false;
            forcePreview = true;
            previewOppId = "";
            Time.timeScale = 1f;
            if (match != null) match.StopMatch();
            audioMgr?.StopStinger();
            audioMgr?.DuckMusic(1f);
            if (ballT != null) ballT.gameObject.SetActive(false);
            playerRig?.ClearServeState(); playerRig?.SetVisible(false);
            oppRig?.ClearServeState(); oppRig?.SetVisible(false);
            if (menuDisplay != null) menuDisplay.SetActive(true);
            hud?.Hide();
            menuUI.Show(screen);
        }

        public void OpenScreen(MenuScreen screen) { if (state == AppState.Menu) menuUI.ShowScreen(screen); }

        public void OnScreenShown(MenuScreen screen)
        {
            currentScreen = screen;
            if (state != AppState.Menu) return;
            OpponentDef target = null;
            if (screen == MenuScreen.Main) target = GameData.GetOpponentByOrder(Mathf.Min(SaveData.D.careerIndex, GameData.CareerCount - 1));
            else if (screen == MenuScreen.Career) target = GameData.GetOpponentByOrder(Mathf.Clamp(menuUI.SelectedCareerOrder, 0, Mathf.Min(SaveData.D.careerIndex, GameData.CareerCount - 1)));
            else if (screen == MenuScreen.Quick) target = GameData.Opponents[Mathf.Clamp(menuUI.SelectedQuickIndex, 0, GameData.Opponents.Length - 1)];
            if (target != null)
            {
                bool force = forcePreview; forcePreview = false;
                if (force || previewOppId != target.id) PreviewOpponentInternal(target, force);
                else
                {
                    camRig.SetMenu(currentArena, true);
                    post.ApplyArena(currentArena, true);
                }
            }
        }

        public void PreviewOpponent(OpponentDef opp)
        {
            if (state != AppState.Menu || opp == null) return;
            PreviewOpponentInternal(opp, false);
        }

        void PreviewOpponentInternal(OpponentDef opp, bool forceArena)
        {
            currentOpp = opp;
            previewOppId = opp.id;
            if (menuDisplay != null) menuDisplay.SetActive(true);
            SetupMenuDisplay(opp);
            ApplyArena(opp.arenaId, true, forceArena);
            camRig.SetMenu(currentArena, true);
            if (ballT != null) ballT.gameObject.SetActive(false);
        }

        public void RefreshPlayerAppearance()
        {
            if (state != AppState.Menu) return;
            var opp = currentOpp ?? GameData.GetOpponentByOrder(Mathf.Min(SaveData.D.careerIndex, GameData.CareerCount - 1));
            currentOpp = opp;
            SetupMenuDisplay(opp);
        }

        void ApplyArena(string id, bool menu, bool force = false)
        {
            var def = GameData.GetArena(id);
            if (!force && currentArena != null && currentArenaId == id && currentArena.root.activeSelf)
            {
                table.ApplyArena(id);
                post.ApplyArena(currentArena, menu);
                return;
            }
            currentArenaId = id;
            foreach (var kv in arenas)
            {
                bool on = kv.Key == id;
                if (on) { kv.Value.root.SetActive(true); currentArena = kv.Value; }
                else if (kv.Value.root.activeSelf) kv.Value.root.SetActive(false);
            }
            var inst = currentArena;
            RenderSettings.skybox = inst.skyMat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = inst.fogColor;
            RenderSettings.fogDensity = inst.fogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            float ai = inst.ambientIntensity;
            RenderSettings.ambientSkyColor = inst.ambientSky * ai;
            RenderSettings.ambientEquatorColor = inst.ambientEq * ai;
            RenderSettings.ambientGroundColor = inst.ambientGround * ai;
            RenderSettings.reflectionIntensity = 1.0f;
            // shared lighting globals for the custom terrain / foliage / ocean shaders
            Vector3 sunToward = def.KeySunToward;
            Shader.SetGlobalVector("_TTHSunDir", new Vector4(sunToward.x, sunToward.y, sunToward.z, 0f));
            Shader.SetGlobalColor("_TTHSunColor", def.sunColor * def.sunIntensity);
            Shader.SetGlobalColor("_TTHAmbSky", inst.ambientSky * ai);
            Shader.SetGlobalColor("_TTHAmbEq", inst.ambientEq * ai);
            Shader.SetGlobalColor("_TTHAmbGnd", inst.ambientGround * ai);
            Light dir = null;
            foreach (var l in inst.root.GetComponentsInChildren<Light>(true))
                if (l.type == LightType.Directional) { dir = l; break; }
            RenderSettings.sun = dir;
            inst.rt.Activate();
            table.ApplyArena(id);
            post.ApplyArena(inst, menu);
            Debug.Log($"[GameApp] Arena {id} active. menu={menu} lights={inst.root.GetComponentsInChildren<Light>(true).Length} renderers={inst.root.GetComponentsInChildren<Renderer>(true).Length}");
        }

        // ==================================================================
        // match flow
        // ==================================================================
        public void StartSelected(OpponentDef opp, bool career)
        {
            if (opp == null) return;
            StartMatch(opp, career);
        }

        public void StartMatch(OpponentDef opp, bool career)
        {
            if (match.phase != MatchController.Phase.Idle) match.StopMatch();
            state = AppState.Playing; paused = false; forcePreview = false;
            currentOpp = opp; previewOppId = opp.id;
            autoMatchResult = null;
            menuUI.Hide();
            if (menuDisplay != null) menuDisplay.SetActive(false);
            audioMgr?.StopStinger();
            audioMgr?.DuckMusic(1f);

            var pdef = GameData.Paddles[Mathf.Clamp(SaveData.D.equippedPaddle, 0, GameData.Paddles.Length - 1)];
            playerRig.Setup(pdef); oppRig.Setup(opp.Paddle);
            playerRig.SetVisible(true); oppRig.SetVisible(true);
            playerRig.SetMode(RigMode.Ready); oppRig.SetMode(RigMode.Ready);
            playerRig.ResetPoseTargets(0f, -1.56f); oppRig.ResetPoseTargets(0f, 1.56f);
            playerRig.ClearServeState(); oppRig.ClearServeState();

            ApplyArena(opp.arenaId, false, true);
            if (ballT != null) ballT.gameObject.SetActive(false);

            int needed = (opp.careerOrder >= GameData.CareerCount - 2 || (opp.rating >= 94 && !career)) ? 3 : 2;
            hud.ShowForMatch(opp, currentArena.def, career, needed);
            match.autoPlay = autoPlayMode;
            match.debugSpeed = debugSpeed > 0 ? debugSpeed : 1f;
            match.StartMatch(opp, currentArena.def, currentArena, career);
            Debug.Log($"[GameApp] StartMatch vs {opp.name} arena={opp.arenaId} career={career} auto={autoPlayMode} speed={debugSpeed}");
        }

        public void OnSmashButton()
        {
            if (state == AppState.Playing && !paused) match.OnActionButton();
        }

        public void TogglePause()
        {
            if (state != AppState.Playing) return;
            if (match.phase == MatchController.Phase.MatchOver || match.phase == MatchController.Phase.Idle || match.phase == MatchController.Phase.Intro) return;
            paused = !paused;
            match.SetPaused(paused);
            hud.SetPaused(paused);
        }

        public void Rematch()
        {
            if (match.opp == null) { EnterMenu(MenuScreen.Main); return; }
            var opp = match.opp; bool career = match.career;
            if (ballT != null) ballT.gameObject.SetActive(false);
            StartMatch(opp, career);
        }

        public void QuitToMenu()
        {
            EnterMenu(MenuScreen.Main);
        }

        public void ContinueAfterMatch(MatchResult res)
        {
            EnterMenu(res != null && res.career ? MenuScreen.Career : MenuScreen.Main);
        }

        public void ContinueAfterMatch()
        {
            ContinueAfterMatch(autoMatchResult != null ? autoMatchResult : new MatchResult { career = match.career, won = match.playerGames > match.aiGames });
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && state == AppState.Playing && !paused) TogglePause();
        }

        void Update()
        {
            if (state == AppState.Playing)
            {
                if (Input.GetKeyDown(KeyCode.Escape) && match.phase != MatchController.Phase.MatchOver) TogglePause();
                if (hud != null && !paused && match.phase != MatchController.Phase.MatchOver) hud.UpdateHUD(match);
            }
            else if (state == AppState.Menu)
            {
                if (Input.GetKeyDown(KeyCode.Escape) && currentScreen != MenuScreen.Main) menuUI.ShowScreen(MenuScreen.Main);
            }
        }

        // ==================================================================
        // automated capture / smoke tests
        // ==================================================================
        Button FindActiveButton(string name)
        {
            Button fallback = null;
            foreach (var b in GetComponentsInChildren<Button>(true))
            {
                if (b.name != name) continue;
                if (b.gameObject.activeInHierarchy && b.interactable) return b;
                if (fallback == null) fallback = b;
            }
            return fallback;
        }

        bool ClickButton(string name)
        {
            var b = FindActiveButton(name);
            if (b == null) { Debug.LogWarning("[Flow] button not found: " + name); return false; }
            b.onClick.Invoke();
            return true;
        }

        IEnumerator Capture(string dir, string file)
        {
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, file);
            if (File.Exists(path)) File.Delete(path);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(path);
            float t = 0f;
            while (!File.Exists(path) && t < 4f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSecondsRealtime(0.14f);
            Debug.Log("[TTHSHOT] " + path + " exists=" + File.Exists(path));
        }

        IEnumerator WaitMenuDiorama(string oppId)
        {
            PreviewOpponent(GameData.GetOpponent(oppId));
            yield return new WaitForSecondsRealtime(1.6f);
        }

        IEnumerator ShotRoutine()
        {
            if (string.IsNullOrEmpty(shotDir)) shotDir = Path.Combine(Application.persistentDataPath, "Captures");
            Directory.CreateDirectory(shotDir);
            yield return new WaitForSecondsRealtime(1.0f);

            if (shotMode == "selftest")
            {
                // Headless logic regression: gesture classifier, slower ball speeds, drop-shot physics and the slow serve solver.
                int pass = 0, fail = 0;
                System.Action<string, bool, string> check = (name, ok, detail) =>
                {
                    if (ok) pass++; else fail++;
                    Debug.Log($"[SelfTest] {(ok ? "PASS" : "FAIL")} {name} {detail}");
                };
                void Gest(string name, float gx, float gy, bool expectHit, SwingKind expectKind, float dirLo, float dirHi, float powLo, float powHi)
                {
                    bool hit = MatchController.ClassifyGesture(new Vector2(gx, gy), out var k, out float d, out float p);
                    bool ok = hit == expectHit && (!expectHit || (k == expectKind && d >= dirLo - 1e-3f && d <= dirHi + 1e-3f && p >= powLo - 1e-3f && p <= powHi + 1e-3f));
                    check("gesture:" + name, ok, $"hit={hit} kind={k} dir={d:0.00} pow={p:0.00}");
                }
                Gest("up=topspin", 0f, 0.10f, true, SwingKind.Topspin, -0.01f, 0.01f, 0.05f, 0.12f);
                Gest("down=chop", 0f, -0.12f, true, SwingKind.Backspin, -0.01f, 0.01f, 0.14f, 0.26f);
                Gest("right=drive", 0.14f, 0f, true, SwingKind.Drive, 0.62f, 1f, 0.28f, 0.36f);
                Gest("left=drive", -0.14f, 0f, true, SwingKind.Drive, -1f, -0.62f, 0.28f, 0.36f);
                Gest("up-right steers right", 0.10f, 0.10f, true, SwingKind.Topspin, 0.99f, 1f, 0.28f, 0.36f);
                Gest("up-left steers left", -0.07f, 0.12f, true, SwingKind.Topspin, -0.64f, -0.63f, 0.28f, 0.34f);
                Gest("down-right chop steers", 0.08f, -0.12f, true, SwingKind.Backspin, 0.72f, 0.73f, 0.30f, 0.37f);
                Gest("gentle up-right", 0.04f, 0.11f, true, SwingKind.Topspin, 0.39f, 0.40f, 0.10f, 0.20f);
                Gest("too short = no shot", 0f, 0.06f, false, SwingKind.Drive, 0, 0, 0, 0);
                Gest("long up = full power", 0f, 0.30f, true, SwingKind.Topspin, -0.01f, 0.01f, 0.99f, 1f);
                Gest("shallow diagonal = drive", 0.16f, 0.09f, true, SwingKind.Drive, 0.94f, 0.96f, 0.50f, 0.62f);
                Gest("shallow diagonal left", -0.16f, -0.09f, true, SwingKind.Drive, -0.96f, -0.94f, 0.50f, 0.62f);

                // Slower ball speeds: launch speeds at the new base flight times (old game: drive 6.5, topspin 6.2, smash 9.0 m/s)
                var pStart = new Vector3(0f, 1.12f, -1.56f);
                float driveSp = BallPhysics.SolveShot(pStart, new Vector3(0f, BallPhysics.TableTop, 0.95f), 0.56f, 0.32f, 0f, 0.045f, out float driveT, out bool driveOk).magnitude;
                float topSp = BallPhysics.SolveShot(pStart, new Vector3(0f, BallPhysics.TableTop, 1.04f), 0.66f, 1.10f, 0f, 0.055f, out float topT, out bool topOk).magnitude;
                float chopSp = BallPhysics.SolveShot(pStart, new Vector3(0f, BallPhysics.TableTop, 0.70f), 0.74f, -1.05f, 0f, 0.050f, out float chopT, out bool chopOk).magnitude;
                float smashSp = BallPhysics.SolveShot(pStart, new Vector3(0.45f, BallPhysics.TableTop, 1.09f), 0.46f, 0.18f, 0f, 0.038f, out float smashT, out bool smashOk).magnitude;
                Vector3 dropV = BallPhysics.SolveShot(pStart, new Vector3(0.10f, BallPhysics.TableTop, 0.40f), 0.66f, -0.95f, 0f, 0.050f, out float dropT, out bool dropOk);
                check("pace:drive", driveOk && driveSp < 5.8f && driveSp > 4.0f, $"v0={driveSp:0.00} m/s T={driveT:0.00}s");
                check("pace:topspin", topOk && topSp < 5.9f && topSp > 4.0f, $"v0={topSp:0.00} m/s T={topT:0.00}s");
                check("pace:chop", chopOk && chopSp < 4.9f && chopSp > 3.5f, $"v0={chopSp:0.00} m/s T={chopT:0.00}s");
                check("pace:smash", smashOk && smashSp < 7.2f && smashSp > 5.0f, $"v0={smashSp:0.00} m/s T={smashT:0.00}s");
                check("pace:drop", dropOk && dropV.magnitude < 4.6f, $"v0={dropV.magnitude:0.00} m/s T={dropT:0.00}s");
                var dropPred = BallPhysics.PredictIntercept(pStart, dropV, -0.95f, 0f, +1, 1.56f, 3.2f);
                check("predict:drop reachable", dropPred.valid && dropPred.interceptPos.y > 0.80f && dropPred.interceptPos.y < 1.55f && Mathf.Abs(dropPred.interceptPos.x - 0.10f) < 0.12f,
                    $"valid={dropPred.valid} short={dropPred.shortBall} pos=({dropPred.interceptPos.x:0.00},{dropPred.interceptPos.y:0.00},{dropPred.interceptPos.z:0.00}) t={dropPred.interceptTime:0.00}");
                var drivePred = BallPhysics.PredictIntercept(pStart, BallPhysics.SolveShot(pStart, new Vector3(0.4f, BallPhysics.TableTop, 0.95f), 0.56f, 0.32f, 0.2f, 0.045f, out _, out _), 0.32f, 0.2f, +1, 1.56f, 3.2f);
                check("predict:drive", drivePred.valid && !drivePred.shortBall && Mathf.Abs(drivePred.interceptPos.x - 0.45f) < 0.15f, $"pos=({drivePred.interceptPos.x:0.00},{drivePred.interceptPos.y:0.00},{drivePred.interceptPos.z:0.00})");

                // Slow serve solver across all six serves for both servers
                for (int i = 0; i < ServeCatalog.Count; i++)
                {
                    var def = ServeCatalog.Get(i);
                    Vector3 sp = BallPhysics.SolveServe(new Vector3(0f, 1.32f, -1.56f), new Vector3(0.20f, BallPhysics.TableTop, 0.90f), def.top, def.side, def.timeScale, out float spT, out bool spOk, out float spClr);
                    check("serve:P:" + def.id, spOk && spClr >= 0.04f && spT > 0.88f && spT < 2.2f && sp.magnitude < 4.6f, $"ok={spOk} t={spT:0.00}s clr={spClr:0.000} v0={sp.magnitude:0.00}");
                    Vector3 sv = BallPhysics.SolveServe(new Vector3(0f, 1.32f, 1.58f), new Vector3(-0.25f, BallPhysics.TableTop, -0.90f), def.top, def.side, def.timeScale, out float svT, out bool svOk, out float svClr);
                    check("serve:R:" + def.id, svOk && svClr >= 0.04f && svT > 0.88f && svT < 2.2f && sv.magnitude < 4.6f, $"ok={svOk} t={svT:0.00}s clr={svClr:0.000} v0={sv.magnitude:0.00}");
                }
                Debug.Log($"[SelfTest] DONE pass={pass} fail={fail}");
            }
            else if (shotMode == "india")
            {
                // Verifies the Indian rival (Arjun Mehta) in Quick Match, Career final and a live match.
                autoPlayMode = false; debugSpeed = 1f;
                yield return new WaitForSecondsRealtime(1.2f);
                menuUI.ShowScreen(MenuScreen.Quick); yield return new WaitForSecondsRealtime(0.95f);
                ClickButton("QCard10"); yield return new WaitForSecondsRealtime(0.95f);
                yield return Capture(shotDir, "india_quick.png");
                Debug.Log($"[India] quick selected={menuUI.SelectedQuickIndex} opp={currentOpp.id} flag={currentOpp.flag} arena={currentArenaId}");
                int prevCareer = SaveData.D.careerIndex;
                SaveData.D.careerIndex = 10; SaveData.Save();
                menuUI.ShowScreen(MenuScreen.Career); yield return new WaitForSecondsRealtime(0.95f);
                ClickButton("CCard10"); yield return new WaitForSecondsRealtime(0.95f);
                yield return Capture(shotDir, "india_career.png");
                Debug.Log($"[India] career selected={menuUI.SelectedCareerOrder} opp={currentOpp.id} arena={currentArenaId}");
                menuUI.ShowScreen(MenuScreen.Main); yield return new WaitForSecondsRealtime(0.95f);
                yield return Capture(shotDir, "india_main.png");
                SaveData.D.careerIndex = prevCareer; SaveData.Save();
                StartMatch(GameData.GetOpponent("arjun"), false);
                Debug.Log($"[India] match opp={match.opp.id} neededGames={match.neededGames} arena={currentArenaId}");
                yield return new WaitForSecondsRealtime(1.0f);
                yield return Capture(shotDir, "india_intro.png");
                autoPlayMode = true; match.autoPlay = true;
                yield return new WaitForSecondsRealtime(2.6f);
                yield return Capture(shotDir, "india_match.png");
            }
            else if (shotMode == "menus")
            {
                yield return new WaitForSecondsRealtime(1.4f);
                yield return Capture(shotDir, "01_menu_main.png");
                menuUI.ShowScreen(MenuScreen.Quick); yield return new WaitForSecondsRealtime(0.95f); yield return Capture(shotDir, "02_menu_quick.png");
                menuUI.ShowScreen(MenuScreen.Career); yield return new WaitForSecondsRealtime(0.95f); yield return Capture(shotDir, "03_menu_career.png");
                menuUI.ShowScreen(MenuScreen.Locker); yield return new WaitForSecondsRealtime(0.95f); yield return Capture(shotDir, "04_menu_locker.png");
                menuUI.ShowScreen(MenuScreen.HowTo); yield return new WaitForSecondsRealtime(0.95f); yield return Capture(shotDir, "05_menu_playbook.png");
                menuUI.ShowScreen(MenuScreen.Settings); yield return new WaitForSecondsRealtime(0.95f); yield return Capture(shotDir, "06_menu_settings.png");
            }
            else if (shotMode == "arena" || shotMode == "arenas")
            {
                autoPlayMode = true; debugSpeed = 1f;
                StartMatch(GameData.GetOpponent("riku"), false);
                yield return new WaitForSecondsRealtime(4.35f); yield return Capture(shotDir, "10_match_meadow_a.png");
                yield return new WaitForSecondsRealtime(2.3f); yield return Capture(shotDir, "10_match_meadow_b.png");
                StartMatch(GameData.GetOpponent("minjun"), false);
                yield return new WaitForSecondsRealtime(4.35f); yield return Capture(shotDir, "11_match_coast_a.png");
                yield return new WaitForSecondsRealtime(2.3f); yield return Capture(shotDir, "12_match_coast_b.png");
                StartMatch(GameData.GetOpponent("volkov"), false);
                yield return new WaitForSecondsRealtime(4.35f); yield return Capture(shotDir, "13_match_alpine_a.png");
                yield return new WaitForSecondsRealtime(2.3f); yield return Capture(shotDir, "14_match_alpine_b.png");
                state = AppState.Menu; paused = false; forcePreview = true; previewOppId = ""; Time.timeScale = 1f;
                match.StopMatch(); if (ballT != null) ballT.gameObject.SetActive(false); hud.Hide(); playerRig.SetVisible(false); oppRig.SetVisible(false); menuDisplay.SetActive(true);
                menuUI.Show(MenuScreen.Main);
                yield return WaitMenuDiorama("minjun"); yield return Capture(shotDir, "15_menu_coast.png");
                yield return WaitMenuDiorama("volkov"); yield return Capture(shotDir, "16_menu_alpine.png");
            }
            else if (shotMode == "ui")
            {
                yield return new WaitForSecondsRealtime(1.6f);
                yield return Capture(shotDir, "01_menu_main.png");
                menuUI.ShowScreen(MenuScreen.Quick); yield return new WaitForSecondsRealtime(1.0f); yield return Capture(shotDir, "02_menu_quick.png");
                menuUI.ShowScreen(MenuScreen.Career); yield return new WaitForSecondsRealtime(1.0f); yield return Capture(shotDir, "03_menu_career.png");
                menuUI.ShowScreen(MenuScreen.Locker); yield return new WaitForSecondsRealtime(1.0f); yield return Capture(shotDir, "04_menu_locker.png");
                menuUI.ShowScreen(MenuScreen.HowTo); yield return new WaitForSecondsRealtime(1.0f); yield return Capture(shotDir, "05_menu_playbook.png");
                menuUI.ShowScreen(MenuScreen.Settings); yield return new WaitForSecondsRealtime(1.0f); yield return Capture(shotDir, "06_menu_settings.png");

                autoPlayMode = true; debugSpeed = 1f;
                StartMatch(GameData.GetOpponent("riku"), false);
                yield return new WaitForSecondsRealtime(0.8f); yield return Capture(shotDir, "07_match_intro.png");
                yield return new WaitForSecondsRealtime(1.9f); yield return Capture(shotDir, "08_match_meadow_serve.png");
                yield return new WaitForSecondsRealtime(2.1f); yield return Capture(shotDir, "09_match_meadow_a.png");
                yield return new WaitForSecondsRealtime(2.4f); yield return Capture(shotDir, "10_match_meadow_b.png");
                StartMatch(GameData.GetOpponent("minjun"), false);
                yield return new WaitForSecondsRealtime(4.35f); yield return Capture(shotDir, "11_match_coast_a.png");
                yield return new WaitForSecondsRealtime(2.4f); yield return Capture(shotDir, "12_match_coast_b.png");
                StartMatch(GameData.GetOpponent("volkov"), false);
                yield return new WaitForSecondsRealtime(4.35f); yield return Capture(shotDir, "13_match_alpine_a.png");
                yield return new WaitForSecondsRealtime(2.4f); yield return Capture(shotDir, "14_match_alpine_b.png");
                state = AppState.Menu; paused = false; forcePreview = true; previewOppId = ""; Time.timeScale = 1f;
                match.StopMatch(); if (ballT != null) ballT.gameObject.SetActive(false); hud.Hide(); playerRig.SetVisible(false); oppRig.SetVisible(false); menuDisplay.SetActive(true);
                menuUI.Show(MenuScreen.Main);
                yield return WaitMenuDiorama("minjun"); yield return Capture(shotDir, "15_menu_coast.png");
                yield return WaitMenuDiorama("volkov"); yield return Capture(shotDir, "16_menu_alpine.png");
            }
            else if (shotMode == "serves")
            {
                autoPlayMode = false; debugSpeed = 1f;
                StartMatch(GameData.GetOpponent(Arg("opp", "riku")), false);
                match.galleryMode = true;
                yield return new WaitForSecondsRealtime(2.4f);
                for (int i = 0; i < ServeCatalog.Count; i++)
                {
                    var def = ServeCatalog.Get(i);
                    match.autoPlay = false;
                    match.DebugSetupServe(i, 0);
                    yield return new WaitForSecondsRealtime(0.36f);
                    yield return Capture(shotDir, $"serve_{i}_{def.id}_a_ready.png");
                    match.autoPlay = true;
                    match.DebugTossServe();
                    yield return new WaitForSecondsRealtime(0.15f);
                    yield return Capture(shotDir, $"serve_{i}_{def.id}_b_toss.png");
                    yield return new WaitForSecondsRealtime(0.22f);
                    yield return Capture(shotDir, $"serve_{i}_{def.id}_c_strike.png");
                    yield return new WaitForSecondsRealtime(0.27f);
                    yield return Capture(shotDir, $"serve_{i}_{def.id}_d_flight.png");
                    yield return new WaitForSecondsRealtime(0.52f);
                    yield return Capture(shotDir, $"serve_{i}_{def.id}_e_bounce.png");
                    Debug.Log($"[ServeShot] player {def.id} solved={match.lastServeSolved} clr={match.lastServeClearance:0.000}");
                }
                for (int i = 0; i < ServeCatalog.Count; i++)
                {
                    var def = ServeCatalog.Get(i);
                    match.autoPlay = true;
                    match.DebugSetupServe(i, 1);
                    yield return new WaitForSecondsRealtime(0.30f);
                    yield return Capture(shotDir, $"rival_{i}_{def.id}_a_ready.png");
                    yield return new WaitForSecondsRealtime(0.86f);
                    yield return Capture(shotDir, $"rival_{i}_{def.id}_b_strike.png");
                    yield return new WaitForSecondsRealtime(0.34f);
                    yield return Capture(shotDir, $"rival_{i}_{def.id}_c_flight.png");
                    Debug.Log($"[ServeShot] rival {def.id} solved={match.lastServeSolved} clr={match.lastServeClearance:0.000}");
                }
            }
            else if (shotMode == "audit")
            {
                // Verifies human-input requirements: no auto toss, no auto serve, no auto rally swing.
                autoPlayMode = false; debugSpeed = 1f;
                StartMatch(GameData.GetOpponent("riku"), false);
                yield return new WaitForSecondsRealtime(2.35f);
                bool noAutoToss = false, noAutoServeDrop = false, noAutoSwing = false;
                yield return new WaitForSecondsRealtime(1.25f);
                noAutoToss = (match.phase == MatchController.Phase.ServeSetup && match.PhaseTime > 0.9f && match.playerServeDrops == 0 && match.playerSwings == 0);
                Debug.Log($"[Audit] no-touch-setup phase={match.phase} phaseT={match.PhaseTime:0.00} drops={match.playerServeDrops} swings={match.playerSwings} noAutoToss={noAutoToss}");
                if (match.phase == MatchController.Phase.ServeSetup) match.DebugTossServe();
                yield return new WaitForSecondsRealtime(1.45f);
                noAutoServeDrop = (match.phase == MatchController.Phase.ServeSetup && match.playerServeDrops == 1 && match.playerSwings == 0);
                Debug.Log($"[Audit] toss-without-serve phase={match.phase} drops={match.playerServeDrops} swings={match.playerSwings} noAutoServe={noAutoServeDrop}");
                for (int attempt = 0; attempt < 5 && !noAutoSwing; attempt++)
                {
                    float waitSetup = 0f;
                    while (match.phase != MatchController.Phase.ServeSetup && waitSetup < 6f) { waitSetup += Time.unscaledDeltaTime; yield return null; }
                    if (match.phase != MatchController.Phase.ServeSetup) break;
                    int sw0 = match.playerSwings;
                    match.DebugTossServe();
                    yield return new WaitForSecondsRealtime(0.15f);
                    match.OnActionButton(); // human taps SERVE
                    float t0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - t0 < 8f && match.phase != MatchController.Phase.PointOver && match.phase != MatchController.Phase.MatchOver) yield return null;
                    bool rivalWon = match.phase == MatchController.Phase.PointOver && match.LastPointWinner == 1;
                    Debug.Log($"[Audit] serve-attempt {attempt} endedPhase={match.phase} winner={match.LastPointWinner} sw0={sw0} sw1={match.playerSwings} rivalWonWithoutInput={rivalWon}");
                    if (rivalWon && match.playerSwings == sw0) noAutoSwing = true;
                    yield return new WaitForSecondsRealtime(1.9f);
                }
                Debug.Log($"[Audit] RESULT noAutoToss={noAutoToss} noAutoServeDrop={noAutoServeDrop} noAutoSwing={noAutoSwing} netHits={match.serveNetHits} drops={match.playerServeDrops} playerSwings={match.playerSwings} aiSwings={match.aiSwings}");
            }
            else if (shotMode == "film")
            {
                // Captures live stroke/serve moments the instant the spin call-out is raised.
                autoPlayMode = true; debugSpeed = Arg("speed") != null ? debugSpeed : 1.5f;
                StartMatch(GameData.GetOpponent(Arg("opp", "riku")), false);
                bool pTop = false, pChop = false, pDrive = false, pSmash = false, rTop = false, rChop = false, rDrive = false, rSmash = false, pServe = false, rServe = false;
                int lastSeq = 0;
                float t0 = Time.realtimeSinceStartup;
                int want = 10;
                while (Time.realtimeSinceStartup - t0 < 130f && want > 0)
                {
                    if (match.spinCalloutSeq != lastSeq)
                    {
                        lastSeq = match.spinCalloutSeq;
                        string title = match.spinCalloutTitle;
                        string key = null;
                        if (title.StartsWith("YOUR ") && title.Contains("PENDULUM") && !pServe) { pServe = true; key = "p_serve"; }
                        else if (title.StartsWith("RIVAL ") && title.Contains("PENDULUM") && !rServe) { rServe = true; key = "r_serve"; }
                        else if (title == "YOUR TOPSPIN LOOP" && !pTop) { pTop = true; key = "p_topspin"; }
                        else if (title == "YOUR BACKSPIN CHOP" && !pChop) { pChop = true; key = "p_backspin_chop"; }
                        else if (title == "YOUR DRIVE" && !pDrive) { pDrive = true; key = "p_drive"; }
                        else if (title == "YOUR SMASH" && !pSmash) { pSmash = true; key = "p_smash"; }
                        else if (title == "RIVAL TOPSPIN LOOP" && !rTop) { rTop = true; key = "r_topspin"; }
                        else if (title == "RIVAL BACKSPIN CHOP" && !rChop) { rChop = true; key = "r_backspin_chop"; }
                        else if (title == "RIVAL DRIVE" && !rDrive) { rDrive = true; key = "r_drive"; }
                        else if (title == "RIVAL SMASH" && !rSmash) { rSmash = true; key = "r_smash"; }
                        if (key != null)
                        {
                            want--;
                            yield return null; // let the HUD call-out update to this exact shot
                            yield return Capture(shotDir, $"film_{key}.png");
                        }
                    }
                    yield return null;
                }
                Debug.Log($"[Film] done remaining={want} pTop={pTop} pChop={pChop} pDrive={pDrive} pSmash={pSmash} pServe={pServe} rTop={rTop} rChop={rChop} rDrive={rDrive} rSmash={rSmash} rServe={rServe}");
            }
            else if (shotMode == "contacts")
            {
                // Freezes the exact frame of bat-to-ball contact for every serve type and every rally stroke.
                autoPlayMode = false; debugSpeed = 1f;
                StartMatch(GameData.GetOpponent(Arg("opp", "riku")), false);
                match.galleryMode = true;
                yield return new WaitForSecondsRealtime(2.4f);
                for (int i = 0; i < ServeCatalog.Count; i++)
                {
                    var def = ServeCatalog.Get(i);
                    match.autoPlay = false;
                    match.DebugSetupServe(i, 0);
                    yield return new WaitForSecondsRealtime(0.34f);
                    match.autoPlay = true; match.debugFreezeNextContact = true;
                    match.DebugTossServe();
                    float t0 = Time.realtimeSinceStartup;
                    while (!match.debugFrozenContact && Time.realtimeSinceStartup - t0 < 4f) yield return null;
                    yield return null; // HUD call-out refresh
                    yield return new WaitForSecondsRealtime(0.24f); // let the call-out chip fade fully in while time is frozen
                    yield return Capture(shotDir, $"contact_p_serve_{i}_{def.id}.png");
                    Debug.Log($"[ContactShot] p_serve {def.id} frozen={match.debugFrozenContact} tag={match.debugFrozenShot}");
                    match.ResumeDebugFreeze(); match.debugFreezeNextContact = false; match.autoPlay = false;
                    yield return new WaitForSecondsRealtime(0.30f);
                }
                for (int i = 0; i < ServeCatalog.Count; i++)
                {
                    var def = ServeCatalog.Get(i);
                    match.autoPlay = true;
                    match.DebugSetupServe(i, 1);
                    match.debugFreezeNextContact = true;
                    float t0 = Time.realtimeSinceStartup;
                    while (!match.debugFrozenContact && Time.realtimeSinceStartup - t0 < 5f) yield return null;
                    yield return null; // HUD call-out refresh
                    yield return new WaitForSecondsRealtime(0.24f); // let the call-out chip fade fully in while time is frozen
                    yield return Capture(shotDir, $"contact_r_serve_{i}_{def.id}.png");
                    Debug.Log($"[ContactShot] r_serve {def.id} frozen={match.debugFrozenContact} tag={match.debugFrozenShot}");
                    match.ResumeDebugFreeze(); match.debugFreezeNextContact = false;
                    yield return new WaitForSecondsRealtime(0.20f);
                }

                // Rally contacts: drive the test player/rival through each stroke type in turn.
                autoPlayMode = true; debugSpeed = 1.8f;
                StartMatch(GameData.GetOpponent("riku"), false);
                yield return new WaitForSecondsRealtime(0.25f);
                match.galleryMode = false;
                int[] planP = { 1, 2, 0, 3, 4 }; string[] nameP = { "player_Topspin", "player_Backspin", "player_Drive", "player_Smash", "player_Drop" };
                int[] planR = { 1, 2, 0, 3, 4 }; string[] nameR = { "rival_Topspin", "rival_Backspin", "rival_Drive", "rival_Smash", "rival_Drop" };
                for (int phase = 0; phase < 2; phase++)
                {
                    for (int k = 0; k < 5; k++)
                    {
                        string expected = phase == 0 ? nameP[k] : nameR[k];
                        match.debugForcePlayerShot = phase == 0 ? planP[k] : 0;
                        match.debugForceRivalShot = phase == 1 ? planR[k] : 0;
                        bool got = false; float deadline = Time.realtimeSinceStartup + 34f;
                        while (Time.realtimeSinceStartup < deadline && !got)
                        {
                            if (match.phase == MatchController.Phase.MatchOver)
                            {
                                if (match.debugFrozenContact) match.ResumeDebugFreeze();
                                StartMatch(GameData.GetOpponent("riku"), false);
                                match.debugSpeed = 1.8f; match.autoPlay = true;
                                yield return new WaitForSecondsRealtime(0.2f);
                                continue;
                            }
                            if (!match.debugFrozenContact) { match.debugFreezeNextContact = true; yield return null; continue; }
                            string tag = match.debugFrozenShot;
                            if (tag == expected)
                            {
                                yield return null; // HUD call-out refresh
                                yield return new WaitForSecondsRealtime(0.24f); // let the call-out chip fade fully in while time is frozen
                                yield return Capture(shotDir, $"contact_{expected}.png");
                                Debug.Log($"[ContactShot] {expected} frozen=True");
                                match.ResumeDebugFreeze(); match.debugFreezeNextContact = false;
                                got = true;
                            }
                            else
                            {
                                match.ResumeDebugFreeze(); match.debugFreezeNextContact = false;
                                yield return null;
                            }
                        }
                        Debug.Log($"[ContactShot] {(got ? "OK" : "TIMEOUT")} {expected}");
                        if (match.debugFrozenContact) match.ResumeDebugFreeze();
                        match.debugFreezeNextContact = false;
                    }
                }
                match.debugForcePlayerShot = -1; match.debugForceRivalShot = -1;
                Debug.Log("[ContactMode] done");
            }
            else if (shotMode == "inspect")
            {
                autoPlayMode = false; debugSpeed = 1f;
                StartMatch(GameData.GetOpponent("riku"), false);
                yield return new WaitForSecondsRealtime(3.05f); // intro (2 s at 0.86x clock) + held serve pose settled
                yield return Capture(shotDir, "inspect_00_firstperson_serve.png");
                hud.Hide();
                match.SetPaused(true);
                camRig.SetOverride(new Vector3(1.25f, 1.06f, -1.75f), new Vector3(0.25f, 0.84f, 0.05f), 40f);
                yield return new WaitForSecondsRealtime(0.45f);
                yield return Capture(shotDir, "inspect_01_table_net.png");
                camRig.SetOverride(new Vector3(0.38f, 1.03f, -0.70f), new Vector3(0.04f, 0.86f, 0.02f), 35f);
                yield return new WaitForSecondsRealtime(0.35f);
                yield return Capture(shotDir, "inspect_02_net_close.png");
                camRig.SetOverride(new Vector3(1.30f, 0.74f, -2.30f), new Vector3(0.35f, 0.55f, -1.28f), 40f);
                yield return new WaitForSecondsRealtime(0.35f);
                yield return Capture(shotDir, "inspect_03_apron.png");
                EnterMenu(MenuScreen.Main);
                yield return new WaitForSecondsRealtime(0.6f);
                camRig.SetOverride(new Vector3(0.58f, 1.20f, -1.28f), new Vector3(0.02f, 0.79f, -0.06f), 44f);
                yield return new WaitForSecondsRealtime(0.45f);
                yield return Capture(shotDir, "inspect_04_menu_paddles.png");
            }
            else if (shotMode == "play")
            {
                autoPlayMode = true;
                StartMatch(GameData.GetOpponent(Arg("opp", "riku")), false);
                yield return new WaitForSecondsRealtime(shotDelay);
                yield return Capture(shotDir, "play_" + Arg("arena", currentArenaId) + ".png");
            }
            else if (shotMode == "sim")
            {
                autoPlayMode = true;
                if (debugSpeed <= 1f) debugSpeed = 2.2f;
                var opp = GameData.GetOpponent(Arg("opp", "riku"));
                StartMatch(opp, false);
                float t0 = Time.realtimeSinceStartup;
                float nextLog = 0f;
                while (autoMatchResult == null && Time.realtimeSinceStartup - t0 < 300f)
                {
                    if (Time.realtimeSinceStartup - t0 > nextLog)
                    {
                        nextLog += 5f;
                        Debug.Log($"[Sim] t={Time.realtimeSinceStartup - t0:0}s phase={match.phase} score={match.playerScore}-{match.aiScore} games={match.playerGames}-{match.aiGames} heat={match.heat:0} rally={match.rallyHits} serve={match.currentOppServe}");
                    }
                    yield return null;
                }
                yield return new WaitForSecondsRealtime(1.0f);
                yield return Capture(shotDir, "sim_result.png");
                Debug.Log($"[Sim] DONE result={(autoMatchResult != null)} won={(autoMatchResult != null && autoMatchResult.won)} phase={match.phase} score={match.playerScore}-{match.aiScore} games={match.playerGames}-{match.aiGames} time={Time.realtimeSinceStartup - t0:0.0}s");
            }
            else if (shotMode == "overlays")
            {
                autoPlayMode = false; debugSpeed = 1f;
                yield return new WaitForSecondsRealtime(0.5f);
                ClickButton("CareerBtn"); yield return new WaitForSecondsRealtime(0.35f);
                Debug.Log($"[Flow] CareerBtn -> screen={currentScreen} preview={currentOpp.id} arena={currentArenaId}");
                ClickButton("BackBtn"); yield return new WaitForSecondsRealtime(0.35f);
                ClickButton("LockerBtn"); yield return new WaitForSecondsRealtime(0.35f);
                Debug.Log($"[Flow] LockerBtn -> screen={currentScreen}");
                ClickButton("BackBtn"); yield return new WaitForSecondsRealtime(0.35f);
                ClickButton("QuickBtn"); yield return new WaitForSecondsRealtime(0.35f);
                ClickButton("QCard4"); yield return new WaitForSecondsRealtime(0.45f);
                Debug.Log($"[Flow] QCard4 -> preview={currentOpp.id} arena={currentArenaId}");
                ClickButton("BackBtn"); yield return new WaitForSecondsRealtime(0.35f);
                int ci0 = SaveData.D.careerIndex, c0 = SaveData.D.coins;
                StartMatch(GameData.GetOpponent("riku"), true);
                yield return new WaitForSecondsRealtime(2.45f);
                TogglePause(); yield return new WaitForSecondsRealtime(0.5f);
                yield return Capture(shotDir, "17_pause.png");
                Debug.Log($"[Flow] pause paused={paused} timescale={Time.timeScale}");
                TogglePause(); yield return new WaitForSecondsRealtime(0.3f);
                match.DebugEndMatch(true);
                yield return new WaitForSecondsRealtime(1.7f);
                yield return Capture(shotDir, "18_result_victory.png");
                Debug.Log($"[Flow] victory career {ci0}->{SaveData.D.careerIndex} coins {c0}->{SaveData.D.coins}");
                yield return new WaitForSecondsRealtime(0.4f);
                ClickButton("ContinueBtn"); yield return new WaitForSecondsRealtime(1.2f);
                Debug.Log($"[Flow] ContinueBtn -> screen={currentScreen} preview={currentOpp.id} arena={currentArenaId}");
                yield return Capture(shotDir, "19_career_after_win.png");
                int ci1 = SaveData.D.careerIndex;
                StartMatch(GameData.GetOpponentByOrder(Mathf.Min(ci1, GameData.CareerCount - 1)), true);
                yield return new WaitForSecondsRealtime(2.45f);
                match.DebugEndMatch(false);
                yield return new WaitForSecondsRealtime(1.7f);
                yield return Capture(shotDir, "20_result_defeat.png");
                Debug.Log($"[Flow] defeat career {ci1}->{SaveData.D.careerIndex}");
                yield return new WaitForSecondsRealtime(0.3f);
                ClickButton("RematchBtn"); yield return new WaitForSecondsRealtime(0.7f);
                Debug.Log($"[Flow] RematchBtn -> state={state} phase={match.phase} opp={match.opp.name}");
                yield return new WaitForSecondsRealtime(2.5f);
                ClickButton("PauseBtn"); yield return new WaitForSecondsRealtime(0.35f);
                ClickButton("Btn_QUIT TO MENU"); yield return new WaitForSecondsRealtime(1.0f);
                Debug.Log($"[Flow] Quit -> state={state} screen={currentScreen}");
            }
            else if (shotMode == "fx")
            {
                autoPlayMode = true;
                if (debugSpeed <= 1f) debugSpeed = 1.7f;
                StartMatch(GameData.GetOpponent("riku"), false);
                float t0 = Time.realtimeSinceStartup;
                bool gotPoint = false, gotHG = false;
                while (Time.realtimeSinceStartup - t0 < 150f && !(gotPoint && gotHG))
                {
                    if (!gotPoint && match.phase == MatchController.Phase.PointOver && match.PhaseTime > 0.30f && match.PhaseTime < 1.2f)
                    {
                        gotPoint = true;
                        yield return Capture(shotDir, "fx_point_banner.png");
                    }
                    if (!gotHG && match.highGear && autoMatchResult == null)
                    {
                        yield return new WaitForSecondsRealtime(0.2f);
                        if (match.highGear) { gotHG = true; yield return Capture(shotDir, "fx_high_gear.png"); }
                    }
                    yield return null;
                }
                Debug.Log($"[Shot] fx done gotPoint={gotPoint} gotHighGear={gotHG}");
            }
            else if (shotMode == "result")
            {
                autoPlayMode = true; debugSpeed = 2.2f;
                StartMatch(GameData.GetOpponent("riku"), true);
                float t0 = Time.realtimeSinceStartup;
                while (autoMatchResult == null && Time.realtimeSinceStartup - t0 < 300f) yield return null;
                yield return new WaitForSecondsRealtime(1.3f);
                yield return Capture(shotDir, "result.png");
                Debug.Log($"[Shot] result mode done won={(autoMatchResult != null && autoMatchResult.won)}");
            }
            yield return new WaitForSecondsRealtime(0.3f);
            Application.Quit(0);
        }
    }
}
