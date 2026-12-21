# Table Tennis Choppers — In-Depth Game Analysis

**Release analysed:** `release/1.0.0` (Play Store release, versionName `1.0.0`, versionCode `100`)
**Engine:** Unity 6000.6.3f1 (URP 17.6.0) · **Package:** `com.innovatelabs.tabletennischoppers` · **Publisher:** Innovate Labs
**Analysis date:** December 21, 2026

---

## 1. Executive summary

**Table Tennis Choppers** is a first-person, character-free 3D table tennis game with a fully offline, single-player design. The player sees only their own paddle, a floating rival paddle across the net, a procedurally-built natural arena (Meadow Club / Coastal Links / Alpine Pines) and a physically simulated ball.

What makes the game technically distinctive:

1. **A shared deterministic ball model** (`BallPhysics`) drives live play, AI prediction, the player's Hit Assist, the rally-shot solver and the two-bounce serve solver. Solved trajectories therefore always agree with what actually happens on the table.
2. **Two numerical trajectory solvers** (`SolveShot`, `SolveServe`): finite-difference Newton corrections over 480 Hz flight simulation, with net-clearance margins, arc search loops, safe fallbacks and a 60/90/144 Hz frame-rate validation pass for serves.
3. **Fully manual input**: nothing swings, tosses or serves on its own. A tap = Drive, swipe up = Topspin Loop, swipe down = Backspin Chop, SMASH button = Smash; serves need a TOSS and then a separate SERVE tap.
4. **Readable spin**: every stroke and serve publishes a spin call-out (shot name, RPM, expected bounce behaviour) and is colour-coded through trails, bursts, table rings and the HUD.
5. **A data-driven roster and economy**: 11 rivals, 6 paddles, 6 serves, 3 arenas, all declared as plain C# definitions in `GameData.cs` / `ServeTypes.cs`.
6. **A runtime-built world**: the Unity scene contains a single `GameApp` object; arenas, terrain, foliage, ocean, sky, UI, camera rigs, effects and audio all build themselves in code from generated assets.
7. **A built-in automated capture/verification harness** (`-tthshot=...` CLI modes) that drives the real build through menus, matches, serves, contacts, overlays and full simulated matches.

**Overall assessment:** a technically ambitious, feature-complete and genuinely original-feeling table tennis game with strong presentation, a robust simulation core and unusually thorough self-test tooling. Its main release risks are not gameplay bugs but **distribution-readiness items**: large APK/AAB size (~100 MB), an unnecessary `INTERNET` permission inherited from Unity's template, test/debug code shipping in release, and the absence of automated unit tests / CI and device-lab coverage.

---

## 2. Release snapshot

| Item | Value |
|---|---|
| Product name | Table Tennis Choppers |
| Company | Innovate Labs |
| Package ID | `com.innovatelabs.tabletennischoppers` |
| Version | `1.0.0` (versionCode `100`) |
| Min / target / compile SDK | 26 / 37 / 37 |
| Architectures | ARMv7 + ARM64, IL2CPP |
| Orientation | Landscape auto-rotation (left + right); portrait disabled |
| Render pipeline | URP 17.6, Forward renderer, LDR camera (`allowHDR=false`), SMAA High |
| Target frame rate | 60 fps (`Application.targetFrameRate = 60`) |
| Signed artifacts | `Builds/Android/TableTennisChoppers-1.0.0-release.apk` (committed), `TableTennisChoppers-1.0.0-release.aab` (Play upload, gitignored) |
| Signing key | Upload key `tabletennischoppers`, DN `CN=Innovate Labs, OU=Games, O=Innovate Labs, C=IN`, cert SHA-256 `e35028c4…73c82f`; keystore + `creds.txt` live in gitignored `Keystore/` only |
| App icon | Store icon from `StoreListing/icon/` applied to the project (`Assets/TableTennisHigh/Icons/`): Android adaptive icon = blurred blue backdrop + rounded art badge, 6 density slots |
| Privacy policy | https://someshsampat2.github.io/table-tennis-choppers-privacy/ |

---

## 3. Product & content overview

### 3.1 Design pillars

- **Natural, calm presentation** — real CC0 HDRI skies, hand-built gardens / clifftops / mountain clearings; no neon, no crowd, no athlete bodies, no background music.
- **Physical honesty** — spin has visible, model-backed consequences (topspin dips and kicks, backspin floats and checks, sidespin curves and breaks).
- **Readable skill** — every incoming ball is telegraphed by spin call-outs and trails; success comes from reading spin and choosing Drive / Loop / Chop / Smash and placement.
- **No dark patterns** — no ads, no IAP, no energy timers, no online requirement; everything is unlocked by playing.

### 3.2 Game modes & screens

| Screen / mode | Contents |
|---|---|
| **Main menu** | Live 3D arena diorama behind UI, logo, Quick Match / Career / Locker / Playbook / Settings / Quit, "next match" card, coin balance, rank pill (`ROOKIE · 0/11 WINS`) |
| **Road to High (Career)** | 11 rivals grouped by venue (Meadow 3, Coast 3, Alpine 5); star ratings, OVR, reward, "CLEARED / NEXT UP" states, progress `n/11` |
| **Quick Match** | 6×2 grid of all 11 rivals, VS preview, friendlies use best-of-3 (best-of-5 for 94+ OVR) |
| **Locker** | 6 paddles with rubber preview, description, stat sheet (POWER / SPIN / CONTROL), cost, Unlock / Equip |
| **Playbook** | Controls (move, strokes, smash, serves, High Gear) |
| **Settings** | Sound FX volume, Screen Shake, Hit Assist, Reset Progress (two-step confirm) |
| **Match HUD** | Score bug with game pips, server tag, game/match point, High Gear meter, serve tray (6 cards), SMASH / TOSS / SERVE action button, spin call-out chip, banners, pause panel |
| **Result overlay** | Victory/defeat, score, winners, smashes, aces, max rally, perfects, top speed, stars, coin reward, Continue / Rematch / Menu |

