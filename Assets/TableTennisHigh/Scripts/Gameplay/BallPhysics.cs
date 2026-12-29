using System.Collections.Generic;
using UnityEngine;

namespace TableTennisHigh
{
    public enum BallEventType { None, Table, Net, Floor }
    public struct BallEvent
    {
        public BallEventType type;
        public int side;       // -1 player half, +1 AI half
        public Vector3 pos;
        public float speed;
    }

    /// <summary>
    /// Deterministic table-tennis ball model shared by live play, the AI, the serve solver and the shot solver.
    /// Spin is stored as two intuitive values: top (+ topspin / forward roll, - backspin / reverse roll) and
    /// side (+ curves and kicks to the ball's right as it travels). Both solvers simulate the exact same
    /// sub-stepped equations used in play, so solved trajectories always agree with the live rally.
    /// </summary>
    public static class BallPhysics
    {
        public const float TableHalfW = 0.7625f;
        public const float TableHalfL = 1.37f;
        public const float TableY = 0.76f;
        public const float NetHeight = 0.1525f;
        public const float NetOverhang = 0.1525f;
        public const float BallRadius = 0.024f;
        public const float BallVisualRadius = 0.024f * 1.20f; // rendered ball mesh scale (for exact bat contact)
        public const float Gravity = -9.81f;
        public const float TableRestitution = 0.86f;

        // Flight model constants
        const float DragK = 0.010f;
        const float SpinTopDecay = 0.18f;
        const float SpinSideDecay = 0.24f;
        const float MagnusTop = 2.25f;
        const float MagnusSide = 1.75f;
        const float BounceRestFactor = 0.050f;
        const float BounceTopKick = 0.15f;
        const float BounceChopCheck = 0.35f;
        const float BounceSideKick = 0.55f;
        const float BounceTopKeep = 0.60f;
        const float BounceSideKeep = 0.55f;
        const float PhysicsHz = 240f;
        const float SolveHz = 480f;

        public static float TableTop => TableY + BallRadius;
        public static float NetTop => TableY + NetHeight;
        public static float NetHalfW => TableHalfW + NetOverhang;

        // ------------------------------------------------------------------
        // spin helpers (shared by physics, rendering and HUD)
        // ------------------------------------------------------------------
        /// <summary>World angular-velocity direction for the given top/side spin and travel velocity.</summary>
        public static Vector3 SpinAxis(Vector3 vel, float top, float side)
        {
            Vector3 h = new Vector3(vel.x, 0f, vel.z);
            if (h.sqrMagnitude < 1e-5f) h = Vector3.forward;
            h.Normalize();
            return Vector3.Cross(Vector3.up, h) * top + Vector3.up * (side * 0.80f);
        }

        public static float SpinMagnitude(float top, float side)
        {
            return Mathf.Sqrt(top * top + side * side * 0.65f);
        }

        public static int SpinRpm(float top, float side)
        {
            float m = Mathf.Sqrt(top * top + side * side * 0.72f);
            return Mathf.RoundToInt(m * 2600f / 50f) * 50;
        }

        // ------------------------------------------------------------------
        // main physics step (sub-stepped at 240 Hz or finer)
        // ------------------------------------------------------------------
        public static void Step(ref Vector3 pos, ref Vector3 vel, ref float top, ref float side, float dt, List<BallEvent> events)
        {
            if (dt <= 0f) return;
            int n = Mathf.Clamp(Mathf.CeilToInt(dt * PhysicsHz - 1e-5f), 1, 24);
            float h = dt / n;
            for (int s = 0; s < n; s++) SubStep(ref pos, ref vel, ref top, ref side, h, events);
        }

        /// <summary>Advances a copy of the ball by dt without mutating the live ball (used for contact prediction).</summary>
        public static void PredictBall(Vector3 pos, Vector3 vel, float top, float side, float dt, out Vector3 outPos, out Vector3 outVel)
        {
            float tp = top, sp = side;
            int n = Mathf.Clamp(Mathf.CeilToInt(dt * SolveHz), 1, 48);
            float h = dt / n;
            for (int s = 0; s < n; s++) SubStep(ref pos, ref vel, ref tp, ref sp, h, null);
            outPos = pos; outVel = vel;
        }

        static void MagnusAccel(Vector3 vel, float top, float side, out Vector3 accel)
        {
            float speed = vel.magnitude;
            float sf = Mathf.Clamp(speed / 8f, 0.35f, 1.7f);
            accel = new Vector3(0f, Gravity - top * MagnusTop * sf, 0f);
            float hs = Mathf.Sqrt(vel.x * vel.x + vel.z * vel.z);
            if (hs > 0.05f)
            {
                float dx = vel.x / hs, dz = vel.z / hs;
                accel.x += dz * side * MagnusSide * sf;
                accel.z += -dx * side * MagnusSide * sf;
            }
        }

