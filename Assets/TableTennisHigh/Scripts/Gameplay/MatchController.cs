using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TableTennisHigh
{
    public class MatchResult
    {
        public bool won;
        public int playerGames, aiGames;
        public OpponentDef opp;
        public bool career;
        public int stars, coins;
        public int winners, smashes, aces, maxRally, perfects;
        public float topSpeed;
        public int totalPlayerPoints, totalAiPoints;
        public bool unlockedNext;
        public string nextOpponentName;
    }

    /// <summary>
    /// First-person table tennis simulation with fully manual gesture play:
    ///   TAP = drop shot (tap left/right of the screen to place it) · SWIPE UP = topspin loop · SWIPE DOWN = chop
    ///   SWIPE LEFT / RIGHT = flat drive to that side · diagonal swipes steer the ball, longer flicks go deeper
    ///   SMASH button when it glows · drag left/right to slide the paddle · serve with TOSS then SERVE.
    /// The paddle is animated in world space to meet the ball exactly, and every shot carries readable spin cues.
    /// </summary>
    public class MatchController : MonoBehaviour
    {
        public enum Phase { Idle, Intro, ServeSetup, ServeToss, Rally, PointOver, GameBreak, MatchOver }

        public Phase phase = Phase.Idle;
        public int playerScore, aiScore, playerGames, aiGames, neededGames, server;
        public bool paused;
        public bool highGear;
        public float heat;
        public float smashReadyTime;
        public bool smashAvailable;
        public OpponentDef opp;
        public ArenaDef arena;
        public bool career;
        public bool autoPlay = false; // test / attract-mode driver only; never enabled by normal gameplay
        public int rallyHits;
        public float highGearMax = 6.5f;
        public float debugSpeed = 1f;
        public int selectedServe = 0;
        public ServeType currentOppServe = ServeType.Pendulum;
        public bool IsPlayerServing => (phase == Phase.ServeSetup || phase == Phase.ServeToss) && server == 0;
        public bool IsServeTossPhase => phase == Phase.ServeToss;
        public bool IsIncomingForHud => phase == Phase.Rally && lastHitter == 1 && validBounce && ballVel.z < -0.12f;
        public int LastPointWinner => pointWinner;
        public float PhaseTime => phaseT;
        public string GamePointText { get; private set; } = "";
        public bool lastServeSolved = true;
        public float lastServeClearance = 0f;
        public bool galleryMode = false;
        public float serveTossIdeal => 0.30f;

        // Spin call-out read by MatchHUD (also useful for visual accessibility)
        public int spinCalloutSeq;
        public string spinCalloutTitle = "";
        public string spinCalloutSub = "";
        public int spinCalloutKind; // 0 drive, 1 topspin, 2 backspin, 3 smash, 4 serve/side
        public Color spinCalloutColor = Color.white;
        public float spinCalloutAt = -99f;
        // Gesture intent read by MatchHUD: instant "what your flick registered" chip while the shot waits for the ball
        public int shotIntentSeq;
        public int shotIntentKindInt;
        public float shotIntentDir, shotIntentPower;
        public float shotIntentAt = -99f;

        // Audit counters used by automated input tests
        public int playerSwings, aiSwings, serveNetHits, letCount, playerServeDrops;
        // Automation-only contact freeze (pins the frame at exact bat-ball contact for inspection captures)
        public bool debugFreezeNextContact, debugFrozenContact;
        public string debugFrozenTitle = "";
        public string debugFrozenShot = "";
        public int debugForcePlayerShot = -1, debugForceRivalShot = -1;

        public System.Action<int, string, string> onPoint;
        public System.Action<string, string> onNotice;
        public System.Action<string> onSmallNote;
        public System.Action onScoreChanged;
        public System.Action<MatchResult> onMatchEnd;

        FirstPersonRig playerRig;
        OpponentPaddleRig oppRig;
        TableInstance table;
        FxManager fx;
        CameraRig cam;
        PostFXController post;
        ArenaInstance arenaInst;
        Transform ballT;
        TrailRenderer ballTrail;
        MeshRenderer ballRenderer;

        const float PlayerReadyZ = -1.56f;
        const float RivalReadyZ = 1.56f;
        const float PlayerSwingLead = 0.135f;
        const float AiSwingLead = 0.115f;
        const float TossGravity = -8.8f;
        const float TossVelBase = 2.45f;
        const float ServeStrikeLead = 0.125f;
        const float ServeTossY = 0.985f;
        const float NormalGameSpeed = 0.86f; // slightly slowed presentation so strokes and spin read clearly

        // ------------------------------------------------------------------
        // Touch-mechanics tuning (v3): readable, slower ball speeds + gesture-driven shots.
        // These are base flight times for the rally solver — larger = slower ball.
        // ------------------------------------------------------------------
        const float PlayerDriveT = 0.56f, PlayerTopspinT = 0.66f, PlayerChopT = 0.74f, PlayerDropT = 0.66f, PlayerSmashT = 0.46f;
        const float AiDriveT = 0.60f, AiTopspinT = 0.68f, AiChopT = 0.78f, AiDropT = 0.68f, AiSmashT = 0.48f;
        const float HeatPaceGain = 0.006f;     // pace gained per rally hit above 2 (capped at 6 hits)
        const float AiRallyTempoGain = 0.008f; // AI pace gained per rally hit above 2 (capped at 6 hits)

        // Gesture thresholds (screen-height-normalised flick vector)
        const float SwipeMinLen = 0.085f;   // ~9 % of the short screen side: smallest flick that counts as a shot
        const float SwipeMaxLen = 0.26f;    // flick length that counts as full power / depth
        const float ShotBufferLife = 1.05f; // a fresh gesture waits this long for the ball to arrive
        const int PtrNone = -2, PtrMouse = -1;
        float ActiveTimeScale()
        {
            float s = debugSpeed > 0f ? debugSpeed : 1f;
            return Mathf.Abs(s - 1f) < 0.001f ? NormalGameSpeed : s;
        }
        // Quantises the swing lead to whole frames so the contact frame, rig pose and predicted ball always line up,
        // including at high test time-scales where one frame is a significant fraction of the swing.
        float FrameLead(float baseLead)
        {
            float fdt = Time.deltaTime;
            if (fdt <= 1e-5f) return baseLead;
            return Mathf.Ceil(baseLead / fdt) * fdt;
        }

        Vector3 ballPos, ballVel, tossStartPos, serveOrigin;
        float ballTop, ballSide;
        bool ballInPlay;
        bool isServe, serveNetTouched, serveOwnBounced;
        bool validBounce;
        int lastHitter = -1;
        SwingKind lastShotKind;
        readonly List<BallEvent> events = new List<BallEvent>(8);
        Color trailColor = new Color(0.95f, 0.96f, 0.94f);
        float trailWidth = 1f;
        float phaseT;
        float slowmoT;
        float pointDelay = 1.45f;
        bool pointOverReplay;
        int pointWinner, gameWonBy = -1, matchWonBy = -1;
        float highGearT;
        Coroutine confettiCo;

        // serve state
        float tossVelY;
        bool serveStrikeScheduled;
        float serveStrikeContactT;
        Vector3 serveContactBall;
        float autoServeTimer;

        // human input state (one tracked pointer: a touch finger or the mouse)
        int ptrId = PtrNone;
        Vector2 pressStartPos, lastPointerPos, swipeAnchor;
        float pressStartTime;
        bool pressMoved;
        float lastDragTime = -99f;
        float paddleX = 0f; // the paddle only slides left/right; contact depth is fixed at PlayerReadyZ

        // manual shot input buffer + active player swing
        bool hasBufferedShot;
        SwingKind bufferedKind;
        float bufferedDirX = 0f, bufferedPower = 0.55f;
        float bufferedAt;
        bool playerSwingActive;
        SwingKind playerSwingKind;
        int playerSwingVariant;
        float playerSwingDirX = 0f, playerSwingPower = 0.55f;
        float playerSwingLead, playerSwingT;
        Vector3 playerSwingContactPos, playerSwingContactVel;

        // AI state
        BallPhysics.Prediction aiPred, playerPred;
        float aiPredictTimer, playerPredTimer;
        float aiReactTimer, aiErrorX;
        bool aiFaultRoll;
        float aiServeTimer;
        float lastPerfectTime = -99f;
        bool aiSwingActive;
        SwingKind aiSwingKind;
        int aiSwingVariant;
        float aiSwingLead, aiSwingT;
        bool aiSwingFault;
        Vector3 aiSwingContactPos, aiSwingContactVel;

        // stats
        int totalPlayerPoints, totalAiPoints, statWinners, statSmashes, statAces, statMaxRally, statPerfects;
        float statTopSpeed;

        public void Init(FirstPersonRig player, OpponentPaddleRig opponent, TableInstance tableInst, FxManager fxMgr, CameraRig camRig, PostFXController postFx, Transform ball, TrailRenderer trail, MeshRenderer ballRend)
        {
            playerRig = player; oppRig = opponent; table = tableInst; fx = fxMgr; cam = camRig; post = postFx; ballT = ball; ballTrail = trail; ballRenderer = ballRend;
            phase = Phase.Idle;
        }

        public void StartMatch(OpponentDef opponent, ArenaDef arenaDef, ArenaInstance inst, bool isCareer)
        {
            if (confettiCo != null) { StopCoroutine(confettiCo); confettiCo = null; }
            opp = opponent; arena = arenaDef; arenaInst = inst; career = isCareer;
            neededGames = (opp.careerOrder >= GameData.CareerCount - 2 || (opp.rating >= 94 && !career)) ? 3 : 2;
            playerScore = aiScore = playerGames = aiGames = 0;
            totalPlayerPoints = totalAiPoints = 0;
            statWinners = statSmashes = statAces = statMaxRally = statPerfects = 0; statTopSpeed = 0f;
            playerSwings = aiSwings = serveNetHits = letCount = playerServeDrops = 0;
            heat = 0f; highGear = false; highGearT = 0f; rallyHits = 0;
            paused = false;
            Time.timeScale = 1f;
            slowmoT = 0f; lastHitter = -1; isServe = false; validBounce = false; serveOwnBounced = false; serveNetTouched = false;
            ballInPlay = false; ballVel = Vector3.zero; ballPos = new Vector3(0f, 1.1f, -1.6f); ballTop = ballSide = 0f;
            paddleX = 0f; ptrId = PtrNone; pressMoved = false;
            bufferedDirX = 0f; bufferedPower = 0.55f; playerSwingDirX = 0f; playerSwingPower = 0.55f;
            hasBufferedShot = false; playerSwingActive = false; aiSwingActive = false; serveStrikeScheduled = false;
            smashAvailable = false; smashReadyTime = 0f; GamePointText = "";
            spinCalloutSeq = 0; spinCalloutAt = -99f;
            selectedServe = Mathf.Clamp(SaveData.D.serveSel, 0, ServeCatalog.Count - 1);
            currentOppServe = ServeCatalog.Get(opp.favoriteServe).type;
            playerRig.SetMode(RigMode.Ready); oppRig.SetMode(RigMode.Ready);
            playerRig.ResetPoseTargets(0f, PlayerReadyZ);
            oppRig.ResetPoseTargets(0f, RivalReadyZ);
            playerRig.ClearServeState(); oppRig.ClearServeState();
            if (ballTrail != null) { ballTrail.Clear(); ballTrail.emitting = false; }
            if (ballT != null) ballT.gameObject.SetActive(false);
            phase = Phase.Intro; phaseT = 0f; pointOverReplay = false; gameWonBy = matchWonBy = -1;
            cam.SetServeLean(0f);
            cam.SetIntro(arenaDef.introCamPos, arenaDef.introCamTarget, arenaDef.introFov, 2.2f);
            onScoreChanged?.Invoke();
            Debug.Log($"[Match] Start vs {opp.name} arena={arena.id} bestOf={neededGames * 2 - 1} career={career}");
        }

        public void SetPaused(bool p)
        {
            if (phase == Phase.MatchOver || phase == Phase.Idle) return;
            paused = p;
            Time.timeScale = p ? 0f : ActiveTimeScale();
        }

        public void StopMatch()
        {
            if (confettiCo != null) { StopCoroutine(confettiCo); confettiCo = null; }
            phase = Phase.Idle; paused = false; slowmoT = 0f; debugSpeed = 1f; ballInPlay = false;
            Time.timeScale = 1f;
            playerSwingActive = false; aiSwingActive = false; hasBufferedShot = false; serveStrikeScheduled = false;
            cam?.SetServeLean(0f);
            if (ballTrail != null) { ballTrail.emitting = false; ballTrail.Clear(); }
            if (ballT != null) ballT.gameObject.SetActive(false);
            if (playerRig != null) { playerRig.SetMode(RigMode.Ready); playerRig.ClearServeState(); }
            if (oppRig != null) { oppRig.SetMode(RigMode.Ready); oppRig.ClearServeState(); }
            if (arenaInst != null && arenaInst.rt != null && arenaInst.rt.confetti != null)
            {
                var em = arenaInst.rt.confetti.emission; em.enabled = false;
                arenaInst.rt.confetti.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        public void OnActionButton()
        {
            if (paused) return;
            if (phase == Phase.ServeSetup || phase == Phase.ServeToss)
            {
                if (server != 0) return;
                if (phase == Phase.ServeSetup) TossServe();
                else ScheduleServeStrike(0);
            }
            else if (phase == Phase.Rally)
            {
                if (autoPlay) return;
                // SMASH button: smashes when it glows gold, otherwise plays a steady drive down the middle
                QueuePlayerShot(smashAvailable ? SwingKind.Smash : SwingKind.Drive, 0f, 0.62f);
            }
        }

        public void SelectServe(int index)
        {
            if (!(phase == Phase.ServeSetup || phase == Phase.ServeToss) || server != 0) return;
            index = Mathf.Clamp(index, 0, ServeCatalog.Count - 1);
            if (index == selectedServe) return;
            selectedServe = index;
            SaveData.D.serveSel = index;
            if (phase == Phase.ServeSetup)
            {
                playerRig.SetServePreview(index, serveOrigin);
                ballPos = serveOrigin;
            }
            else if (!serveStrikeScheduled)
            {
                playerRig.TriggerServeTossAnim(index, serveOrigin, tossVelY * tossVelY / (2f * -TossGravity));
            }
        }

        // ==================================================================
        // input
        // ==================================================================
        bool PointerOverUI(int fingerId)
        {
            if (EventSystem.current == null) return false;
            if (fingerId >= 0) return EventSystem.current.IsPointerOverGameObject(fingerId);
            return EventSystem.current.IsPointerOverGameObject();
        }

        bool ActivePointerOverUI()
        {
            if (EventSystem.current == null || ptrId == PtrNone) return false;
            return ptrId >= 0 ? EventSystem.current.IsPointerOverGameObject(ptrId) : EventSystem.current.IsPointerOverGameObject();
        }

        bool IsBallIncoming => phase == Phase.Rally && lastHitter == 1 && (validBounce || ballVel.z < -0.2f);

        /// <summary>Queues a rally shot. dirX (-1..1) steers the placement left/right, power01 (0..1) sets depth.</summary>
        void QueuePlayerShot(SwingKind kind, float dirX = 0f, float power01 = 0.55f)
        {
            if (phase != Phase.Rally || paused || autoPlay) return;
            if (playerSwingActive || lastHitter != 1) return; // only buffer while a ball is actually coming at you
            hasBufferedShot = true;
            bufferedKind = kind;
            bufferedDirX = Mathf.Clamp(dirX, -1f, 1f);
            bufferedPower = Mathf.Clamp01(power01);
            bufferedAt = Time.time;
            shotIntentSeq++;
            shotIntentKindInt = (int)kind;
            shotIntentDir = bufferedDirX;
            shotIntentPower = bufferedPower;
            shotIntentAt = Time.unscaledTime;
        }

        /// <summary>Classifies a flick vector (normalised by screen height, +x right, +y up) into a shot + placement.
        /// Up = topspin, down = chop, sideways = flat drive; diagonals steer the ball left/right and longer flicks go deeper.</summary>
        public static bool ClassifyGesture(Vector2 g, out SwingKind kind, out float dirX, out float power)
        {
            float len = g.magnitude;
            kind = SwingKind.Drive; dirX = 0f; power = 0f;
            if (len < SwipeMinLen) return false;
            float nx = g.x / len, ny = g.y / len;
            power = Mathf.Clamp01((len - SwipeMinLen) / (SwipeMaxLen - SwipeMinLen));
            if (ny >= 0.58f)
            {
                kind = SwingKind.Topspin;
                dirX = Mathf.Clamp(g.x / (Mathf.Abs(g.y) * 0.92f), -1f, 1f);
            }
            else if (ny <= -0.58f)
            {
                kind = SwingKind.Backspin;
                dirX = Mathf.Clamp(g.x / (Mathf.Abs(g.y) * 0.92f), -1f, 1f);
            }
            else
            {
                kind = SwingKind.Drive;
                dirX = Mathf.Sign(g.x) * Mathf.Lerp(0.62f, 1f, Mathf.Abs(nx));
            }
            return true;
        }

        void UpdateInput(float dt, float udt)
        {
            float now = Time.time;
            if (autoPlay) { UpdateAutoPlayer(dt, udt); return; }

            // keyboard serve selection
            if ((phase == Phase.ServeSetup || phase == Phase.ServeToss) && server == 0)
            {
                for (int i = 0; i < ServeCatalog.Count; i++)
                    if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)) || Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad1 + i))) SelectServe(i);
                if (Input.GetKeyDown(KeyCode.Z)) SelectServe((selectedServe + ServeCatalog.Count - 1) % ServeCatalog.Count);
                if (Input.GetKeyDown(KeyCode.X)) SelectServe((selectedServe + 1) % ServeCatalog.Count);
            }

            // keyboard movement: A/D or left/right arrows slide the paddle
            float kx = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) kx -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) kx += 1f;
            if (kx != 0f)
            {
                paddleX = Mathf.Clamp(paddleX + kx * 1.55f * dt, -0.82f, 0.82f);
                lastDragTime = now;
            }
            if (phase == Phase.Rally)
            {
                // keyboard gesture equivalents (hold A / D while pressing a shot key to steer it that way):
                // W / UP / Q = topspin · S / DOWN / E = chop · F = drive · C = drop shot · SPACE / ENTER = smash (or drive)
                float kaim = kx * 0.85f;
                if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.LeftShift)) QueuePlayerShot(SwingKind.Topspin, kaim, 0.6f);
                else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.LeftControl)) QueuePlayerShot(SwingKind.Backspin, kaim, 0.6f);
                else if (Input.GetKeyDown(KeyCode.F)) QueuePlayerShot(SwingKind.Drive, kaim, 0.6f);
                else if (Input.GetKeyDown(KeyCode.C)) QueuePlayerShot(SwingKind.Drop, kaim, 0.45f);
                else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) OnActionButton();
            }
            else if ((phase == Phase.ServeSetup || phase == Phase.ServeToss) && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
            {
                OnActionButton();
            }

            // pointer (touch or mouse): drag to slide the paddle, flick to choose the shot
            UpdatePointer(now);

            if (phase == Phase.Rally || phase == Phase.ServeSetup || phase == Phase.ServeToss)
            {
                playerRig.SetTargetX(paddleX);
                playerRig.SetTargetZ(PlayerReadyZ);
            }
        }

        // Tracks exactly one pointer (the first finger that lands on the court, or the mouse) so extra fingers
        // resting on the HUD can never jam or hijack a gesture.
        void UpdatePointer(float now)
        {
            int touchCount = Input.touchCount;
            if (ptrId == PtrNone)
            {
                if (touchCount > 0)
                {
                    for (int i = 0; i < touchCount; i++)
                    {
                        var t = Input.GetTouch(i);
                        if (t.phase != TouchPhase.Began) continue;
                        if (PointerOverUI(t.fingerId)) continue; // HUD fingers never leak into court gestures
                        ptrId = t.fingerId;
                        BeginPointer(t.position, now);
                        break;
                    }
                }
                else if (Input.GetMouseButtonDown(0))
                {
                    if (!PointerOverUI(-1)) { ptrId = PtrMouse; BeginPointer(Input.mousePosition, now); }
                }
                return;
            }

            if (ptrId == PtrMouse)
            {
                if (touchCount > 0) { EndPointer(lastPointerPos, now, false); return; }
                Vector2 m = Input.mousePosition;
                if (Input.GetMouseButton(0)) MovePointer(m, now);
                if (Input.GetMouseButtonUp(0)) EndPointer(m, now, true);
            }
            else
            {
                bool found = false;
                for (int i = 0; i < touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.fingerId != ptrId) continue;
                    found = true;
                    if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary) MovePointer(t.position, now);
                    if (t.phase == TouchPhase.Ended) { EndPointer(t.position, now, true); found = false; }
                    else if (t.phase == TouchPhase.Canceled) { EndPointer(t.position, now, false); found = false; }
                    break;
                }
                if (!found && ptrId != PtrNone) EndPointer(lastPointerPos, now, false);
            }
        }

        void BeginPointer(Vector2 pos, float now)
        {
            pressStartPos = pos; lastPointerPos = pos; swipeAnchor = pos; pressStartTime = now; pressMoved = false;
            lastDragTime = now;
            if ((phase == Phase.ServeSetup || phase == Phase.ServeToss) && server == 0)
            {
                OnActionButton();  // tapping the court tosses the ball, then serves
                pressMoved = true; // ...and must never be treated as a rally tap
            }
        }

        void MovePointer(Vector2 pos, float now)
        {
            if (ActivePointerOverUI())
            {
                // second safety net: a finger that started on a HUD button (whose Began raycast can land a frame late)
                // never slides the paddle or fires a gesture
                lastPointerPos = pos; swipeAnchor = pos; pressMoved = true;
                return;
            }
            Vector2 d = pos - lastPointerPos;
            lastPointerPos = pos;
            float tapSlop = Mathf.Max(14f, Screen.height * 0.018f);
            if ((pos - pressStartPos).sqrMagnitude > tapSlop * tapSlop) pressMoved = true;
            if (d.sqrMagnitude > 0.0001f)
            {
                // horizontal drag slides the paddle with the finger; there is no hidden near/far paddle depth any more
                float dxW = d.x / (Screen.width * 0.5f) * 0.86f;
                paddleX = Mathf.Clamp(paddleX + dxW, -0.82f, 0.82f);
                lastDragTime = now;
            }
            if (IsBallIncoming)
            {
                Vector2 g = (pos - swipeAnchor) / Screen.height;
                if (ClassifyGesture(g, out SwingKind kind, out float dirX, out float power))
                {
                    QueuePlayerShot(kind, dirX, power);
                    swipeAnchor = pos; // a follow-up flick is measured from here
                }
            }
            else
            {
                swipeAnchor = pos; // dragging before the ball is incoming only moves the paddle
            }
        }

        void EndPointer(Vector2 pos, float now, bool valid)
        {
            int id = ptrId;
            bool overUI = ActivePointerOverUI();
            ptrId = PtrNone;
            if (!valid || id == PtrNone || overUI) return;
            if (!IsBallIncoming) return;
            float dur = now - pressStartTime;
            float tapSlop = Mathf.Max(14f, Screen.height * 0.018f);
            if (!pressMoved && (pos - pressStartPos).magnitude < tapSlop && dur < 0.42f)
            {
                // TAP = DROP SHOT. Where you tap across the screen sets its direction.
                float dirX = Mathf.Clamp((pos.x / Screen.width - 0.5f) * 2.2f, -1f, 1f);
                QueuePlayerShot(SwingKind.Drop, dirX, 0.45f);
            }
        }

        void UpdateAutoPlayer(float dt, float udt)
        {
            if (phase == Phase.ServeSetup && server == 0)
            {
                autoServeTimer -= dt;
                if (autoServeTimer <= 0f) { TossServe(); autoServeTimer = 0.38f; }
            }
            else if (phase == Phase.ServeToss && server == 0)
            {
                if (phaseT >= 0.09f && !serveStrikeScheduled) ScheduleServeStrike(0);
            }
            else if (phase == Phase.Rally)
            {
                // Track the flight as soon as the rival hits (footwork happens before the bounce, just like a real return).
                bool incomingAir = lastHitter == 1 && ballVel.z < -0.15f && ballPos.z > playerRig.targetZ - 0.9f;
                bool incoming = incomingAir && validBounce;
                if (incomingAir && playerPred.valid)
                {
                    float tx = Mathf.Clamp(playerPred.interceptPos.x, -0.82f, 0.82f);
                    paddleX = Mathf.MoveTowards(paddleX, tx, 2.6f * dt);
                }
                playerRig.SetTargetX(paddleX);
                playerRig.SetTargetZ(PlayerReadyZ);
                if (incoming && !hasBufferedShot && !playerSwingActive && ballPos.z < playerRig.targetZ + 1.9f)
                {
                    SwingKind kind = SwingKind.Drive; float dirX = 0f, power = 0.65f; bool queue = true;
                    if (debugForcePlayerShot >= 0)
                    {
                        if (debugForcePlayerShot == 3)
                        {
                            if (smashAvailable && Time.unscaledTime >= smashReadyTime) kind = SwingKind.Smash; else queue = false;
                        }
                        else if (debugForcePlayerShot == 4) kind = SwingKind.Drop;
                        else kind = (SwingKind)Mathf.Clamp(debugForcePlayerShot, 0, 2);
                        dirX = Random.Range(-0.7f, 0.7f); power = 0.75f;
                    }
                    else if (smashAvailable && Time.unscaledTime >= smashReadyTime && Random.value < 0.55f)
                    {
                        kind = SwingKind.Smash; dirX = Random.Range(-0.6f, 0.6f); power = 0.8f;
                    }
                    else
                    {
                        float r = Random.value;
                        if (r < 0.12f) { kind = SwingKind.Drop; dirX = Random.Range(-0.8f, 0.8f); power = Random.Range(0.2f, 0.9f); }
                        else if (r < 0.44f) { kind = SwingKind.Topspin; dirX = Random.Range(-0.9f, 0.9f); power = Random.Range(0.25f, 1f); }
                        else if (r < 0.64f) { kind = SwingKind.Backspin; dirX = Random.Range(-0.8f, 0.8f); power = Random.Range(0.25f, 1f); }
                        else { kind = SwingKind.Drive; dirX = Random.Range(-0.9f, 0.9f); power = Random.Range(0.25f, 1f); }
                    }
                    // test driver only: queue the same buffered input a human would (no direct physics bypass)
                    if (queue)
                    {
                        hasBufferedShot = true; bufferedKind = kind; bufferedDirX = dirX; bufferedPower = power; bufferedAt = Time.time;
                    }
                }
            }
        }

        // ==================================================================
        // main loop
        // ==================================================================
        void Update()
        {
            if (phase == Phase.Idle) { Time.timeScale = 1f; return; }
            if (paused) { Time.timeScale = 0f; return; }
            float udt = Time.unscaledDeltaTime;
            if (slowmoT > 0f)
            {
                slowmoT -= udt;
                Time.timeScale = slowmoT > 0f ? 0.32f : ActiveTimeScale();
            }
            else Time.timeScale = ActiveTimeScale();
            float dt = Time.deltaTime;
            phaseT += dt;

            switch (phase)
            {
                case Phase.Intro:
                    ballInPlay = false;
                    if (phaseT >= 2.0f) { cam.SetMatch(false); BeginServeSetup(); }
                    break;
                case Phase.ServeSetup:
                    UpdateInput(dt, udt);
                    UpdateServeSetup(dt);
                    break;
                case Phase.ServeToss:
                    UpdateInput(dt, udt);
                    UpdateServeToss(dt);
                    break;
                case Phase.Rally:
                    UpdateInput(dt, udt);
                    UpdateRally(dt);
                    break;
                case Phase.PointOver:
                    UpdatePointOver(dt);
                    break;
                case Phase.GameBreak:
                    UpdateGameBreak(dt);
                    break;
                case Phase.MatchOver:
                    UpdateMatchOverIdle(dt);
                    break;
            }
            UpdateBallVisual(dt);
            UpdateHeat(dt);
            if (table != null) table.Tick(dt);
        }

        // ==================================================================
        // serve flow
        // ==================================================================
        int ServerForCurrentPoint()
        {
            int gameIdx = playerGames + aiGames;
            int baseServer = gameIdx % 2;
            int total = playerScore + aiScore;
            if (playerScore >= 10 && aiScore >= 10)
                return baseServer == 0 ? (((total - 20) % 2 == 0) ? 0 : 1) : (((total - 20) % 2 == 0) ? 1 : 0);
            return baseServer == 0 ? (((total / 2) % 2 == 0) ? 0 : 1) : (((total / 2) % 2 == 0) ? 1 : 0);
        }

        ServeType ChooseAIServe()
        {
            float r = Random.value;
            if (r < 0.46f) return (ServeType)Mathf.Clamp(opp.favoriteServe, 0, ServeCatalog.Count - 1);
            if (opp.rating < 75) return (ServeType)Random.Range(0, 3);
            if (r < 0.70f) return (ServeType)Random.Range(0, 4);
            return (ServeType)Random.Range(0, ServeCatalog.Count);
        }

        Vector3 ComputePlayerServeOrigin()
        {
            float sx = Mathf.Clamp(paddleX * 0.42f - 0.06f, -0.34f, 0.34f);
            return new Vector3(sx, ServeTossY, PlayerReadyZ);
        }

        Vector3 ComputeRivalServeOrigin()
        {
            float px = playerRig != null ? playerRig.LogicPointWorld.x : 0f;
            float sx = Mathf.Clamp(-px * 0.22f + (Random.value < 0.5f ? -0.10f : 0.10f), -0.30f, 0.30f);
            return new Vector3(sx, ServeTossY, 1.58f);
        }

        void CancelSwingsAndBuffer()
        {
            hasBufferedShot = false; playerSwingActive = false; aiSwingActive = false;
        }

        void BeginServeSetup(int forceServer = -1, int forceServe = -1)
        {
            phase = Phase.ServeSetup; phaseT = 0f;
            server = forceServer >= 0 ? forceServer : ServerForCurrentPoint();
            isServe = false; serveOwnBounced = false; serveNetTouched = false; validBounce = false; lastHitter = -1;
            ballInPlay = true; ballVel = Vector3.zero; ballTop = ballSide = 0f; serveStrikeScheduled = false;
            ptrId = PtrNone; pressMoved = false; slowmoT = 0f;
            CancelSwingsAndBuffer();
            rallyHits = 0; GamePointText = ComputeGamePointText();
            playerRig.SetMode(RigMode.Ready); oppRig.SetMode(RigMode.Ready);
            playerRig.ResetPoseTargets(0f, PlayerReadyZ); oppRig.ResetPoseTargets(0f, RivalReadyZ);
            paddleX = 0f;
            playerRig.SetTargetX(paddleX); playerRig.SetTargetZ(PlayerReadyZ);
            aiPredictTimer = 0f; playerPredTimer = 0f; aiPred = new BallPhysics.Prediction(); playerPred = new BallPhysics.Prediction();
            autoServeTimer = 0.82f;
            cam.SetServeLean(0f);
            if (ballTrail != null) { ballTrail.emitting = false; ballTrail.Clear(); }

            if (server == 0)
            {
                if (forceServe >= 0) selectedServe = Mathf.Clamp(forceServe, 0, ServeCatalog.Count - 1);
                selectedServe = Mathf.Clamp(selectedServe, 0, ServeCatalog.Count - 1);
                serveOrigin = ComputePlayerServeOrigin();
                ballPos = serveOrigin;
                playerRig.SetServePreview(selectedServe, serveOrigin);
                oppRig.ClearServeState(); oppRig.ResetTargetY();
            }
            else
            {
                currentOppServe = forceServe >= 0 ? (ServeType)Mathf.Clamp(forceServe, 0, ServeCatalog.Count - 1) : ChooseAIServe();
                serveOrigin = ComputeRivalServeOrigin();
                ballPos = serveOrigin;
                oppRig.SetServePreview((int)currentOppServe, serveOrigin);
                playerRig.ClearServeState(); playerRig.ResetTargetY();
                aiServeTimer = Mathf.Lerp(0.86f, 0.60f, Mathf.InverseLerp(60f, 98f, opp.rating));
            }
            if (ballT != null) { ballT.gameObject.SetActive(true); ballT.position = ballPos; }
            onScoreChanged?.Invoke();
        }

        void UpdateServeSetup(float dt)
        {
            if (phase != Phase.ServeSetup) return;
            ballPos = serveOrigin; ballVel = Vector3.zero;
            if (server == 1)
            {
                aiServeTimer -= dt;
                if (aiServeTimer <= 0f) StartTossForServer(1);
            }
        }

        void TossServe() { if (phase == Phase.ServeSetup && server == 0) StartTossForServer(0); }

        void StartTossForServer(int who)
        {
            phase = Phase.ServeToss; phaseT = 0f;
            int serveIdx = who == 0 ? selectedServe : (int)currentOppServe;
            tossStartPos = serveOrigin; serveOrigin = tossStartPos;
            float v0 = TossVelBase * ServeCatalog.Get(serveIdx).tossScale;
            tossVelY = v0;
            ballPos = tossStartPos; ballVel = new Vector3(0f, v0, 0f); ballTop = ballSide = 0f;
            serveStrikeScheduled = false;
            float rise = v0 * v0 / (2f * -TossGravity);
            if (who == 0) playerRig.TriggerServeTossAnim(selectedServe, tossStartPos, rise);
            else oppRig.TriggerServeTossAnim((int)currentOppServe, tossStartPos, rise);
            if (ballTrail != null) { ballTrail.emitting = false; ballTrail.Clear(); }
        }

        void ScheduleServeStrike(int who)
        {
            if (phase != Phase.ServeToss || serveStrikeScheduled) return;
            int serveIdx = who == 0 ? selectedServe : (int)currentOppServe;
            float apexT = tossVelY / -TossGravity;
            float ideal = apexT + 0.025f;
            float contactT = Mathf.Max(phaseT + ServeStrikeLead, ideal);
            float yAt = tossStartPos.y + tossVelY * contactT + 0.5f * TossGravity * contactT * contactT;
            if (yAt < BallPhysics.TableTop + 0.18f)
            {
                // late tap: still try to strike quickly if the ball is catchable
                contactT = phaseT + 0.085f;
                yAt = tossStartPos.y + tossVelY * contactT + 0.5f * TossGravity * contactT * contactT;
                if (yAt < BallPhysics.TableTop + 0.08f) return;
            }
            serveStrikeScheduled = true;
            serveStrikeContactT = contactT;
            serveContactBall = tossStartPos + Vector3.up * (tossVelY * contactT + 0.5f * TossGravity * contactT * contactT);
            float lead = Mathf.Max(0.085f, contactT - phaseT);
            if (who == 0) playerRig.TriggerServeStrike(serveIdx, serveContactBall, lead);
            else oppRig.TriggerServeStrike(serveIdx, serveContactBall, lead);
        }

        void UpdateServeToss(float dt)
        {
            if (phase != Phase.ServeToss) return;
            int who = server;
            if (who == 1 && !serveStrikeScheduled && phaseT >= 0.09f) ScheduleServeStrike(1);

            if (!serveStrikeScheduled)
            {
                ballVel = new Vector3(0f, tossVelY + TossGravity * Mathf.Min(phaseT, 10f), 0f);
                ballPos = tossStartPos + Vector3.up * (tossVelY * phaseT + 0.5f * TossGravity * phaseT * phaseT);
                ballPos.x = tossStartPos.x; ballPos.z = tossStartPos.z;
                cam.SetServeLean(PaddleGeo.Smooth(Mathf.Clamp01(phaseT / 0.25f)) * 0.75f);
                if (ballVel.y < -0.2f && ballPos.y <= tossStartPos.y - 0.035f)
                {
                    // No auto-serve: a dropped toss simply resets to the serve setup for a retry.
                    if (who == 0)
                    {
                        playerServeDrops++;
                        onSmallNote?.Invoke("TOSS DROPPED — TAP TOSS TO TRY AGAIN");
                        AudioManager.I?.Sfx("floor_bounce", 0.28f, 1.05f);
                        BeginServeSetup(0, selectedServe);
                    }
                    else BeginServeSetup(1, (int)currentOppServe);
                }
                return;
            }

            // Scheduled strike: ball follows exact gravity arc; at contact time it is anchored to the predicted contact point.
            float t = Mathf.Min(phaseT, serveStrikeContactT);
            ballPos = tossStartPos + new Vector3(0f, tossVelY * t + 0.5f * TossGravity * t * t, 0f);
            ballVel = new Vector3(0f, tossVelY + TossGravity * t, 0f);
            cam.SetServeLean(0.75f);
            if (phaseT >= serveStrikeContactT)
            {
                ballPos = serveContactBall;
                ExecuteServeContact(who, serveContactBall);
            }
        }

        void ExecuteServeContact(int who, Vector3 contactPos)
        {
            int serveIdx = who == 0 ? selectedServe : (int)currentOppServe;
            var def = ServeCatalog.Get(serveIdx);
            int mirror = (who == 1 && Random.value < 0.5f) ? -1 : 1;
            float top = def.top;
            float side = def.side * mirror;
            float tx, tz;
            float jitter = Random.Range(-0.022f, 0.022f);
            if (who == 0)
            {
                tx = Mathf.Clamp(paddleX * 0.62f + def.placementBias * 0.35f + jitter, -0.52f, 0.52f);
                tz = Mathf.Clamp(Random.Range(def.depthMin, def.depthMax), 0.48f, 1.24f);
            }
            else
            {
                float px = playerRig.LogicPointWorld.x;
                float away = px > 0.05f ? -1f : (px < -0.05f ? 1f : (Random.value < 0.5f ? -1f : 1f));
                float baseX = away * Random.Range(0.32f, 0.50f) * (1f - Mathf.Abs(def.placementBias) * 0.30f) + def.placementBias * 0.18f * away + jitter;
                tx = Mathf.Clamp(baseX, -0.52f, 0.52f);
                tz = -Mathf.Clamp(Random.Range(def.depthMin, def.depthMax), 0.48f, 1.24f);
            }
            // contact position must be in server's own half of the table geometry (behind the end line)
            Vector3 start = contactPos;
            start.y = Mathf.Clamp(start.y, BallPhysics.TableTop + 0.16f, 1.55f);
            ballPos = start;
            Vector3 target = new Vector3(tx, BallPhysics.TableTop, tz);
            // per-serve pace (ServeDef.timeScale) keeps the slower, readable serve speeds while preserving each serve's character
            Vector3 v = BallPhysics.SolveServe(start, target, top, side, def.timeScale, out float flight, out bool ok, out float clr);
            if (!ok)
            {
                float safeZ = -Mathf.Sign(start.z) * 0.90f;
                v = BallPhysics.SolveServe(start, new Vector3(0f, BallPhysics.TableTop, safeZ), top * 0.3f, side * 0.2f, 1f, out flight, out ok, out clr);
                if (ok) { target = new Vector3(0f, BallPhysics.TableTop, safeZ); }
            }
            lastServeSolved = ok; lastServeClearance = clr;
            ballVel = v; ballTop = top; ballSide = side;
            lastHitter = who; isServe = true; serveOwnBounced = false; serveNetTouched = false; validBounce = false;
            rallyHits = 1; phase = Phase.Rally; phaseT = 0f; slowmoT = 0f; serveStrikeScheduled = false;
            lastShotKind = SwingKind.Serve;
            cam.SetServeLean(0f);
            if (who == 0) playerRig.RealignContact(ballPos); else oppRig.RealignContact(ballPos);
            trailColor = who == 0 ? def.trailColor : Color.Lerp(new Color(1f, 0.84f, 0.62f), opp.Paddle.accent, 0.35f);
            trailWidth = 0.96f;
            if (ballTrail != null) { ballTrail.Clear(); ballTrail.emitting = true; }

            AudioManager.I?.Sfx(who == 0 ? "paddle_0" : "paddle_2", 0.72f, 1.06f);
            Color burst = who == 0 ? def.trailColor : new Color(1f, 0.88f, 0.70f);
            fx.HitBurst(ballPos, burst, 0.72f, 9, 1.55f);
            cam.Punch(who == 0 ? 0.17f : 0.10f);
            if (who == 0) cam.ZoomKick(0.10f);
            int ck = def.top > 0.25f ? 1 : (def.top < -0.25f ? 2 : 4);
            string title = (who == 0 ? "YOUR " : "RIVAL ") + def.name;
            string sub = $"{def.spinKind} · {BallPhysics.SpinRpm(top, side):N0} RPM · {def.spinFeel}";
            PostSpinCallout(title, sub, ck, who == 0 ? def.accent : Color.Lerp(def.accent, new Color(1f, 0.62f, 0.44f), 0.25f));

            if (who == 0)
            {
                // rival's read on the serve: reaction delay + spin-weighted placement error + occasional return fault
                aiReactTimer = opp.reaction * Random.Range(0.8f, 1.2f);
                float spinLoad = Mathf.Abs(def.side) * 0.55f + Mathf.Max(0f, def.top) * 0.22f + Mathf.Abs(def.placementBias) * 0.6f;
                aiErrorX = NextGaussian() * opp.errorRate * (0.40f + spinLoad * 0.55f) + (Random.value < 0.5f ? -1f : 1f) * def.placementBias * 0.20f;
                float serveTrouble = Mathf.Clamp01(0.030f + spinLoad * 0.070f - (opp.rating - 60f) * 0.0013f);
                aiFaultRoll = Random.value < serveTrouble;
                aiPredictTimer = 0f; aiPred = new BallPhysics.Prediction();
            }
            else
            {
                playerPredTimer = 0f; playerPred = new BallPhysics.Prediction();
                aiReactTimer = 0f;
            }
            Debug.Log($"[Serve] {(who == 0 ? "Player" : "Rival")} {def.name} ok={ok} top={top:0.00} side={side:0.00} target=({tx:0.00},{tz:0.00}) clr={clr:0.000} t={flight:0.00}s start=({start.x:0.00},{start.y:0.00},{start.z:0.00})");
            if (debugFreezeNextContact) { debugFreezeNextContact = false; DebugFreezeContact((who == 0 ? "player_serve_" : "rival_serve_") + def.id); }
        }

        void DebugFreezeContact(string shotTag)
        {
            debugFrozenContact = true; debugFrozenTitle = spinCalloutTitle; debugFrozenShot = shotTag;
            paused = true; Time.timeScale = 0f;
            playerRig.DebugPinContact(); oppRig.DebugPinContact();
            Debug.Log($"[ContactFreeze] shot={shotTag} title={spinCalloutTitle} ball=({ballPos.x:0.000},{ballPos.y:0.000},{ballPos.z:0.000}) playerBlade=({playerRig.BladeCenterWorld.x:0.000},{playerRig.BladeCenterWorld.y:0.000},{playerRig.BladeCenterWorld.z:0.000}) oppBlade=({oppRig.BladeCenterWorld.x:0.000},{oppRig.BladeCenterWorld.y:0.000},{oppRig.BladeCenterWorld.z:0.000})");
        }

        public void ResumeDebugFreeze()
        {
            if (!debugFrozenContact) return;
            debugFrozenContact = false; paused = false; Time.timeScale = ActiveTimeScale();
            if (playerRig != null) playerRig.DebugUnpin();
            if (oppRig != null) oppRig.DebugUnpin();
        }

        // ==================================================================
        // rally
        // ==================================================================
        void UpdateRally(float dt)
        {
            bool playerDue = false, aiDue = false;
            if (playerSwingActive)
            {
                playerSwingT += dt;
                if (playerSwingT >= playerSwingLead) playerDue = true;
            }
            else TryStartPlayerSwing();
            if (aiSwingActive)
            {
                aiSwingT += dt;
                if (aiSwingT >= aiSwingLead) aiDue = true;
            }

            events.Clear();
            BallPhysics.Step(ref ballPos, ref ballVel, ref ballTop, ref ballSide, dt, events);
            foreach (var ev in events)
            {
                if (phase != Phase.Rally) break;
                if (ev.type == BallEventType.Table) HandleTableBounce(ev);
                else if (ev.type == BallEventType.Net) HandleNet(ev);
                else if (ev.type == BallEventType.Floor) HandleFloor(ev);
            }
            if (phase != Phase.Rally) { smashAvailable = false; CancelSwingsAndBuffer(); return; }

            if (aiDue && aiSwingActive)
            {
                aiSwingActive = false;
                ExecuteAIContact();
                if (phase != Phase.Rally) { smashAvailable = false; CancelSwingsAndBuffer(); return; }
            }
            if (playerDue && playerSwingActive)
            {
                playerSwingActive = false;
                ExecutePlayerContact();
                if (phase != Phase.Rally) { smashAvailable = false; CancelSwingsAndBuffer(); return; }
            }

            UpdatePlayerPredictionAndAssist(dt);
            UpdateAI(dt);

            bool incoming = lastHitter == 1 && validBounce && ballVel.z < -0.15f;
            bool canSmash = incoming && ballPos.y > BallPhysics.TableTop + 0.18f && ballPos.y < 1.66f &&
                            ballPos.z < playerRig.targetZ + 1.35f && ballPos.z > playerRig.targetZ - 0.90f;
            smashAvailable = canSmash && Time.unscaledTime >= smashReadyTime;
            playerRig.SetTargetX(paddleX); playerRig.SetTargetZ(PlayerReadyZ);
        }

        void UpdatePlayerPredictionAndAssist(float dt)
        {
            bool incomingToPlayer = phase == Phase.Rally && lastHitter == 1 && (isServe || validBounce || ballVel.z < -0.2f) &&
                                    ballPos.z > playerRig.targetZ - 0.78f;
            playerRig.SetCombatFocus(incomingToPlayer);
            playerPredTimer -= dt;
            bool incoming = lastHitter == 1 && ballVel.z < -0.15f && ballPos.z > playerRig.targetZ - 0.9f;
            if (incoming)
            {
                if (playerPredTimer <= 0f)
                {
                    playerPredTimer = 0.030f;
                    playerPred = BallPhysics.PredictIntercept(ballPos, ballVel, ballTop, ballSide, -1, playerRig.targetZ, 2.8f);
                }
                if (playerPred.valid)
                {
                    playerRig.SetInterceptY(playerPred.interceptPos.y + 0.01f);
                    bool pointerHeld = ptrId != PtrNone;
                    bool noTouch = Time.time - lastDragTime > 0.45f && !pointerHeld && !autoPlay;
                    if (SaveData.D.hitAssist == 1 && noTouch)
                    {
                        float lx = Mathf.Clamp(playerPred.interceptPos.x, -0.82f, 0.82f);
                        paddleX = Mathf.MoveTowards(paddleX, lx, 1.95f * dt);
                        playerRig.SetTargetX(paddleX);
                    }
                }
                else
                {
                    if (ballPos.z > playerRig.targetZ - 0.5f && ballPos.z < playerRig.targetZ + 2.0f)
                        playerRig.SetInterceptY(ballPos.y + 0.03f);
                }
            }
            else if (lastHitter == 0 || !validBounce)
            {
                playerRig.ResetTargetY();
            }
        }

        int PlayerShotVariant(SwingKind kind, float contactDx, float aim01)
        {
            if (kind == SwingKind.Drive)
            {
                if (contactDx < -0.07f) return 1;                        // backhand drive
                if (contactDx < 2f && aim01 < -0.55f && contactDx < 0.16f) return 2; // inside-out hook drive
                return 0;
            }
            return contactDx < -0.04f ? 1 : 0;
        }

        void TryStartPlayerSwing()
        {
            if (!hasBufferedShot) return;
            if (Time.time - bufferedAt > ShotBufferLife)
            {
                Debug.Log($"[Buffer] expired kind={bufferedKind} age={Time.time - bufferedAt:0.00}s ballZ={ballPos.z:0.00} lastHitter={lastHitter} validBounce={validBounce}");
                hasBufferedShot = false; return;
            }
            if (phase != Phase.Rally || !validBounce || lastHitter != 1) return;
            float lead = FrameLead(PlayerSwingLead);
            BallPhysics.PredictBall(ballPos, ballVel, ballTop, ballSide, lead, out Vector3 predPos, out Vector3 predVel);
            float tz = playerRig.targetZ;
            bool inX = Mathf.Abs(predPos.x - paddleX) <= 0.56f;
            // The window reaches 1.05 m behind the ready plane: a deep, fast ball has already crossed the whole
            // window by the time the 0.135 s swing lead is added, so the old 0.60 m back edge made those balls unhittable.
            bool standard = predVel.z < -0.05f && inX &&
                            predPos.z >= tz - 1.05f && predPos.z <= tz + 0.52f &&
                            predPos.y >= 0.44f && predPos.y <= 1.85f;
            bool early = false;
            if (!standard && predVel.z < -0.05f && inX &&
                predPos.z > tz + 0.52f && predPos.z <= tz + 1.25f &&
                predPos.y >= 0.42f && predPos.y <= 1.65f)
            {
                // A drop shot / dink that dies before the normal contact zone: lunge forward and take it early.
                early = BallPhysics.WillDieShort(ballPos, ballVel, ballTop, ballSide, tz + 0.52f, 1.3f);
            }
            if (!standard && !early) return;

            SwingKind kind = bufferedKind;
            if (kind == SwingKind.Smash && !smashAvailable) kind = SwingKind.Drive;
            hasBufferedShot = false;
            float rootX = cam.transform.position.x;
            float contactDx = predPos.x - rootX;
            int variant = PlayerShotVariant(kind, contactDx, bufferedDirX);
            playerSwingActive = true; playerSwingKind = kind; playerSwingVariant = variant;
            playerSwingDirX = bufferedDirX; playerSwingPower = bufferedPower;
            playerSwingLead = lead; playerSwingT = 0f;
            playerSwingContactPos = predPos; playerSwingContactVel = predVel;
            playerRig.TriggerShot(kind, variant, predPos, lead);
            playerSwings++;
        }

        void ExecutePlayerContact()
        {
            if (phase != Phase.Rally || !validBounce || lastHitter != 1) return;
            SwingKind kind = playerSwingKind;
            int variant = playerSwingVariant;
            float dirX = Mathf.Clamp(playerSwingDirX, -1f, 1f);
            float power = Mathf.Clamp01(playerSwingPower);
            // Contact happens at the exact frame the rig reaches its contact pose: anchor the ball to the predicted
            // contact point so bat and ball meet exactly even if the frame delta varied slightly during the swing.
            ballPos = playerSwingContactPos; ballVel = playerSwingContactVel;
            Vector3 start = ballPos;
            if (start.y < BallPhysics.TableTop + 0.06f) { start.y = BallPhysics.TableTop + 0.06f; ballPos.y = start.y; }
            playerRig.RealignContact(start);

            float px = paddleX;
            float sweetDx = Mathf.Abs(start.x - px);
            float sweetDy = Mathf.Abs(start.y - 1.14f);
            bool perfect = sweetDx < 0.16f && sweetDy < 0.13f;
            float speedMul = (highGear ? 1.05f : 1f) * (perfect ? 1.03f : 1f);
            speedMul *= 1f + Mathf.Clamp(rallyHits - 2, 0, 6) * HeatPaceGain;

            // Gesture-driven placement: dirX steers left/right, power sets how deep the ball lands.
            // Ball speeds are deliberately tuned slow and readable — see the *T constants at the top of the class.
            float tx, tzTarget, T, top, side, clearance;
            float jx = Random.Range(-0.02f, 0.02f);
            switch (kind)
            {
                case SwingKind.Topspin:
                    tx = Mathf.Clamp(dirX * 0.58f + jx, -0.58f, 0.58f);
                    tzTarget = Mathf.Clamp(Mathf.Lerp(0.84f, 1.17f, power) + Random.Range(0f, 0.03f), 0.80f, 1.20f);
                    T = PlayerTopspinT / speedMul; top = 1.10f + (highGear ? 0.12f : 0f); clearance = 0.055f;
                    side = Mathf.Clamp(dirX * 0.28f + (dirX < -0.15f ? -0.05f : (dirX > 0.15f ? 0.05f : 0f)), -0.34f, 0.34f);
                    break;
                case SwingKind.Backspin:
                    tx = Mathf.Clamp(dirX * 0.54f + jx, -0.54f, 0.54f);
                    tzTarget = Mathf.Clamp(Mathf.Lerp(0.50f, 0.84f, power) + Random.Range(0f, 0.03f), 0.48f, 0.88f);
                    T = PlayerChopT / speedMul; top = -1.05f - (highGear ? 0.06f : 0f); clearance = 0.050f;
                    side = Mathf.Clamp(dirX * 0.14f, -0.22f, 0.22f);
                    break;
                case SwingKind.Drop:
                    tx = Mathf.Clamp(dirX * 0.48f + jx * 0.6f, -0.48f, 0.48f);
                    tzTarget = Mathf.Lerp(0.32f, 0.50f, power);
                    T = PlayerDropT / speedMul; top = -0.95f; clearance = 0.050f;
                    side = Mathf.Clamp(dirX * 0.06f, -0.08f, 0.08f);
                    break;
                case SwingKind.Smash:
                    {
                        float aiWX = oppRig.LogicPointWorld.x;
                        float aimSign = aiWX > 0.04f ? -1f : (aiWX < -0.04f ? 1f : (dirX >= 0f ? 1f : -1f));
                        tx = Mathf.Clamp(aimSign * Mathf.Lerp(0.38f, 0.55f, Random.value), -0.57f, 0.57f);
                        tzTarget = Random.Range(0.98f, 1.20f);
                        T = PlayerSmashT / speedMul; top = 0.18f; clearance = 0.038f;
                        side = Mathf.Clamp(dirX * 0.10f + aimSign * 0.05f, -0.20f, 0.20f);
                        break;
                    }
                default: // flat drive
                    tx = Mathf.Clamp(dirX * 0.57f + jx, -0.57f, 0.57f);
                    tzTarget = Mathf.Clamp(Mathf.Lerp(0.74f, 1.12f, power) + Random.Range(0f, 0.03f), 0.70f, 1.15f);
                    T = PlayerDriveT / speedMul; top = 0.32f + (highGear ? 0.12f : 0f); clearance = 0.045f;
                    side = Mathf.Clamp(dirX * 0.22f + (variant == 2 ? -0.12f : 0f), -0.32f, 0.32f);
                    break;
            }
            Vector3 target = new Vector3(tx, BallPhysics.TableTop, tzTarget);
            Vector3 v = BallPhysics.SolveShot(start, target, T, top, side, clearance, out float flight, out bool ok, out float clr);
            if (!ok)
            {
                v = BallPhysics.SolveShot(start, new Vector3(0f, BallPhysics.TableTop, kind == SwingKind.Drop ? 0.44f : 0.92f), Mathf.Max(T, 0.72f) * 1.1f, top * 0.4f, 0f, clearance + 0.02f, out flight, out ok, out clr);
                top *= 0.4f; side = 0f;
            }
            ballVel = v; ballTop = top; ballSide = side;
            lastHitter = 0; validBounce = false; isServe = false; rallyHits++; lastShotKind = kind;
            statMaxRally = Mathf.Max(statMaxRally, rallyHits);
            statTopSpeed = Mathf.Max(statTopSpeed, v.magnitude);
            if (kind == SwingKind.Smash) { statSmashes++; smashReadyTime = Time.unscaledTime + 1.15f; }
            if (perfect && !galleryMode)
            {
                statPerfects++;
                if (Time.unscaledTime - lastPerfectTime > 0.8f) { lastPerfectTime = Time.unscaledTime; onSmallNote?.Invoke(variant == 1 ? "PERFECT BACKHAND!" : "PERFECT!"); }
            }
            float heatGain = 9f + (perfect ? 7f : 0f) + (kind == SwingKind.Smash ? 7f : 0f) + (kind == SwingKind.Topspin || kind == SwingKind.Backspin || kind == SwingKind.Drop ? 2f : 0f);
            if (!highGear && !galleryMode) heat = Mathf.Min(100f, heat + heatGain * (rallyHits > 1 ? 1f : 0.5f));

            aiReactTimer = opp.reaction * Random.Range(0.8f, 1.2f);
            aiErrorX = NextGaussian() * opp.errorRate * 0.30f;
            float failChance = opp.errorRate * 0.055f;
            if (kind == SwingKind.Smash) failChance += Mathf.Clamp(0.28f - (opp.rating - 55f) * 0.0048f, 0.03f, 0.32f);
            if (kind == SwingKind.Topspin) failChance *= 0.8f;
            if (kind == SwingKind.Drop)
            {
                // a well-disguised short ball makes the rival stretch: slower movers are likelier to miss it
                failChance += Mathf.Clamp(0.11f - opp.moveSpeed * 0.028f, 0.015f, 0.06f);
                aiErrorX = NextGaussian() * opp.errorRate * 0.55f;
            }
            if (highGear) failChance += 0.025f;
            // slower balls make rallies longer, so per-hit rally pressure is roughly halved (was 0.012) to keep totals fair
            failChance += Mathf.Clamp(rallyHits - 1, 0, 8) * 0.006f * (opp.errorRate / 0.21f);
            aiFaultRoll = Random.value < failChance;
            aiPredictTimer = 0f; aiPred = new BallPhysics.Prediction();

            trailWidth = kind == SwingKind.Smash ? 1.55f : (kind == SwingKind.Topspin ? 1.28f : (kind == SwingKind.Backspin ? 1.06f : (kind == SwingKind.Drop ? 0.86f : 1.02f)));
            if (highGear) trailWidth = Mathf.Max(trailWidth, 1.35f);
            trailColor = highGear ? Color.Lerp(new Color(0.98f, 0.96f, 0.90f), new Color(1f, 0.84f, 0.52f), 0.65f) : SpinTrailColor(top, side, kind);
            PlayHitFx(true, kind, ballPos, v, new Color(1f, 0.84f, 0.52f), new Color(0.78f, 0.92f, 1f), new Color(0.72f, 0.94f, 0.80f), new Color(0.98f, 0.96f, 0.90f));
            PostShotCallout(true, kind, top, side);
            playerPredTimer = 0f; playerPred = new BallPhysics.Prediction();
            Debug.Log($"[Shot] Player {kind} variant={variant} ok={ok} top={top:0.00} side={side:0.00} target=({tx:0.00},{tzTarget:0.00}) clr={clr:0.000} T={flight:0.00}s rally={rallyHits}");
            if (debugFreezeNextContact) { debugFreezeNextContact = false; DebugFreezeContact("player_" + kind); }
        }

        void ExecuteAIContact()
        {
            if (phase != Phase.Rally || lastHitter != 0) return;
            SwingKind kind = aiSwingKind;
            int variant = aiSwingVariant;
            bool fault = aiSwingFault;
            bool diggingDrop = lastShotKind == SwingKind.Drop; // stretched forward to a short ball → soft, defensive return
            // Anchor to the rival rig's exact contact point so the paddle always meets the ball cleanly.
            ballPos = aiSwingContactPos; ballVel = aiSwingContactVel;
            Vector3 start = ballPos;
            if (start.y < BallPhysics.TableTop + 0.06f) { start.y = BallPhysics.TableTop + 0.06f; ballPos.y = start.y; }
            oppRig.RealignContact(start);

            float aiTempo = Mathf.Lerp(0.94f, 1.08f, Mathf.InverseLerp(60f, 98f, opp.rating));
            float tempo = aiTempo * (1f + Mathf.Clamp(rallyHits - 2, 0, 6) * AiRallyTempoGain);
            if (diggingDrop) tempo *= 0.86f;
            float playerWX = playerRig.LogicPointWorld.x;
            int aimSign = playerWX > 0.04f ? -1 : (playerWX < -0.04f ? 1 : (Random.value < 0.5f ? -1 : 1));
            if (kind == SwingKind.Backspin)
            {
                // chops are often directed short and across; keep them mostly away from the player's paddle side
                if (Random.value < 0.25f) aimSign = -aimSign;
            }
            else if (Random.value < 0.18f) aimSign = -aimSign;
            float tx, tz, T, top, side, clearance;
            switch (kind)
            {
                case SwingKind.Topspin:
                    tx = Mathf.Clamp(aimSign * Mathf.Lerp(0.38f, 0.58f, Random.value), -0.58f, 0.58f);
                    tz = -Mathf.Lerp(0.96f, 1.18f, Random.value);
                    T = AiTopspinT / tempo; top = 1.08f; clearance = 0.055f;
                    side = Mathf.Clamp(-aimSign * Random.Range(0.16f, 0.30f), -0.34f, 0.34f);
                    break;
                case SwingKind.Backspin:
                    tx = Mathf.Clamp(aimSign * Mathf.Lerp(0.28f, 0.52f, Random.value), -0.56f, 0.56f);
                    tz = -Mathf.Lerp(0.52f, 0.80f, Random.value);
                    T = AiChopT / tempo; top = -1.05f; clearance = 0.050f;
                    side = Mathf.Clamp(Random.Range(-0.16f, 0.16f), -0.18f, 0.18f);
                    break;
                case SwingKind.Drop:
                    tx = Mathf.Clamp(aimSign * Mathf.Lerp(0.10f, 0.44f, Random.value), -0.48f, 0.48f);
                    tz = -Mathf.Lerp(0.32f, 0.50f, Random.value);
                    T = AiDropT / tempo; top = -0.95f; clearance = 0.050f;
                    side = Mathf.Clamp(Random.Range(-0.06f, 0.06f), -0.08f, 0.08f);
                    break;
                case SwingKind.Smash:
                    tx = Mathf.Clamp(aimSign * Mathf.Lerp(0.40f, 0.57f, Random.value), -0.58f, 0.58f);
                    tz = -Mathf.Lerp(0.94f, 1.16f, Random.value);
                    T = AiSmashT / tempo; top = 0.18f; clearance = 0.038f;
                    side = Mathf.Clamp(Random.Range(-0.10f, 0.10f), -0.14f, 0.14f);
                    break;
                default:
                    tx = Mathf.Clamp(aimSign * Mathf.Lerp(0.34f, 0.56f, Random.value) * (diggingDrop ? 0.72f : 1f), -0.57f, 0.57f);
                    tz = -Mathf.Lerp(0.84f, 1.10f, Random.value) * (diggingDrop ? 0.84f : 1f);
                    T = AiDriveT / tempo * (diggingDrop ? 1.16f : 1f); top = diggingDrop ? 0.50f : 0.32f; clearance = 0.045f;
                    side = Mathf.Clamp(Random.Range(-0.22f, 0.22f), -0.26f, 0.26f);
                    break;
            }
            Vector3 v;
            float flight, clr; bool ok;
            if (fault)
            {
                // rare unforced error: AI sends it wide/long
                float fx = (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.86f, 1.00f);
                float fz = -Random.Range(0.55f, 0.95f);
                float TF = 0.80f;
                v = new Vector3((fx - start.x) / TF, (BallPhysics.TableTop - start.y) / TF - 0.5f * BallPhysics.Gravity * TF, (fz - start.z) / TF);
                top = 0.20f; side = 0f; ok = true; flight = TF; clr = 0f;
            }
            else
            {
                Vector3 target = new Vector3(Mathf.Clamp(tx, -0.58f, 0.58f), BallPhysics.TableTop, tz);
                v = BallPhysics.SolveShot(start, target, T, top, side, clearance, out flight, out ok, out clr);
                if (!ok)
                {
                    v = BallPhysics.SolveShot(start, new Vector3(0f, BallPhysics.TableTop, -0.92f), Mathf.Max(T, 0.72f) * 1.1f, top * 0.4f, 0f, clearance + 0.02f, out flight, out ok, out clr);
                    top *= 0.4f; side = 0f;
                }
            }
            ballVel = v; ballTop = top; ballSide = side;
            lastHitter = 1; validBounce = false; isServe = false; rallyHits++; lastShotKind = kind;
            statTopSpeed = Mathf.Max(statTopSpeed, v.magnitude);
            if (!highGear && !galleryMode) heat = Mathf.Min(100f, heat + 3.2f);

            trailColor = SpinTrailColor(top, side, kind);
            trailWidth = kind == SwingKind.Smash ? 1.42f : (kind == SwingKind.Topspin ? 1.22f : (kind == SwingKind.Backspin ? 1.04f : (kind == SwingKind.Drop ? 0.84f : 0.98f)));
            Color gold = new Color(1f, 0.80f, 0.52f), cream = new Color(1f, 0.92f, 0.80f);
            Color fxc = kind == SwingKind.Smash ? gold : Color.Lerp(new Color(0.96f, 0.94f, 0.88f), opp.Paddle.accent, 0.28f); fxc.a = 1f;
            if (kind == SwingKind.Smash)
            {
                fx.SmashBurst(start, gold);
                fx.FlashLight(start, new Color(1f, 0.82f, 0.58f), 4f, 0.20f);
                cam.Punch(0.42f); cam.Shake(0.20f, 0.25f);
                AudioManager.I?.Sfx("smash", 0.82f, 0.95f);
            }
            else
            {
                fx.HitBurst(start, fxc, kind == SwingKind.Drop ? 0.52f : 0.76f, 9, 1.55f);
                if (kind == SwingKind.Topspin)
                    fx.DirectionalBurst(start, new Color(0.68f, 0.90f, 1.0f), new Vector3(v.x * 0.25f, 0.90f, v.z * 0.32f), 13, 2.15f, 1.0f);
                else if (kind == SwingKind.Backspin)
                    fx.DirectionalBurst(start, new Color(0.64f, 0.98f, 0.78f), new Vector3(v.x * 0.16f, -0.72f, Mathf.Abs(v.z) * 0.22f), 14, 1.85f, 1.0f);
                else if (kind == SwingKind.Drop)
                    fx.DirectionalBurst(start, new Color(0.84f, 0.97f, 0.94f), new Vector3(v.x * 0.20f, -0.30f, v.z * 0.34f), 8, 1.35f, 1.0f);
                else
                    fx.DirectionalBurst(start, new Color(0.99f, 0.94f, 0.86f), new Vector3(v.x * 0.35f, 0.10f, v.z * 0.45f), 8, 1.65f, 0.85f);
                cam.Punch(kind == SwingKind.Topspin ? 0.18f : (kind == SwingKind.Drop ? 0.09f : 0.13f));
                if (kind == SwingKind.Backspin) cam.Shake(0.04f, 0.12f);
                AudioManager.I?.Sfx("paddle_" + Random.Range(0, 4), kind == SwingKind.Drop ? 0.54f : 0.64f, kind == SwingKind.Drop ? 1.14f : 0.95f);
            }
            PostShotCallout(false, kind, top, side);
            playerPredTimer = 0f; playerPred = new BallPhysics.Prediction();
            Debug.Log($"[Shot] Rival {kind} variant={variant} fault={fault} ok={ok} top={top:0.00} side={side:0.00} target=({tx:0.00},{tz:0.00}) clr={clr:0.000} T={flight:0.00}s rally={rallyHits}");
            if (debugFreezeNextContact) { debugFreezeNextContact = false; DebugFreezeContact("rival_" + kind); }
        }

        Color SpinTrailColor(float top, float side, SwingKind kind)
        {
            if (kind == SwingKind.Smash) return new Color(1f, 0.82f, 0.50f);
            if (kind == SwingKind.Topspin) return new Color(0.62f, 0.86f, 1.0f);
            if (kind == SwingKind.Backspin) return new Color(0.62f, 0.96f, 0.76f);
            if (kind == SwingKind.Drop) return new Color(0.80f, 0.95f, 0.92f);
            if (Mathf.Abs(side) > 0.45f) return new Color(0.84f, 0.78f, 1.0f);
            return new Color(0.96f, 0.94f, 0.88f);
        }

        void PlayHitFx(bool player, SwingKind kind, Vector3 pos, Vector3 vel, Color gold, Color sky, Color grass, Color cream)
        {
            if (kind == SwingKind.Drop)
            {
                // soft, cushioned touch: pale mint puff, tiny push, quiet muffled bat sound
                fx.HitBurst(pos, new Color(0.84f, 0.97f, 0.94f), 0.50f, 6, 1.05f);
                fx.DirectionalBurst(pos, new Color(0.80f, 0.97f, 0.92f), new Vector3(vel.x * 0.20f, -0.28f, vel.z * 0.30f), 8, 1.30f, 1.0f);
                cam.Punch(0.09f);
                AudioManager.I?.Sfx("paddle_" + Random.Range(0, 4), 0.58f, highGear ? 1.08f : 1.16f);
            }
            else if (kind == SwingKind.Smash)
            {
                fx.SmashBurst(pos, gold);
                fx.FlashLight(pos, new Color(1f, 0.9f, 0.7f), 5f, 0.22f);
                cam.Punch(0.68f); cam.Shake(0.30f, 0.30f); cam.ZoomKick(0.88f);
                post.Pulse(0.50f); post.Flash(0.10f);
                AudioManager.I?.Sfx("smash", 0.95f);
                slowmoT = 0.11f;
            }
            else
            {
                Color fxc = kind == SwingKind.Topspin ? Color.Lerp(sky, new Color(0.75f, 0.9f, 1f), 0.5f) : (kind == SwingKind.Backspin ? Color.Lerp(grass, new Color(0.78f, 1f, 0.82f), 0.5f) : cream);
                fx.HitBurst(pos, fxc, kind == SwingKind.Topspin || kind == SwingKind.Backspin ? 0.88f : 0.74f, kind == SwingKind.Topspin ? 11 : 9, kind == SwingKind.Topspin ? 1.85f : 1.45f);
                if (kind == SwingKind.Topspin)
                    fx.DirectionalBurst(pos, new Color(0.68f, 0.90f, 1.0f), new Vector3(vel.x * 0.25f, 0.90f, vel.z * 0.32f), 14, 2.25f, 1.0f);
                else if (kind == SwingKind.Backspin)
                    fx.DirectionalBurst(pos, new Color(0.64f, 0.98f, 0.78f), new Vector3(vel.x * 0.16f, -0.72f, Mathf.Abs(vel.z) * 0.22f), 15, 1.95f, 1.0f);
                else
                    fx.DirectionalBurst(pos, new Color(0.99f, 0.96f, 0.88f), new Vector3(vel.x * 0.35f, 0.10f, vel.z * 0.45f), 8, 1.75f, 0.85f);
                cam.Punch(kind == SwingKind.Topspin ? 0.26f : (kind == SwingKind.Backspin ? 0.22f : 0.18f));
                if (highGear) { post.Flash(0.05f); AudioManager.I?.Sfx("paddle_" + Random.Range(0, 4), 0.88f, 1.10f); }
                else AudioManager.I?.Sfx("paddle_" + Random.Range(0, 4), 0.82f, kind == SwingKind.Topspin ? 1.05f : 1.0f);
                if (kind == SwingKind.Backspin) cam.Shake(0.055f, 0.14f);
                if (kind == SwingKind.Topspin) cam.Shake(0.03f, 0.12f);
            }
        }

        void PostShotCallout(bool player, SwingKind kind, float top, float side)
        {
            string owner = player ? "YOUR " : "RIVAL ";
            string title; string sub; int ck; Color col;
            int rpm = BallPhysics.SpinRpm(top, side);
            if (kind == SwingKind.Topspin)
            {
                title = owner + "TOPSPIN LOOP"; ck = 1; col = new Color(0.55f, 0.82f, 1.0f);
                sub = $"HEAVY TOPSPIN · {rpm:N0} RPM · DIPS & KICKS FORWARD";
            }
            else if (kind == SwingKind.Backspin)
            {
                title = owner + "BACKSPIN CHOP"; ck = 2; col = new Color(0.56f, 0.92f, 0.68f);
                sub = $"HEAVY BACKSPIN · {rpm:N0} RPM · FLOATS, CHECKS & CRAWLS";
            }
            else if (kind == SwingKind.Smash)
            {
                title = owner + "SMASH"; ck = 3; col = new Color(1.0f, 0.82f, 0.42f);
                sub = $"FLAT POWER · {rpm:N0} RPM · TOO HOT TO HANDLE";
            }
            else if (kind == SwingKind.Drop)
            {
                title = owner + "DROP SHOT"; ck = 4; col = new Color(0.70f, 0.95f, 0.88f);
                sub = $"SOFT TOUCH · {rpm:N0} RPM · FLOATS & DIES SHORT";
            }
            else
            {
                title = owner + "DRIVE"; ck = 0; col = new Color(0.96f, 0.93f, 0.84f);
                sub = Mathf.Abs(side) > 0.35f ? $"SIDE-SPUN DRIVE · {rpm:N0} RPM · CURVES IN THE AIR" : $"CONTROLLED DRIVE · {rpm:N0} RPM · STEADY PACE";
            }
            if (!player) col = Color.Lerp(col, new Color(1f, 0.70f, 0.52f), 0.28f);
            PostSpinCallout(title, sub, ck, col);
        }

        void PostSpinCallout(string title, string sub, int kind, Color color)
        {
            spinCalloutSeq++;
            spinCalloutTitle = title; spinCalloutSub = sub; spinCalloutKind = kind; spinCalloutColor = color;
            spinCalloutAt = Time.unscaledTime;
        }

        float NextGaussian()
        {
            float u1 = 1f - Random.value, u2 = 1f - Random.value;
            return Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Cos(2f * Mathf.PI * u2);
        }

        void UpdateAI(float dt)
        {
            bool approaching = lastHitter == 0 && ballVel.z > 0.30f && ballPos.z < 1.95f && phase == Phase.Rally;
            oppRig.SetCombatFocus(approaching || aiSwingActive);
            if (!approaching || aiSwingActive)
            {
                if (!aiSwingActive) oppRig.ResetTargetY();
                return;
            }
            aiPredictTimer -= dt;
            if (aiPredictTimer <= 0f)
            {
                aiPredictTimer = 0.025f;
                aiPred = BallPhysics.PredictIntercept(ballPos, ballVel, ballTop, ballSide, +1, oppRig.targetZ, 2.8f);
            }
            aiReactTimer -= dt;
            if (aiReactTimer <= 0f && aiPred.valid)
            {
                float desiredX = Mathf.Clamp(aiPred.interceptPos.x + aiErrorX, -0.86f, 0.86f);
                float desiredY = Mathf.Clamp(aiPred.interceptPos.y + 0.01f, 0.74f, 1.58f);
                // Footwork is scaled to the slower ball speeds: the old 0.92 factor assumed ~40 % less air time,
                // so 0.68 keeps the same "can be stretched by wide shots" balance without making rivals statues.
                float maxSpeed = opp.moveSpeed * 0.68f;
                float newX = Mathf.MoveTowards(oppRig.targetX, desiredX, maxSpeed * dt);
                oppRig.SetTargetX(newX);
                oppRig.SetInterceptY(desiredY);
                oppRig.SetTargetZ(RivalReadyZ);
            }
            if (aiSwingActive || aiReactTimer > 0f) return;
            if (!validBounce || lastHitter != 0) return;

            float lead = FrameLead(AiSwingLead);
            BallPhysics.PredictBall(ballPos, ballVel, ballTop, ballSide, lead, out Vector3 predPos, out Vector3 predVel);
            if (predVel.z < 0.25f) return;
            if (predPos.y < 0.42f || predPos.y > 1.82f) return;
            // Normal balls are met as they reach the rival's strike plane. Short balls (drop shots) die before that
            // plane, so the rival waits for the ball to rise and takes it near its post-bounce apex instead.
            bool normalWindow = predPos.z >= 1.20f && predPos.z <= 1.94f;
            bool shortWindow = aiPred.valid && aiPred.shortBall && predPos.z >= 0.45f && predPos.z <= 1.36f && ballVel.y <= 0.9f;
            if (!normalWindow && !shortWindow) return;
            if (Mathf.Abs(predPos.x - oppRig.targetX) > opp.reach + 0.14f) return;

            SwingKind kind = SwingKind.Drive;
            // Slower balls sit up higher for longer, so the smash gate is stricter than v2 (had to be > table + 0.20)
            // and the chance is scaled down — rivals now smash only when the ball genuinely pops up.
            bool canSmash = predPos.y > BallPhysics.TableTop + 0.32f && Mathf.Abs(predPos.x) < 0.88f;
            float r = Random.value;
            if (debugForceRivalShot >= 0) kind = (SwingKind)Mathf.Clamp(debugForceRivalShot, 0, 4); // 0..4 = drive/topspin/chop/smash/drop
            else if (shortWindow && !normalWindow) kind = SwingKind.Drive;      // digging out a drop shot: controlled push
            else if (lastShotKind == SwingKind.Drop) kind = SwingKind.Drive;    // no smash / loop off a drop shot — just dig it back
            else if (canSmash && r < opp.smashChance * 0.85f) kind = SwingKind.Smash;
            else if (ballTop < -0.30f && Random.value < 0.72f) kind = SwingKind.Topspin;
            else
            {
                float tp = opp.topspinChance;
                float rr = Random.value;
                float dropChance = Mathf.Lerp(0.015f, 0.085f, Mathf.InverseLerp(60f, 98f, opp.rating)); // AI drop shot variety
                if (rr < tp) kind = SwingKind.Topspin;
                else if (rr > 0.88f && opp.aggression < 0.80f) kind = SwingKind.Backspin;
                else if (rr > 0.62f && rr < 0.62f + dropChance && predPos.y > 0.86f && lastShotKind != SwingKind.Backspin) kind = SwingKind.Drop;
                else kind = SwingKind.Drive;
            }
            float localBallX = -(predPos.x - oppRig.targetX);
            int variant;
            if (kind == SwingKind.Drive) variant = localBallX < -0.05f ? 1 : (localBallX < 0.06f && Random.value < 0.25f ? 2 : 0);
            else variant = localBallX < -0.04f ? 1 : 0;

            bool fault = aiFaultRoll; aiFaultRoll = false;
            aiSwingActive = true; aiSwingKind = kind; aiSwingVariant = variant; aiSwingLead = lead; aiSwingT = 0f; aiSwingFault = fault;
            aiSwingContactPos = predPos; aiSwingContactVel = predVel;
            oppRig.TriggerShot(kind, variant, predPos, lead);
            aiSwings++;
        }

        // ==================================================================
        // bounce / point rules
        // ==================================================================
        void HandleTableBounce(BallEvent ev)
        {
            table?.Ripple(0.32f);
            AudioManager.I?.Sfx("table_" + Random.Range(0, 4), 0.72f, 1f, 0.05f);
            fx.Dust(ev.pos, new Color(0.97f, 0.95f, 0.88f), 0.55f);
            Color ring = Color.Lerp(new Color(0.98f, 0.96f, 0.90f, 0.55f), SpinTrailColor(ballTop, ballSide, lastShotKind), 0.55f); ring.a = 0.58f;
            fx.ShockRing(ev.pos + Vector3.up * 0.012f, ring, 0.065f, 0.40f, 0.30f, false, true);
            int side = ev.side;
            int hitterSide = lastHitter == 0 ? -1 : (lastHitter == 1 ? 1 : 0);
            if (hitterSide == 0) return;

            if (isServe)
            {
                if (side == hitterSide)
                {
                    if (serveOwnBounced) { AwardPoint(1 - lastHitter, lastHitter == 0 ? "SERVE FAULT" : "RIVAL FAULT", "Double bounce on the serve"); return; }
                    serveOwnBounced = true; validBounce = false;
                }
                else
                {
                    if (!serveOwnBounced) { AwardPoint(1 - lastHitter, lastHitter == 0 ? "SERVE FAULT" : "RIVAL FAULT", "Serve missed the server's side"); return; }
                    if (serveNetTouched) { LetReplay("LET!", "The serve clipped the net — replay"); return; }
                    isServe = false; validBounce = true; serveOwnBounced = false;
                }
            }
            else
            {
                if (side == hitterSide) { AwardPoint(1 - lastHitter, lastHitter == 0 ? "FAULT" : "RIVAL FAULT", lastHitter == 0 ? "Ball landed on your side" : "Ball landed on the rival's side"); return; }
                if (validBounce)
                {
                    int w = lastHitter;
                    string title = w == 0 ? "WINNER!" : "POINT LOST";
                    string sub = w == 0 ? WinnerSubtitle() : $"{opp.name.Split(' ')[0]} finds the open court";
                    AwardPoint(w, title, sub);
                    return;
                }
                validBounce = true;
            }
        }

        string WinnerSubtitle()
        {
            if (lastShotKind == SwingKind.Serve) { var sd = ServeCatalog.Get(selectedServe); return $"{sd.name} serve — unreturnable!"; }
            if (lastShotKind == SwingKind.Smash) return "SMASHED! Too hot to handle";
            if (lastShotKind == SwingKind.Topspin) return "Heavy topspin does the damage";
            if (lastShotKind == SwingKind.Backspin) return "The chop checks and skids past the paddle";
            if (lastShotKind == SwingKind.Drop) return "The drop shot dies on the table";
            if (rallyHits >= 8) return $"{rallyHits}-shot rally — brilliant table tennis!";
            return "Placed with precision";
        }

        void HandleNet(BallEvent ev)
        {
            table?.Ripple(0.85f);
            AudioManager.I?.Sfx("net_hit", 0.78f);
            fx.Dust(ev.pos, new Color(0.94f, 0.94f, 0.90f), 0.42f);
            if (isServe) { serveNetTouched = true; serveNetHits++; Debug.Log($"[ServeNet] serve clipped the net at ({ev.pos.x:0.00},{ev.pos.y:0.00})"); }
        }

        void HandleFloor(BallEvent ev)
        {
            AudioManager.I?.Sfx("floor_bounce", 0.50f, 0.95f);
            fx.Dust(ev.pos, new Color(0.88f, 0.86f, 0.80f), 0.5f);
            if (isServe)
            {
                if (serveNetTouched && serveOwnBounced) { LetReplay("LET!", "Serve touched the net — replay"); return; }
                AwardPoint(1 - lastHitter, lastHitter == 0 ? "SERVE FAULT" : "RIVAL FAULT", "The serve did not land on the table");
            }
            else
            {
                if (validBounce)
                {
                    if (lastHitter == 1)
                        Debug.Log($"[Miss] rival ball reached the floor: ball=({ballPos.x:0.00},{ballPos.y:0.00},{ballPos.z:0.00}) paddleX={paddleX:0.00} buf={hasBufferedShot} swing={playerSwingActive} predValid={(playerPred.valid ? 1 : 0)} predX={playerPred.interceptPos.x:0.00} predShort={(playerPred.shortBall ? 1 : 0)} predTime={playerPred.interceptTime:0.00} rally={rallyHits}");
                    AwardPoint(lastHitter, lastHitter == 0 ? "WINNER!" : "POINT LOST", lastHitter == 0 ? WinnerSubtitle() : "The ball flew past you");
                }
                else AwardPoint(1 - lastHitter, lastHitter == 0 ? "OUT!" : "POINT WON", lastHitter == 0 ? "Your shot missed the table" : $"{opp.name.Split(' ')[0]} sent it wide");
            }
        }

        // ==================================================================
        // scoring & progression
        // ==================================================================
        string ComputeGamePointText()
        {
            bool playerGamePoint = playerScore >= 10 && playerScore - aiScore >= 1;
            bool aiGamePoint = aiScore >= 10 && aiScore - playerScore >= 1;
            bool matchPointP = playerGamePoint && playerGames == neededGames - 1;
            bool matchPointA = aiGamePoint && aiGames == neededGames - 1;
            if (matchPointP || matchPointA) return "MATCH POINT";
            if (playerGamePoint || aiGamePoint) return "GAME POINT";
            return "";
        }

        void AwardPoint(int winner, string title, string sub)
        {
            if (phase != Phase.Rally) return;
            if (galleryMode) return;
            bool wasServeOnly = rallyHits <= 1;
            Debug.Log($"[Point] {(winner == 0 ? "PLAYER" : "RIVAL")} +1 — {title} ({sub}) → {playerScore + (winner == 0 ? 1 : 0)}-{aiScore + (winner == 1 ? 1 : 0)}");
            phase = Phase.PointOver; pointOverReplay = false; phaseT = 0f; smashRequestedClear(); smashAvailable = false;
            CancelSwingsAndBuffer();
            playerRig.CancelSwings(); oppRig.CancelSwings();
            playerRig.SetCombatFocus(false); oppRig.SetCombatFocus(false);
            pointWinner = winner;
            if (winner == 0)
            {
                if (wasServeOnly && server == 0) { title = "ACE!"; statAces++; }
                playerScore++; totalPlayerPoints++; statWinners++;
            }
            else
            {
                if (wasServeOnly && server == 1) { title = "ACE!"; }
                aiScore++; totalAiPoints++;
            }
            if (rallyHits > 0) statMaxRally = Mathf.Max(statMaxRally, rallyHits);
            if (statMaxRally > SaveData.D.bestRally) SaveData.D.bestRally = statMaxRally;

            gameWonBy = -1; matchWonBy = -1;
            bool gameOver = (playerScore >= 11 || aiScore >= 11) && Mathf.Abs(playerScore - aiScore) >= 2;
            if (gameOver)
            {
                gameWonBy = winner;
                if (winner == 0) playerGames++; else aiGames++;
                if (playerGames >= neededGames) matchWonBy = 0;
                else if (aiGames >= neededGames) matchWonBy = 1;
            }
            GamePointText = ComputeGamePointText();

            if (winner == 0)
            {
                playerRig.SetMode(RigMode.Celebrate); oppRig.SetMode(RigMode.Dejected);
                playerRig.TriggerEmote(true); oppRig.TriggerEmote(false);
                cam.Punch(0.30f); cam.ZoomKick(0.18f); post.Pulse(0.22f);
                if (!highGear) heat = Mathf.Min(100f, heat + 6f);
            }
            else
            {
                playerRig.SetMode(RigMode.Dejected); oppRig.SetMode(RigMode.Celebrate);
                playerRig.TriggerEmote(false); oppRig.TriggerEmote(true);
                cam.Shake(0.08f, 0.18f);
                if (!highGear) heat = Mathf.Max(0f, heat - 9f);
            }
            onPoint?.Invoke(winner, title, sub);
            onScoreChanged?.Invoke();
        }

        void smashRequestedClear() { hasBufferedShot = false; }

        void LetReplay(string title, string sub)
        {
            phase = Phase.PointOver; pointOverReplay = true; phaseT = 0f; smashAvailable = false; letCount++;
            CancelSwingsAndBuffer();
            playerRig.CancelSwings(); oppRig.CancelSwings();
            Debug.Log($"[Let] {title} {sub}");
            onNotice?.Invoke(title, sub);
        }

        void UpdatePointOver(float dt)
        {
            if (ballInPlay)
            {
                events.Clear();
                BallPhysics.Step(ref ballPos, ref ballVel, ref ballTop, ref ballSide, dt, events);
                if (ballPos.z > 9f || ballPos.z < -9f || ballPos.y < -0.5f) ballInPlay = false;
            }
            if (phaseT < pointDelay) return;
            if (pointOverReplay) { BeginServeSetup(); return; }
            if (matchWonBy >= 0) { EndMatch(); return; }
            if (gameWonBy >= 0)
            {
                phase = Phase.GameBreak; phaseT = 0f; ballInPlay = false;
                if (ballT != null) ballT.gameObject.SetActive(false);
                onNotice?.Invoke(gameWonBy == 0 ? "GAME!" : "GAME LOST", gameWonBy == 0 ? $"{playerScore} – {aiScore} · You take the game" : $"{aiScore} – {playerScore} · {opp.name.Split(' ')[0]} takes the game");
                return;
            }
            BeginServeSetup();
        }

        void UpdateGameBreak(float dt)
        {
            if (phaseT < 1.6f) return;
            playerScore = 0; aiScore = 0;
            GamePointText = "";
            BeginServeSetup();
        }

        void UpdateMatchOverIdle(float dt)
        {
            if (ballInPlay)
            {
                events.Clear();
                BallPhysics.Step(ref ballPos, ref ballVel, ref ballTop, ref ballSide, dt, events);
            }
        }

        void EndMatch()
        {
            phase = Phase.MatchOver; phaseT = 0f; ballInPlay = false; smashAvailable = false;
            bool won = playerGames > aiGames;
            int stars = 0, coins;
            bool unlockedNext = false; string nextName = "";
            int diff = totalPlayerPoints - totalAiPoints;
            if (career)
            {
                if (won)
                {
                    stars = GameData.StarsForWin(aiGames, diff);
                    coins = opp.reward + stars * 40;
                    if (opp.careerOrder == SaveData.D.careerIndex && SaveData.D.careerIndex < GameData.CareerCount)
                    {
                        SaveData.D.stars[opp.careerOrder] = Mathf.Max(SaveData.D.stars[opp.careerOrder], stars);
                        SaveData.D.careerIndex++;
                        unlockedNext = true;
                        if (SaveData.D.careerIndex < GameData.CareerCount) nextName = GameData.GetOpponentByOrder(SaveData.D.careerIndex).name;
                    }
                }
                else coins = 40;
            }
            else
            {
                coins = won ? 120 + opp.rating : 30;
                stars = won ? 3 : 0;
            }
            SaveData.D.coins += coins;
            SaveData.D.totalMatches++;
            if (won) SaveData.D.totalWins++;
            SaveData.Save();

            var res = new MatchResult
            {
                won = won, playerGames = playerGames, aiGames = aiGames, opp = opp, career = career, stars = stars, coins = coins,
                winners = statWinners, smashes = statSmashes, aces = statAces, maxRally = statMaxRally, perfects = statPerfects,
                topSpeed = statTopSpeed, totalPlayerPoints = totalPlayerPoints, totalAiPoints = totalAiPoints, unlockedNext = unlockedNext, nextOpponentName = nextName
            };
            trailColor = won ? new Color(1f, 0.82f, 0.42f) : new Color(0.82f, 0.90f, 1.0f);
            if (won)
            {
                playerRig.SetMode(RigMode.Celebrate); oppRig.SetMode(RigMode.Dejected);
                playerRig.TriggerEmote(true); oppRig.TriggerEmote(false);
                cam.Punch(0.55f); cam.Shake(0.22f, 0.32f); cam.ZoomKick(0.4f); post.Flash(0.28f); post.Pulse(0.55f);
                if (arenaInst != null && arenaInst.rt != null)
                {
                    arenaInst.rt.BurstConfetti(280);
                    confettiCo = StartCoroutine(ConfettiBursts());
                }
            }
            else
            {
                playerRig.SetMode(RigMode.Dejected); oppRig.SetMode(RigMode.Celebrate);
                playerRig.TriggerEmote(false); oppRig.TriggerEmote(true);
                cam.Shake(0.07f, 0.2f);
            }
            onMatchEnd?.Invoke(res);
            Debug.Log($"[Match] End won={won} games={playerGames}-{aiGames} points={totalPlayerPoints}-{totalAiPoints} stars={stars} coins={coins} | netHits={serveNetHits} lets={letCount} drops={playerServeDrops} swings={playerSwings}/{aiSwings}");
        }

        public void DebugEndMatch(bool playerWon)
        {
            if (phase == Phase.Idle || phase == Phase.MatchOver) return;
            if (confettiCo != null) { StopCoroutine(confettiCo); confettiCo = null; }
            playerGames = playerWon ? neededGames : 0;
            aiGames = playerWon ? 0 : neededGames;
            playerScore = playerWon ? 11 : 8; aiScore = playerWon ? 7 : 11;
            totalPlayerPoints = playerWon ? 33 + neededGames * 11 : 19 + (neededGames - 1) * 8;
            totalAiPoints = playerWon ? 21 : 19 + neededGames * 11;
            statWinners = playerWon ? 14 : 8; statSmashes = playerWon ? 5 : 2; statAces = playerWon ? 3 : 1;
            statMaxRally = 14; statPerfects = 6; statTopSpeed = 12.8f + 0.4f * statSmashes;
            EndMatch();
        }

        public void DebugSetupServe(int type, int who = 0)
        {
            if (phase == Phase.Idle) return;
            if (confettiCo != null) { StopCoroutine(confettiCo); confettiCo = null; }
            slowmoT = 0f; paused = false; Time.timeScale = ActiveTimeScale();
            heat = 0f; highGear = false; highGearT = 0f;
            ballInPlay = false; ballVel = Vector3.zero; smashAvailable = false;
            if (ballT != null) ballT.gameObject.SetActive(false);
            if (ballTrail != null) { ballTrail.emitting = false; ballTrail.Clear(); }
            playerRig.SetMode(RigMode.Ready); oppRig.SetMode(RigMode.Ready);
            playerRig.ResetPoseTargets(0f, PlayerReadyZ); oppRig.ResetPoseTargets(0f, RivalReadyZ);
            BeginServeSetup(who, Mathf.Clamp(type, 0, ServeCatalog.Count - 1));
        }

        public void DebugTossServe() { if (phase == Phase.ServeSetup && server == 0) TossServe(); }

        IEnumerator ConfettiBursts()
        {
            yield return new WaitForSecondsRealtime(0.5f);
            if (arenaInst != null && arenaInst.rt != null) arenaInst.rt.BurstConfetti(200);
            yield return new WaitForSecondsRealtime(0.9f);
            if (arenaInst != null && arenaInst.rt != null) arenaInst.rt.BurstConfetti(160);
        }

        // ==================================================================
        // momentum / high gear
        // ==================================================================
        void UpdateHeat(float dt)
        {
            if (galleryMode) { if (highGear || heat != 0f) { highGear = false; highGearT = 0f; heat = 0f; } return; }
            if (highGear)
            {
                highGearT -= dt;
                heat = Mathf.Clamp01(highGearT / highGearMax) * 100f;
                if (highGearT <= 0f)
                {
                    highGear = false; heat = 0f;
                    onNotice?.Invoke("HIGH GEAR OVER", "Keep the rally alive to charge it again");
                }
            }
            else if (heat >= 100f)
            {
                ActivateHighGear();
            }
        }

        void ActivateHighGear()
        {
            highGear = true; highGearT = highGearMax; heat = 100f;
            post.Pulse(0.5f); post.Flash(0.16f); cam.Punch(0.26f);
            onNotice?.Invoke("HIGH GEAR!", "Every shot is supercharged");
        }

        // ==================================================================
        // visuals (ball rotation, trail, spin call-out)
        // ==================================================================
        Color SpinCalloutColor(Vector3 axis)
        {
            return new Color(0.75f, 0.90f, 1.0f);
        }

        void UpdateBallVisual(float dt)
        {
            if (ballT == null) return;
            ballT.position = ballPos;
            float mag = BallPhysics.SpinMagnitude(ballTop, ballSide);
            bool spinning = phase == Phase.Rally || phase == Phase.PointOver || phase == Phase.MatchOver;
            if (ballT.gameObject.activeSelf && spinning && mag > 0.035f)
            {
                Vector3 axis = BallPhysics.SpinAxis(ballVel, ballTop, ballSide);
                if (axis.sqrMagnitude > 1e-6f)
                {
                    // Stylised readable rotation speed (real RPM is shown in the HUD call-out).
                    float rate = 4.2f + 5.6f * Mathf.Clamp(mag / 1.05f, 0f, 1f);
                    ballT.Rotate(axis.normalized, rate * Mathf.Rad2Deg * dt, Space.World);
                }
            }
            if (ballTrail != null)
            {
                bool emit = (phase == Phase.Rally && ballInPlay) || (phase == Phase.PointOver && phaseT < 0.32f);
                ballTrail.emitting = emit;
                Color end = trailColor; end.a = 0f;
                ballTrail.startColor = new Color(trailColor.r, trailColor.g, trailColor.b, 0.82f);
                ballTrail.endColor = end;
                ballTrail.widthMultiplier = trailWidth * 0.072f;
            }
            if (ballRenderer != null)
            {
                Color mc = highGear && phase == Phase.Rally ? new Color(1f, 0.95f, 0.82f) : Color.white;
                if (ballRenderer.sharedMaterial != null) ballRenderer.sharedMaterial.SetColor("_BaseColor", mc);
            }
        }
    }
}
