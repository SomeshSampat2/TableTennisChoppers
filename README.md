# Table Tennis Choppers — Natural Edition (v2.3.0)

**Table Tennis Choppers** is a polished, character-free, first-person 3D table tennis game for mobile and desktop, built in **Unity 6 (6000.6.3f1, URP 17.6)** with a reproducible Blender + Python art pipeline.

You see only your own paddle in front of you and your rival's paddle waiting across the net — no athlete bodies, no crowd, no neon and no background music. Play on three hand-built natural courts — **Meadow Club (Surrey)**, **Coastal Links (Cornwall)** and **Alpine Pines (Banff)** — each with a real CC0 HDRI sky, living turf, wildflowers, wind-swept trees, sculpted terrain and its own lighting, atmosphere and colour grade. During play only bat, table, ball and net impacts can be heard.

Master six distinct serves, climb the **Road to High** career ladder across **eleven** rivals — including Indian final boss **Arjun Mehta "The Bengal Tiger"** — charge **HIGH GEAR**, and collect pro paddles in the Locker.

**v3.0 is the "touch mechanics" pass — slower, readable ball &amp; finger-driven shots:**
- **Lower, readable ball speeds everywhere** — rally shots, smashes, AI returns, rally-heat acceleration and all six serves were re-timed (roughly 30–40 % slower in flight) so you can read the spin, move your paddle and pick your shot.
- **Shots follow your finger (gesture controls):** **swipe UP = topspin loop**, **swipe DOWN = backspin chop**, **swipe LEFT / RIGHT = flat drive to that side**, **TAP = drop shot** (tap left/right to aim it). Diagonals steer the ball left/right and flick length sets depth — every shot is aimed by gesture rather than by hidden paddle offsets.
- **Drop shot** — a new soft backspin touch that floats over the net and dies near the front of the table; it has its own paddle animation, trail, callout and AI response (the rival must stretch forward and dig it back softly, and weaker rivals often miss it). The AI can also surprise you with its own drop shots.
- **Cleaner touch input** — the paddle now only slides left/right (no hidden near/far depth drag), one tracked finger at a time so HUD fingers never break a gesture, early flicks buffer for over a second and can be overwritten before contact.
- **AI that can play short balls** — ball prediction now finds the post-bounce apex of drop shots so both the rival and Hit Assist can reach dying short balls.
- **Keyboard &amp; mouse parity** — `W/↑` topspin, `S/↓` chop, `F` drive, `C` drop, hold `A/D` to steer; mouse flick = gesture, click = drop shot, `SPACE` = smash (or drive), `A/D` move.

**v2.3 is the "Table Tennis Choppers" identity & polish pass:**
- **Renamed to Table Tennis Choppers everywhere** — main-menu logo and top bar, brand emblem, app icon, window/app name (`Table Tennis Choppers`), bundle id (`com.highlinestudios.tabletennischoppers`), save key (`TTC_Save_v2`), table watermarks, apron plates, net tape, match ball prints, court signboards, HUD team name, VS intro, rival file and career-complete copy, README and capture sets.
- **Empty, real-world rackets** — every rubber face is now a plain pro topsheet (pimple grain, moulded sheen, zero print): no wordmarks or labels on any paddle, in first-person, on the rival's paddle, on the menu diorama, in the Locker and on Quick Match cards.
- **Locker card alignment fixed** — the action button no longer collides with the stats: each card now shows a tidy three-row stat sheet (POWER / SPIN / CONTROL) with the CTA button anchored clear at the bottom-right.
- **Main-menu whitish fog removed** — the cream side-wash overlay is gone; the living 3D court now fills the screen while the logo, brand and tagline stay crisp with forest outlines and shadows.
- **Table apron plates fixed** — the CHOPPERS / TOURNAMENT SERIES plaques now read upright from the player's and menu-camera's side instead of appearing mirrored.

**v2.2 is the "golden-hour environments & Indian final boss" pass:** every arena was rebuilt from the ground up with real lit-and-shadowed terrain and foliage, new HDRI skies, a layered ocean/lake shader, sculpted landforms, richer Blender props, living wildlife and cinematic colour grading — and India joins the roster as a playable Quick Match rival and the new career final at Alpine Pines.

**v2.1.2 sound pass:** all background ambience was removed completely — no wind, waves, birds, brook, music or crowd. While a match is running, the only sounds that can play are bat, table, ball and net impacts. Point-win/lose stingers, HIGH GEAR power-up sounds, swing whooshes and all in-match UI clicks/hovers are suppressed; menus keep quiet UI taps only. The Ambience slider was removed from Settings.

**v2.1.1 polish:** the ring/circle around the ball — the spin-orbit halo, orbiting dots and billboard contact rings — was removed. Spin remains readable through ball rotation, trails, directional hit sparks and the HUD spin call-out.

![Table Tennis Choppers montage](docs/hero_montage.png)

---

## Play it now

| Platform | Build |
|---|---|
| **Android** (min SDK 26, ARMv7 + ARM64, IL2CPP) | [`Builds/Android/TableTennisChoppers.apk`](Builds/Android/TableTennisChoppers.apk) |
| **macOS** (Apple Silicon) | [`Builds/Mac/TableTennisChoppers.app`](Builds/Mac/TableTennisChoppers.app) |
| **Unity project** | Open this folder with Unity **6000.6.3f1** and load `Assets/Scenes/Main.unity` |

Landscape-only on mobile. On macOS, double-click the app or launch it from a terminal:

```bash
"Builds/Mac/TableTennisChoppers.app/Contents/MacOS/Table Tennis Choppers" -screen-width 1920 -screen-height 1080 -screen-fullscreen 0
```

---

## What's new in v2.2 — sunlit natural arenas & the Indian final boss

### Environment, lighting, textures, colours, objects & meshes
- **Three new CC0 Poly Haven HDRI skies** with a rewritten panorama-sky shader (soft highlight shoulder, saturation control, per-arena sky tint and a horizon haze that dissolves into the scene fog):
  - **Meadow Club** — `kloofendal_48d_partly_cloudy_puresky`: deep blue summer sky with billowing white cumulus and a high warm sun.
  - **Coastal Links** — `table_mountain_2_puresky`: dramatic golden-hour sky with a low sun over the sea, warm horizon glow and layered clouds.
  - **Alpine Pines** — `kloppenheim_05_puresky`: crisp mid-day alpine blue with scattered clouds, lit by a high side key light.