### 3.3 Arenas

| Arena | Venue | Signature content |
|---|---|---|
| **Meadow Club** | Garden Court · Surrey | Summer cumulus HDRI, picket fences, clipped hedges, rose arch, lupin/poppy/daisy borders, slate pavilion, birdbath, deck chairs, oaks/birches/golden maples, patchwork hills |
| **Coastal Links** | Seaside Links · Cornwall | Golden-hour `table_mountain` HDRI, clifftop headland, animated ocean (`TTH/Ocean`) with swells, Fresnel reflections, sun-glitter, surf bands, whitecaps, striped beach huts, lighthouse + cottage, sea stacks, sailboats, gulls |
| **Alpine Pines** | Mountain Clearing · Banff | Alpine HDRI, valley with turquoise lake, pine slopes, snow-capped procedural Rockies, log cabin with porch/smoke, larches, wildflowers, valley mist, eagles |

Each arena carries its own sun direction (`KeySunToward`), fill light, trilight ambient, exponential fog, sky exposure/rotation/tint, and post-processing grade (white balance, split-tone gains, grain, vignette, exposure/contrast/saturation).

### 3.4 Rival roster & AI parameters

| # | Rival | Country | Arena | OVR | Favourite serve | Paddle | Reward | Reaction | Move | Error | Smash | Topspin | Aggro | Speed× | Reach |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Riku Tanaka "The Spark" | Japan | Meadow Club | 62 | Pendulum | Classic Crimson | 180 | 0.26 s | 2.45 | 0.210 | 0.08 | 0.28 | 0.42 | 0.92 | 0.40 |
| 2 | Luca Vega "El Fuego" | Brazil | Meadow Club | 70 | Tomahawk | Solar Flare | 220 | 0.24 s | 2.65 | 0.180 | 0.13 | 0.55 | 0.52 | 1.00 | 0.41 |
| 3 | Jade Carter "Showtime" | USA | Meadow Club | 76 | Hook | Azure Tide | 260 | 0.22 s | 2.75 | 0.160 | 0.17 | 0.30 | 0.55 | 1.01 | 0.42 |
| 4 | Astrid Lind "Ice Wall" | Sweden | Coastal Links | 79 | Ghost Chop | Champion's Ice | 320 | 0.20 s | 2.85 | 0.130 | 0.12 | 0.30 | 0.42 | 1.00 | 0.43 |
| 5 | Amélie Laurent "La Tempête" | France | Coastal Links | 83 | Flick Punch | Classic Crimson | 360 | 0.18 s | 3.00 | 0.115 | 0.22 | 0.42 | 0.62 | 1.04 | 0.43 |
| 6 | Min-jun Park "Lightning" | South Korea | Coastal Links | 86 | Reverse Pendulum | Azure Tide | 420 | 0.16 s | 3.15 | 0.100 | 0.26 | 0.45 | 0.70 | 1.07 | 0.44 |
| 7 | Jonas Brandt "The Machine" | Germany | Alpine Pines | 88 | Tomahawk | Golden Apex | 500 | 0.15 s | 3.10 | 0.085 | 0.26 | 0.45 | 0.66 | 1.07 | 0.45 |
| 8 | Sofia Reyes "La Reina" | Spain | Alpine Pines | 91 | Hook | Ultra Violet | 560 | 0.14 s | 3.20 | 0.075 | 0.29 | 0.50 | 0.72 | 1.09 | 0.45 |
| 9 | Mei Lin "Dragon Wall" | China | Alpine Pines | 94 | Ghost Chop | Solar Flare | 680 | 0.125 s | 3.35 | 0.060 | 0.33 | 0.55 | 0.78 | 1.12 | 0.46 |
| 10 | Sergei Volkov "The Tsar" | Serbia | Alpine Pines | 98 | Flick Punch | Golden Apex | 1000 | 0.11 s | 3.50 | 0.050 | 0.38 | 0.48 | 0.86 | 1.15 | 0.47 |
| 11 | **Arjun Mehta "The Bengal Tiger"** | **India** | Alpine Pines | **99** | Flick Punch | Ultra Violet | 1200 | 0.10 s | 3.55 | 0.042 | 0.40 | 0.52 | 0.88 | 1.16 | 0.48 |

Balance observations:
- Difficulty scales monotonically across every AI axis: reaction time −62 % (0.26 → 0.10 s), error rate −80 % (0.21 → 0.042), smash chance ×5, tempo up to ×1.16, move speed +45 %, reach +20 %.
- All six serves are represented as favourite serves across the roster; the final two bosses both favour Flick Punch, matching their "attacking" identity.
- Paddle assignment reflects character: Astrid's "Ice Wall" uses Champion's Ice; Arjun uses Ultra Violet (matching his "Ultra Violet paddle" lore).

### 3.5 Paddles & economy

| Paddle | Cost | Power | Spin | Control | Notes |
|---|---|---|---|---|---|
| Classic Crimson | 0 | 0.72 | 0.72 | 0.86 | Starter paddle (always unlocked, `paddleMask` bit 0 forced) |
| Azure Tide | 450 | 0.80 | 0.76 | 0.80 | Fast counter-attack rubber |
| Solar Flare | 650 | 0.90 | 0.78 | 0.68 | Explosive power looper |
| Golden Apex | 950 | 0.86 | 0.86 | 0.84 | Precision placement |
| Ultra Violet | 1300 | 0.86 | 0.94 | 0.78 | Heavy dipping spin |
| Champion's Ice | 1900 | 0.95 | 0.92 | 0.90 | Top-tier all-round |

Economy:
- Start: **300 coins**. Career win: `reward + stars × 40`; career loss: 40 consolation coins. Quick Match win: `120 + OVR` (182–219); loss: 30.
- Stars: 3 if the player loses 0 games **or** has a point difference ≥ 14; otherwise 2 (a win always earns at least 2 stars).
- Total career rewards: 5,700 + up to 1,320 star bonus = **7,020 coins**; clearing the career comfortably covers all paddle unlocks (5,250 coins). Quick Match acts as a grinding fallback.
- Career progress only advances when the player beats the current `careerOrder`; replays of cleared rivals still pay coins and keep the best star rating.

