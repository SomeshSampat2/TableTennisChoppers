# Touch Mechanics Pass (v3.0) — Gameplay Notes

Branch: `feature/touch-shot-mechanics` (branched from `main` after pull).
This pass reworks the feel of the game: **slower, readable ball speeds**, **gesture-driven shots** (tap = drop shot,
swipe up = topspin, swipe down = chop, swipe by direction = drive), and a set of fixes that came out of an in-depth
mechanics audit.

---

## 1. What was wrong with the v2.3 mechanics

| # | Problem | Effect on the player |
|---|---|---|
| 1 | **Ball was too fast.** Player drive `T=0.42 s` (~6.5 m/s launch), topspin `0.52 s` (~6.2 m/s), smash `0.31 s` (~9.0 m/s); top rivals returned in `0.36–0.40 s` (~7 m/s) and smashed at `0.29 s` (~9.8 m/s). | Reaction + paddle drag + gesture had to happen inside ~0.7 s per exchange; rallies felt frantic and spin was hard to read. |
| 2 | **Tap was Drive**, not a soft touch; there was no drop shot at all. | No change-of-pace weapon; every touch was a fast drive. |
| 3 | **Drag and swipe fought each other.** Dragging moved the paddle in X *and* Z, and the same vertical drag accumulated a swipe that fired topspin/chop after 3.2 % of screen height. | Simply repositioning the paddle could fire an unintended topspin/chop, and the "hidden" near/far paddle depth changed contact timing and serve depth without any visual cue. |
| 4 | **No directional control from the gesture.** Placement came from `paddleX − ballX` plus an invisible `aimBias` that drifted as you dragged. | "Swipe up-left to put it in the left corner" was impossible — the swipe only picked the spin. |
| 5 | **Deep fast balls were literally unhittable.** The player's reach window was `z ∈ [ready − 0.60 m, ready + 0.52 m]`, but the swing lead is 0.135 s; a heavy topspin landing near the end line crosses the whole window during the lead, so `TryStartPlayerSwing` never passed. | Auto-play logs showed 6–12 "ball flew past you" points per match against high-rated rivals where the bot's paddle was already in the right place. Humans hit the same wall. |
| 6 | **Input plumbing nits.** Only `Input.GetTouch(0)` was read; `PointerOverUI` returned true if *any* touch was over UI; the shot buffer lasted 0.62 s and could not be replaced. | A second finger resting on the HUD could block a gesture; an early flick expired before the slower ball arrived. |
| 7 | **AI smash spam once balls got slower.** With more airtime, slow looping balls sat high in the AI strike zone (gate was `y > table + 0.20 m`), so the 99 OVR boss smashed 37 % of all shots in a test match. | Slowing the ball alone would have turned the AI into a smash machine. |

---

## 2. New gesture map (touch + mouse)

| Gesture | Shot | Placement |
|---|---|---|
| **Tap** (no movement, < 0.42 s) | **Drop shot** (soft backspin touch, lands 0.32–0.50 m past the net) | Where you tap horizontally: left half = left, right half = right |
| **Swipe ↑** (within ±55° of up) | **Topspin loop** | Lateral tilt steers the target corner (`dirX = x / (0.92·|y|)`), flick length sets depth (0.84 → 1.17 m) |
| **Swipe ↓** | **Backspin chop** | Same steering rule, depth 0.50 → 0.84 m |
| **Swipe ← / →** (within ±35° of horizontal) | **Flat drive** to that side | Wide flicks aim closer to the corner (0.62–1.0 × 0.57 m), flick length sets depth (0.74 → 1.12 m) |
| **Drag** | Slides the paddle 1:1 with your finger (X only) | Depth no longer drifts: contact plane is always `PlayerReadyZ` |
| **SMASH button** | Smash when it glows gold, steady centre drive when not | Smash aims at the open corner away from the rival paddle |

Gesture vector `g = (pos − swipeAnchor) / Screen.height`:

* minimum flick length **0.085** (~9 % of the short screen side), full-power length **0.26**
* `ny ≥ 0.58` → Topspin, `ny ≤ −0.58` → Backspin, otherwise Drive (`nx` sign picks the side)
* power = `clamp01((|g| − 0.085) / (0.26 − 0.085))`

**Buffer & forgiveness**