- **New sculpted procedural terrain** (`TerrainFactory` heightfields + custom URP `TTH/Terrain` shader with true main-light shadow receiving, triple-vertex-colour tints, dual detail textures, macro variation and trilight ambient):
  - **Meadow Club**: rolling Surrey parkland with patchwork fields and hedgerow borders rising beyond the garden, a newly rebuilt three-tier slate pavilion, a rose arch set into the hedge with climbing roses, a stone birdbath, striped deck chairs, hanging flower baskets, meadow oaks/birches/golden maples (including distant tree lines), and lush lupin / daisy / poppy / buttercup / rose borders.
  - **Coastal Links**: a Cornish clifftop headland with a rocky, grass-capped cliff; an animated golden-hour ocean with layered swells, Fresnel sky reflection, a sparkling sun-glitter path, whitecaps, and rolling surf lines in a sandy cove; striped beach huts on the cove beach; a lighthouse with keeper's cottage on a rock islet with animated foam rings; sea stacks; three heeling sailboats with curved sails and colourful hulls; wind-swept pines on the far headland; marram grass, sea thrift and wildflowers along the rim.
  - **Alpine Pines**: a mountain clearing that falls away into a valley with a turquoise alpine lake, pine-forested slopes, and jagged snow-capped procedural Rockies with a second distant range; a rebuilt log cabin with covered porch, glowing windows, porch railings, chimney and drifting chimney smoke, and a firewood stack; golden larches, a birch, wildflower drifts, and a low mist layer over the lake.