---

## 4. Core gameplay systems

### 4.1 Match state machine

`MatchController.Phase`: `Idle → Intro (2.0 s) → ServeSetup → ServeToss → Rally → PointOver (1.45 s) → [GameBreak (1.6 s) → ServeSetup] → … → MatchOver`.

- **Presentation clock:** normal matches run at `0.86×` real time so strokes and spin read clearly; test CLI `-tthspeed` overrides it.
- **Match length:** best-of-3 (`neededGames = 2`) by default; best-of-5 (`neededGames = 3`) for the last two career rivals (Volkov, Mehta) and every 94+ OVR Quick Match opponent.
- **Games:** first to 11 points, win by 2. Deuce at 10–10, HUD shows "DEUCE", service alternates every point.
- **Service rotation:** server alternates every 2 points; the first server of each game alternates by game index (`gameIdx % 2`).
- **Serve legality:** the serve must bounce once on the server's half, then cross the net and bounce on the receiver's half. Net-touch + legal landing = **LET** replay; a serve clipping the net and going out, double-bouncing, or missing the first/second bounce is a fault.
- **Rally legality:** after a valid serve bounce, the receiver must return before the second bounce; a ball landing on the hitter's own half, missing the table, or a double bounce awards the point. `wasServeOnly` (rally ≤ 1 hit off the serve) upgrades a won serve point to "ACE!".
- **Pause:** `Time.timeScale = 0`; Android `OnApplicationPause` auto-pauses a live match. Pausing is disallowed during Intro and MatchOver.

### 4.2 Controls & input pipeline

| Action | Mobile | Desktop |
|---|---|---|
| Move / aim paddle | Drag anywhere on the court (x = direction, y = near/far) | Mouse drag, `A/D/W/S`, arrows |
| Drive | Quick tap (< 0.40 s, no movement, no swipe) | Click court, `SPACE` (or `Enter`) when SMASH isn't lit |
| Topspin Loop | Swipe up past `max(14 px, 1.8 % height)` slop + `3.2 % height` accumulated swipe | `Q` / `Left Shift` |
| Backspin Chop | Swipe down | `E` / `Left Ctrl` |
| Smash | Tap the glowing SMASH button | `SPACE` / click SMASH |
| Select serve | Tap a card in the serve tray | `1–6`, `Z/X`, or click |
| Toss / Serve | Tap TOSS, then SERVE (or court) | `SPACE`, or click court/button |
| Pause | Top-right button | `ESC` or button |

Pipeline details (`UpdateInput`, `QueuePlayerShot`, `TryStartPlayerSwing`):
- Pointer-over-UI is detected with `EventSystem.IsPointerOverGameObject` per finger, so HUD taps never leak into court gestures.
- Shot inputs are buffered (`hasBufferedShot`, 0.62 s expiry) and only launch when the **frame-quantised predicted contact point** (`BallPhysics.PredictBall` + `FrameLead`) is reachable: `|Δx| ≤ 0.56 m`, `z ∈ [targetZ − 0.60, targetZ + 0.52]`, `y ∈ [0.48, 1.80] m`, incoming `vz < −0.05`. This makes swings frame-rate independent at 30–144 fps.
- **Hit Assist** (default ON) only nudges `paddleX` toward the predicted intercept line at 1.55 m/s when the player has not touched the screen for 0.55 s; it never swings, tosses or serves. The automation audit confirms zero player inputs produce zero player swings.
- **Aim & placement** are derived from where the paddle meets the ball relative to the ball (`offset = clamp(paddleX − ballX) + aimBias·0.22`) and the contact side determines forehand/backhand/inside-out variants.
- **Smash availability:** incoming ball after a valid bounce, `ballY ∈ (tableTop + 0.18, 1.66) m`, `ballZ ∈ (targetZ − 0.45, targetZ + 1.35) m`, and a 1.15 s cooldown after each smash.
- **Serves:** TOSS launches the ball with `TossVelBase 2.45 × tossScale` under `TossGravity −8.8`; tapping SERVE schedules contact at `max(now + 0.125 s, apex + 0.025 s)` — timing the tap near the apex gives the cleanest contact. A dropped toss returns to ServeSetup with no penalty (tracked as `playerServeDrops`).

### 4.3 Ball physics model (`BallPhysics.cs`)

Geometry (metres): table half-width `0.7625`, half-length `1.37`, top `0.76`; net height `0.1525`, overhang `0.1525`; ball radius `0.024` (rendered at ×1.20 for readability, visual radius `0.0288` used for contacts); gravity `−9.81`; table restitution `0.86`.

Flight model (sub-stepped at 240 Hz live, up to 24 sub-steps per frame):

| Effect | Implementation |
|---|---|
| Magnus lift (topspin / backspin) | `a_y = g − top · 2.25 · sf` where `sf = clamp(speed / 8, 0.35, 1.7)` |
| Magnus curve (sidespin) | lateral acceleration `side · 1.75 · sf` perpendicular to horizontal velocity |
| Drag | `v *= 1 − 0.010 · h · |v|` |
| Spin decay | `top *= exp(−0.18 h)`, `side *= exp(−0.24 h)` |
| Table bounce | `e = clamp(0.86 · (1 − 0.05·top), 0.55, 0.94)`; horizontal kick `clamp(1 + 0.15·top − max(0, −top − 0.80)·0.35, 0.52, 1.30)`; sidespin adds `side · 0.55` m/s sideways; `top × 0.60`, `side × 0.55` retained |
| Net collision | plane crossing at `z = 0` inside `|x| ≤ netHalfW` and `y ≤ netTop + ballRadius`: `vz × −0.22`, `vx × 0.45`, `vy = 0.30·vy + 0.25`, spin × 0.25 |
| Floor | bounces at `0.55` restitution + friction `0.82`; settles below 0.65 m/s vertical speed |