        static void SubStep(ref Vector3 pos, ref Vector3 vel, ref float top, ref float side, float h, List<BallEvent> events)
        {
            Vector3 prev = pos;
            MagnusAccel(vel, top, side, out var accel);
            vel += accel * h;
            // mild air drag
            vel *= (1f - DragK * h * vel.magnitude);
            pos += vel * h;
            top *= Mathf.Exp(-SpinTopDecay * h);
            side *= Mathf.Exp(-SpinSideDecay * h);

            // --- net plane crossing at z = 0
            if ((prev.z < 0f && pos.z >= 0f) || (prev.z > 0f && pos.z <= 0f))
            {
                float denom = pos.z - prev.z;
                if (Mathf.Abs(denom) > 1e-6f)
                {
                    float f = -prev.z / denom;
                    float xAt = prev.x + (pos.x - prev.x) * f;
                    float yAt = prev.y + (pos.y - prev.y) * f;
                    if (Mathf.Abs(xAt) <= NetHalfW && yAt <= NetTop + BallRadius && yAt >= TableY - 0.10f)
                    {
                        int sideBefore = prev.z < 0f ? -1 : 1;
                        pos.x = xAt;
                        pos.y = yAt;
                        pos.z = sideBefore * 0.015f;
                        float netSpeed = Mathf.Sqrt(vel.x * vel.x + vel.y * vel.y + vel.z * vel.z);
                        vel.z = -vel.z * 0.22f;
                        vel.x *= 0.45f;
                        vel.y = vel.y * 0.30f + 0.25f;
                        top *= 0.25f;
                        side *= 0.25f;
                        events?.Add(new BallEvent { type = BallEventType.Net, side = 0, pos = pos, speed = netSpeed });
                        return;
                    }
                }
            }

            // --- table bounce
            float planeY = TableTop;
            if (vel.y < 0f && prev.y > planeY && pos.y <= planeY)
            {
                float f = (prev.y - planeY) / (prev.y - pos.y);
                float xAt = prev.x + (pos.x - prev.x) * f;
                float zAt = prev.z + (pos.z - prev.z) * f;
                if (Mathf.Abs(xAt) <= TableHalfW - 0.002f && Mathf.Abs(zAt) <= TableHalfL - 0.002f)
                {
                    pos.x = xAt; pos.z = zAt; pos.y = planeY;
                    int sideHit = zAt < 0f ? -1 : 1;
                    float impactVy = vel.y;
                    // Topspin presses into the table and springs forward/low; backspin sits up and checks.
                    float e = TableRestitution * (1f - BounceRestFactor * top);
                    e = Mathf.Clamp(e, 0.55f, 0.94f);
                    vel.y = -vel.y * e;
                    float kick = 1f + BounceTopKick * top - Mathf.Max(0f, -top - 0.80f) * BounceChopCheck;
                    kick = Mathf.Clamp(kick, 0.52f, 1.30f);
                    float hs = Mathf.Sqrt(vel.x * vel.x + vel.z * vel.z);
                    if (hs > 0.05f)
                    {
                        Vector3 dirH = new Vector3(vel.x / hs, 0f, vel.z / hs);
                        Vector3 right = new Vector3(dirH.z, 0f, -dirH.x);
                        vel.x *= kick; vel.z *= kick;
                        vel += right * (side * BounceSideKick);
                    }
                    top *= BounceTopKeep;
                    side *= BounceSideKeep;
                    events?.Add(new BallEvent { type = BallEventType.Table, side = sideHit, pos = pos, speed = Mathf.Abs(impactVy) });
                    return;
                }
            }

            // --- floor bounce / rest
            if (pos.y - BallRadius <= 0f && vel.y <= 0f)
            {
                pos.y = BallRadius;
                if (vel.y < -0.65f)
                {
                    float impact = -vel.y;
                    vel.y = -vel.y * 0.55f;
                    vel.x *= 0.82f; vel.z *= 0.82f;
                    top *= 0.4f; side *= 0.5f;
                    events?.Add(new BallEvent { type = BallEventType.Floor, side = pos.z < 0 ? -1 : 1, pos = pos, speed = impact });
                }
                else
                {
                    vel.y = 0f;
                    vel.x *= Mathf.Exp(-2.8f * h);
                    vel.z *= Mathf.Exp(-2.8f * h);
                    top = 0f; side = 0f;
                }
            }
        }

        // ------------------------------------------------------------------
        // rally shot flight simulation + solver
        // ------------------------------------------------------------------
        struct FlightResult
        {
            public Vector3 landing;
            public bool hitTable;
            public bool netHit;
            public float netClearance;
            public float time;
        }

        static FlightResult SimulateFlight(Vector3 start, Vector3 v0, float top, float side, float maxTime)
        {
            var res = new FlightResult { landing = start, netClearance = 999f, time = maxTime, netHit = false };
            Vector3 pos = start, vel = v0;
            float tp = top, sp = side, t = 0f, h = 1f / SolveHz;
            while (t < maxTime)
            {
                Vector3 prev = pos;
                float px = prev.x, py = prev.y, pz = prev.z;
                MagnusAccel(vel, tp, sp, out var accel);
                vel += accel * h;
                vel *= (1f - DragK * h * vel.magnitude);
                pos += vel * h;
                tp *= Mathf.Exp(-SpinTopDecay * h);
                sp *= Mathf.Exp(-SpinSideDecay * h);
                t += h;

                if ((pz < 0f && pos.z >= 0f) || (pz > 0f && pos.z <= 0f))
                {
                    float den = pos.z - pz;
                    if (Mathf.Abs(den) > 1e-9f)
                    {
                        float f = -pz / den;
                        float xa = px + (pos.x - px) * f;
                        float ya = py + (pos.y - py) * f;
                        if (Mathf.Abs(xa) <= NetHalfW)
                        {
                            res.netClearance = Mathf.Min(res.netClearance, ya - (NetTop + BallRadius));
                            if (res.netClearance < 0f) res.netHit = true;
                        }
                    }
                }

                if (vel.y < 0f && py > TableTop && pos.y <= TableTop)
                {
                    float f = (py - TableTop) / (py - pos.y);
                    float xAt = px + (pos.x - px) * f;
                    float zAt = pz + (pos.z - pz) * f;
                    res.landing = new Vector3(xAt, TableTop, zAt);
                    res.hitTable = Mathf.Abs(xAt) <= TableHalfW - 0.002f && Mathf.Abs(zAt) <= TableHalfL - 0.002f;
                    res.time = t;
                    return res;
                }
                if (pos.y < 0f) break;
            }
            res.landing = pos; res.time = t;
            return res;
        }