- **New URP-lit foliage shader** (`TTH/Foliage`): real sun & ambient lighting, alpha-clipped shadow casting (so canopies dapple the turf), gentle wind sway (synced into the shadow pass), back-lit translucency, leaf height gradients and distance cooling. All-new dense, full-card branch-cluster textures for oak, birch, golden maple and a fir bough spray.
- **New ocean & lake shader** (`TTH/Ocean`): analytic multi-octave wave normals, calmer cove water, deep/shallow colour blending, warm horizon reflection, dual-width sun glitter with twinkle, cove surf bands + swash edge, whitecaps, and distance haze.
- **Lighting & colour grading**: every arena now has its own key-light direction (the sunset disc's azimuth is raised for the key light so the court stays rich while the sun glints stay aligned), fill light, trilight ambient, exponential-squared fog matched to sky horizon haze, white balance, shadow/midtone/highlight colour grading, grain and vignette.
- **Living details**: gulls wheeling over the bay, eagles soaring above the lake, butterflies fluttering over flower borders, drifting pollen and petals, sea spray, valley mist, chimney smoke and pulsing shoreline foam rings.
- **New textures**: lush naturally-coloured mown turf with subtle stripes, tileable soft & rock terrain detail maps, white birch bark, sail cloth with seams, foam ring and refreshed crisp flag sprites.
- **Rebuilt / new Blender props**: `tree_oak`, `tree_oak_b`, `tree_birch`, `tree_gold`, `tree_pine`, `tree_pine_b`, `tree_pine_far`, `rose_arch`, `birdbath`, `deck_chair`, `firewood`, `beach_hut`, lofted `sailboat` / `sailboat_b`, `lighthouse` with keeper's cottage, `parasol`, 3-tier `pavilion`, `cabin` (with `SmokeAnchor`), `lamp_post` with hanging baskets, `flower_lupin`, `flower_lupin_pink`, `flower_daisy`, `flower_poppy`, `flower_buttercup`, `flower_rose`, faceted `rocks`, fuller `grass_tuft`.

### Indian rival — Arjun Mehta "The Bengal Tiger"
- **New rival for Quick Match and Career**: **ARJUN MEHTA — "THE BENGAL TIGER" — INDIA — 99 OVR**, an unstoppable attacker whose signature weapon is the Flick Punch serve (Ultra Violet paddle). He appears in **Quick Match** (all 11 rivals on a new 6×2 card grid) and as the **new final boss of the Road to High** at Alpine Pines (career order 10, replacing Volkov as the last match — Volkov is now the penultimate "Title enforcer").
- **New Indian flag sprite**: crisp 336×224 rounded flag with saffron / white / green bands and a 24-spoke navy-blue Ashoka Chakra; all eleven rival flags were regenerated at 4× supersampling in a matching style.
- **Career ladder now 11 rivals**: Meadow Club 3, Coastal Links 3, Alpine Pines 5 (the five-card Alpine row automatically tightens to fit). Header chips, rank pill, main-menu next-match card, career completion text and save data all read `GameData.CareerCount` (11) — no hard-coded tens remain.
- **Match format**: best-of-5 now applies to the final two career rivals (Volkov & Mehta) and every 94+ OVR exhibition match; Arjun's AI is the strongest in the game (99 OVR, 0.10 s reaction, fastest footwork, lowest error rate, highest smash chance, 1.16× tempo).
- **Save migration**: existing `TTH_Save_v2` saves load unchanged as a fallback for `TTC_Save_v2` — star slots 0–9 stay valid, the new 11th slot starts empty, `careerIndex` clamps to 0–11, and a player who had already cleared Volkov (index 10) immediately sees Arjun as "NEXT UP".
- **New automated proof mode**: `-tthshot=india` captures Quick Match with Arjun selected, the Career final card, the main-menu next-match card, the VS intro and a live match, and logs `[India] quick… / career… / match… neededGames=3`.

---

## Game features

### 🏆 Career — "Road to High" (11 rivals)
- **Meadow Club · Surrey** — Riku Tanaka "The Spark" (62, Pendulum), Luca Vega "El Fuego" (70, Tomahawk), Jade Carter "Showtime" (76, Hook)
- **Coastal Links · Cornwall** — Astrid Lind "Ice Wall" (79, Ghost Chop), Amélie Laurent "La Tempête" (83, Flick Punch), Min-jun Park "Lightning" (86, Reverse Pendulum)
- **Alpine Pines · Banff** — Jonas Brandt "The Machine" (88, Tomahawk), Sofia Reyes "La Reina" (91, Hook), Mei Lin "Dragon Wall" (94, Ghost Chop), Sergei Volkov "The Tsar" (98, Flick Punch), **Arjun Mehta "The Bengal Tiger" (99, Flick Punch — final boss)**
- Best-of-3 matches (best-of-5 for the Volkov and Mehta finals and 94+ OVR exhibition matches), first to 11 points, win by 2, correct service rotation and deuce rules.
- 1–3 star ratings, coin rewards and permanent progression saved on device (`TTC_Save_v2`, migrates older v1 / v2 saves).
- Each rival has a written play style, quote, signature paddle, favourite serve, AI stats and home court; no athlete visuals are shown.

### 🎾 Serve system — six wicked serves
| # | Serve | Spin | Character | Trail |
|---|---|---|---|---|
| 1 | **Pendulum** | Side + backspin | Classic forehand swing; skids low and breaks away. | Ice blue |
| 2 | **Reverse Pendulum** | Side + backspin | Forearm opens outward; breaks the opposite way. | Mint |
| 3 | **Tomahawk** | Topspin + side | Axe-chop motion; fast, deep kick that attacks the body. | Amber |
| 4 | **Hook** | Heavy sidespin | Upright hooking wrist; swings wide off the table. | Violet |
| 5 | **Ghost Chop** | Heavy backspin | High-to-low slice; checks up and barely crawls off the table. | Leaf green |
| 6 | **Flick Punch** | Fast topspin | Short backhand punch; low toss, sudden pace, deep corners. | Coral |

- The bottom **serve tray** shows all six cards with their spin read-out, key number, lift animation and selection state; `1–6`, `Z` / `X` or tap select; tap **TOSS**, then tap **SERVE** as the ball peaks (desktop `SPACE`). The tray fades back during the toss so the cradle, wind-up, exact bat-to-ball contact and follow-through are unobstructed. A dropped toss retries without penalty — there is no automatic serve.
- While the rival serves, a prompt names their serve and the rival paddle acts out the matching cradle, toss, wind-up, contact and follow-through in its own frame across the net. The spin call-out appears at contact so you can read the incoming spin before the ball arrives.

### ⚡ Gameplay
- **Physics-driven ball simulation:** gravity, Magnus curve from topspin/backspin/sidespin, spin-dependent bounce kick and check, spin decay, drag, 3D-cord net collisions, floor bounces, an exact sub-step two-bounce serve solver and a net-clearing rally shot solver. Topspin presses into the table, springs forward and speeds up; backspin sits up, loses forward speed sharply and floats, so a heavy chop visibly checks after the bounce.
- **Fully manual gesture shots:** Tap = Drop Shot, Swipe Up = Topspin Loop, Swipe Down = Backspin Chop, Swipe Left/Right = flat Drive, SMASH button = Smash. The flick direction places the ball (diagonals steer it left/right, tap position aims the drop shot) and flick length sets depth. Nothing swings on its own; Hit Assist only helps line the paddle up. Ball flight times are tuned for readable, slower-paced rallies (`Player*T` / `Ai*T` constants in `MatchController`, `ServePace` in `BallPhysics`).
- **Drop shots &amp; short balls:** a tap floats a soft backspin drop shot over the net that dies near the front of the table. The rival has to stretch forward — its paddle waits for the ball's post-bounce apex — and can only dig it back gently, often setting you up for a smash. The AI mixes in drop shots of its own at higher ratings, and both Hit Assist and the player's reach can take dying short balls.
- **Exact contact rig:** every stroke and serve animates the actual world-space paddle to the ball. Contact points are encoded relative to the ball (topspin = over the top from below; chop = under the ball from above; drives = equator; smashes = down over the top), and the controller anchors the ball to the rig's contact point at the contact frame for a clean, visible hit.
- **HIGH GEAR:** keep rallies alive, hit sweet-spot shots and use variety to fill the meter. At 100%, every shot is supercharged for ~6.5 seconds with golden trails, stronger speed and extra flash.
- **Smash:** the SMASH button lights up gold when the ball sits high — finish the point at the open corner with hit-stop slow motion, shockwave, flash and camera kick.
- **Rally pressure:** the longer a rally runs, the faster and more aggressive both players become.
- **AI opponents:** reaction time, footwork speed, reach, error rate, smash chance, topspin tendency, aggression, favourite serve and a serve-specific read (reaction delay + spin-weighted placement error + return-fault chance). The rival pre-plans every swing with the same predicted-contact scheduling as the player, so it meets the ball with its blade and can return with drives, loops, chops, smashes, drop shots (1.5–8.5 % of rally shots by rating) and all six serves. It stretches forward to dig out your drop shots and waits for the ball's post-bounce apex when a ball dies short.
- **Hit Assist** (toggleable in Settings) gently slides the paddle toward the incoming ball's predicted line when you rest your finger. It never swings and never overrides a finger on the court — flick direction and length give full placement and depth control.

### 🎮 Controls

| Action | Mobile | Desktop |
|---|---|---|
| Slide the paddle | Drag left/right anywhere on the court | Mouse drag or `A/D` / `←/→` |
| Topspin loop | Swipe **UP** (diagonal up-left/up-right places it; longer = deeper) | `W` / `↑` / `Q` / `Left Shift` (hold `A/D` to steer) or mouse flick up |
| Backspin chop | Swipe **DOWN** (diagonal down-left/down-right places it) | `S` / `↓` / `E` / `Left Ctrl` (hold `A/D` to steer) or mouse flick down |
| Flat drive | Swipe **LEFT** or **RIGHT** | `F` (hold `A/D` to steer) or mouse flick sideways |
| Drop shot | **Tap** the court — tap left/right to aim it | `C`, or left-click the court |
| Smash | Tap the glowing **SMASH** button (plays a steady drive when not glowing) | `SPACE` or click the SMASH button |
| Choose serve | Tap a card in the bottom serve tray | `1–6`, `Z` / `X`, or click the tray |
| Toss / serve | Tap **TOSS** (or the court), then tap **SERVE** (or the court) as the ball peaks | `SPACE` or click the action button / court |
| Pause | Top-right pause button | `ESC` or pause button |

> **How gestures work:** a flick counts as a shot once it travels about 9 % of the short screen side. Direction picks the shot (up = topspin, down = chop, sideways = drive) and steers placement (angle left/right, length = depth); a tap without movement is a drop shot. Your gesture is buffered for ~1 s and can be replaced by a later flick, so flicking early is safe. Dragging while the ball is not incoming only slides the paddle. Only one finger is tracked at a time, so a second finger resting on the HUD never interferes.
>
> **No automatic shots:** in Quick Match, Career or any normal play, a rally ball is only struck after you tap/swipe/click/press a stroke input, and a serve only happens after TOSS **and** a separate SERVE tap. The `-tthauto=1` command-line flag is only a test/attract driver.

### 🎨 Presentation
- **Three natural arenas**, built at runtime from sculpted terrain, CC0 HDRI skies, new shaders and Blender props:
  - **Meadow Club · Surrey** — an English garden court framed by white picket fences, clipped hedges, a rose arch, dense lupin/poppy/daisy/buttercup borders, a three-tier slate pavilion, birdbath, parasol & deck chairs, hanging baskets, oaks, birches and golden maples under a bright blue summer sky with rolling patchwork hills behind.
  - **Coastal Links · Cornwall** — a golden-hour clifftop links court with a rail fence, marram grasses and wildflowers, an animated sunset ocean with a sun-glitter path and rolling surf in a sandy cove, striped beach huts, a lighthouse and keeper's cottage on a rock islet, sea stacks with foam rings, heeling sailboats and wheeling gulls.
  - **Alpine Pines · Banff** — a clearing falling away to a turquoise alpine lake, pine-forested slopes, snow-capped Rockies, a log cabin with glowing windows, covered porch and chimney smoke, golden larches, wildflower drifts, soaring eagles and a low valley mist.
- **Hero table, paddle and ball** modelled in Blender: ITTF-proportioned table with apron plates, undercarriage, wheels and brand marks; a real 3D-cord net mesh with canvas top band; a five-ply blade paddle with handle, collar and ferrule; clean, unprinted rubber topsheets and aligned handle textures; 40+ match ball with high-legibility asymmetric spin markings.
- **Contact-driven paddle rigs:** the player's paddle rests at the lower-right of the camera, raises to the predicted intercept line during incoming balls, and travels along solved world-space arcs to the ball for every stroke and serve. The rival paddle uses the same cradle → toss → wind-up → contact → follow-through system in its mirrored frame across the net, scaled and raised for readability without ever showing a body. Both rigs support win/lose emotes.
- **Live 3D menu diorama:** the selected rival's home arena is rendered behind the UI with a slow cinematic camera drift; picking a rival in Quick Match or Career instantly switches the 3D scene.
- **Clubhouse card UI:** custom 9-slice cards, buttons, chips, bars and orbs, Fredoka / Nunito typography, Material Icons Round glyphs, animated VS intro, score bug with game pips, serve tray, banners, pause panel, result screen with stats/rewards/stars, and full screens for Career, Quick Match (6×2 rival grid), Locker, Playbook, Settings and How-To.
- **Audio:** in-match sound is strictly bat, table, ball and net impacts — `paddle_0–3`, `table_0–3`, `floor_bounce`, `net_hit` and `smash`. No ambience, waves, wind, birds, music, crowd, point stingers, power-up sounds, swing whooshes or in-match UI clicks. Menus keep quiet UI taps (`ui_click`, `ui_back`, `ui_confirm`, `ui_coin`, `ui_hover`). `AudioManager` enforces a playback whitelist during `AppState.Playing`, so nothing else can slip through.
- **Spin & VFX:** true-spin-axis ball rotation (no ring or halo around the ball), colour-coded curved trails, hit bursts plus directional brushing sparks (upward for loops, downward for chops, forward for drives), spin-tinted flat table rings, dust puffs, smash flash lights, camera punch/shake/zoom kick, post-processing pulses, table ripple on net/table events and victory confetti.
- **Spin call-out chip:** appears after every player or rival hit with the shot/serve name, a direction icon, RPM read-out and the expected bounce behaviour (e.g. "HEAVY BACKSPIN · 2,800 RPM · FLOATS, CHECKS & CRAWLS"), so incoming spin is readable before you have to return it.

### 🎒 Locker & progression
- 6 unlockable paddles with unique rubber textures, grips, previews and stats: **Classic Crimson**, **Azure Tide**, **Solar Flare**, **Golden Apex**, **Ultra Violet**, **Champion's Ice**.
- Coins are earned from every match (bigger rewards for Career wins and 3-star ratings).
- Settings: Sound FX volume, Screen Shake, Hit Assist, Reset Progress (two-step confirmation).

---

## Screenshots

| | |
|---|---|
| ![Main menu](docs/screenshots/01_menu_main.png) | ![Quick Match](docs/screenshots/02_menu_quick.png) |
| ![Road to High](docs/screenshots/03_menu_career.png) | ![Locker](docs/screenshots/04_menu_locker.png) |
| ![Playbook](docs/screenshots/05_menu_playbook.png) | ![Settings](docs/screenshots/06_menu_settings.png) |
| ![Meadow Club](docs/screenshots/09_match_meadow_a.png) | ![Meadow rally](docs/screenshots/10_match_meadow_b.png) |
| ![Coastal Links](docs/screenshots/11_match_coast_a.png) | ![Coastal rally](docs/screenshots/12_match_coast_b.png) |
| ![Alpine Pines](docs/screenshots/13_match_alpine_a.png) | ![Alpine rally](docs/screenshots/14_match_alpine_b.png) |
| ![Coast diorama](docs/screenshots/15_menu_coast.png) | ![Alpine diorama](docs/screenshots/16_menu_alpine.png) |
| ![Indian rival — Quick Match](docs/screenshots/india_quick.png) | ![Indian rival — Career final](docs/screenshots/india_career.png) |
| ![VS Arjun Mehta](docs/screenshots/india_intro.png) | ![Match vs Arjun Mehta](docs/screenshots/india_match.png) |
| ![HIGH GEAR](docs/screenshots/fx_high_gear.png) | ![Point banner](docs/screenshots/fx_point_banner.png) |
| ![Victory](docs/screenshots/18_result_victory.png) | ![Defeat](docs/screenshots/20_result_defeat.png) |
| ![Pause](docs/screenshots/17_pause.png) | ![Career progression](docs/screenshots/19_career_after_win.png) |
| ![Net close-up](docs/screenshots/21_net_closeup.png) | ![Menu paddles](docs/screenshots/22_menu_paddles.png) |
| ![Serve tray](docs/screenshots/23_serve_tray.png) | ![Pendulum toss](docs/screenshots/24_serve_pendulum_toss.png) |
| ![Ghost Chop ready](docs/screenshots/25_serve_ghostchop_ready.png) | ![Rival Tomahawk](docs/screenshots/26_rival_tomahawk.png) |
| ![Player contact sheet](docs/contact_sheet_player.jpg) | ![Rival contact sheet](docs/contact_sheet_rival.jpg) |

The **contact sheets** above are generated from `-tthshot=contacts`: the game freezes time on the exact bat-to-ball contact frame for all six player serves, all six rival serves and every player/rival rally stroke (Drive, Topspin Loop, Backspin Chop, Smash and Drop Shot), so the over-the-top, under-the-ball and cushioned drop-shot contact geometry can be inspected directly.

The full automated 1080p capture set lives in [`Captures/final`](Captures/final): menus + arena matches (`*.png`), Indian rival captures (`india_*.png`), the serve gallery (`serves/`), exact contact frames (`contacts/`), live in-rally spin call-outs (`film/`), inspection close-ups, overlay/flow captures, FX captures and verification logs (`logs/`).

---

## Project layout

```
TableTennisHigh/
├─ Assets/
│  ├─ Scenes/Main.unity                  # single bootstrap scene (GameApp)
│  ├─ Settings/                          # URP assets (pipeline, renderer, volume)
│  └─ TableTennisHigh/
│     ├─ Scripts/
│     │  ├─ Core/        GameApp, GameData, SaveData, AudioManager, MaterialLibrary, MeshFactory
│     │  ├─ Gameplay/    BallPhysics, MatchController, ServeTypes (ServeCatalog)
│     │  ├─ Presentation/ ArenaBuilder, ArenaRuntime, TerrainFactory, PaddleRigs (FirstPersonRig,
│     │  │                OpponentPaddleRig, PaddleAnimLib), CameraRig, FxManager
│     │  └─ UI/          UIFactory, MainMenuUI, MatchHUD, TTHIcons
│     ├─ Editor/         TTHBuilder (import settings, URP setup, scene, Mac/Android builds)
│     └─ Resources/      Models, Textures, Sprites/UI, Fonts, Audio, Shaders, TTHPostProfile.asset
├─ ArtSource/                            # reproducible art & audio generators
│  ├─ build_hero_assets.py               # table, paddle, ball (Blender)
│  ├─ build_nature_assets.py             # v2 trees, pines, flowers, arch, birdbath, deck chair, firewood,
│  │                                     # beach hut, cabin, pavilion, lighthouse+cottage, sailboats, lamp posts,
│  │                                     # benches, fences, signpost, rocks, grass tufts, hedge
│  ├─ generate_textures_natural.py       # table, net, paddles, ball, wood, rubber, signs, icon, PBR sources
│  ├─ env_textures_v2.py                 # detail_soft / detail_rock, natural mown turf, birch bark, sail cloth, foam ring
│  ├─ generate_foliage_v2.py             # dense full-card leaf clusters (oak, birch, golden maple) + fir bough
│  ├─ generate_flags_natural.py          # crisp 336×224 rival flags incl. India (24-spoke Ashoka Chakra)
│  ├─ generate_ui_natural.py             # clubhouse 9-slice cards/buttons/chips/bars/orbs, emblem
│  ├─ downloads/polyhaven/               # CC0 source HDRIs and PBR textures
│  └─ downloads/fonts/                   # OFL Fredoka & Nunito sources + license texts
├─ Builds/
│  ├─ Android/TableTennisChoppers.apk
│  └─ Mac/TableTennisChoppers.app
├─ Captures/final/                       # automated 1080p capture set (menus, arenas, india/, serves/, contacts/, film/, logs)
├─ docs/                                 # README images, hero montage, REFERENCE_NOTES.md (stroke/serve technique notes)
└─ README.md
```

Reference clips studied for serves, chops, loops, contact points and follow-throughs are listed in
[`docs/REFERENCE_NOTES.md`](docs/REFERENCE_NOTES.md); the downloaded study clips and extracted contact sheets live on the
external SSD under `/Volumes/Seagate/TTH_References/` (not part of the shipped project).

---

## Building from source

Requirements: **Unity 6000.6.3f1** with Android Build Support (SDK/NDK/OpenJDK, IL2CPP) for APK builds; Blender 5.x + Python 3 (PIL, numpy, scipy) only if you want to regenerate art or audio. The checked-in `ArtSource/downloads` folder already contains the CC0 Poly Haven HDRIs/PBR sources and OFL fonts, so regeneration works offline.

### Rebuild assets, prefabs and scene headlessly

```bash
Unity -batchmode -nographics -projectPath . \
  -executeMethod TableTennisHigh.EditorTools.TTHBuilder.BuildAll -quit
# add -tthnoreimport to skip asset re-import for fast code-only iterations
# helper methods: BuildMacFast (code-only macOS build), ReimportTextures (re-apply texture import rules)
```

### Build macOS app

```bash
Unity -batchmode -nographics -projectPath . \
  -executeMethod TableTennisHigh.EditorTools.TTHBuilder.BuildMac -quit
# output: Builds/Mac/TableTennisChoppers.app
```

### Build Android APK

```bash
Unity -batchmode -nographics -projectPath . -buildTarget Android \
  -executeMethod TableTennisHigh.EditorTools.TTHBuilder.BuildAndroid -quit
# output: Builds/Android/TableTennisChoppers.apk
```

`TTHBuilder` configures player settings (product name `Table Tennis Choppers`, bundle version `2.3.0`, bundle id `com.highlinestudios.tabletennischoppers`, landscape auto-rotation, Android min SDK 26 / ARMv7 + ARM64 / IL2CPP, app icon), re-imports every resource with the project's custom import rules (sprites + 9-slice borders, HDRI/normal/alpha handling for `leaf_`, `pine_`, `fx_`, `foam_`, `sun_` textures, repeat wrapping for `detail_`, `sail_`, `ground_`, `turf_`, `bark_`, `rock_`, `hedge_` and `canvas_` textures, audio, readable model meshes), assigns the URP pipeline + forward renderer, rebuilds the post profile and saves the bootstrap scene.

### Regenerate art (optional)

```bash
cd ArtSource
/Applications/Blender.app/Contents/MacOS/Blender -b --python build_hero_assets.py
/Applications/Blender.app/Contents/MacOS/Blender -b --python build_nature_assets.py
python3 generate_textures_natural.py     # PBR sources, table, net, paddles, ball, sign board
python3 env_textures_v2.py               # terrain detail, turf, birch bark, sail cloth, foam ring
python3 generate_foliage_v2.py           # leaf cluster & pine bough cards
python3 generate_ui_natural.py           # clubhouse UI sprites + emblem + app icon
python3 generate_flags_natural.py        # rival flags (incl. India)
# SFX clips live in Assets/TableTennisHigh/Resources/Audio; ambient loops were removed in v2.1.2
```

### Note on the `bob` art tool

The suggested tool [`Bndrwe/bob`](https://github.com/Bndrwe/bob) was evaluated during development. Its v0.1.9 release only ships a Linux binary and expects a Docker/WSL container host; Docker is not installed on this macOS machine, so it could not be run locally. The natural environment art therefore comes from the in-house Blender + Python pipeline above, built on CC0 Poly Haven source assets downloaded from the internet.

---

## Automated capture & test modes

The built player accepts `-tth...` flags used for verification. **All `-tthshot=...` automated runs automatically mute the audio listener** (and `-tthmute=1` / `-tthmute` forces silence on any launch), so capture and simulation checks run silently while normal gameplay keeps its bat/table/ball sounds:

| Flag | Purpose |
|---|---|
| `-tthshot=ui -tthout=<dir>` | Full 16-shot 1080p suite (menus, all three natural matches, coast/alpine dioramas) |
| `-tthshot=menus -tthout=<dir>` | The six menu screens only |
| `-tthshot=arenas -tthout=<dir>` | Three arena matches + coast/alpine 3D menu dioramas |
| `-tthshot=india -tthout=<dir>` | Indian rival verification: Quick Match with Arjun selected, Career final card, main-menu next card, VS intro and live match; logs `[India] …` |
| `-tthshot=serves -tthout=<dir>` | Serve gallery: 6 player serves × 5 stages + 6 rival serves × 3 stages (scores/banners suppressed); logs `[ServeShot] … solved=True` and solved clearance |
| `-tthshot=contacts -tthout=<dir>` | Freezes the exact contact frame (`debugFreezeNextContact`) and captures all 12 serve contacts plus player/rival Drive, Topspin, Backspin Chop, Smash and Drop Shot contacts; logs `[ContactShot]` / `[ContactMode]` |
| `-tthshot=audit -tthout=<dir>` | Human-input audit with zero touches: proves no auto toss, no auto serve after a dropped toss, and no auto rally swing; logs `[Audit] RESULT noAutoToss=True noAutoServeDrop=True noAutoSwing=True` |
| `-tthshot=film -tthout=<dir>` | Autoplay capture that waits for live spin call-outs and grabs the first player/rival serve, drive, topspin, chop and smash moments during real rallies |
| `-tthshot=inspect -tthout=<dir>` | Close-up inspection shots: first-person serve view, table/net, net cords, apron, menu paddles |
| `-tthshot=overlays -tthout=<dir>` | Drives real UI buttons, pause overlay, career win/loss, rewards/saves, rematch & quit; logs `[Flow]` assertions |
| `-tthshot=fx -tthout=<dir>` | Autoplays until a point banner and HIGH GEAR activation are captured |
| `-tthshot=sim -tthopp=<id> -tthout=<dir>` | Plays a complete autoplay match at accelerated speed and captures the result; logs every `[Serve]`, `[Point]` and `[Sim]` summary |
| `-tthshot=play -tthopp=<id> -tthdelay=<s>` | Single gameplay screenshot |
| `-tthshot=selftest -tthout=<dir>` | Headless mechanics regression (no match needed): 12 gesture-classification cases, slower ball-speed checks for drive / topspin / chop / smash / drop, drop-shot prediction reachability and the slow serve solver for all 6 serves from both ends; logs `[SelfTest] PASS/FAIL` and `DONE pass=… fail=…` |
| `-tthreset=1` | Reset the save file before the run |
| `-tthmute=1` | Force all game audio silent for this launch (automatic for every `-tthshot=...` mode) |
| `-tthspeed=<n>` / `-tthauto=1` | Time multiplier and autoplay toggle |
| `-logFile <path>` | Write player logs (including `[Arena]`, `[India]`, `[Flow]`, `[ServeShot]` lines) to a file |

Example:

```bash
"Builds/Mac/TableTennisChoppers.app/Contents/MacOS/Table Tennis Choppers" \
  -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 \
  -tthshot=overlays -tthreset=1 -tthout="$PWD/Captures/work" \
  -logFile "$PWD/Captures/work/logs/overlays.log"
```

Validated flows (see `Captures/final` and the run logs in `Captures/final/logs/`):
- Menu → Career → Back, Locker → Back, Quick Match → select rival (diorama/arena switches to Coastal Links), Back.
- Pause freezes time and shows the pause panel; Resume continues.
- Career win: +stars, +coins (300 → 600), career index 0 → 1, next rival Luca Vega selected, star row and "CLEARED / NEXT UP" states update.
- Career defeat: no progress lost, 40 consolation coins, rematch works, quit to menu works.
- Indian rival (`-tthshot=india`): Quick Match selection index 10 = Arjun Mehta with `flag_ind` on Alpine Pines; Career final card (CCard10) selects Arjun with `10/11` progress; live match starts best-of-5 (neededGames=3) against ARJUN MEHTA at Alpine Pines (`[India] quick selected=10 opp=arjun flag=flag_ind arena=alpine`, `[India] career selected=10 opp=arjun arena=alpine`, `[India] match opp=arjun neededGames=3 arena=alpine`).
- Serve gallery (`-tthshot=serves`): all 6 player serves and all 6 rival serves report `solved=True` — 12/12 with 11.5–27.6 cm clearance (mean 21.5 cm) in the final run.
- Input audit (`-tthshot=audit`): untouched setup stays in `ServeSetup`; TOSS without SERVE drops the toss and resets without serving (`drops=1`, `playerSwings=0`); after a real SERVE tap with no further input, the rival returns and wins the point while `playerSwings` stays 0 — `[Audit] RESULT noAutoToss=True noAutoServeDrop=True noAutoSwing=True netHits=0 drops=1 playerSwings=0 aiSwings=1`.
- Full autoplay match (`-tthshot=sim -tthopp=arjun -tthspeed=2.4`) runs from intro through serves, rallies, faults, game break, match end and result overlay against the 99 OVR Indian final boss: final run completed a best-of-5 in 120.3 s with `netHits=0`, `lets=0`, `swings=42/50`, no exceptions and no missing-asset warnings (zero `[MatLib] Missing texture` lines across all ten final logs).
- Contact gallery (`-tthshot=contacts`): all 22 exact contact frames captured (`ContactMode done`, 12 serve contacts + player/rival Topspin, Backspin, Drive, Smash and Drop Shot; no timeouts); the refreshed contact sheets are in `docs/contact_sheet_player.jpg` and `docs/contact_sheet_rival.jpg`.

**v3.0 touch-mechanics verification (this branch, macOS build):**
- `-tthshot=selftest`: `DONE pass=31 fail=0` — 12 gesture-classification cases, slower launch-speed checks (drive 5.19, topspin 5.26, chop 4.26, drop 3.91, smash 6.27 m/s vs 6.46 / 6.22 / 4.14 / — / 9.04 before), drop-shot prediction reachability, and all 6 serves solved from both ends (flight times 0.92–1.44 s, clearance 21–31 cm).
- `-tthshot=audit`: unchanged `noAutoToss=True noAutoServeDrop=True noAutoSwing=True netHits=0 drops=1 playerSwings=0 aiSwings=1` — nothing swings on its own with the new gesture pipeline.
- `-tthshot=ui`: 16/16 captures; Playbook, Settings and HUD hint text checked on the rendered frames (no clipped or overlapping text).
- `-tthshot=overlays`: every `[Flow]` assertion passes.
- `-tthshot=sim`: Riku 2–0 (22–0, 114/113 swings), Astrid 2–0 (22–0, 100/95 swings), Arjun 3–0 (33–0, 87/73 swings) at 2.4–2.8× with the autoplay driver; no exceptions, no failed or fallback serves, player and rival drop shots both observed (rival digs them back with soft `top=0.50` drives).
- See `docs/TOUCH_MECHANICS.md` for the full breakdown (gesture math, speed table, drop-shot & AI design, fix list).

---

## Design & technical notes

- **Runtime-built world:** only `GameApp` lives in the scene. Arenas, terrain, table instance, paddles, UI, post-processing volume, ball and wildlife are constructed in code from generated assets, keeping the scene deterministic and easy to rebuild.
- **Terrain (`TerrainFactory`):** deterministic analytic height functions + fractal noise build heightfield meshes at startup with world-space UVs, smooth computed normals, sRGB-authored vertex tints converted to linear (`.linear`), per-vertex soft/rock detail weights and optional baked shade. The `TTH/Terrain` URP HLSL shader samples two detail maps at two scales, applies macro painterly variation, evaluates main-light shadows via `TransformWorldToShadowCoord` + `GetMainLight`, adds trilight ambient and URP fog. Boundary walls, beaches, cliffs, lake basins, snow lines and mountain ridgelines are all authored as procedural colour fields — no external terrain tools.
- **Foliage (`TTH/Foliage`):** custom URP forward pass (main-light shadows, trilight ambient, wrap + back-lit translucency, vertex-colour gradients, height gradient, distance cooling, URP fog) plus a custom `ShadowCaster` pass with the same wind displacement and alpha clip, so leaf canopies cast swaying dappled shadows.
- **Water (`TTH/Ocean`):** one shader drives both the Cornish sea and the alpine lake via parameters: vertex swell (calmer inside the cove), analytic wave-gradient normals with distance-faded fine ripples, Fresnel mixing of a deep→shallow body colour with a horizon→zenith sky-reflection gradient, warm sun-azimuth glow, dual-width sun glitter + twinkle, cove-windowed surf lines, swash edge and whitecaps with noise breakup, plus distance horizon blend and URP fog.
- **Sky & lighting (`TTH/PanoramaSky`):** equirect HDRI sampling with rotation, exposure, highlight shoulder/compression, saturation, optional tint and an elevation-based horizon haze mixed toward the arena fog colour so terrain/sea fade seamlessly into the sky. Each arena's key light can be raised above the HDRI sun disc (`sunKeyElevation`) while the ocean glints, sun-glow billboard and sparkle stay aligned to the real sun disc (`SunDiscToward` vs `KeySunToward`). Custom shaders share lighting globals (`_TTHSunDir/_TTHSunColor/_TTHAmbSky/_TTHAmbEq/_TTHAmbGnd`) set in `GameApp.ApplyArena`.
- **Colour grading (`PostFXController`):** per-arena exposure/contrast/saturation/vignette plus white balance, film grain and a `ShadowsMidtonesHighlights` split-tone pass interpolated smoothly when switching arenas.
- **First-person presentation & contact rigs:** `CameraRig` combines an inertial first-person head with swing punch, shake, zoom kicks and serve lean. `FirstPersonRig` and `OpponentPaddleRig` both use world-space `PaddlePose` targets; `PaddleGeo.ContactGap(scale)` places the rubber exactly on the ball; `PaddleAnimLib` defines all 6 serve routines and 9 rally stroke styles, mirrored for the rival by a 180° basis. `EvalStrike` draws back, sweeps along a quadratic Bezier to contact, holds 18 ms for frame-rate sync, follows through and recovers.
- **Serve solver (`SolveServe`):** multi-start search over analytic seeds plus damped 2-D Newton on landing, ≥ 7 cm net clearance, then `ValidateServeLive` at 60/90/144 Hz, with a gentle high-arc fallback.
- **Rally solver (`SolveShot`):** 480 Hz exact flight model, ballistic seeds, net-clearance checks, finite-difference Newton corrections with line search and a central safe fallback.
- **Manual input pipeline:** one tracked pointer (a single touch finger or the mouse) slides the paddle with horizontal drag and recognises flicks with `ClassifyGesture`: up = Topspin, down = Backspin, sideways = Drive (angle → left/right placement, length → depth/power), quick tap = Drop Shot (tap position → aim). Desktop adds `W/↑` topspin, `S/↓` chop, `F` drive, `C` drop, `A/D` steer, `SPACE` smash/drive, `1–6/Z/X` serves. Gestures fill a 1.05 s shot buffer (re-flick to replace it); `TryStartPlayerSwing` only launches when the frame-quantised predicted contact point is reachable, including an early lunge for dying short balls (`BallPhysics.WillDieShort`). `autoPlay` (CLI test driver only) pushes the same buffered input path (`bufferedKind`, `bufferedDirX`, `bufferedPower`).
- **Wildlife & atmosphere:** gulls/eagles are lightweight multi-part meshes (body + wing quads with mirrored flapping, banking and gliding in `ArenaRuntime`); butterflies are flapping double-sided wing quads on looping flight paths; pollen/petals/spray/mist/smoke use pooled billboard particle systems (`GlowParticle` shader); shoreline foam uses pulsing, alpha-faded ring quads.
- **Rival roster & layout:** `GameData.CareerCount` (11) is the single source of truth for career progression, stars array size, rank thresholds, header chips, next-match cards and completion text. `MainMenuUI` builds the Career cards with dynamic per-venue counts (the five-card Alpine row tightens to 266 px cards) and the Quick Match grid as 6×2 cards. `SaveData` migrates 10-star v2.1 arrays by appending an empty 11th slot, and legacy v1 saves are still imported.
- **Engine findings baked in:** the camera runs with `allowHDR = false` because HDR + URP post-processing produced a large white bloom blowout on Apple Metal; URP/Lit table materials are cloned so their GPU texture state binds freshly in player builds; FBX props are placed under an empty wrapper so the importer axis-fix rotation is preserved; foliage textures use alpha coverage-preserving mip maps; Billboard glows require alpha-enabled import (`fx_*`, `foam_*`, `sun_*`).
- **Mobile readiness:** landscape orientation locked, scalable Canvas (1920×1080 reference, width/height match), touch + mouse + keyboard input, forward URP renderer without heavy renderer features, pooled impact SFX, prewarmed particle systems, reflection probes rendered once per arena activation, lightweight far-pine variant (`tree_pine_far`) for distant forest belts.

### Asset credits & licenses
- **Code, models, textures, shaders, UI, SFX:** created in-house for this project. All Blender generators and Python texture/audio scripts are in `ArtSource/` and reproducible.
- **CC0 sources from [Poly Haven](https://polyhaven.com):**
  - HDRI skies — `kloofendal_48d_partly_cloudy_puresky` (sky_meadow), `table_mountain_2_puresky` (sky_coast), `kloppenheim_05_puresky` (sky_alpine), distributed under CC0.
  - PBR source textures — `leafy_grass`, `grass_ground`, `bark_brown_02`, `pine_bark`, `rock_face_03`, `rough_linen`, `oak_veneer_01`, `wood_table_001` used to derive grounds, detail maps, bark, rock, canvas, wood, leaf cards and flags, distributed under CC0. Originals are kept in `ArtSource/downloads/polyhaven/`.
- **Fonts:** **Fredoka** (Bold / SemiBold / Medium) and **Nunito** (Regular / SemiBold / Bold / ExtraBold), licensed under the **SIL Open Font License 1.1**; license texts are in `ArtSource/downloads/fonts/` (`OFL-Fredoka.txt`, `OFL-Nunito.txt`).
- **Icons:** Material Icons Round / Material Icons by Google, **Apache License 2.0**.
- **`bob` tool:** evaluated (see above); not included or required.
- **Technique study clips:** referenced for animation/contact research only (not included in the build); source links and findings are recorded in `docs/REFERENCE_NOTES.md`.
- **Tools:** Unity 6000.6.3f1, Blender 5.x, Python 3 with Pillow/NumPy/SciPy, ffmpeg/yt-dlp (reference study only).

---

## Known notes
- Career now has 11 rivals: Meadow Club 3, Coastal Links 3, Alpine Pines 5 (Jonas Brandt, Sofia Reyes, Mei Lin, Sergei Volkov, Arjun Mehta). Sergei Volkov (98 OVR) and Arjun Mehta (99 OVR, final boss) use best-of-5 in Career; every 94+ OVR exhibition rival also uses best-of-5.
- Saves are stored under `TTC_Save_v2`; older `TTH_Save_v2` / `TTH_Save_v1` saves are read as a fallback and keep their stars, coins, unlocks and career index.
- The menu "NEXT MATCH" card shows the next Career opponent; Quick Match previews are shown on the Quick Match screen while the 3D diorama always follows the highlighted rival.
- At deuce (10–10) service alternates every point and the HUD shows "DEUCE"; game point / match point indicators appear only when one more point can actually win the game or match.
- The rival paddle is deliberately scaled larger than life so it reads clearly across the net in first-person.
- Normal matches run at a 0.86× presentation clock (`NormalGameSpeed`) so strokes and spin stay readable; passing `-tthspeed=<n>` (n ≠ 1) overrides the clock for accelerated verification runs.
- Hit Assist (default ON) only helps position the paddle toward the predicted incoming line when you are idle. It never swings, tosses or serves; the untouched-input audit (`-tthshot=audit`) verifies this with zero player input.
- `-tthshot=sim` uses the test-only `autoPlay` driver which feeds the same buffered shot inputs a human would. Real Quick Match, Career and all menu flows always start with `autoPlay=false`.
- Unused legacy Barlow / Rajdhani font files remain in `Resources/Fonts` but are not referenced by the v2.2 UI.