* Gestures are only recognised while a ball is incoming (`lastHitter == 1`); dragging at any other time only slides the paddle.
* After a recognised flick the anchor resets, so a follow-up flick is measured fresh and **replaces** the buffered shot while no swing has started.
* The buffer now lasts **1.05 s** (was 0.62 s), so flicking early is safe.
* Tapping the court when you are the server still tosses / serves; that tap never becomes a drop shot.

**Desktop parity**

| Action | Keys / mouse |
|---|---|
| Slide paddle | `A/D` or `←/→` (1.55 m/s); mouse drag |
| Topspin | `W`, `↑`, `Q`, `Left Shift` (hold `A/D` to steer) or mouse flick up |
| Chop | `S`, `↓`, `E`, `Left Ctrl` (hold `A/D` to steer) or mouse flick down |
| Drive | `F` (hold `A/D` to steer) or mouse flick sideways |
| Drop shot | `C` or left-click the court |
| Smash / centre drive | `SPACE` / `ENTER` / click SMASH |
| Serves | `1–6`, `Z/X`, `SPACE` |

**Immediate feedback**: every queued human shot increments `shotIntentSeq`, and the HUD shows a small
"TOPSPIN LOOP · AIM LEFT · DEEP" / "DROP SHOT · AIM RIGHT" chip above the hint bar for ~1 s, so you can see exactly
what the game registered from your finger before contact.

---

## 3. Slower ball speeds

All flight times below are base solver times for a centre-to-centre rally shot from the ready plane — larger = slower.
They live as constants at the top of `MatchController` (`Player*T`, `Ai*T`) and `BallPhysics.ServePace`.

| Shot | Old base T | New base T | Launch speed old → new | Landing time old → new | Post-bounce horizontal old → new |
|---|---|---|---|---|---|
| Player drive | 0.42 s | **0.56 s** | 6.46 → 5.19 m/s | 0.40 → 0.54 s | 6.46 → 4.80 m/s |
| Player topspin | 0.52 s | **0.66 s** | 6.22 → 5.26 m/s | 0.45 → 0.59 s | 6.68 → 5.02 m/s |
| Player chop | 0.64 s | **0.74 s** | 4.14 → 4.25 m/s (higher, floatier arc) | 0.70 → 0.81 s | 2.56 → 2.27 m/s |
| Player drop | — | **0.66 s** | — → 3.92 m/s | — → 0.71 s (lands 0.41 m from net) | — → 2.37 m/s |
| Player smash | 0.31 s | **0.46 s** | 9.04 → 6.27 m/s | 0.30 → 0.45 s | 9.01 → 6.06 m/s |
| AI drive / topspin / chop / drop / smash | 0.44 / 0.54 / 0.66 / — / 0.32 s ÷ tempo | **0.60 / 0.68 / 0.78 / 0.68 / 0.48 s ÷ tempo** | — | — | — |
| Serves (all 6) | ~0.87–1.01 s | **0.92–1.44 s** (`ServePace 1.24` × `ServeDef.timeScale`) | 2.64–3.09 m/s | — | — |

Other pace tweaks:

* Rally heat speed-up reduced from +1.5 % per hit (up to 8 hits, +12 %) to **+0.6 % per hit (up to 6 hits, +3.6 %)**;
  High Gear speed bonus 1.08 → **1.05**.
* AI rally tempo growth reduced from +1.6 % per hit (up to 8) to **+0.8 % per hit (up to 6)**.
* `ServeDef.timeScale` (previously unused data) now actually scales the serve solver's flight-time seeds, so
  Flick Punch stays the quick serve (~0.92 s) and Ghost Chop the slow floater (~1.44 s).

---

## 4. Drop shot

* **Tap** → `SwingKind.Drop`: target depth 0.32–0.50 m past the net, lateral 0.48 × tap-direction, `top = −0.95`
  (heavy backspin), `T = 0.66 s / speedMul`, clearance 0.05 m. Lands near the net, checks, and sits up only gently.
* Own paddle animation (`drop_fh` / `drop_bh` in `PaddleRigs.cs`): a cushioned push — bat starts just behind with an open
  face, eases through the bottom of the ball, short follow-through.
* Own trail colour (pale mint, thinner), soft mint hit burst, muffled bat sound, spin call-out `YOUR/RIVAL DROP SHOT ·
  SOFT TOUCH · RPM · FLOATS & DIES SHORT`, winner subtitle "The drop shot dies on the table".