Readable spin units: `SpinMagnitude = sqrt(top² + 0.65·side²)`, `SpinRpm = round50(sqrt(top² + 0.72·side²) × 2600)`; ball rotation axis `cross(up, heading)·top + up·(side·0.80)`, rendered at a stylised `4.2 + 5.6·clamp(mag/1.05)` rad/s.

Why it feels right — the three spin behaviours fall straight out of the formulas:
- **Backspin / chop (`top = −1.05`):** the Magnus term pushes the ball *up* (`a_y = g + 1.05·2.25·sf`) so it floats; table restitution rises to ≈ 0.905 (it sits up); the kick term becomes `1 − 0.158 − 0.088 = 0.755`, so the ball loses roughly a quarter of its forward speed at the bounce. Result: "floats, checks and crawls".
- **Topspin / loop (`top = +1.15`):** the Magnus term pushes the ball *down* so it dips; restitution drops to ≈ 0.81; the kick term is `1 + 0.173 = 1.17`, so it springs forward and speeds up.
- **Sidespin (`side`):** adds a lateral Magnus acceleration in flight and a `side · 0.55` m/s sideways kick off the table, so the ball curves in the air and breaks after the bounce (direction depends on the sign of `side`, which is what separates Pendulum from Reverse Pendulum and makes Hook swing wide).

### 4.4 Trajectory solvers

**Rally solver — `SolveShot(start, target, baseTime, top, side, clearance)`**
- Simulates at 480 Hz (`SimulateFlight`) recording landing point, table hit and minimum net clearance.
- Outer loop over 10 arc durations (`T = baseTime · (1 + 0.085·arc)`), inner loop up to 12 finite-difference Newton iterations on `(vx, vz)` using a 0.05 m/s perturbation Jacobian, line search with 5 halvings (step clamped to 1.5 m/s), requiring landing error < 0.008 m and net clearance ≥ requested margin (0.038–0.055 m by shot type).
- If no solution converges: a verifiable central safe fallback with softened spin, and if that fails `ExecutePlayerContact`/`ExecuteAIContact` fall back again to a softer central shot.

**Serve solver — `SolveServe(start, target, top, side)`**
- Target clamped safe: `|x| ≤ 0.62`, `|z| ∈ [0.42, 1.27]` on the receiver's half; **minimum net clearance 7 cm**.
- Multi-start: 9 `(t1, t2)` timing pairs × 18 vertical-offset seeds (`vy + i·0.1`, `i = −8…26`), each repaired by `MakeValidServe` (up to 22 iterations fixing net/first-bounce/second-bounce reasons), scoring by landing error + clearance penalty, then up to 16 damped Newton iterations with line search on the 3 best distinct seeds.
- Every candidate must pass `ValidateServeLive` — re-simulating at 60, 90 and 144 Hz and requiring a legal two-bounce serve, net untouched, landing within 5.5 cm (x) / 7 cm (z) of target and ≥ 4 cm clearance at every refresh rate.
- Final deterministic high-arc soft-spin fallback (3 passes) before reporting failure.

**Prediction — `PredictIntercept(...)`**: steps the ball at 120 Hz, waits for the first table bounce on the player's/AI's side, then returns the crossing point/time of a vertical plane (`targetZ = ∓1.56`). Used by AI (25–30 ms refresh), Hit Assist and the automation driver.

### 4.5 AI architecture

- **Per-rival profile** (listed in §3.4): reaction, move speed, error rate, smash chance, topspin tendency, aggression, tempo multiplier, reach, favourite serve.
- **Perception loop:** every 25 ms runs `PredictIntercept`; after `reaction × U(0.8, 1.2)` seconds moves the paddle toward `interceptX + Gaussian(0, errorRate·0.30)` at `moveSpeed·0.92` m/s with clamped reach.
- **Shot planning:** when the predicted contact is in the strike window (`z ∈ [1.20, 1.94]`, `y ∈ [0.48, 1.82]`, within `reach + 0.14` of the paddle), the rival pre-plans a swing with a frame-quantised lead (0.115 s) so its blade meets the ball; the ball is anchored to the rival rig's exact contact point at the contact frame.
- **Shot selection:** Smash if the ball sits high and `rand < smashChance`; Topspin 72 % of the time vs heavy backspin; otherwise weighted Topspin / Backspin (only when aggression < 0.80) / Drive. Chops are often redirected across the table.
- **Error model:** `aiFaultRoll` is pre-rolled at the player's contact. Fault chance = `errorRate·0.055`, plus smash risk `clamp(0.28 − (OVR−55)·0.0048, 0.03, 0.32)`, × 0.8 for topspin, + 0.025 during High Gear, plus rally-length pressure `clamp(rallyHits−1, 0, 8)·0.012·(errorRate/0.21)`. A fault sends the ball wide/long with a flat ballistic arc.
- **Serve read:** after a player serve, reaction delay uses the rival's reaction; placement error uses `errorRate · (0.40 + spinLoad·0.55)`, and a return-fault roll uses `clamp(0.030 + spinLoad·0.070 − (OVR−60)·0.0013, 0, 1)` — heavy spin and placement bias genuinely trouble weaker rivals.
- **Serve choice:** 46 % favourite serve, otherwise weighted by rating (weak rivals only roll Pendulum/Reverse/Tomahawk; stronger ones can roll all six). Rival serve timer 0.86 → 0.60 s by rating.
- **Rally pressure (both sides):** shot tempo rises `+1.6 %` per hit up to +8 hits for the AI and `+1.5 %` for the player; AI fault chance also climbs with rally length.
- **High-tempo scaling:** `aiTempo = lerp(0.94, 1.08, inverseLerp(60, 98, rating))`.

### 4.6 Serve system