        static Vector3 BallisticSeed(Vector3 start, Vector3 target, float T)
        {
            return new Vector3(
                (target.x - start.x) / T,
                (target.y - start.y) / T - 0.5f * Gravity * T,
                (target.z - start.z) / T);
        }

        /// <summary>Solves a rally shot from start that lands at target with the requested net clearance and spin.</summary>
        public static Vector3 SolveShot(Vector3 start, Vector3 target, float baseTime, float top, float side, float clearance, out float flightTime, out bool ok)
        {
            return SolveShot(start, target, baseTime, top, side, clearance, out flightTime, out ok, out _);
        }

        public static Vector3 SolveShot(Vector3 start, Vector3 target, float baseTime, float top, float side, float clearance, out float flightTime, out bool ok, out float finalClearance)
        {
            target.y = TableTop;
            clearance = Mathf.Max(clearance, 0.035f);
            Vector3 v = SolveShotCore(start, target, baseTime, top, side, clearance, out float T, out bool solved, out float clr);
            if (solved)
            {
                flightTime = T; ok = true; finalClearance = clr;
                return v;
            }
            // Safe central fallback with the requested spin softened; verified against the same model.
            int sgn = target.z < 0f ? -1 : 1;
            Vector3 safe = new Vector3(0f, TableTop, sgn * 0.92f);
            v = SolveShotCore(start, safe, Mathf.Max(baseTime, 0.62f) * 1.10f, top * 0.45f, side * 0.35f, clearance + 0.02f, out T, out solved, out clr);
            flightTime = T; ok = solved; finalClearance = clr;
            return v;
        }