* **AI response**: when the incoming shot is a drop, the rival never smashes or loops it — it plays a controlled push
  with 35 % longer flight time, shallower depth and lower topspin (a "dig"), and slower rivals carry an extra 1.5–6 %
  fault chance (`clamp(0.11 − moveSpeed·0.028)`) plus wider placement error. A drop that the rival cannot reach in time
  simply wins the point.
* **AI drop shots**: rivals rated 60–98 mix in drop shots on 1.5–8.5 % of eligible rally balls (only when the ball sits
  reasonably high and the previous shot was not a backspin chop), so the player has to handle short balls too.
* **Short-ball prediction**: `BallPhysics.PredictIntercept` now records the post-bounce apex and returns it (flagged
  `shortBall = true`) whenever the ball would die before crossing the normal strike plane; `TryStartPlayerSwing` also
  has an early-lunge path (`WillDieShort`) for dinks that never reach the normal window.

---

## 5. AI & reach fixes

* **AI footwork scaled to the slower ball**: `moveSpeed × 0.68` instead of `× 0.92`, preserving the old "wide shots can
  stretch the rival" balance now that every ball is in the air ~35–50 % longer.
* **AI smash gate** raised from `y > table + 0.20 m` to **`y > table + 0.32 m`** and the smash roll multiplied by
  **0.85** — in a test match vs Arjun (99 OVR) the AI smash share dropped from 37 % of swings (46 of 124) to ~16 %
  (21 of 133) while keeping the final boss dangerous.
* **Rally-pressure fault growth** halved (`0.012 → 0.006` per hit), because slower balls make rallies about twice as
  long and the old per-hit term made weak rivals self-destruct in long rallies.
* **Player reach window** extended behind the ready plane from `ready − 0.60 m` to **`ready − 1.05 m`** (front edge
  unchanged at `ready + 0.52 m`, height 0.44–1.85 m) so deep attacking balls can be returned; smash availability now
  covers `z ∈ [ready − 0.90, ready + 1.35]`.
* **Hit Assist** still only slides the paddle when your finger is off the court for > 0.45 s (1.95 m/s, was 1.55 m/s
  with 0.55 s), and never swings.

---

## 6. Input pipeline fixes

* **One tracked pointer** (`ptrId`: a touch `fingerId` or `PtrMouse`); extra fingers on the screen are ignored, and a
  finger that began on a HUD element is rejected both when it lands and again while it moves (catches the classic
  one-frame `IsPointerOverGameObject` race).
* Paddle Z is locked to `PlayerReadyZ`; the old `drag y`, `W/S` depth movement, `aimBias`, accumulated `swipeAccum`
  and direction cooldowns are removed.
* `QueuePlayerShot(kind, dirX, power)` refuses to buffer while the ball is not incoming (`lastHitter != 1`).
* All automation hooks (`debugForcePlayerShot`, `debugForceRivalShot`, `UpdateAutoPlayer`) still push the same buffered
  intent fields (`bufferedKind`, `bufferedDirX`, `bufferedPower`) a human uses.

---

## 7. Files changed

| File | Change |
|---|---|
| `Scripts/Gameplay/MatchController.cs` | New input pipeline + `ClassifyGesture`, gesture intent fields, new shot solver parameters, drop shot, crash-free short-ball reach, AI tuning, callouts/FX, auto-player update |
| `Scripts/Gameplay/BallPhysics.cs` | `ServePace`, per-serve `timeScale` in `SolveServe`, `Prediction.shortBall` apex fallback, `WillDieShort` |
| `Scripts/Presentation/PaddleRigs.cs` | `SwingKind.Drop`, `drop_fh` / `drop_bh` stroke poses |
| `Scripts/UI/MatchHUD.cs` | New gesture hint texts, gesture intent chip, narrower hint bar (no longer overlaps the HIGH GEAR panel) |
| `Scripts/UI/MainMenuUI.cs` | Playbook rewritten for gestures + drop shot, Settings controls card & Hit Assist copy updated |
| `Scripts/Core/GameApp.cs` | New `-tthshot=selftest` regression mode |
| `README.md` | v3.0 summary, controls table, input pipeline & AI notes, selftest row |

---

## 8. Verification (`-tthshot=...` on the macOS build)