| # | Serve | Spin recipe (`top`, `side`) | Time × | Landing depth (m) | Toss × | Trail | HUD call-out |
|---|---|---|---|---|---|---|---|
| 1 | Pendulum | −0.45, −0.80 | 1.04 | 0.80–0.96 | 1.00 | Ice blue | SIDE + BACKSPIN · skids & breaks away |
| 2 | Reverse Pendulum | −0.42, +0.80 | 1.04 | 0.80–0.96 | 1.00 | Mint | SIDE + BACKSPIN · breaks the other way |
| 3 | Tomahawk | +0.55, −0.55 | 0.92 | 1.02–1.20 | 1.00 | Amber | TOPSPIN + SIDE · dips & kicks forward |
| 4 | Hook | −0.12, +0.95 | 1.02 | 0.68–0.86 | 1.00 | Violet | HEAVY SIDESPIN · swings wide in the air |
| 5 | Ghost Chop | −1.05, 0.00 | 1.14 | 0.50–0.66 | 1.00 | Leaf green | HEAVY BACKSPIN · floats, checks & crawls |
| 6 | Flick Punch | +0.65, +0.20 | 0.86 | 1.08–1.24 | 0.84 | Coral | FAST TOPSPIN · snaps forward & deep |

- Player serve target: `tx = clamp(paddleX·0.62 + bias·0.35 + jitter, ±0.52)`, depth from the serve's `[depthMin, depthMax]` band ± small paddle-depth influence. Rival serves aim away from the player's paddle (`±0.32–0.50 m`) and mirror side spin 50 % of the time.
- Each serve has its own paddle rig routine (cradle → toss → wind-up → contact → follow-through) and brief camera serve lean; the serve tray fades during the toss so the contact is unobstructed.
- All 12 serve variants (6 player + 6 rival) are solved deterministically and verified in the serve gallery (`solved=True` 12/12, clearances 0.115–0.275 m in the final run).

### 4.7 Progression, save data & migration

- `SaveModel` (`TTC_Save_v2` in `PlayerPrefs`): `careerIndex`, `coins`, `stars[11]`, `paddleMask`, `equippedPaddle`, `sfxVol`, `screenShake`, `hitAssist`, `hintsSeen`, `totalWins`, `totalMatches`, `bestRally`, `serveSel` (+ legacy `ambVol` migrated).
- Load fallback chain: `TTC_Save_v2` → `TTH_Save_v2` → `TTH_Save_v1`; 10-star v2.1 arrays are extended to 11 slots so existing players keep all stars and see Arjun Mehta as the new final; indices are clamped.
- `ResetAll()` restores a fresh `SaveModel` (300 coins, all-zero stars, only Classic Crimson unlocked).

### 4.8 Momentum, High Gear, Smash & feel

- **Heat economy:** player gains `9 + 7 (perfect or smash) + 2 (spin shot)` heat per hit (halved on the first hit of a rally), +6 on winning a point; AI hits add +3.2; losing a point costs −9. At 100 % heat, **High Gear** triggers for 6.5 s: +8 % shot speed, +0.12 topspin on drives/loops, −0.06 backspin on chops, golden trails, slightly higher fault chance, post flash/pulse and a "HIGH GEAR!" banner.
- **Perfect contact:** `|ballX − paddleX| < 0.16 m` and `|ballY − 1.14| < 0.13 m` → "PERFECT!" / "PERFECT BACKHAND!" note, +3 % speed, +7 heat.
- **Smash feedback:** hit-stop slow-motion (`timeScale 0.32` for 0.11 s), zoom kick, flash light, shockwave, post pulse/flash, camera punch/shake, dedicated `smash` SFX.
- **Emotes:** rigs switch to Celebrate / Dejected poses on points and at match end; winner triggers confetti bursts (280 + 200 + 160 particles) and a post pulse.

---

## 5. Presentation & content pipeline

### 5.1 Runtime-built world

`Assets/Scenes/Main.unity` holds only a `GameApp` object. On `Awake()` it initialises materials, meshes, fonts, audio, camera, post FX, all three arenas (`ArenaBuilder.BuildAll`), the table, player/rival rigs, the ball, UI and `MatchController`. Switching arena toggles scene roots, updates RenderSettings, shader globals (`_TTHSunDir`, `_TTHSunColor`, `_TTHAmb*`), reflection probe, table, post FX and camera. This keeps the scene deterministic and rebuildable by `TTHBuilder.BuildAll`.

### 5.2 Shaders & rendering

| Shader | Role |
|---|---|
| `TTH/Terrain` | URP terrain with main-light shadow receiving, dual detail maps, painterly macro variation, trilight ambient, fog |
| `TTH/Foliage` | Sun + ambient lighting, alpha-clipped shadow caster with synced wind sway, back-lit translucency, height gradient, distance cooling |
| `TTH/Ocean` | Analytic multi-octave wave normals, Fresnel sky reflection, sun glitter, cove surf/swash, whitecaps, haze; drives both the Cornish sea and the alpine lake |
| `TTH/PanoramaSky` | Equirect HDRI sampling with rotation/exposure/highlight shoulder/saturation/tint + horizon haze matched to fog |
| `TTH/GlowParticle`, `TTH/Ground` | Particle billboards and ground shader |

Post-processing (`PostFXController` + `TTHPostProfile`): ACES tonemapping, Color Adjustments, White Balance, Split Toning (Shadows/Midtones/Highlights gains), Vignette, Film Grain — all interpolated per arena. Camera runs LDR because HDR + URP post-processing produced a white bloom blowout on Apple Metal; SMAA High is enabled on the camera.

### 5.3 Paddle rigs, camera, FX

