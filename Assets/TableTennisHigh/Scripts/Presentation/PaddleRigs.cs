using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TableTennisHigh
{
    public enum RigMode { Ready, Rally, Celebrate, Dejected }
    public enum SwingKind { Drive, Topspin, Backspin, Smash, Drop, Serve }
    public enum ServeStage { None, Held, Toss, Strike }

    /// <summary>World-space paddle pose. blade = centre of the blade face; rot = +Z front rubber normal, +Y blade tip.</summary>
    public struct PaddlePose
    {
        public Vector3 blade;
        public Quaternion rot;
        public static PaddlePose Blend(PaddlePose a, PaddlePose b, float u)
        {
            return new PaddlePose { blade = Vector3.LerpUnclamped(a.blade, b.blade, u), rot = Quaternion.SlerpUnclamped(a.rot, b.rot, u) };
        }
    }

    public static class PaddleGeo
    {
        public const float ModelBladeY = 0.134f;   // grip origin -> blade centre in model space
        public const float RubberFaceZ = 0.0048f;  // front rubber outer surface ahead of the blade centre
        public static float ContactGap(float scale) => BallPhysics.BallVisualRadius + RubberFaceZ * scale;

        public static Quaternion BladeRot(Vector3 normal, Vector3 tip)
        {
            normal = normal.sqrMagnitude > 1e-8f ? normal.normalized : Vector3.forward;
            tip = Vector3.ProjectOnPlane(tip, normal);
            if (tip.sqrMagnitude < 1e-6f)
            {
                tip = Vector3.ProjectOnPlane(Vector3.up, normal);
                if (tip.sqrMagnitude < 1e-6f) tip = Vector3.ProjectOnPlane(Vector3.right, normal);
            }
            tip.Normalize();
            return Quaternion.LookRotation(normal, tip);
        }

        public static PaddlePose LocalPose(Vector3 bladeLocal, Vector3 normal, Vector3 tip)
        {
            return new PaddlePose { blade = bladeLocal, rot = BladeRot(normal, tip) };
        }

        public static PaddlePose ToWorld(Quaternion basis, PaddlePose local)
        {
            return new PaddlePose { blade = basis * local.blade, rot = basis * local.rot };
        }

        public static PaddlePose WorldPose(Vector3 bladeWorld, Vector3 normalWorld, Vector3 tipWorld)
        {
            return new PaddlePose { blade = bladeWorld, rot = BladeRot(normalWorld, tipWorld) };
        }

        public static Vector3 Bezier2(Vector3 a, Vector3 b, Vector3 c, float u)
        {
            float v = 1f - u;
            return v * v * a + 2f * v * u * b + u * u * c;
        }

        public static float Smooth(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }

        public static float EaseOutCubic(float u) { u = Mathf.Clamp01(u); float v = 1f - u; return 1f - v * v * v; }

        /// <summary>Places the paddle model so its blade centre and face orientation match the pose exactly.</summary>
        public static void Apply(Transform paddleT, PaddlePose pose, float scale)
        {
            if (paddleT == null) return;
            Vector3 grip = pose.blade - pose.rot * (Vector3.up * (ModelBladeY * scale));
            paddleT.SetPositionAndRotation(grip, pose.rot);
        }

        /// <summary>Shared strike evaluation: quick wind-up draw, accelerating Bezier strike to exact contact,
        /// short contact hold (frame-rate sync), follow-through, then return to the normal pose.</summary>
        public static PaddlePose EvalStrike(float t, float lead, float windDur, float followDur, float recoverDur,
            PaddlePose start, PaddlePose wind, PaddlePose contact, PaddlePose follow, Vector3 ctrl, PaddlePose normal)
        {
            if (t <= windDur)
            {
                return new PaddlePose { blade = Vector3.LerpUnclamped(start.blade, wind.blade, Smooth(t / windDur)), rot = Quaternion.SlerpUnclamped(start.rot, wind.rot, Smooth(t / windDur)) };
            }
            if (t <= lead)
            {
                float u = PaddleGeo.Smooth((t - windDur) / Mathf.Max(0.001f, lead - windDur));
                return new PaddlePose { blade = Bezier2(wind.blade, ctrl, contact.blade, u), rot = Quaternion.SlerpUnclamped(wind.rot, contact.rot, u) };
            }
            const float hold = 0.018f;
            if (t <= lead + hold) return contact;
            float fs = lead + hold;
            if (t <= fs + followDur)
            {
                float e = EaseOutCubic((t - fs) / followDur);
                return PaddlePose.Blend(contact, follow, e);
            }
            float tt = t - fs - followDur;
            if (tt <= recoverDur)
            {
                return PaddlePose.Blend(follow, normal, Smooth(tt / recoverDur));
            }
            return normal;
        }
    }

    // ------------------------------------------------------------------
    // Serve animation library (server-local frame: +X server right, +Y up, +Z toward net)
    // ------------------------------------------------------------------
    public class ServeStyle
    {
        public Vector3 contactN, contactT;   // exact bat-ball contact orientation (cradle uses this too)
        public Vector3 windOffset;           // wind-up blade centre relative to the ball at contact
        public Vector3 windN, windT;
        public Vector3 strikeCtrl;           // arc control offset from the linear mid-point of wind-up -> contact
        public Vector3 followOffset;         // follow-through blade centre relative to contact blade centre
        public Vector3 followN, followT;
    }

    public class ShotStyle
    {
        public Vector3 windOffset;           // wind-up blade centre relative to contact blade centre
        public Vector3 windN, windT;
        public Vector3 contactN, contactT;   // contact point on the ball (e.g. over the top for topspin, under for chop)
        public Vector3 strikeCtrl;
        public Vector3 followOffset;
        public Vector3 followN, followT;
    }

    /// <summary>All stroke and serve poses, expressed relative to the ball so that the bat meets the ball exactly.</summary>
    public static class PaddleAnimLib
    {
        static readonly Dictionary<string, ShotStyle> shots = new Dictionary<string, ShotStyle>();
        static readonly ServeStyle[] serves = new ServeStyle[6];
        static bool built;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static ServeStyle Serve(int type) { Build(); return serves[Mathf.Clamp(type, 0, serves.Length - 1)]; }

        public static ShotStyle Shot(SwingKind kind, int variant)
        {
            Build();
            switch (kind)
            {
                case SwingKind.Topspin: return shots[variant == 1 ? "top_bh" : "top_fh"];
                case SwingKind.Backspin: return shots[variant == 1 ? "chop_bh" : "chop_fh"];
                case SwingKind.Smash: return shots[variant == 1 ? "smash_bh" : "smash_fh"];
                case SwingKind.Drive:
                    if (variant == 1) return shots["drive_bh"];
                    if (variant == 2) return shots["drive_hook"];
                    return shots["drive_fh"];
                case SwingKind.Drop: return shots[variant == 1 ? "drop_bh" : "drop_fh"];
                default: return shots["drive_fh"];
            }
        }

        static void Build()
        {
            if (built) return;
            built = true;

            // ============ SERVE ROUTINES (6) ============
            // 1. PENDULUM — forehand right-to-left sweep, bat brushes under the ball (side + backspin)
            serves[0] = new ServeStyle
            {
                contactN = V(-0.28f, 0.90f, 0.33f), contactT = V(-0.86f, 0.18f, 0.48f),
                windOffset = V(0.108f, 0.012f, -0.040f), windN = V(0.34f, 0.86f, 0.38f), windT = V(-0.68f, 0.30f, 0.66f),
                strikeCtrl = V(0.030f, 0.024f, -0.028f),
                followOffset = V(-0.235f, 0.095f, 0.070f), followN = V(-0.16f, 0.72f, 0.68f), followT = V(-0.80f, 0.32f, 0.50f)
            };
            // 2. REVERSE PENDULUM — mirrored sweep, bat under and across the other way
            serves[1] = new ServeStyle
            {
                contactN = V(0.28f, 0.90f, 0.33f), contactT = V(0.86f, 0.18f, 0.48f),
                windOffset = V(-0.108f, 0.012f, -0.040f), windN = V(-0.34f, 0.86f, 0.38f), windT = V(0.68f, 0.30f, 0.66f),
                strikeCtrl = V(-0.030f, 0.024f, -0.028f),
                followOffset = V(0.235f, 0.095f, 0.070f), followN = V(0.16f, 0.72f, 0.68f), followT = V(0.80f, 0.32f, 0.50f)
            };
            // 3. TOMAHAWK — high right axe swing, bat passes over the top/right of the ball (topspin + side)
            serves[2] = new ServeStyle
            {
                contactN = V(-0.33f, -0.52f, 0.79f), contactT = V(-0.72f, 0.35f, 0.30f),
                windOffset = V(0.130f, 0.150f, -0.040f), windN = V(0.46f, 0.55f, 0.70f), windT = V(-0.55f, 0.55f, 0.55f),
                strikeCtrl = V(0.024f, 0.032f, -0.030f),
                followOffset = V(-0.215f, -0.115f, 0.080f), followN = V(-0.20f, -0.20f, 0.96f), followT = V(-0.52f, -0.25f, 0.62f)
            };
            // 4. HOOK — vertical blade hooks around the right side of the ball (heavy sidespin)
            serves[3] = new ServeStyle
            {
                contactN = V(-0.86f, 0.10f, 0.50f), contactT = V(0.0f, 0.98f, 0.18f),
                windOffset = V(0.075f, 0.020f, -0.070f), windN = V(0.10f, 0.12f, 0.99f), windT = V(-0.15f, 0.98f, -0.10f),
                strikeCtrl = V(0.026f, 0.0f, -0.026f),
                followOffset = V(-0.175f, 0.015f, 0.110f), followN = V(-0.90f, 0.12f, 0.42f), followT = V(0.0f, 0.98f, 0.18f)
            };
            // 5. GHOST CHOP — high-to-low straight slice under the ball (heavy backspin)
            serves[4] = new ServeStyle
            {
                contactN = V(0.0f, 0.94f, 0.34f), contactT = V(1.0f, 0.0f, 0.0f),
                windOffset = V(0.0f, 0.170f, -0.040f), windN = V(0.0f, 0.35f, 0.935f), windT = V(1.0f, 0.0f, 0.0f),
                strikeCtrl = V(0.0f, 0.036f, -0.030f),
                followOffset = V(-0.030f, -0.200f, 0.040f), followN = V(0.05f, 0.65f, 0.76f), followT = V(0.98f, 0.0f, 0.10f)
            };
            // 6. FLICK PUNCH — short backhand snap, bat brushes over the top/back (fast topspin, low toss)
            serves[5] = new ServeStyle
            {
                contactN = V(-0.05f, -0.42f, 0.905f), contactT = V(-0.90f, 0.40f, 0.18f),
                windOffset = V(-0.065f, -0.035f, -0.060f), windN = V(0.02f, -0.15f, 0.988f), windT = V(-0.85f, 0.50f, 0.15f),
                strikeCtrl = V(-0.010f, -0.015f, -0.025f),
                followOffset = V(0.090f, 0.070f, 0.050f), followN = V(0.0f, -0.20f, 0.98f), followT = V(-0.86f, 0.46f, 0.20f)
            };

            // ============ RALLY STROKES (9) ============
            // Forehand drive — level sweep through the equator
            shots["drive_fh"] = new ShotStyle
            {
                windOffset = V(0.160f, 0.030f, -0.080f), windN = V(0.25f, 0.15f, 0.955f), windT = V(-0.30f, 0.94f, -0.05f),
                contactN = V(0.0f, 0.05f, 0.999f), contactT = V(-0.25f, 0.968f, -0.05f),
                strikeCtrl = V(0.020f, 0.0f, -0.020f),
                followOffset = V(-0.170f, 0.080f, 0.100f), followN = V(-0.25f, 0.20f, 0.945f), followT = V(-0.35f, 0.93f, -0.05f)
            };
            shots["drive_bh"] = new ShotStyle
            {
                windOffset = V(-0.140f, 0.020f, -0.080f), windN = V(-0.20f, 0.12f, 0.97f), windT = V(0.35f, 0.93f, -0.05f),
                contactN = V(0.0f, 0.05f, 0.999f), contactT = V(0.28f, 0.96f, -0.05f),
                strikeCtrl = V(-0.020f, 0.0f, -0.020f),
                followOffset = V(0.150f, 0.060f, 0.100f), followN = V(0.20f, 0.16f, 0.97f), followT = V(0.38f, 0.92f, -0.05f)
            };
            shots["drive_hook"] = new ShotStyle
            {
                windOffset = V(0.170f, 0.035f, -0.085f), windN = V(0.30f, 0.16f, 0.94f), windT = V(-0.30f, 0.94f, -0.05f),
                contactN = V(-0.10f, 0.07f, 0.992f), contactT = V(-0.28f, 0.96f, -0.05f),
                strikeCtrl = V(0.024f, 0.0f, -0.020f),
                followOffset = V(-0.205f, 0.065f, 0.090f), followN = V(-0.30f, 0.18f, 0.935f), followT = V(-0.38f, 0.92f, -0.05f)
            };

            // Forehand topspin loop — bat starts below/behind, brushes UP and OVER the top of the ball
            shots["top_fh"] = new ShotStyle
            {
                windOffset = V(0.120f, -0.145f, -0.090f), windN = V(0.20f, -0.35f, 0.915f), windT = V(-0.30f, 0.90f, 0.30f),
                contactN = V(-0.06f, -0.40f, 0.914f), contactT = V(-0.30f, 0.90f, 0.30f),
                strikeCtrl = V(0.015f, -0.030f, -0.020f),
                followOffset = V(-0.150f, 0.200f, 0.090f), followN = V(-0.12f, -0.25f, 0.96f), followT = V(-0.36f, 0.88f, 0.30f)
            };
            shots["top_bh"] = new ShotStyle
            {
                windOffset = V(-0.105f, -0.145f, -0.090f), windN = V(-0.16f, -0.36f, 0.92f), windT = V(0.36f, 0.88f, 0.30f),
                contactN = V(0.05f, -0.40f, 0.915f), contactT = V(0.36f, 0.88f, 0.30f),
                strikeCtrl = V(-0.015f, -0.030f, -0.020f),
                followOffset = V(0.130f, 0.200f, 0.090f), followN = V(0.10f, -0.25f, 0.96f), followT = V(0.40f, 0.86f, 0.30f)
            };

            // Forehand / backhand chop — bat starts high above/behind and slices DOWN under the ball
            shots["chop_fh"] = new ShotStyle
            {
                windOffset = V(0.080f, 0.165f, -0.080f), windN = V(0.10f, 0.32f, 0.94f), windT = V(-0.15f, 0.90f, -0.40f),
                contactN = V(0.0f, 0.62f, 0.785f), contactT = V(-0.10f, 0.78f, -0.62f),
                strikeCtrl = V(0.0f, 0.022f, -0.022f),
                followOffset = V(-0.040f, -0.190f, 0.070f), followN = V(0.0f, 0.45f, 0.89f), followT = V(-0.05f, 0.89f, -0.45f)
            };
            shots["chop_bh"] = new ShotStyle
            {
                windOffset = V(-0.060f, 0.165f, -0.080f), windN = V(-0.08f, 0.32f, 0.94f), windT = V(0.20f, 0.90f, -0.38f),
                contactN = V(0.0f, 0.62f, 0.785f), contactT = V(0.10f, 0.78f, -0.62f),
                strikeCtrl = V(0.0f, 0.022f, -0.022f),
                followOffset = V(0.040f, -0.190f, 0.070f), followN = V(0.0f, 0.45f, 0.89f), followT = V(0.05f, 0.89f, -0.45f)
            };

            // Smash — bat raised high/behind, strikes down over the top/back of the ball
            shots["smash_fh"] = new ShotStyle
            {
                windOffset = V(0.140f, 0.180f, -0.080f), windN = V(0.25f, 0.25f, 0.935f), windT = V(-0.20f, 0.92f, -0.30f),
                contactN = V(0.0f, -0.32f, 0.947f), contactT = V(-0.25f, 0.90f, 0.25f),
                strikeCtrl = V(0.012f, 0.030f, -0.022f),
                followOffset = V(-0.110f, -0.120f, 0.130f), followN = V(-0.05f, -0.30f, 0.95f), followT = V(-0.30f, 0.90f, 0.30f)
            };
            shots["smash_bh"] = new ShotStyle
            {
                windOffset = V(-0.100f, 0.180f, -0.080f), windN = V(-0.20f, 0.25f, 0.94f), windT = V(0.25f, 0.92f, -0.30f),
                contactN = V(0.0f, -0.32f, 0.947f), contactT = V(0.25f, 0.90f, 0.25f),
                strikeCtrl = V(-0.012f, 0.030f, -0.022f),
                followOffset = V(0.100f, -0.120f, 0.130f), followN = V(0.05f, -0.30f, 0.95f), followT = V(0.30f, 0.90f, 0.30f)
            };

            // Drop shot — a soft, cushioned push: bat starts just behind the ball with an open face,
            // eases through the back/bottom of the ball and finishes with a short, gentle follow-through.
            shots["drop_fh"] = new ShotStyle
            {
                windOffset = V(0.075f, -0.040f, -0.060f), windN = V(0.10f, 0.18f, 0.98f), windT = V(-0.22f, 0.96f, 0.08f),
                contactN = V(0.0f, 0.10f, 0.995f), contactT = V(-0.20f, 0.96f, 0.16f),
                strikeCtrl = V(0.010f, -0.010f, -0.014f),
                followOffset = V(-0.060f, 0.045f, 0.075f), followN = V(-0.10f, 0.24f, 0.96f), followT = V(-0.25f, 0.94f, 0.20f)
            };
            shots["drop_bh"] = new ShotStyle
            {
                windOffset = V(-0.065f, -0.035f, -0.060f), windN = V(-0.10f, 0.18f, 0.98f), windT = V(0.22f, 0.96f, 0.08f),
                contactN = V(0.0f, 0.10f, 0.995f), contactT = V(0.20f, 0.96f, 0.16f),
                strikeCtrl = V(-0.010f, -0.010f, -0.014f),
                followOffset = V(0.055f, 0.045f, 0.075f), followN = V(0.10f, 0.24f, 0.96f), followT = V(0.25f, 0.94f, 0.20f)
            };
        }
    }

    public static class PaddleModelFactory
    {
        public static Transform Create(Transform parent, PaddleDef def)
        {
            // Empty pivot (blade +Y, front face +Z, origin = grip centre); the FBX child keeps its
            // importer axis-fix rotation (Blender Z-up -> Unity Y-up) so handle and rubber always align.
            var pivot = new GameObject("PaddlePivot");
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = Vector3.zero;
            pivot.transform.localRotation = Quaternion.identity;
            pivot.transform.localScale = Vector3.one;
            var prefab = Resources.Load<GameObject>("Models/paddle");
            if (prefab != null)
            {
                var go = Object.Instantiate(prefab, pivot.transform);
                go.name = "PaddleModel";
                go.transform.localPosition = Vector3.zero;
                go.transform.localScale = Vector3.one;
            }
            var map = MatLib.PaddleMatMap(def);
            foreach (var r in pivot.GetComponentsInChildren<Renderer>(true))
            {
                MatLib.RemapRenderer(r, map, MatLib.PaddleMat("HandleDark", def));
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            return pivot.transform;
        }
    }

    // ======================================================================
    // FIRST-PERSON RIG — paddle lives in world space at the ball so hits are real
    // ======================================================================
    public class FirstPersonRig : MonoBehaviour
    {
        public RigMode Mode { get; private set; } = RigMode.Ready;
        public float targetX = 0f, targetY = 1.16f, targetZ = -1.56f;
        float curX = 0f, curY = 1.16f, curZ = -1.56f, vx, vy, vz;
        public Vector3 LogicPointWorld => new Vector3(curX, curY, curZ);
        public Vector3 BladeCenterWorld => shown.blade;
        public Vector3 BasePos => new Vector3(0f, 1.16f, -1.56f);
        public bool combatFocus;

        const float PaddleScale = 1.08f;
        public const float ReadyHeight = 1.16f;

        Camera cam;
        Transform paddleT;
        PaddlePose shown; bool hasShown;
        float emoteT; bool emoteWin;
        float t0;
        bool built;

        // serve state
        ServeStage serveStage = ServeStage.None;
        int serveType;
        Vector3 serveTossOrigin;
        float serveRiseEstimate;
        float tossWindT;
        PaddlePose tossFromPose;
        bool serveStrikeActive, skipServeTick;
        float serveStrikeT, serveLead, serveWindDur, serveFollowDur, serveRecoverDur;
        PaddlePose serveStartPose, serveWindPose, serveContactPose, serveFollowPose;
        Vector3 serveCtrlWorld;
        ServeStyle activeServeStyle;

        // rally stroke state
        bool shotActive, skipShotTick, debugPinned;
        float shotT, shotLead, shotWindDur, shotFollowDur, shotRecoverDur;
        PaddlePose shotStartPose, shotWindPose, shotContactPose, shotFollowPose;
        Vector3 shotCtrlWorld;
        ShotStyle activeShotStyle;

        public void Init(Camera camera)
        {
            cam = camera;
            t0 = Time.time;
            ResetPoseTargets(0f, -1.56f);
            Debug.Log("[FirstPersonRig] Init (world-space contact rig)");
        }

        public void Setup(PaddleDef def)
        {
            if (paddleT != null) { if (Application.isPlaying) Destroy(paddleT.gameObject); else DestroyImmediate(paddleT.gameObject); }
            paddleT = PaddleModelFactory.Create(cam.transform, def);
            paddleT.localScale = Vector3.one * PaddleScale;
            built = true;
            hasShown = false;
            Animate(0.016f);
        }

        public void SetVisible(bool v) { if (paddleT != null) paddleT.gameObject.SetActive(v); }
        public void SetTargetX(float x) { targetX = Mathf.Clamp(x, -0.82f, 0.82f); }
        public void SetTargetZ(float z) { targetZ = Mathf.Clamp(z, -1.82f, -1.24f); }
        public void SetInterceptY(float y) { targetY = Mathf.Clamp(y, 0.76f, 1.62f); }
        public void ResetTargetY() { targetY = ReadyHeight; }
        public void SetCombatFocus(bool focus) { combatFocus = focus; }

        public void SetMode(RigMode m)
        {
            Mode = m;
            if (m != RigMode.Rally && m != RigMode.Ready)
            {
                shotActive = false; serveStrikeActive = false; serveStage = ServeStage.None; emoteT = 0f;
            }
            if (m == RigMode.Ready) { ResetTargetY(); combatFocus = false; }
        }

        public void ResetPoseTargets(float x, float z)
        {
            targetX = curX = Mathf.Clamp(x, -0.82f, 0.82f);
            targetZ = curZ = Mathf.Clamp(z, -1.82f, -1.24f);
            targetY = curY = ReadyHeight;
            vx = vy = vz = 0f;
            emoteT = 0f; combatFocus = false;
            serveStage = ServeStage.None; serveStrikeActive = false; shotActive = false;
            skipServeTick = false; skipShotTick = false;
            hasShown = false;
        }

        public void ClearServeState() { serveStage = ServeStage.None; serveStrikeActive = false; }
        public void CancelSwings() { shotActive = false; serveStrikeActive = false; }

        // ---------------- serve choreography ----------------
        public void SetServePreview(int type, Vector3 tossOriginWorld)
        {
            serveType = Mathf.Clamp(type, 0, ServeCatalog.Count - 1);
            serveStage = ServeStage.Held;
            serveTossOrigin = tossOriginWorld;
            serveStrikeActive = false; shotActive = false;
        }

        public void TriggerServeTossAnim(int type, Vector3 tossOriginWorld, float estimatedRise)
        {
            serveType = Mathf.Clamp(type, 0, ServeCatalog.Count - 1);
            serveTossOrigin = tossOriginWorld;
            serveRiseEstimate = estimatedRise;
            serveStage = ServeStage.Toss;
            tossWindT = 0f;
            tossFromPose = hasShown ? shown : ComputeNormalPose();
            serveStrikeActive = false; shotActive = false;
        }

        public void TriggerServeStrike(int type, Vector3 contactBallWorld, float leadTime)
        {
            serveType = Mathf.Clamp(type, 0, ServeCatalog.Count - 1);
            serveStage = ServeStage.Strike;
            serveStrikeActive = true; skipServeTick = true; serveStrikeT = 0f;
            serveLead = Mathf.Max(0.085f, leadTime);
            serveWindDur = Mathf.Min(0.045f, serveLead * 0.30f);
            serveFollowDur = 0.18f; serveRecoverDur = 0.22f;
            serveStartPose = hasShown ? shown : ComputeNormalPose();
            activeServeStyle = PaddleAnimLib.Serve(serveType);
            BuildServePoses(contactBallWorld);
            shotActive = false;
        }

        void BuildServePoses(Vector3 contactBallWorld)
        {
            var st = activeServeStyle;
            float gap = PaddleGeo.ContactGap(PaddleScale);
            Vector3 n = st.contactN.normalized;
            Vector3 contactBlade = contactBallWorld - n * gap;
            serveContactPose = new PaddlePose { blade = contactBlade, rot = PaddleGeo.BladeRot(st.contactN, st.contactT) };
            serveWindPose = new PaddlePose { blade = contactBallWorld + st.windOffset, rot = PaddleGeo.BladeRot(st.windN, st.windT) };
            serveFollowPose = new PaddlePose { blade = contactBlade + st.followOffset, rot = PaddleGeo.BladeRot(st.followN, st.followT) };
            serveCtrlWorld = 0.5f * (serveWindPose.blade + serveContactPose.blade) + st.strikeCtrl;
        }

        PaddlePose ComputeHeldPose(int type)
        {
            var st = PaddleAnimLib.Serve(type);
            float gap = PaddleGeo.ContactGap(PaddleScale);
            Vector3 n = st.contactN.normalized;
            return new PaddlePose { blade = serveTossOrigin - n * gap, rot = PaddleGeo.BladeRot(st.contactN, st.contactT) };
        }

        PaddlePose ComputeTossWindPose(int type, float rise)
        {
            var st = PaddleAnimLib.Serve(type);
            Vector3 ballAtPeak = serveTossOrigin + Vector3.up * rise;
            return new PaddlePose { blade = ballAtPeak + st.windOffset, rot = PaddleGeo.BladeRot(st.windN, st.windT) };
        }

        // ---------------- rally stroke choreography ----------------
        public void TriggerShot(SwingKind kind, int variant, Vector3 contactBallWorld, float leadTime)
        {
            serveStage = ServeStage.None; serveStrikeActive = false;
            shotActive = true; skipShotTick = true; shotT = 0f;
            shotLead = Mathf.Max(0.085f, leadTime);
            shotWindDur = Mathf.Min(0.045f, shotLead * 0.30f);
            shotFollowDur = 0.17f; shotRecoverDur = 0.20f;
            shotStartPose = hasShown ? shown : ComputeNormalPose();
            activeShotStyle = PaddleAnimLib.Shot(kind, variant);
            BuildShotPoses(contactBallWorld);
        }

        void BuildShotPoses(Vector3 contactBallWorld)
        {
            var st = activeShotStyle;
            float gap = PaddleGeo.ContactGap(PaddleScale);
            Vector3 n = st.contactN.normalized;
            Vector3 contactBlade = contactBallWorld - n * gap;
            shotContactPose = new PaddlePose { blade = contactBlade, rot = PaddleGeo.BladeRot(st.contactN, st.contactT) };
            shotWindPose = new PaddlePose { blade = contactBlade + st.windOffset, rot = PaddleGeo.BladeRot(st.windN, st.windT) };
            shotFollowPose = new PaddlePose { blade = contactBlade + st.followOffset, rot = PaddleGeo.BladeRot(st.followN, st.followT) };
            shotCtrlWorld = 0.5f * (shotWindPose.blade + shotContactPose.blade) + st.strikeCtrl;
        }

        /// <summary>At the contact frame the controller reports the real ball centre; re-anchor the active
        /// contact pose so the rubber face touches the ball exactly.</summary>
        public void RealignContact(Vector3 ballWorld)
        {
            if (serveStage == ServeStage.Strike && serveStrikeActive && serveStrikeT < serveLead + 0.02f && activeServeStyle != null) BuildServePoses(ballWorld);
            else if (shotActive && shotT < shotLead + 0.02f && activeShotStyle != null) BuildShotPoses(ballWorld);
        }

        /// <summary>Automation hook: holds the paddle at its exact bat-ball contact pose for contact-sheet inspection.</summary>
        public void DebugPinContact()
        {
            debugPinned = true;
            if (serveStage == ServeStage.Strike && serveStrikeActive) { skipServeTick = true; serveStrikeT = serveLead + 0.004f; }
            if (shotActive) { skipShotTick = true; shotT = shotLead + 0.004f; }
        }
        public void DebugUnpin() { debugPinned = false; }

        public void TriggerEmote(bool win)
        {
            emoteT = 0.85f; emoteWin = win;
            shotActive = false; serveStrikeActive = false; serveStage = ServeStage.None;
        }

        // ---------------- evaluation ----------------
        PaddlePose ComputeNormalPose()
        {
            float t = Time.time - t0;
            float bobX = 0.006f * Mathf.Sin(t * 1.35f);
            float bobY = 0.007f * Mathf.Sin(t * 2.15f + 0.4f);
            if (combatFocus)
            {
                Vector3 blade = new Vector3(curX, curY, curZ);
                Vector3 normal = new Vector3(-curX * 0.10f, 0.12f, 1f);
                Vector3 tip = new Vector3(-0.30f, 0.95f, 0.0f);
                return new PaddlePose { blade = blade, rot = PaddleGeo.BladeRot(normal, tip) };
            }
            Vector3 localBlade = new Vector3(
                0.265f + Mathf.Clamp((curX - 0f) * 0.11f, -0.075f, 0.075f) + Mathf.Clamp(-vx * 0.004f, -0.018f, 0.018f) + bobX,
                -0.205f + (curY - ReadyHeight) * 0.10f + bobY,
                0.80f + (curZ + 1.56f) * 0.10f);
            Quaternion localRot = Quaternion.Euler(-6f, -24f, 12f + (curX) * 7f);
            if (emoteT > 0f)
            {
                float e = Mathf.Sin(Mathf.Clamp01(emoteT / 0.85f) * Mathf.PI);
                if (emoteWin) { localBlade += new Vector3(-0.025f * e, 0.12f * e, 0.02f * e); localRot = localRot * Quaternion.Euler(-12f * e, -8f * e, 12f * e); }
                else { localBlade += new Vector3(0f, -0.09f * e, -0.03f * e); localRot = localRot * Quaternion.Euler(16f * e, 4f * e, -8f * e); }
            }
            Vector3 wb = cam.transform.TransformPoint(localBlade);
            Quaternion wr = cam.transform.rotation * localRot;
            return new PaddlePose { blade = wb, rot = wr };
        }

        void LateUpdate()
        {
            if (!built) return;
            Animate(Time.deltaTime);
        }

        void Animate(float dt)
        {
            dt = Mathf.Clamp(dt, 0.001f, 0.05f);
            if (debugPinned && hasShown)
            {
                if (serveStage == ServeStage.Strike && serveStrikeActive)
                    shown = PaddleGeo.EvalStrike(serveLead + 0.004f, serveLead, serveWindDur, serveFollowDur, serveRecoverDur, serveStartPose, serveWindPose, serveContactPose, serveFollowPose, serveCtrlWorld, shown);
                else if (shotActive)
                    shown = PaddleGeo.EvalStrike(shotLead + 0.004f, shotLead, shotWindDur, shotFollowDur, shotRecoverDur, shotStartPose, shotWindPose, shotContactPose, shotFollowPose, shotCtrlWorld, shown);
                PaddleGeo.Apply(paddleT, shown, PaddleScale);
                return;
            }
            if (!hasShown)
            {
                curX = targetX; curY = targetY; curZ = targetZ;
                vx = vy = vz = 0f;
                shown = ComputeNormalPose(); hasShown = true;
                PaddleGeo.Apply(paddleT, shown, PaddleScale);
                return;
            }
            curX = Mathf.SmoothDamp(curX, targetX, ref vx, 0.05f, 26f, dt);
            curY = Mathf.SmoothDamp(curY, targetY, ref vy, 0.055f, 24f, dt);
            curZ = Mathf.SmoothDamp(curZ, targetZ, ref vz, 0.075f, 20f, dt);
            if (emoteT > 0f) emoteT = Mathf.Max(0f, emoteT - dt);

            if (serveStage == ServeStage.Held)
            {
                PaddlePose target = ComputeHeldPose(serveType);
                float k = 1f - Mathf.Exp(-dt * 14f);
                shown = PaddlePose.Blend(shown, target, k);
            }
            else if (serveStage == ServeStage.Toss)
            {
                tossWindT += dt;
                float u = PaddleGeo.Smooth(Mathf.Clamp01(tossWindT / 0.20f));
                PaddlePose wind = ComputeTossWindPose(serveType, serveRiseEstimate);
                shown = PaddlePose.Blend(tossFromPose, wind, u);
            }
            else if (serveStage == ServeStage.Strike && serveStrikeActive)
            {
                if (skipServeTick) skipServeTick = false; else serveStrikeT += dt;
                float total = serveLead + 0.018f + serveFollowDur + serveRecoverDur;
                shown = PaddleGeo.EvalStrike(serveStrikeT, serveLead, serveWindDur, serveFollowDur, serveRecoverDur,
                    serveStartPose, serveWindPose, serveContactPose, serveFollowPose, serveCtrlWorld, ComputeNormalPose());
                if (serveStrikeT >= total) { serveStrikeActive = false; serveStage = ServeStage.None; }
            }
            else if (shotActive)
            {
                if (skipShotTick) skipShotTick = false; else shotT += dt;
                float total = shotLead + 0.018f + shotFollowDur + shotRecoverDur;
                shown = PaddleGeo.EvalStrike(shotT, shotLead, shotWindDur, shotFollowDur, shotRecoverDur,
                    shotStartPose, shotWindPose, shotContactPose, shotFollowPose, shotCtrlWorld, ComputeNormalPose());
                if (shotT >= total) shotActive = false;
            }
            else
            {
                PaddlePose target = ComputeNormalPose();
                float k = 1f - Mathf.Exp(-dt * (combatFocus ? 15f : 11f));
                shown = PaddlePose.Blend(shown, target, k);
            }
            PaddleGeo.Apply(paddleT, shown, PaddleScale);
        }
    }

    // ======================================================================
    // OPPONENT RIG — floating rival paddle across the net, same world-space choreography
    // ======================================================================
    public class OpponentPaddleRig : MonoBehaviour
    {
        public RigMode Mode { get; private set; } = RigMode.Ready;
        public float targetX = ReadyX, targetY = ReadyY, targetZ = 1.56f;
        float curX = ReadyX, curY = ReadyY, vx, vy;
        public Vector3 LogicPointWorld => new Vector3(curX, curY, targetZ);
        public Vector3 BasePos => new Vector3(0f, ReadyY, 1.56f);
        public Vector3 BladeCenterWorld => shown.blade;
        public bool combatFocus;
        public const float ReadyX = 0.10f;
        public const float ReadyY = 1.24f;

        const float PaddleScale = 1.85f;
        const float CombatZ = 1.56f;
        static readonly Quaternion Facing = Quaternion.Euler(0f, 180f, 0f);
        static readonly Quaternion InvFacing = Quaternion.Euler(0f, -180f, 0f);

        Transform paddleT;
        PaddlePose shown; bool hasShown;
        float emoteT; bool emoteWin;
        float t0;
        bool built;

        ServeStage serveStage = ServeStage.None;
        int serveType;
        Vector3 serveTossOrigin; // world
        float serveRiseEstimate;
        float tossWindT;
        PaddlePose tossFromPose;
        bool serveStrikeActive, skipServeTick;
        float serveStrikeT, serveLead, serveWindDur, serveFollowDur, serveRecoverDur;
        PaddlePose serveStartPose, serveWindPose, serveContactPose, serveFollowPose;
        Vector3 serveCtrlWorld;
        ServeStyle activeServeStyle;

        bool shotActive, skipShotTick, debugPinned;
        float shotT, shotLead, shotWindDur, shotFollowDur, shotRecoverDur;
        PaddlePose shotStartPose, shotWindPose, shotContactPose, shotFollowPose;
        Vector3 shotCtrlWorld;
        ShotStyle activeShotStyle;

        public void Init()
        {
            t0 = Time.time;
            ResetPoseTargets(0f, 1.56f);
            Debug.Log("[OpponentPaddleRig] Init (world-space contact rig)");
        }

        public void Setup(PaddleDef def)
        {
            if (paddleT != null) { if (Application.isPlaying) Destroy(paddleT.gameObject); else DestroyImmediate(paddleT.gameObject); }
            paddleT = PaddleModelFactory.Create(transform, def);
            paddleT.localScale = Vector3.one * PaddleScale;
            built = true; hasShown = false;
            Animate(0.016f);
        }

        public void SetVisible(bool v) { if (paddleT != null) paddleT.gameObject.SetActive(v); }
        public void SetTargetX(float x) { targetX = Mathf.Clamp(x, -0.88f, 0.88f); }
        public void SetTargetZ(float z) { targetZ = Mathf.Clamp(z, 1.48f, 1.66f); }
        public void SetInterceptY(float y) { targetY = Mathf.Clamp(y, 0.74f, 1.60f); }
        public void ResetTargetY() { targetY = ReadyY; if (Mode == RigMode.Ready || Mode == RigMode.Rally) targetX = ReadyX; }
        public void SetCombatFocus(bool focus) { combatFocus = focus; }

        public void SetMode(RigMode m)
        {
            Mode = m;
            if (m != RigMode.Rally && m != RigMode.Ready)
            {
                shotActive = false; serveStrikeActive = false; serveStage = ServeStage.None; emoteT = 0f;
            }
            if (m == RigMode.Ready) { ResetTargetY(); combatFocus = false; }
        }

        public void ResetPoseTargets(float x, float z)
        {
            targetX = curX = Mathf.Clamp(x, -0.88f, 0.88f);
            targetZ = Mathf.Clamp(z, 1.48f, 1.66f);
            targetY = curY = ReadyY;
            vx = vy = 0f;
            emoteT = 0f; combatFocus = false;
            serveStage = ServeStage.None; serveStrikeActive = false; shotActive = false;
            skipServeTick = false; skipShotTick = false;
            hasShown = false;
        }

        public void ClearServeState() { serveStage = ServeStage.None; serveStrikeActive = false; }
        public void CancelSwings() { shotActive = false; serveStrikeActive = false; }

        // ---------------- serve choreography ----------------
        public void SetServePreview(int type, Vector3 tossOriginWorld)
        {
            serveType = Mathf.Clamp(type, 0, ServeCatalog.Count - 1);
            serveStage = ServeStage.Held;
            serveTossOrigin = tossOriginWorld;
            serveStrikeActive = false; shotActive = false;
        }

        public void TriggerServeTossAnim(int type, Vector3 tossOriginWorld, float estimatedRise)
        {
            serveType = Mathf.Clamp(type, 0, ServeCatalog.Count - 1);
            serveTossOrigin = tossOriginWorld;
            serveRiseEstimate = estimatedRise;
            serveStage = ServeStage.Toss;
            tossWindT = 0f;
            tossFromPose = hasShown ? shown : ComputeNormalPose();
            serveStrikeActive = false; shotActive = false;
        }

        public void TriggerServeStrike(int type, Vector3 contactBallWorld, float leadTime)
        {
            serveType = Mathf.Clamp(type, 0, ServeCatalog.Count - 1);
            serveStage = ServeStage.Strike;
            serveStrikeActive = true; skipServeTick = true; serveStrikeT = 0f;
            serveLead = Mathf.Max(0.085f, leadTime);
            serveWindDur = Mathf.Min(0.045f, serveLead * 0.30f);
            serveFollowDur = 0.18f; serveRecoverDur = 0.22f;
            serveStartPose = hasShown ? shown : ComputeNormalPose();
            activeServeStyle = PaddleAnimLib.Serve(serveType);
            BuildServePoses(contactBallWorld);
            shotActive = false;
        }

        PaddlePose LocalToWorldPose(Vector3 bladeLocal, Vector3 nLocal, Vector3 tLocal)
        {
            return new PaddlePose { blade = Facing * bladeLocal, rot = Facing * PaddleGeo.BladeRot(nLocal, tLocal) };
        }

        void BuildServePoses(Vector3 contactBallWorld)
        {
            var st = activeServeStyle;
            float gap = PaddleGeo.ContactGap(PaddleScale);
            Vector3 ballLocal = InvFacing * contactBallWorld;
            Vector3 n = st.contactN.normalized;
            Vector3 contactBladeLocal = ballLocal - n * gap;
            serveContactPose = LocalToWorldPose(contactBladeLocal, st.contactN, st.contactT);
            serveWindPose = LocalToWorldPose(ballLocal + st.windOffset, st.windN, st.windT);
            serveFollowPose = LocalToWorldPose(contactBladeLocal + st.followOffset, st.followN, st.followT);
            serveCtrlWorld = 0.5f * (serveWindPose.blade + serveContactPose.blade) + Facing * st.strikeCtrl;
        }

        PaddlePose ComputeHeldPose(int type)
        {
            var st = PaddleAnimLib.Serve(type);
            float gap = PaddleGeo.ContactGap(PaddleScale);
            Vector3 ballLocal = InvFacing * serveTossOrigin;
            Vector3 n = st.contactN.normalized;
            return LocalToWorldPose(ballLocal - n * gap, st.contactN, st.contactT);
        }

        PaddlePose ComputeTossWindPose(int type, float rise)
        {
            var st = PaddleAnimLib.Serve(type);
            Vector3 ballLocal = InvFacing * serveTossOrigin + Vector3.up * rise;
            return LocalToWorldPose(ballLocal + st.windOffset, st.windN, st.windT);
        }

        // ---------------- rally stroke choreography ----------------
        public void TriggerShot(SwingKind kind, int variant, Vector3 contactBallWorld, float leadTime)
        {
            serveStage = ServeStage.None; serveStrikeActive = false;
            shotActive = true; skipShotTick = true; shotT = 0f;
            shotLead = Mathf.Max(0.085f, leadTime);
            shotWindDur = Mathf.Min(0.045f, shotLead * 0.30f);
            shotFollowDur = 0.17f; shotRecoverDur = 0.20f;
            shotStartPose = hasShown ? shown : ComputeNormalPose();
            activeShotStyle = PaddleAnimLib.Shot(kind, variant);
            BuildShotPoses(contactBallWorld);
        }

        void BuildShotPoses(Vector3 contactBallWorld)
        {
            var st = activeShotStyle;
            float gap = PaddleGeo.ContactGap(PaddleScale);
            Vector3 ballLocal = InvFacing * contactBallWorld;
            Vector3 n = st.contactN.normalized;
            Vector3 contactBladeLocal = ballLocal - n * gap;
            shotContactPose = LocalToWorldPose(contactBladeLocal, st.contactN, st.contactT);
            shotWindPose = LocalToWorldPose(contactBladeLocal + st.windOffset, st.windN, st.windT);
            shotFollowPose = LocalToWorldPose(contactBladeLocal + st.followOffset, st.followN, st.followT);
            shotCtrlWorld = 0.5f * (shotWindPose.blade + shotContactPose.blade) + Facing * st.strikeCtrl;
        }

        public void RealignContact(Vector3 ballWorld)
        {
            if (serveStage == ServeStage.Strike && serveStrikeActive && serveStrikeT < serveLead + 0.02f && activeServeStyle != null) BuildServePoses(ballWorld);
            else if (shotActive && shotT < shotLead + 0.02f && activeShotStyle != null) BuildShotPoses(ballWorld);
        }

        public void DebugPinContact()
        {
            debugPinned = true;
            if (serveStage == ServeStage.Strike && serveStrikeActive) { skipServeTick = true; serveStrikeT = serveLead + 0.004f; }
            if (shotActive) { skipShotTick = true; shotT = shotLead + 0.004f; }
        }
        public void DebugUnpin() { debugPinned = false; }

        public void TriggerEmote(bool win)
        {
            emoteT = 0.85f; emoteWin = win;
            shotActive = false; serveStrikeActive = false; serveStage = ServeStage.None;
        }

        // ---------------- evaluation ----------------
        PaddlePose ComputeNormalPose()
        {
            float t = Time.time - t0;
            float bobY = 0.010f * Mathf.Sin(t * 1.9f + 1.2f);
            float bobX = 0.007f * Mathf.Sin(t * 1.25f);
            if (combatFocus)
            {
                Vector3 blade = new Vector3(curX, curY, targetZ);
                Vector3 nLocal = new Vector3(-curX * 0.08f, 0.12f, 1f);
                Vector3 tLocal = new Vector3(-0.28f, 0.95f, 0f);
                return new PaddlePose { blade = blade, rot = Facing * PaddleGeo.BladeRot(nLocal, tLocal) };
            }
            Vector3 worldBlade = new Vector3(ReadyX + bobX, ReadyY + bobY, 1.60f);
            Quaternion worldRot = Facing * Quaternion.Euler(-8f, 14f, -12f);
            if (emoteT > 0f)
            {
                float e = Mathf.Sin(Mathf.Clamp01(emoteT / 0.85f) * Mathf.PI);
                if (emoteWin) { worldBlade += new Vector3(0f, 0.18f * e, 0f); worldRot = worldRot * Quaternion.Euler(-14f * e, 10f * e, -10f * e); }
                else { worldBlade += new Vector3(0f, -0.12f * e, -0.04f * e); worldRot = worldRot * Quaternion.Euler(18f * e, -6f * e, 8f * e); }
            }
            return new PaddlePose { blade = worldBlade, rot = worldRot };
        }

        void LateUpdate()
        {
            if (!built) return;
            Animate(Time.deltaTime);
        }

        void Animate(float dt)
        {
            dt = Mathf.Clamp(dt, 0.001f, 0.05f);
            if (debugPinned && hasShown)
            {
                if (serveStage == ServeStage.Strike && serveStrikeActive)
                    shown = PaddleGeo.EvalStrike(serveLead + 0.004f, serveLead, serveWindDur, serveFollowDur, serveRecoverDur, serveStartPose, serveWindPose, serveContactPose, serveFollowPose, serveCtrlWorld, shown);
                else if (shotActive)
                    shown = PaddleGeo.EvalStrike(shotLead + 0.004f, shotLead, shotWindDur, shotFollowDur, shotRecoverDur, shotStartPose, shotWindPose, shotContactPose, shotFollowPose, shotCtrlWorld, shown);
                PaddleGeo.Apply(paddleT, shown, PaddleScale);
                return;
            }
            if (!hasShown)
            {
                curX = targetX; curY = targetY;
                vx = vy = 0f;
                shown = ComputeNormalPose(); hasShown = true;
                PaddleGeo.Apply(paddleT, shown, PaddleScale);
                return;
            }
            curX = Mathf.SmoothDamp(curX, targetX, ref vx, 0.06f, 16f, dt);
            curY = Mathf.SmoothDamp(curY, targetY, ref vy, 0.06f, 18f, dt);
            if (emoteT > 0f) emoteT = Mathf.Max(0f, emoteT - dt);

            if (serveStage == ServeStage.Held)
            {
                PaddlePose target = ComputeHeldPose(serveType);
                float k = 1f - Mathf.Exp(-dt * 14f);
                shown = PaddlePose.Blend(shown, target, k);
            }
            else if (serveStage == ServeStage.Toss)
            {
                tossWindT += dt;
                float u = PaddleGeo.Smooth(Mathf.Clamp01(tossWindT / 0.20f));
                PaddlePose wind = ComputeTossWindPose(serveType, serveRiseEstimate);
                shown = PaddlePose.Blend(tossFromPose, wind, u);
            }
            else if (serveStage == ServeStage.Strike && serveStrikeActive)
            {
                if (skipServeTick) skipServeTick = false; else serveStrikeT += dt;
                float total = serveLead + 0.018f + serveFollowDur + serveRecoverDur;
                shown = PaddleGeo.EvalStrike(serveStrikeT, serveLead, serveWindDur, serveFollowDur, serveRecoverDur,
                    serveStartPose, serveWindPose, serveContactPose, serveFollowPose, serveCtrlWorld, ComputeNormalPose());
                if (serveStrikeT >= total) { serveStrikeActive = false; serveStage = ServeStage.None; }
            }
            else if (shotActive)
            {
                if (skipShotTick) skipShotTick = false; else shotT += dt;
                float total = shotLead + 0.018f + shotFollowDur + shotRecoverDur;
                shown = PaddleGeo.EvalStrike(shotT, shotLead, shotWindDur, shotFollowDur, shotRecoverDur,
                    shotStartPose, shotWindPose, shotContactPose, shotFollowPose, shotCtrlWorld, ComputeNormalPose());
                if (shotT >= total) shotActive = false;
            }
            else
            {
                PaddlePose target = ComputeNormalPose();
                float k = 1f - Mathf.Exp(-dt * (combatFocus ? 14f : 11f));
                shown = PaddlePose.Blend(shown, target, k);
            }
            PaddleGeo.Apply(paddleT, shown, PaddleScale);
        }
    }
}
