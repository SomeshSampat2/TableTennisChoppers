using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TableTennisHigh
{
    /// <summary>First-person camera rig with natural menu diorama orbit, intro sweep, impact feedback and post FX.</summary>
    [DefaultExecutionOrder(100)]
    public class CameraRig : MonoBehaviour
    {
        public Camera cam;
        public FirstPersonRig playerRig;
        public enum CamMode { Menu, Match, Intro, Override }
        public CamMode mode = CamMode.Menu;
        public bool menuDrift = true;
        public bool inspectLock = false;

        Vector3 curPos, curTarget;
        float curFov = 55f;
        Vector3 menuPos, menuTarget;
        float menuFov = 40f;

        // first-person follow state
        float followX, followY, followRoll;
        float lookYaw, lookPitch;

        // feedback
        float shakeAmt, shakeDur = 0.3f, shakeT = 1f;
        float punchAmt, zoomKick, aimKickX;
        float orbitT;
        float serveLean; // 0..1 during serve
        float introDamp = 2.1f;

        public const float MatchFov = 55f;
        static readonly Vector3 MatchEye = new Vector3(0f, 1.64f, -2.99f);
        static readonly Vector3 MatchLook = new Vector3(0f, 0.89f, 0.58f);

        public void Init(Camera c)
        {
            cam = c;
            curPos = MatchEye; curTarget = MatchLook; curFov = MatchFov;
            cam.fieldOfView = curFov;
            cam.nearClipPlane = 0.045f;
            cam.farClipPlane = 420f;
            cam.backgroundColor = new Color(0.55f, 0.68f, 0.72f);
            Apply();
        }

        public void SetMenu(ArenaInstance arena, bool instant = false)
        {
            mode = CamMode.Menu; inspectLock = false;
            menuPos = arena.menuCamPos; menuTarget = arena.menuCamTarget; menuFov = arena.menuFov;
            if (instant) { curPos = menuPos; curTarget = menuTarget; curFov = menuFov; Apply(); }
        }

        public void SetMatch(bool instant = false)
        {
            mode = CamMode.Match; inspectLock = false;
            if (instant)
            {
                if (playerRig != null) { followX = playerRig.targetX; followY = playerRig.targetY; }
                curPos = MatchEye + new Vector3(followX * 0.20f, 0f, 0f);
                curTarget = MatchLook + new Vector3(followX * 0.10f, 0f, 0f);
                curFov = MatchFov; followRoll = 0f;
                Apply();
            }
        }

        public void SetIntro(Vector3 pos, Vector3 target, float fov, float damp = 2.0f)
        {
            mode = CamMode.Intro; inspectLock = false;
            curPos = pos; curTarget = target; curFov = fov;
            introDamp = damp; followRoll = 0f;
            Apply();
        }

        public void SetOverride(Vector3 pos, Vector3 target, float fov)
        {
            mode = CamMode.Override; inspectLock = true;
            curPos = pos; curTarget = target; curFov = fov;
            Apply();
        }

        public void ClearOverride(bool toMenu = false)
        {
            inspectLock = false;
            if (toMenu) mode = CamMode.Menu; else SetMatch(true);
        }

        public void SetServeLean(float lean) { serveLean = Mathf.Clamp01(lean); }

        public void Shake(float amount, float duration = 0.28f)
        {
            if (SaveData.D.screenShake == 0) return;
            if (amount > shakeAmt || shakeT >= shakeDur) { shakeAmt = amount; shakeDur = duration; shakeT = 0f; }
        }

        public void Punch(float amount) { punchAmt = Mathf.Max(punchAmt, amount); }
        public void ZoomKick(float amount) { zoomKick = Mathf.Max(zoomKick, amount); }
        public void AimKick(float x) { aimKickX += x; }

        Vector3 FirstPersonDest(out Vector3 destTarget, out float destFov)
        {
            float px = playerRig != null ? playerRig.targetX : 0f;
            float py = playerRig != null ? playerRig.targetY : 1.08f;
            float t = Time.unscaledTime;
            // follow player footwork gently
            followX = Mathf.Lerp(followX, px, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 6f));
            followY = Mathf.Lerp(followY, py, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 5f));
            float breath = 0.006f * Mathf.Sin(t * 1.7f);
            float sway = 0.004f * Mathf.Sin(t * 1.15f + 0.6f);
            Vector3 pos = MatchEye + new Vector3(followX * 0.20f + sway, breath + (followY - 1.08f) * 0.055f, -serveLean * 0.045f);
            destTarget = MatchLook + new Vector3(followX * 0.11f + sway * 0.8f, (followY - 1.08f) * 0.075f + 0.012f * Mathf.Sin(t * 1.6f) + aimKickX, 0f);
            destFov = MatchFov - serveLean * 1.6f;
            return pos;
        }

        public void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            Vector3 destPos, destTarget;
            float destFov;
            float damp = 5f;

            if (mode == CamMode.Menu)
            {
                orbitT += dt;
                float ox = menuDrift ? Mathf.Sin(orbitT * 0.065f) * 0.42f : 0f;
                float oz = menuDrift ? Mathf.Sin(orbitT * 0.048f + 1.1f) * 0.16f : 0f;
                float oy = menuDrift ? Mathf.Sin(orbitT * 0.09f) * 0.045f : 0f;
                destPos = menuPos + new Vector3(ox, oy, oz);
                destTarget = menuTarget + new Vector3(Mathf.Sin(orbitT * 0.085f) * 0.05f, Mathf.Sin(orbitT * 0.12f + 0.5f) * 0.025f, 0f);
                destFov = menuFov;
                damp = 3.4f;
            }
            else if (mode == CamMode.Override)
            {
                destPos = curPos; destTarget = curTarget; destFov = curFov; damp = 30f;
            }
            else
            {
                destPos = FirstPersonDest(out destTarget, out destFov);
                damp = mode == CamMode.Intro ? introDamp : 5.8f;
            }

            float k = 1f - Mathf.Exp(-dt * damp);
            curPos = Vector3.Lerp(curPos, destPos, k);
            curTarget = Vector3.Lerp(curTarget, destTarget, k);
            curFov = Mathf.Lerp(curFov, destFov, k);

            Vector3 finalPos = curPos;
            Vector3 finalTarget = curTarget;
            float finalFov = curFov;

            if (mode == CamMode.Match || mode == CamMode.Intro)
            {
                float t = Time.unscaledTime;
                // tiny handheld sway
                finalPos += new Vector3(Mathf.Sin(t * 0.72f) * 0.007f, Mathf.Sin(t * 0.95f + 1f) * 0.005f, 0f);
                if (punchAmt > 0.001f)
                {
                    Vector3 dir = (finalTarget - finalPos).normalized;
                    finalPos += dir * (punchAmt * 0.075f);
                    finalTarget += new Vector3(Mathf.Sin(t * 42f) * 0.018f * punchAmt, punchAmt * 0.02f, 0f);
                    punchAmt = Mathf.MoveTowards(punchAmt, 0f, dt * 2.7f);
                }
                if (zoomKick > 0.001f)
                {
                    finalFov -= zoomKick * 3.4f;
                    zoomKick = Mathf.MoveTowards(zoomKick, 0f, dt * 1.7f);
                }
            }
            aimKickX = Mathf.MoveTowards(aimKickX, 0f, dt * 0.9f);

            if (shakeT < shakeDur && shakeAmt > 0.0001f)
            {
                shakeT += dt;
                float u = Mathf.Clamp01(1f - shakeT / shakeDur);
                float amp = shakeAmt * u * u;
                float tt = Time.unscaledTime * 39f;
                finalPos += new Vector3(Mathf.PerlinNoise(tt, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, tt) - 0.5f, 0f) * (amp * 0.18f);
                finalTarget += new Vector3(Mathf.PerlinNoise(tt, 4.3f) - 0.5f, Mathf.PerlinNoise(2.7f, tt) - 0.5f, 0f) * (amp * 0.16f);
                if (shakeT >= shakeDur) shakeAmt = 0f;
            }

            Quaternion rot = Quaternion.LookRotation((finalTarget - finalPos).normalized, Vector3.up);
            if (mode != CamMode.Menu && mode != CamMode.Override)
            {
                float rollTarget = Mathf.Clamp(-(playerRig != null ? playerRig.targetX : 0f) * 1.3f, -1.6f, 1.6f);
                followRoll = Mathf.Lerp(followRoll, rollTarget, 1f - Mathf.Exp(-dt * 4f));
                rot *= Quaternion.Euler(0f, 0f, followRoll);
            }
            cam.transform.SetPositionAndRotation(finalPos, rot);
            cam.fieldOfView = finalFov;
        }

        void Apply()
        {
            cam.transform.position = curPos;
            cam.transform.rotation = Quaternion.LookRotation((curTarget - curPos).normalized, Vector3.up);
            cam.fieldOfView = curFov;
        }
    }

    public class PostFXController : MonoBehaviour
    {
        Volume vol;
        Bloom bloom;
        ColorAdjustments ca;
        Vignette vg;
        WhiteBalance wb;
        FilmGrain grain;
        ChromaticAberration chroma;
        ShadowsMidtonesHighlights smh;
        float tBloom = 0.2f, tExp = 0.15f, tSat = 8f, tCon = 10f, tVig = 0.12f;
        float cBloom = 0.2f, cExp = 0.15f, cSat = 8f, cCon = 10f, cVig = 0.12f;
        float tWbTemp = 0f, tWbTint = 0f, cWbTemp = 0f, cWbTint = 0f;
        float tGrain = 0.03f, cGrain = 0.03f;
        Vector4 tShadowGain = new Vector4(1f, 1f, 1f, 0f), tMidGain = new Vector4(1f, 1f, 1f, 0f), tHighGain = new Vector4(1f, 1f, 1f, 0f);
        Vector4 cShadowGain = new Vector4(1f, 1f, 1f, 0f), cMidGain = new Vector4(1f, 1f, 1f, 0f), cHighGain = new Vector4(1f, 1f, 1f, 0f);
        float flash = 0f, pulse = 0f;

        public void Init()
        {
            var profile = Resources.Load<VolumeProfile>("TTHPostProfile");
            if (profile != null) profile = Instantiate(profile);
            else
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(1.12f); bloom.intensity.Override(0.22f); bloom.scatter.Override(0.55f); bloom.tint.Override(new Color(1f, 0.97f, 0.9f)); bloom.highQualityFiltering.Override(true);
                ca = profile.Add<ColorAdjustments>(true);
                ca.postExposure.Override(0.15f); ca.contrast.Override(10f); ca.saturation.Override(8f); ca.colorFilter.Override(Color.white);
                vg = profile.Add<Vignette>(true); vg.intensity.Override(0.12f); vg.smoothness.Override(0.45f); vg.rounded.Override(false);
                wb = profile.Add<WhiteBalance>(true); wb.temperature.Override(0f); wb.tint.Override(0f);
                grain = profile.Add<FilmGrain>(true); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.08f); grain.response.Override(0.8f);
                var tm = profile.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            }
            profile.TryGet(out bloom);
            profile.TryGet(out ca);
            profile.TryGet(out vg);
            profile.TryGet(out wb);
            profile.TryGet(out chroma);
            profile.TryGet(out grain);
            // Natural, crisp daylight look: bloom stays off (avoids blown highlights from HDR skies).
            if (bloom != null) { bloom.active = false; bloom.intensity.Override(0.04f); bloom.threshold.Override(1.6f); }
            if (ca != null) { ca.active = true; ca.colorFilter.Override(Color.white); }
            if (vg != null) { vg.active = true; vg.smoothness.Override(0.45f); vg.rounded.Override(false); }
            if (wb != null) { wb.active = true; wb.temperature.Override(0f); wb.tint.Override(0f); }
            if (grain != null) { grain.active = true; grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.07f); grain.response.Override(0.8f); }
            if (chroma != null) { chroma.active = false; chroma.intensity.Override(0f); }
            // split-toning style colour grade (shadows / midtones / highlights)
            profile.TryGet(out smh);
            if (smh == null) smh = profile.Add<ShadowsMidtonesHighlights>(true);
            if (smh != null)
            {
                smh.active = true;
                smh.shadowsStart.Override(0.0f); smh.shadowsEnd.Override(0.30f);
                smh.highlightsStart.Override(0.55f); smh.highlightsEnd.Override(1.0f);
                smh.shadows.Override(new Vector4(1f, 1f, 1f, 0f));
                smh.midtones.Override(new Vector4(1f, 1f, 1f, 0f));
                smh.highlights.Override(new Vector4(1f, 1f, 1f, 0f));
            }
            if (wb != null) { wb.temperature.Override(0f); wb.tint.Override(0f); }
            Tonemapping tm2 = null;
            profile.TryGet(out tm2);
            if (tm2 == null) { tm2 = profile.Add<Tonemapping>(true); profile.TryGet(out tm2); }
            tm2.mode.Override(TonemappingMode.ACES);

            var go = new GameObject("GlobalVolume");
            go.transform.SetParent(transform, false);
            vol = go.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 10f; vol.sharedProfile = profile;
            cBloom = tBloom; cExp = tExp; cSat = tSat; cCon = tCon; cVig = tVig;
        }

        public void ApplyArena(ArenaInstance a, bool menu)
        {
            tBloom = a.bloom * (menu ? 1.05f : 1.0f);
            tExp = a.exposure + (menu ? 0.02f : 0f);
            tSat = a.saturation;
            tCon = a.contrast;
            tVig = a.vignette + (menu ? 0.0f : 0.015f);
            tWbTemp = a.wbTemp;
            tWbTint = a.wbTint;
            tGrain = a.grain;
            tShadowGain = new Vector4(a.shadowGain.r, a.shadowGain.g, a.shadowGain.b, 0f);
            tMidGain = new Vector4(a.midGain.r, a.midGain.g, a.midGain.b, 0f);
            tHighGain = new Vector4(a.highGain.r, a.highGain.g, a.highGain.b, 0f);
        }

        public void Flash(float amount) { flash = Mathf.Max(flash, amount); }
        public void Pulse(float amount) { pulse = Mathf.Max(pulse, amount); }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float k = 1f - Mathf.Exp(-dt * 3.2f);
            cBloom = Mathf.Lerp(cBloom, tBloom, k);
            cExp = Mathf.Lerp(cExp, tExp, k);
            cSat = Mathf.Lerp(cSat, tSat, k);
            cCon = Mathf.Lerp(cCon, tCon, k);
            cVig = Mathf.Lerp(cVig, tVig, k);
            cWbTemp = Mathf.Lerp(cWbTemp, tWbTemp, k);
            cWbTint = Mathf.Lerp(cWbTint, tWbTint, k);
            cGrain = Mathf.Lerp(cGrain, tGrain, k);
            cShadowGain = Vector4.Lerp(cShadowGain, tShadowGain, k);
            cMidGain = Vector4.Lerp(cMidGain, tMidGain, k);
            cHighGain = Vector4.Lerp(cHighGain, tHighGain, k);
            flash = Mathf.MoveTowards(flash, 0f, dt * 3.2f);
            pulse = Mathf.MoveTowards(pulse, 0f, dt * 1.8f);
            if (bloom != null) bloom.intensity.value = 0f;
            if (ca != null)
            {
                ca.postExposure.value = cExp + flash * 0.16f;
                ca.saturation.value = cSat + pulse * 3.5f;
                ca.contrast.value = cCon;
            }
            if (vg != null) vg.intensity.value = cVig + pulse * 0.02f;
            if (chroma != null) chroma.intensity.value = 0f;
            if (wb != null) { wb.temperature.value = cWbTemp; wb.tint.value = cWbTint; }
            if (grain != null) grain.intensity.value = cGrain;
            if (smh != null)
            {
                smh.shadows.value = cShadowGain;
                smh.midtones.value = cMidGain;
                smh.highlights.value = cHighGain;
            }
        }
    }
}