- **`FirstPersonRig` / `OpponentPaddleRig`** share `PaddleAnimLib` — 6 serve routines and 9 rally stroke styles (Drive FH/BH/inside-out, Topspin FH/BH, Backspin FH/BH, Smash FH/BH), mirrored 180° for the rival. `EvalStrike` draws back, sweeps along a quadratic Bézier to contact, holds 18 ms, follows through and recovers. `PaddleGeo.ContactGap(scale)` places the rubber exactly on the ball at contact.
- Paddle models come from `PaddleModelFactory` (five-ply blade, handle, collar, ferrule, pimpled rubber topsheets), re-textured per paddle definition; menu diorama lays both paddles and ball on the table.
- **`CameraRig`** combines an inertial first-person head, swing punch, shake, zoom kicks, serve lean, menu drift, intro framing and a debug override for inspection captures.
- **`FxManager`** pools hit bursts, directional spin brushing sparks, shockwave rings, dust puffs, smash flash lights, trail width/colour changes and confetti; `TableInstance` handles ripple pulses.
- **`ArenaRuntime`** animates ocean time, flags, trees (shader wind), clouds, birds/eagles/butterflies, pollen/petals/spray/mist/chimney smoke, shoreline foam rings and the confetti system.

### 5.4 Audio

Strictly impact-only sound: `paddle_0–3`, `table_0–3`, `floor_bounce`, `net_hit`, `smash` in matches; `ui_click`, `ui_back`, `ui_confirm`, `ui_coin`, `ui_hover` only in menus. `AudioManager.Sfx` enforces a whitelist while `AppState.Playing` so music, ambience, stingers or UI clicks cannot play during a match; legacy music/ambience methods are no-ops. 10 pooled `AudioSource`s, ±4 % pitch randomisation, volume scaled by `sfxVol`. All audio is original in-house synthesised WAVs (`ArtSource`).

### 5.5 UI/UX

- UGUI (`com.unity.ugui` 2.6.0) with a 1920×1080 reference canvas, `ScaleWithScreenSize` 0.5 match; built entirely in code (`UIFactory`, `MainMenuUI`, `MatchHUD`).
- "Clubhouse card" theme: warm paper cards, forest ink, sunlit gold; 9-slice generated sprites (buttons, cards, chips, bars, orbs); Fredoka for display, Nunito for body, Material Icons Round for glyphs (all with OFL/Apache licences included).
- Accessibility touches: large score bug and clear contrast, spin call-outs as text + colour + icon, Hit Assist for positioning, Screen Shake toggle, dedicated Playbook screen.

### 5.6 Art & audio pipeline (`ArtSource/`)

All art is reproducible: Blender Python generators (`build_hero_assets.py`, `build_nature_assets.py`, `build_props.py`, `build_athlete_parts.py`), texture generators (`generate_textures_natural.py`, `env_textures_v2.py`, `generate_foliage_v2.py`, `generate_flags_natural.py`, `generate_ui_natural.py`), SFX generator (`generate_audio.py`), plus the `store_art/` sources for the release app icon and feature graphic. CC0 Poly Haven HDRIs/textures (115 MB sources) and OFL fonts are checked in under `ArtSource/downloads/`. Total generator code ≈ 7,400 lines of Python.

---

## 6. Architecture & code map

| Layer | Files | Lines | Responsibility |
|---|---|---|---|
| **Core** | `GameApp.cs` (932), `GameData.cs` (323), `AudioManager.cs` (78), `MaterialLibrary.cs` (501), `MeshFactory.cs` (426) | 2,260 | Bootstrapping, args & capture routines, arena switching, menu/match flow; static content tables & save system; audio whitelist; material cache; procedural meshes |
| **Gameplay** | `MatchController.cs` (1,595), `BallPhysics.cs` (842), `ServeTypes.cs` (89) | 2,526 | Match state machine, input gestures, AI, scoring, progression; ball flight/bounce/net model, solvers, prediction; serve catalogue |
| **Presentation** | `ArenaBuilder.cs` (1,350), `PaddleRigs.cs` (913), `CameraRig.cs` (331), `ArenaRuntime.cs` (261), `FxManager.cs` (257), `TerrainFactory.cs` (161) | 3,273 | Arena construction, paddle rigs & animation, camera + post FX, ambient animation/confetti/table ripple, VFX pools, procedural terrain |
| **UI** | `MatchHUD.cs` (781), `MainMenuUI.cs` (744), `UIFactory.cs` (395), `TTHIcons.cs` (63) | 1,983 | Match HUD & overlays, six menu screens, UI toolkit & theme, icon glyph constants |
| **Editor** | `TTHBuilder.cs` (~480) | ~480 | Import rules, player settings, icon setup, URP/post profile, scene creation, macOS & signed Android builds |
| **Total** | 19 C# files | **~10,500** | |

Key architectural strengths:
- **Single source of truth** for gameplay constants and content (`GameData`, `ServeCatalog`, `BallPhysics` constants) — no scattered magic numbers across scenes.
- **No scene/prefab drift**: the world is code-generated from Assets, so diffs are reviewable and rebuilds are deterministic.
- **Strict layering**: Core/Gameplay never reference UI classes (events `onPoint`, `onNotice`, `onScoreChanged`, `onMatchEnd` bubble state to HUD).

Coupled spots to watch:
- `GameApp.cs` is a large "god object" that mixes bootstrapping, navigation, arena management and all capture/test coroutines; splitting the capture harness into a separate `#if DEVELOPMENT_BUILD`-style editor/test assembly would shrink the shipping surface.
- `MatchController.cs` (1,595 lines) holds input, AI, rules, progression and FX triggers together; extracting `AI`, `ScoringRules` and `ShotSolver` adapters would make unit testing far easier.
- `BallPhysics` uses abstract spin units (not SI rad/s) with hand-tuned constants; documented and internally consistent, but worth locking down with regression tests if retuned.

---

## 7. QA, test harness & verification

The built player accepts `-tth...` CLI flags (all `-tthshot=...` modes auto-mute audio; `-tthmute` forces silence):