        static Vector3 SolveShotCore(Vector3 start, Vector3 target, float baseTime, float top, float side, float clearance, out float flightTime, out bool ok, out float finalClearance)
        {
            Vector3 bestVel = BallisticSeed(start, target, baseTime);
            float bestErr = 999f, bestT = baseTime, bestClr = 0f;
            ok = false; flightTime = baseTime; finalClearance = 0f;
            for (int arc = 0; arc < 10; arc++)
            {
                float T = baseTime * (1f + 0.085f * arc);
                Vector3 v = BallisticSeed(start, target, T);
                float maxTime = T * 2.5f + 0.6f;
                for (int it = 0; it < 12; it++)
                {
                    FlightResult r = SimulateFlight(start, v, top, side, maxTime);
                    float err = r.hitTable ? Vector2.Distance(new Vector2(target.x, target.z), new Vector2(r.landing.x, r.landing.z)) : 999f;
                    if (r.hitTable && r.netClearance >= clearance && err < 0.008f)
                    {
                        flightTime = T; ok = true; finalClearance = r.netClearance;
                        return v;
                    }
                    if (r.hitTable && r.netClearance >= clearance - 0.003f && err < bestErr)
                    {
                        bestErr = err; bestVel = v; bestT = T; bestClr = r.netClearance;
                    }
                    if (!r.hitTable || r.netClearance < clearance || r.netHit) break;

                    const float dv = 0.05f;
                    FlightResult rx = SimulateFlight(start, new Vector3(v.x + dv, v.y, v.z), top, side, maxTime);
                    FlightResult rz = SimulateFlight(start, new Vector3(v.x, v.y, v.z + dv), top, side, maxTime);
                    if (!rx.hitTable || !rz.hitTable) break;
                    float j11 = (rx.landing.x - r.landing.x) / dv, j21 = (rx.landing.z - r.landing.z) / dv;
                    float j12 = (rz.landing.x - r.landing.x) / dv, j22 = (rz.landing.z - r.landing.z) / dv;
                    float det = j11 * j22 - j12 * j21;
                    if (Mathf.Abs(det) < 1e-6f) break;
                    float ex = target.x - r.landing.x, ez = target.z - r.landing.z;
                    float dx = (j22 * ex - j12 * ez) / det;
                    float dz = (-j21 * ex + j11 * ez) / det;
                    float nrm = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz));
                    if (nrm > 1.5f) { dx *= 1.5f / nrm; dz *= 1.5f / nrm; }

                    float alpha = 1f; bool improved = false;
                    for (int ls = 0; ls < 5; ls++)
                    {
                        Vector3 vn = new Vector3(v.x + alpha * dx, v.y, v.z + alpha * dz);
                        FlightResult rn = SimulateFlight(start, vn, top, side, maxTime);
                        if (rn.hitTable && rn.netClearance >= clearance - 0.005f)
                        {
                            float en = Vector2.Distance(new Vector2(target.x, target.z), new Vector2(rn.landing.x, rn.landing.z));
                            if (en < err - 1e-4f || en < 0.01f) { v = vn; improved = true; break; }
                        }
                        alpha *= 0.5f;
                    }
                    if (!improved) break;
                }
            }
            flightTime = bestT; ok = bestErr < 0.045f; finalClearance = bestClr;
            return bestVel;
        }

        // ------------------------------------------------------------------
        // serve simulator + robust two-bounce solver
        // ------------------------------------------------------------------
        struct ServeSim
        {
            public bool valid;
            public Vector3 p2, miss, hitPos, ownPos;
            public float t2, firstT, clr;
            public int reason; // 0 ok, 1 net, 2 floor/timeout, 3 second own-side bounce, 4 first bounce receiver side, 5 first miss, 6 second miss
            public bool own;
        }

        static ServeSim SimServe(Vector3 start, Vector3 v0, float top, float side, List<BallEvent> ev)
        {
            int serverSide = start.z < 0f ? -1 : 1;
            Vector3 pos = start, vel = v0;
            float tp = top, sp = side, t = 0f, h = 1f / PhysicsHz, minClear = 999f;
            bool own = false;
            Vector3 ownPos = Vector3.zero;
            var res = new ServeSim { clr = 999f, miss = Vector3.zero, ownPos = Vector3.zero, hitPos = Vector3.zero, p2 = Vector3.zero };
            for (int i = 0; i < 1300; i++)
            {
                Vector3 prev = pos;
                ev.Clear();
                SubStep(ref pos, ref vel, ref tp, ref sp, h, ev);
                if ((prev.z < 0f && pos.z >= 0f) || (prev.z > 0f && pos.z <= 0f))
                {
                    float den = pos.z - prev.z;
                    if (Mathf.Abs(den) > 1e-9f)
                    {
                        float f = -prev.z / den;
                        float xAt = prev.x + (pos.x - prev.x) * f;
                        float yAt = prev.y + (pos.y - prev.y) * f;
                        if (Mathf.Abs(xAt) <= NetHalfW) minClear = Mathf.Min(minClear, yAt - (NetTop + BallRadius));
                    }
                }
                t += h;
                for (int e = 0; e < ev.Count; e++)
                {
                    var be = ev[e];
                    if (be.type == BallEventType.Net)
                    {
                        res.reason = 1; res.clr = minClear; res.own = own; res.ownPos = ownPos; res.t2 = t; res.firstT = 0f;
                        return res;
                    }
                    if (be.type == BallEventType.Floor)
                    {
                        res.reason = 2; res.clr = minClear; res.own = own; res.ownPos = ownPos; res.t2 = t; res.firstT = 0f;
                        return res;
                    }
                    if (be.type == BallEventType.Table)
                    {
                        if (be.side == serverSide)
                        {
                            if (own)
                            {
                                res.reason = 3; res.clr = minClear; res.own = true; res.ownPos = ownPos; res.miss = be.pos; res.t2 = t;
                                return res;
                            }
                            own = true; ownPos = be.pos; res.own = true; res.ownPos = ownPos; res.firstT = t;
                        }
                        else
                        {
                            if (!own)
                            {
                                res.reason = 4; res.clr = minClear; res.hitPos = be.pos; res.t2 = t;
                                return res;
                            }
                            res.valid = true; res.p2 = be.pos; res.t2 = t; res.clr = minClear; res.reason = 0; res.own = true; res.ownPos = ownPos;
                            return res;
                        }
                    }
                }
                if (prev.y > TableTop && pos.y <= TableTop && vel.y < 0f)
                {
                    float f = (prev.y - TableTop) / (prev.y - pos.y);
                    float xAt = prev.x + (pos.x - prev.x) * f;
                    float zAt = prev.z + (pos.z - prev.z) * f;
                    if (Mathf.Abs(xAt) > TableHalfW || Mathf.Abs(zAt) > TableHalfL)
                    {
                        res.reason = own ? 6 : 5; res.miss = new Vector3(xAt, TableTop, zAt); res.clr = minClear; res.own = own; res.ownPos = ownPos; res.t2 = t;
                        return res;
                    }
                }
                if (pos.y < -0.1f)
                {
                    res.reason = 2; res.clr = minClear; res.own = own; res.ownPos = ownPos; res.t2 = t; res.firstT = own ? res.firstT : 0f;
                    return res;
                }
            }
            res.reason = 2; res.clr = minClear; res.own = own; res.ownPos = ownPos; res.t2 = t;
            return res;
        }

        static Vector3 ServeSeed(Vector3 start, Vector3 target, float top, float t1, float t2)
        {
            float total = t1 + t2;
            float vx = (target.x - start.x) / total;
            float vz = (target.z - start.z) / total;
            float e0 = Mathf.Clamp(TableRestitution * (1f - BounceRestFactor * top), 0.55f, 0.94f);
            float gEff = Gravity - top * 1.2f;
            float vyAfter = -0.5f * gEff * t2;
            float vyPre = -vyAfter / e0;
            float vy0 = vyPre - gEff * t1;
            return new Vector3(vx, vy0, vz);
        }

        static Vector3 MakeValidServe(Vector3 start, Vector3 target, float top, float side, Vector3 v, float t1, float t2, List<BallEvent> ev)
        {
            float sgn = start.z < 0f ? -1f : 1f;
            float z1aim = sgn * Mathf.Clamp(Mathf.Abs(start.z) * 0.55f, 0.28f, 1.0f);
            for (int it = 0; it < 22; it++)
            {
                ServeSim r = SimServe(start, v, top, side, ev);
                if (r.valid) return v;
                switch (r.reason)
                {
                    case 1: // net
                        v.y += 0.12f;
                        break;
                    case 4: // first bounce on receiver side
                        v.y -= 0.14f;
                        if (v.y < -3.5f) v.y = -3.5f;
                        break;
                    case 5: // missed first bounce
                        {
                            float ax = (start.x + target.x) * 0.5f, az = z1aim;
                            float denom = Mathf.Max(0.15f, t1);
                            v.x += Mathf.Clamp((ax - r.miss.x) / denom * 0.6f, -0.8f, 0.8f);
                            v.z += Mathf.Clamp((az - r.miss.z) / denom * 0.6f, -0.8f, 0.8f);
                            if (Mathf.Abs(az - r.miss.z) < 0.15f) v.y += 0.08f;
                            break;
                        }
                    case 3:
                    case 6:
                    case 2:
                        if (r.own)
                        {
                            if (r.reason == 2)
                            {
                                v.z += sgn * 0.2f; v.y += 0.05f; break;
                            }
                            float rem = Mathf.Max(0.2f, r.t2 - r.firstT);
                            v.x += Mathf.Clamp((target.x - r.miss.x) / rem * 0.7f, -0.9f, 0.9f);
                            v.z += Mathf.Clamp((target.z - r.miss.z) / rem * 0.7f, -0.9f, 0.9f);
                        }
                        else v.y += 0.08f;
                        break;
                    default:
                        v.y += 0.08f;
                        break;
                }
            }
            return v;
        }

        static float ServeCost(ServeSim r, Vector3 target, float minClr)
        {
            if (!r.valid) return 1e9f;
            return Vector2.Distance(new Vector2(target.x, target.z), new Vector2(r.p2.x, r.p2.z)) + Mathf.Max(0f, minClr - r.clr) * 3f;
        }

        /// <summary>Global serve pace multiplier. Higher = slower, floatier serves (added with the touch-mechanics pass so
        /// serves arrive at a comfortable, readable speed).</summary>
        public const float ServePace = 1.24f;

        /// <summary>Robust numeric two-bounce serve solver. Uses the exact live physics, finite-difference corrections
        /// and a mandatory net-clearance margin so served balls never clip the net.</summary>
        public static Vector3 SolveServe(Vector3 start, Vector3 target, float top, float side, out float flightTime, out bool ok)
        {
            return SolveServe(start, target, top, side, 1f, out flightTime, out ok, out _);
        }

        public static Vector3 SolveServe(Vector3 start, Vector3 target, float top, float side, out float flightTime, out bool ok, out float clearance)
        {
            return SolveServe(start, target, top, side, 1f, out flightTime, out ok, out clearance);
        }

        /// <summary>timeScale lets each serve type stretch or compress its flight time around the shared ServePace
        /// (ServeDef.timeScale: 0.86 = fast flick, 1.14 = slow ghost chop).</summary>
        public static Vector3 SolveServe(Vector3 start, Vector3 target, float top, float side, float timeScale, out float flightTime, out bool ok, out float clearance)
        {
            const float minClr = 0.070f;
            int sgn = start.z < 0f ? -1 : 1;
            // Keep targets safely inside the receiver's half.
            target.x = Mathf.Clamp(target.x, -0.62f, 0.62f);
            target.y = TableTop;
            target.z = -sgn * Mathf.Clamp(Mathf.Abs(target.z), 0.42f, 1.27f);
            float pace = Mathf.Clamp(timeScale, 0.70f, 1.45f) * ServePace;

            float tx = target.x, tz = target.z;
            Vector3 bestVel = Vector3.zero; float bestT = 0.9f, bestClr = 0f, bestErr = 9f;
            bool haveBest = false;
            var ev = new List<BallEvent>(8);
            float[] t1s = { 0.32f, 0.36f, 0.40f, 0.30f, 0.44f, 0.34f, 0.26f, 0.42f, 0.48f };
            float[] t2s = { 0.58f, 0.72f, 0.86f, 0.66f, 0.78f, 0.95f, 0.76f, 0.62f, 0.90f };
            var starts = new List<(float score, Vector3 v, float t2, float clr, float err, float x, float z)>();

            for (int s = 0; s < t1s.Length; s++)
            {
                float t1 = t1s[s] * pace, t2 = t2s[s] * pace;
                Vector3 v0 = ServeSeed(start, target, top, t1, t2);
                starts.Clear();
                for (int i = -8; i <= 26; i += 2)
                {
                    Vector3 vv = new Vector3(v0.x, v0.y + i * 0.1f, v0.z);
                    vv = MakeValidServe(start, target, top, side, vv, t1, t2, ev);
                    ServeSim rr = SimServe(start, vv, top, side, ev);
                    if (!rr.valid) continue;
                    float err = Vector2.Distance(new Vector2(tx, tz), new Vector2(rr.p2.x, rr.p2.z));
                    float c = err + Mathf.Max(0f, minClr - rr.clr) * 3f + Mathf.Abs(rr.clr - 0.15f) * 0.2f;
                    starts.Add((c, vv, rr.t2, rr.clr, err, rr.p2.x, rr.p2.z));
                }
                starts.Sort((a, b) => a.score.CompareTo(b.score));
                int tried = 0;
                for (int si = 0; si < starts.Count && tried < 3; si++)
                {
                    float kx = Mathf.Round(starts[si].x * 10f), kz = Mathf.Round(starts[si].z * 10f);
                    bool dup = false;
                    for (int pj = 0; pj < si; pj++)
                        if (Mathf.Round(starts[pj].x * 10f) == kx && Mathf.Round(starts[pj].z * 10f) == kz) { dup = true; break; }
                    if (dup) continue;
                    tried++;
                    Vector3 v = starts[si].v;
                    ServeSim r = SimServe(start, v, top, side, ev);
                    for (int it = 0; it < 16; it++)
                    {
                        if (r.valid)
                        {
                            float err = Vector2.Distance(new Vector2(tx, tz), new Vector2(r.p2.x, r.p2.z));
                            if (err < 0.008f && r.clr >= minClr)
                            {
                                // Final independent frame-rate checks (60 / 90 / 144 Hz) guarantee a clean live serve.
                                if (ValidateServeLive(start, v, top, side, sgn, target, out float liveClr))
                                {
                                    flightTime = r.t2; ok = true; clearance = Mathf.Min(r.clr, liveClr);
                                    return v;
                                }
                                // Extremely rare: add arc and keep solving.
                                v.y += 0.05f;
                                v = MakeValidServe(start, target, top, side, v, t1, t2, ev);
                                r = SimServe(start, v, top, side, ev);
                                if (!r.valid) break;
                            }
                            if (r.clr >= minClr - 0.004f && err < bestErr)
                            {
                                bestErr = err; bestVel = v; bestT = r.t2; bestClr = r.clr; haveBest = true;
                            }
                        }
                        ServeSim r0 = r;
                        float dv = 0.03f;
                        float j11 = 0f, j21 = 0f, j12 = 0f, j22 = 0f; bool okJ = true;
                        for (int k = 0; k < 2; k++)
                        {
                            Vector3 vp = v; if (k == 0) vp.x += dv; else vp.z += dv;
                            ServeSim rp = SimServe(start, vp, top, side, ev);
                            if (!rp.valid)
                            {
                                vp = v; if (k == 0) vp.x -= dv; else vp.z -= dv;
                                rp = SimServe(start, vp, top, side, ev);
                                if (!rp.valid) { okJ = false; break; }
                                if (k == 0) { j11 = (r0.p2.x - rp.p2.x) / dv; j21 = (r0.p2.z - rp.p2.z) / dv; }
                                else { j12 = (r0.p2.x - rp.p2.x) / dv; j22 = (r0.p2.z - rp.p2.z) / dv; }
                            }
                            else
                            {
                                if (k == 0) { j11 = (rp.p2.x - r0.p2.x) / dv; j21 = (rp.p2.z - r0.p2.z) / dv; }
                                else { j12 = (rp.p2.x - r0.p2.x) / dv; j22 = (rp.p2.z - r0.p2.z) / dv; }
                            }
                        }
                        if (!okJ)
                        {
                            float ex0 = tx - r0.p2.x, ez0 = tz - r0.p2.z;
                            Vector3 vn = new Vector3(v.x + Mathf.Clamp(ex0 * 0.3f, -0.4f, 0.4f), v.y, v.z + Mathf.Clamp(ez0 * 0.3f, -0.4f, 0.4f));
                            vn = MakeValidServe(start, target, top, side, vn, t1, t2, ev);
                            ServeSim rn = SimServe(start, vn, top, side, ev);
                            if (rn.valid)
                            {
                                float en = Vector2.Distance(new Vector2(tx, tz), new Vector2(rn.p2.x, rn.p2.z));
                                if (en < Vector2.Distance(new Vector2(ex0, ez0), Vector2.zero) - 0.005f || rn.clr < minClr)
                                { v = vn; r = rn; continue; }
                            }
                            break;
                        }
                        float ex = tx - r0.p2.x, ez = tz - r0.p2.z;
                        float det = j11 * j22 - j12 * j21;
                        if (Mathf.Abs(det) < 1e-6f) break;
                        float dx = (j22 * ex - j12 * ez) / det;
                        float dz = (-j21 * ex + j11 * ez) / det;
                        float nrm = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz));
                        if (nrm > 0.55f) { dx *= 0.55f / nrm; dz *= 0.55f / nrm; }
                        float alpha = 1f; bool improved = false; float curLoss = ex * ex + ez * ez;
                        for (int ls = 0; ls < 6; ls++)
                        {
                            Vector3 vn = new Vector3(v.x + alpha * dx, v.y, v.z + alpha * dz);
                            ServeSim rn = SimServe(start, vn, top, side, ev);
                            if (!rn.valid) { alpha *= 0.5f; continue; }
                            float enx = tx - rn.p2.x, enz = tz - rn.p2.z;
                            float loss = enx * enx + enz * enz;
                            if (loss < curLoss * 0.999f || (alpha <= 0.25f && loss < curLoss))
                            { v = vn; r = rn; improved = true; break; }
                            alpha *= 0.5f;
                        }
                        if (!improved) break;
                        if (r.clr < minClr - 0.004f)
                        {
                            v.y += Mathf.Clamp((minClr - r.clr) * 1.5f + 0.02f, 0.03f, 0.14f);
                            v = MakeValidServe(start, target, top, side, v, t1, t2, ev);
                            r = SimServe(start, v, top, side, ev);
                            if (!r.valid) break;
                        }
                    }
                }
            }

            if (haveBest && bestErr < 0.035f && ValidateServeLive(start, bestVel, top, side, sgn, target, out float liveClear))
            {
                flightTime = bestT; ok = true; clearance = liveClear;
                return bestVel;
            }

            // Ultimate safety fallback: deterministic gentle high-arc serve (still solved numerically).
            Vector3 safeTarget = new Vector3(Mathf.Clamp(tx, -0.25f, 0.25f), TableTop, -sgn * 0.90f);
            for (int pass = 0; pass < 3; pass++)
            {
                float t1 = (0.36f + pass * 0.04f) * pace, t2 = (0.80f + pass * 0.10f) * pace;
                Vector3 v = ServeSeed(start, safeTarget, 0f, t1, t2);
                v = MakeValidServe(start, safeTarget, 0f, 0f, v, t1, t2, ev);
                ServeSim rr = SimServe(start, v, 0f, 0f, ev);
                if (rr.valid && rr.clr >= 0.04f && ValidateServeLive(start, v, 0f, 0f, sgn, safeTarget, out float lc))
                {
                    flightTime = rr.t2; ok = true; clearance = lc;
                    Debug.LogWarning($"[SolveServe] using safe fallback start=({start.x:0.00},{start.y:0.00},{start.z:0.00}) target=({tx:0.00},{tz:0.00})");
                    return v;
                }
            }
            Debug.LogError($"[SolveServe] FAILED start=({start.x:0.00},{start.y:0.00},{start.z:0.00}) target=({tx:0.00},{tz:0.00}) top={top:0.00} side={side:0.00} bestErr={bestErr:0.000}");
            flightTime = 0.9f; ok = false; clearance = 0f;
            return bestVel;
        }

        static bool ValidateServeLive(Vector3 start, Vector3 v0, float top, float side, int serverSide, Vector3 target, out float minClr)
        {
            minClr = 0f;
            int[] hzs = { 60, 90, 144 };
            for (int hz = 0; hz < hzs.Length; hz++)
            {
                float dt = 1f / hzs[hz];
                Vector3 pos = start, vel = v0; float tp = top, sp = side, clr = 999f;
                bool own = false, valid = false;
                for (int i = 0; i < hzs[hz] * 5 && !valid; i++)
                {
                    BlockStep(ref pos, ref vel, ref tp, ref sp, dt, out int evType, out int evSide, out float netClrAtCrossing, out Vector3 evPos);
                    if (evType == 1) return false; // net touched
                    if (netClrAtCrossing < 900f) clr = Mathf.Min(clr, netClrAtCrossing);
                    if (evType == 2)
                    {
                        if (evSide == serverSide)
                        {
                            if (own) return false; // double bounce on server's half
                            own = true;
                        }
                        else
                        {
                            if (!own) return false; // never bounced legally on server's half
                            if (Mathf.Abs(evPos.x - target.x) > 0.055f || Mathf.Abs(evPos.z - target.z) > 0.07f) return false;
                            if (clr < 0.04f) return false; // net clearance far too low
                            valid = true;
                        }
                    }
                }
                if (!valid) return false;
                if (hz == 0) minClr = clr; else minClr = Mathf.Min(minClr, clr);
            }
            return true;
        }

        /// <summary>Frame-rate independent live simulation step used by the serve validator. Also reports the
        /// exact crossing clearance when the ball passes over/through the net plane.</summary>
        static void BlockStep(ref Vector3 pos, ref Vector3 vel, ref float top, ref float side, float dt, out int evType, out int evSide, out float crossClr, out Vector3 evPos)
        {
            evType = 0; evSide = 0; crossClr = 999f; evPos = Vector3.zero;
            int n = Mathf.Clamp(Mathf.CeilToInt(dt * PhysicsHz - 1e-5f), 1, 24);
            float h = dt / n;
            for (int s = 0; s < n; s++)
            {
                Vector3 p0 = pos;
                stepEvents.Clear();
                SubStep(ref pos, ref vel, ref top, ref side, h, stepEvents);
                for (int e = 0; e < stepEvents.Count; e++)
                {
                    var be = stepEvents[e];
                    if (be.type == BallEventType.Net)
                    {
                        evType = 1; evSide = 0; evPos = be.pos; return;
                    }
                    if (be.type == BallEventType.Table)
                    {
                        evType = 2; evSide = be.side; evPos = be.pos;
                    }
                }
                if ((p0.z < 0f && pos.z >= 0f) || (p0.z > 0f && pos.z <= 0f))
                {
                    float den = pos.z - p0.z;
                    if (Mathf.Abs(den) > 1e-9f)
                    {
                        float f = -p0.z / den;
                        float xa = p0.x + (pos.x - p0.x) * f;
                        float ya = p0.y + (pos.y - p0.y) * f;
                        if (Mathf.Abs(xa) <= NetHalfW) crossClr = Mathf.Min(crossClr, ya - (NetTop + BallRadius));
                    }
                }
                if (evType != 0) return;
            }
        }

        [System.ThreadStatic] static List<BallEvent> stepEventsThread;
        static List<BallEvent> stepEvents
        {
            get
            {
                if (stepEventsThread == null) stepEventsThread = new List<BallEvent>(4);
                return stepEventsThread;
            }
        }

        // ------------------------------------------------------------------
        // prediction for AI / player assist
        // ------------------------------------------------------------------
        public struct Prediction
        {
            public bool valid;
            public bool shortBall;     // true when the ball dies short of the normal strike plane: interceptPos is then the post-bounce apex
            public Vector3 interceptPos;
            public float interceptTime;
            public Vector3 landingPos;
            public float landingTime;
            public float bounceHeight;
        }

        static Prediction ShortPrediction(Prediction res, Vector3 apexPos, float apexTime)
        {
            // Only usable when the apex is on the receiver's side and not right on top of the net.
            if (Mathf.Abs(apexPos.z) < 0.30f) return res;
            res.valid = true; res.shortBall = true;
            res.interceptPos = apexPos; res.interceptTime = apexTime;
            return res;
        }

        /// <summary>
        /// Predicts where the ball crosses a vertical plane on the given side (-1 player, +1 AI) after bouncing
        /// on that side, assuming the ball is travelling toward that side.
        /// Short balls (drop shots, dinks) that die before reaching that plane return their post-bounce apex
        /// instead, flagged with shortBall = true, so both the AI and the player's Hit Assist can still play them.
        /// </summary>
        public static Prediction PredictIntercept(Vector3 pos, Vector3 vel, float top, float side, int mySide, float interceptZWorld, float maxTime = 3.2f)
        {
            var res = new Prediction();
            var ev = new List<BallEvent>(8);
            Vector3 p = pos, v = vel; float tp = top, sp = side;
            float t = 0f;
            bool bouncedMySide = false;
            bool hasApex = false;
            Vector3 apexPos = Vector3.zero; float apexTime = 0f;
            float dt = 1f / 120f;
            for (int i = 0; i < (int)(maxTime / dt); i++)
            {
                Vector3 prev = p;
                ev.Clear();
                Step(ref p, ref v, ref tp, ref sp, dt, ev);
                t += dt;
                foreach (var e in ev)
                {
                    if (e.type == BallEventType.Floor)
                    {
                        if (!bouncedMySide) return res;
                        return hasApex ? ShortPrediction(res, apexPos, apexTime) : res;
                    }
                    if (e.type == BallEventType.Table)
                    {
                        if (e.side == mySide)
                        {
                            if (!bouncedMySide)
                            {
                                bouncedMySide = true;
                                res.landingPos = e.pos; res.landingTime = t; res.bounceHeight = 0f;
                            }
                            else return hasApex ? ShortPrediction(res, apexPos, apexTime) : res;
                        }
                        else
                        {
                            if (bouncedMySide) return hasApex ? ShortPrediction(res, apexPos, apexTime) : res;
                        }
                    }
                }
                if (bouncedMySide)
                {
                    if (!hasApex && v.y <= 0f && p.y > 0.20f)
                    {
                        apexPos = p; apexTime = t; hasApex = true;
                    }
                    float dz = p.z - prev.z;
                    bool crossed = mySide > 0 ? (prev.z < interceptZWorld && p.z >= interceptZWorld) : (prev.z > interceptZWorld && p.z <= interceptZWorld);
                    if (crossed)
                    {
                        float f = Mathf.Abs(dz) > 1e-6f ? (interceptZWorld - prev.z) / dz : 0f;
                        Vector3 ip = Vector3.Lerp(prev, p, f);
                        if (ip.y > 0.15f)
                        {
                            res.valid = true;
                            res.interceptPos = ip;
                            res.interceptTime = t - dt * (1f - f);
                            return res;
                        }
                        // Crossed the plane too low to hit: a dying short ball can still be taken at its apex.
                        return hasApex ? ShortPrediction(res, apexPos, apexTime) : res;
                    }
                }
                if ((mySide > 0 && v.z < -0.5f) || (mySide < 0 && v.z > 0.5f))
                    return hasApex ? ShortPrediction(res, apexPos, apexTime) : res;
            }
            return hasApex ? ShortPrediction(res, apexPos, apexTime) : res;
        }

        /// <summary>True when the ball will bounce/land and die before it can ever reach zoneZ inside the playable
        /// height band — i.e. a drop shot that must be taken early, in front of the normal contact window.</summary>
        public static bool WillDieShort(Vector3 pos, Vector3 vel, float top, float side, float zoneZ, float maxTime = 1.3f)
        {
            Vector3 p = pos, v = vel; float tp = top, sp = side;
            float dt = 1f / 120f;
            var ev = new List<BallEvent>(4);
            for (int i = 0; i < (int)(maxTime / dt); i++)
            {
                ev.Clear();
                Step(ref p, ref v, ref tp, ref sp, dt, ev);
                for (int e = 0; e < ev.Count; e++)
                {
                    if (ev[e].type == BallEventType.Table || ev[e].type == BallEventType.Floor) return true;
                }
                if (p.z <= zoneZ && p.y >= 0.40f && p.y <= 1.85f) return false;
                if (p.z <= zoneZ && p.y < 0.40f) return true;
            }
            return false;
        }
    }
}