```bash
APP="Builds/Mac/TableTennisChoppers.app/Contents/MacOS/Table Tennis Choppers"
"$APP" -tthshot=selftest -tthout=/tmp/tth_selftest
"$APP" -tthshot=sim -tthopp=riku -tthspeed=2.4 -tthout=/tmp/tth_sim
"$APP" -tthshot=sim -tthopp=arjun -tthspeed=2.6 -tthout=/tmp/tth_sim_arjun
"$APP" -tthshot=audit -tthout=/tmp/tth_audit
"$APP" -tthshot=ui -tthout=/tmp/tth_ui
```

Results from this branch (final run):

* **`selftest`**: `DONE pass=31 fail=0` — 12 gesture-classification cases, 5 ball-speed checks, drop-shot reachability
  prediction, and all 6 serves solved from both ends (0.92–1.44 s flight, 21–31 cm net clearance; Flick Punch 0.92 s,
  Pendulum 1.21 s, Reverse Pendulum 1.25–1.30 s, Tomahawk 1.23 s, Hook 1.08–1.13 s, Ghost Chop 1.44 s).
* **`audit`**: `noAutoToss=True noAutoServeDrop=True noAutoSwing=True netHits=0 drops=1 playerSwings=0 aiSwings=1` —
  the manual-only guarantee still holds with the new gesture pipeline.
* **`ui`**: 16/16 captures written; Playbook, Settings and HUD hint layouts checked visually (last playbook card title
  shortened to "AIM & HIGH GEAR" to stop it touching the "06" numeral, Hit Assist description trimmed to clear the
  toggle, hint bar narrowed to 940 px so it clears the HIGH GEAR panel).
* **`overlays`**: all `[Flow]` assertions pass (career win 0→1, coins 1543→1843 after the earlier test sessions,
  defeat keeps progress, rematch starts a new match, quit returns to menu).
* **`contacts`**: 22/22 frames captured (`ContactMode done`) — 12 serves + player/rival Topspin, Backspin, Drive,
  Smash and the new Drop Shot (paddle meets the ball, "YOUR DROP SHOT · SOFT TOUCH · 2,450 RPM · FLOATS & DIES SHORT"
  call-out confirmed in `contact_player_Drop.png`).
* **`sim`** (autoplay driver at 2.4–2.8×; the bot always reaches, so results show stability and shot mix rather than
  human difficulty):
  * vs Riku (62 OVR): won 2–0 (22–0), 114/113 swings, 19 player drops, 4 rival smashes, no `[Miss]`/`[Buffer]` logs.
  * vs Astrid (79 OVR): won 2–0 (22–0), 100/95 swings, all rival Ghost Chop serves solved (`ok=True`), 4 rival drops.
  * vs Arjun (99 OVR): won 3–0 (33–0), 87/73 swings, 10 player drops and 2 rival drops, 10 rival smashes,
    rival drops answered with soft digs (`Rival Drive top=0.50 T=0.72–0.73 target z≈−0.8`), all four rival serve
    types seen solved. Earlier pre-fix runs had 0–3 with 12 "ball flew past you" points from the reach-window bug.
  * No exceptions, no `[SolveServe] FAILED` / safe-fallback warnings in any final log.

### Android test build

`TableTennisHigh.EditorTools.TTHBuilder.BuildAndroidTestApk` builds `Builds/Android/TableTennisChoppers-v3-test-unsigned.apk`
with `buildAppBundle = false` and the version temporarily lifted to `3.0.0-mechanics-test` / versionCode `101` (restored
afterwards, so `ProjectSettings.asset` is unchanged). The checked build was zipaligned and signed with the upload key
(`CN=Innovate Labs, OU=Games, O=Innovate Labs, C=IN`, SHA-256 `e35028c4…73c82f`) using `apksigner`:

* `Builds/Android/TableTennisChoppers-v3-touch-mechanics.apk` — 103 MB, package `com.highlinestudios.tabletennischoppers`,
  versionCode 101 / versionName 3.0.0-mechanics-test, minSdk 26, targetSdk 37, arm64-v8a + armeabi-v7a.
* Because it uses the same upload key and a higher version code than the 1.0.0 Play release (code 100), it installs
  straight over it and keeps existing save data. No Android device or emulator was attached to this machine, so the
  APK itself has not been launched on-device yet.
* An AAB of the same code is at `Builds/Android/TableTennisChoppers-v3-touch-mechanics.aab`; the previous local
  `TableTennisChoppers.apk` was backed up as `Builds/Android/TableTennisChoppers-1.0.0-backup.apk`.