| Mode | What it proves | Final-run evidence (`Captures/final/logs/`) |
|---|---|---|
| `-tthshot=ui` | 16-shot 1080p suite: 6 menus, intro, 3 arenas, 2 dioramas | 16 `[TTHSHOT]` captures |
| `-tthshot=india` | Arjun Mehta in Quick Match (index 10, `flag_ind`), Career final, main-menu next card, VS intro, live best-of-5 | `[India] quick…/career…/match neededGames=3 arena=alpine` |
| `-tthshot=audit` | Zero-input audit: no auto toss, no auto serve after dropped toss, no auto rally swing | `noAutoToss=True noAutoServeDrop=True noAutoSwing=True netHits=0 drops=1 playerSwings=0 aiSwings=1` |
| `-tthshot=serves` | 6 player serves × 5 stages + 6 rival serves × 3 stages | 12/12 `solved=True`, clearances 0.115–0.275 m |
| `-tthshot=contacts` | Exact frozen contact frames for 12 serves + 8 rally strokes (player & rival) | `[ContactMode] done`, 20 frames captured |
| `-tthshot=film` | Live spin call-outs during real rallies | `remaining=1` — 9 of 10 captured; player smash missed in film mode (player smash contact is covered by `-tthshot=contacts`) |
| `-tthshot=overlays` | Drives real buttons: Career/Locker/Quick/Back, pause, career win (+stars/+coins 300→600/index 0→1), continue, defeat, rematch, quit | All `[Flow]` assertions logged as expected |
| `-tthshot=fx` | Point banner and High Gear activation captured | `gotPoint=True gotHighGear=True` |
| `-tthshot=sim -tthopp=arjun -tthspeed=2.4` | Complete autoplay best-of-5 vs 99 OVR final boss | Finished in 120.3 s, 0–3 games (8–11), `netHits=0 lets=0 swings=42/50`, no exceptions |
| `-tthshot=inspect` | Close-up inspection captures (serve view, table/net, apron, menu paddles) | 5 frames |
| `-tthshot=menus / arenas / play` | Targeted capture subsets | — |

Gaps / recommendations for QA:
- **No automated unit tests** (EditMode/PlayMode) for physics, scoring or save migration; the CLI audit is a strong integration test but slow to run and requires a built player.
- **Film mode misses the player smash** (tuning of the capture heuristic, not a gameplay failure); extend the wait window or capture on `statSmashes` increment.
- **No CI**: tests and builds are manual; a GitHub Actions macOS runner could at least compile the C# project and run EditMode tests on every push.
- **No on-device evidence** in the repo (logs come from the macOS build): run a smoke pass on a low-end ARMv7 device and a 120 Hz phone to check frame pacing, memory and touch latency; verify cold start and arena-switch hitch times.
- Add golden-file regression tests for `SolveServe` (targets, spin pairs) and `SolveShot` to lock the physics before any future tuning.

---

## 8. Privacy, security & compliance audit

### 8.1 Data-flow finding

| Question | Finding | Evidence |
|---|---|---|
| Any network code? | **None** | No `UnityWebRequest`, `HttpClient`, `Socket`, `Dns` or URL calls in `Assets/TableTennisHigh/Scripts` |
| Any analytics / ads / IAP / crash SDK? | **None active** | No SDK packages in `manifest.json` beyond Unity built-ins; `UnityConnectSettings.asset`: Analytics 0, Ads 0, Purchasing 0, PerformanceReporting 0, Insights 0, CrashReporting 0 |
| Any device identifiers or sensitive permissions? | **None** | No `SystemInfo.device*`, location, camera, microphone, contacts, clipboard or ad-ID calls |
| What is stored? | Only local gameplay save + settings in `PlayerPrefs` (`TTC_Save_v2` + legacy keys) | `GameData.cs` |
| When is data deleted? | Reset Progress, clear app storage, or uninstall | `SaveData.ResetAll()` |
| Does it work offline? | Yes — no online features exist | — |

### 8.2 Findings & hardening items

| # | Finding | Risk | Recommendation |
|---|---|---|---|
| P1 | Release APK/AAB declares `android.permission.INTERNET` (Unity default `unityLibrary` manifest) even though the game never uses the network | Low (Play allows it; privacy policy discloses it), but invites user questions and prevents an "no permissions" claim | Remove it via a manifest merge override (`tools:node="remove"`) or a custom launcher manifest, then re-verify the built APK with `aapt dump permissions` |
| P2 | Release player accepts `-tthauto`, `-tthreset=1`, `-tthshot=...` CLI flags | Low on Android (no easy way to inject launch args to a normal app), theoretical save-reset nuisance on desktop | Compile test/capture code only in development builds, or ignore `-tth*` args when not `Debug.isDebugBuild` |
| P3 | `Debug.Log` calls remain active in release (no isDebugBuild guards) | Negligible performance/privacy impact | Strip with `[Conditional("UNITY_EDITOR")]` logging wrapper or disable in release |
| P4 | `ProjectSettings.asset` still has legacy `submitAnalytics: 1` while the Unity Connect master switch is off (`m_Enabled: 0`) | None functional, but easy to misread in audits | Set it to 0 for clarity |
| P5 | `Keystore/creds.txt` and the upload keystore sit in plaintext in the local working copy (gitignored, not in git history) | Medium if the machine is shared/backed up | Confirm the `keystoreAlises` vault has the same material; keep `Keystore/` out of backups/screen shares |
| P6 | `SomeshSampat2/TableTennisChoppers` is currently **public** on GitHub (checked Dec 21, 2026) although the plan is for the game repo to be private | High for code/assets/IP until flipped | Switch repository visibility to private in GitHub Settings → General → Danger Zone; the privacy policy already lives in a separate public repo so the Play Console link is unaffected |
| P7 | Android build ships ARMv7 + ARM64 with ~100 MB APK/AAB | Store size / install conversion | Consider AAB-only delivery (already built), texture/HDR downscaling (3 skies = 53 MB source HDRIs), and stripping unused legacy fonts (Barlow/Rajdhani) |
| P8 | `targetSdkVersion 37`, `compileSdk 37` | Good (meets current Play target requirements) | Re-verify Play Console pre-launch report warnings after each Unity upgrade |

### 8.3 Play Console declarations (recommended answers)

- **Ads:** No ads. **In-app purchases:** No.
- **Data safety:** Does not collect or share any user data; no data types selected; no encryption question applies; data deletion: users can delete local data via Reset Progress/uninstall (no account needed).
- **App access:** All functionality available without special access (no login).
- **Content rating:** Everyone / PEGI 3 / ESRB E — no violence, blood, language, sexual content, drugs, gambling, user interaction, or purchases. (Complete the IARC questionnaire truthfully; expect "Everyone".)
- **Target audience:** All ages (5+ if the questionnaire requires a band). Not a news app, not a COVID-19 app, no financial features.
- **Government app / health:** No.
- **Privacy policy URL:** `https://someshsampat2.github.io/table-tennis-choppers-privacy/`
- **App category:** Games → Sports. **Tags:** Table Tennis, Sports, Arcade, Offline, 3D.

---

## 9. Play Store readiness assessment

### Strengths

- Distinct visual identity ("natural-court table tennis") with three genuinely different arenas and a cohesive blue/gold icon and feature graphic.
- Deep, fair, manual gameplay with real spin physics and a readable spin-call-out system — a clear differentiator from typical tap-to-swing mobile sports games.
- Strong content volume for v1.0.0: 11 rivals, 6 serves, 6 paddles, 3 arenas, career + quick match, progression.
- Clean privacy posture (offline, no ads, no analytics, no IAP) — simple Data Safety and a public policy already live.
- Signed release pipeline with secrets out of version control; versioning and package ID set correctly.
- Unusually thorough automated verification for an indie mobile game (audit, sim, serve solver proof, contact sheets, overlay flow tests).
- Complete store-listing package now in `StoreListing/` (icon, feature graphic in two variants, 8 phone screenshots, 50+ extra screenshots, store copy, release notes).

### Gaps & risks

| Area | Gap | Impact | Priority |
|---|---|---|---|
| Repository visibility | Game repo is currently public | IP/code exposure | **P0 — flip to private** |
| Permissions | `INTERNET` declared but unused | Store listing shows network permission; policy must explain it | **P1** |
| Testing on device | No Android device/emulator logs in repo | Launch crash/performance surprises | **P1** — run internal testing track on 3–5 devices |
| APK/AAB size | ~100 MB APK/AAB; 3 HDRIs alone are 53 MB | Larger download, Play size warnings, lower conversion | P2 — optimize HDRIs/textures; ship AAB (Play delivery handles splits) |
| Release code hygiene | Test/capture CLI + `Debug.Log` in release | Minor | P2 |
| Unit tests / CI | None | Regression risk during post-launch tuning | P2 |
| Accessibility | No remappable controls or colour-blind modes beyond text call-outs; small HUD text on compact phones | Wider audience reach | P3 |
| Live ops | No cloud saves, achievements, leaderboards, or controller support | Post-launch retention hooks | P3 (would require a privacy policy update if online) |
| Store assets | No 7"/10" tablet-specific framing or promotional video yet; screenshots are desktop-render 16:9 frames | Tablet listing completeness | P3 — reuse 16:9 set for tablets; optional 30 s trailer |

### Launch checklist

1. Flip `TableTennisChoppers` repository to private; confirm `table-tennis-choppers-privacy` stays public.
2. Upload `Builds/Android/TableTennisChoppers-1.0.0-release.aab` to Play Console (Internal testing → Closed/Open testing → Production).
3. Paste store copy from `StoreListing/store_text/`, upload `StoreListing/icon/play_store_icon_512.png`, `StoreListing/feature_graphic/feature_graphic_1024x500_titled.png` (or the plain variant), and the 8 screenshots in `StoreListing/screenshots/phone/` in numeric order; reuse them for tablet slots if desired.
4. Complete App content: privacy policy URL, Data Safety "no data collected/shared", ads "No", content rating questionnaire, target audience, app access.
5. Run Pre-launch report on the internal track; verify icons on a real device (adaptive icon masks: circle, squircle, rounded square), launch time, touch controls and audio.
6. Roll out to production with staged rollout (e.g., 20 % → 100 %).

---

## 10. Appendix — metrics & assets

| Metric | Value |
|---|---|
| C# lines (scripts + editor) | ~10,500 across 19 files |
| Python art/audio generator lines | ~7,400 |
| Runtime resources | 35 models, 57 textures (+76 sprites), 16 audio clips, 6 shaders |
| Resource footprint | Textures 129 MB (of which HDRIs 53 MB), Models 4.8 MB, Sprites 2.7 MB, Audio 0.5 MB |
| Builds | Release APK 104.7 MB (committed, rebuilt with new icon), AAB 104.6 MB (Play upload, gitignored), macOS app (Apple Silicon) |
| Automated capture set | `Captures/final/` — 28 hero PNGs + 48 serve frames + 20 contact frames + 9 film frames + 5 inspection frames + contact sheets + 10 logs (~240 MB) |
| Store listing package | `StoreListing/` — icon, feature graphic (plain + titled + master), 8 phone screenshots, 45 extra screenshots + 2 contact sheets, store copy, release notes (≈112 MB) |

### Useful commands

```bash
# Re-apply icons / rebuild signed release APK + AAB (keystore restored in gitignored Keystore/)
Unity -batchmode -nographics -projectPath . -buildTarget Android \
  -executeMethod TableTennisHigh.EditorTools.TTHBuilder.BuildAndroidRelease -quit
Unity -batchmode -nographics -projectPath . -buildTarget Android \
  -executeMethod TableTennisHigh.EditorTools.TTHBuilder.BuildAndroidReleaseBundle -quit

# Verify package, permissions, SDK levels
~/Library/Android/sdk/build-tools/36.0.0/aapt dump badging Builds/Android/TableTennisChoppers-1.0.0-release.apk | head -12
~/Library/Android/sdk/build-tools/36.0.0/apksigner verify --print-certs Builds/Android/TableTennisChoppers-1.0.0-release.apk

# Rebuild icons + feature graphics from source art
cd ArtSource && python3 -c "import generate_ui_natural as g; g.make_app_icon()"
python3 store_art/make_feature_graphic.py   # run from a folder containing attached_0.jpeg or adapt paths
```
