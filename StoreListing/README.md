# Table Tennis Choppers — Google Play Store Listing Package

Everything needed to publish **Table Tennis Choppers** (`com.innovatelabs.tabletennischoppers`, v1.0.0, versionCode 100) on Google Play. All screenshots are real 1920×1080 (16:9) captures from the release build; all assets meet Play Console's current size and format requirements.

## Folder map

```
StoreListing/
├─ icon/
│  ├─ play_store_icon_512.png            # Play Console app icon — 512×512, 32-bit PNG, 346 KB (limit 1 MB)
│  ├─ app_icon_1024.png                  # 1024×1024 master (same art)
│  └─ adaptive_icon_preview.png          # How the Android adaptive icon renders: raw layers, composite, circle mask, squircle mask
├─ feature_graphic/
│  ├─ feature_graphic_1024x500_titled.png  # RECOMMENDED upload — attached artwork + game logo/tagline, 1024×500 PNG
│  ├─ feature_graphic_1024x500.png         # Plain attached artwork cropped/resized to 1024×500 (alternative)
│  └─ feature_graphic_master_1672x941.png  # Full-resolution master (the attached artwork, PNG)
├─ screenshots/
│  ├─ phone/          # 8 curated screenshots — upload these, in numeric order (Play allows 2–8 per phone slot)
│  ├─ serves/         # 16 serve & spin-call-out screenshots (serve setup, toss, strike, flight, bounce, rival serves)
│  ├─ gameplay/       # 15 gameplay screenshots (all 3 arenas, VS intro, High Gear, banners, pause, victory, defeat, India match)
│  ├─ menus/          # 14 menu screenshots (Main, Quick Match incl. India, Career, Locker, Playbook, Settings, dioramas)
│  └─ contact_sheets/ # 2 technique sheets (exact bat-to-ball contact frames, player & rival) — reference/marketing extras
├─ store_text/
│  ├─ app_title.txt                     # 21 / 30 chars ("Table Tennis Choppers")
│  ├─ short_description.txt             # 72 / 80 chars (ASO primary pick)
│  ├─ full_description.txt              # 3,950 / 4,000 chars (ASO-optimised long description)
│  ├─ release_notes_1.0.0.txt           # 437 / 500 chars
│  ├─ aso_variants.md                   # ASO title/short-description A/B variants + keyword coverage map
│  └─ privacy_policy_url.txt            # Live privacy policy URL for Play Console
└─ source/
   ├─ app_icon_attached_original.jpg       # The icon exactly as attached by the user
   └─ feature_graphic_attached_original.jpg # The feature graphic exactly as attached by the user
```

## 1. Icon (Play Console → Main store listing → App icon)

| Spec | Requirement | Our file |
|---|---|---|
| Format | 32-bit PNG (with alpha) | RGBA PNG ✅ |
| Size | 512 × 512 px | 512 × 512 ✅ |
| File size | ≤ 1 MB | 354 KB ✅ |
| Artwork | Attached app icon ("Dynamic Table Tennis Chop Shot"): red paddle, arrow-marked ball, blue burst | Full-bleed rounded tile from the attachment; transparent corners; no added text |

**Also applied inside the game:** the same art is now the launcher icon (`Assets/TableTennisHigh/Icons/`):
- `app_icon_1024.png` / `app_icon_512.png` — legacy/generic icon
- `app_icon_adaptive_bg_432.png` (blurred blue continuation of the art) + `app_icon_adaptive_fg_432.png` (rounded 268 px art badge with soft shadow) — Android adaptive icon assigned to all 6 density slots (432/324/216/162/108/81) by `TTHBuilder.SetupAppIcons()`
- `Resources/Textures/app_icon_1024.png`, `Resources/Textures/app_icon_512.png`, `Resources/Sprites/app_icon_512.png`, `Resources/Sprites/UI/app_icon_512.png` — in-project copies updated

The release APK/AAB were rebuilt after the icon change and verified to contain the new adaptive layers (see §7).

## 2. Feature graphic (Play Console → Main store listing → Feature graphic)

| Spec | Requirement | Our files |
|---|---|---|
| Format | PNG or JPEG (24-bit, no alpha) | RGB PNG ✅ |
| Size | 1024 × 500 px | 1024 × 500 ✅ |
| File size | ≤ 15 MB | ~0.55 MB ✅ |

- **Recommended upload:** `feature_graphic/feature_graphic_1024x500_titled.png` — the attached arena artwork (cropped from 1672×941 to the 1024:500 aspect, table/net/paddle/ball fully preserved) with the in-game logo lock-up **TABLE TENNIS / CHOPPERS** and the tagline *"Natural Courts · Six Wicked Serves"* placed in the open sky area. Fonts: Fredoka (OFL, from the project).
- **Plain alternative:** `feature_graphic/feature_graphic_1024x500.png` — the attached artwork with no text.
- Both are generated from `source/feature_graphic_attached_original.jpg` by `ArtSource/store_art/make_feature_graphic.py`.

## 3. Phone screenshots (Play Console → Main store listing → Phone screenshots)

Upload the 8 files in `screenshots/phone/` **in this order** (each is 1920×1080, 16:9, PNG, 1.0–2.5 MB; Play requires 2–8 screenshots, 320–3840 px, ≤ 8 MB each):

| # | File | What it shows | Suggested caption (for A/B or promo use) |
|---|---|---|---|
| 1 | `01_main_menu.png` | Main menu over the living 3D Meadow Club court, logo, next-match card | **Natural-court 3D table tennis** |
| 2 | `02_serve_setup_meadow.png` | Serve setup: six serve cards in the tray, TOSS button, score bug | **Six wicked serves — pick your spin** |
| 3 | `03_serve_toss_pendulum.png` | Pendulum serve toss in flight with SERVE prompt glowing, tray faded | **Toss… then strike as the ball peaks** |
| 4 | `04_rally_perfect_backhand.png` | Meadow Club rally with spin call-out chip, PERFECT BACKHAND note | **Read the spin. Drive, loop, chop, smash** |
| 5 | `05_coastal_links_rally.png` | Coastal Links golden-hour clifftop court, lighthouse, ocean | **Coastal Links · Cornwall** |
| 6 | `06_alpine_pines_rally.png` | Alpine Pines mountain clearing, cabin, lake, snowy peaks | **Alpine Pines · Banff** |
| 7 | `07_road_to_high_career.png` | Road to High career ladder — 11 rivals across 3 venues | **Climb the Road to High — 11 rivals** |
| 8 | `08_victory_rewards.png` | Victory screen with stars, match stats and coin reward | **Earn stars, coins and pro paddles** |

**Tablet slots (optional):** the same 1920×1080 (16:9) files are accepted for 7" and 10" tablet screenshot slots (Play accepts 16:9 or 9:16, 320–3840 px), so you can reuse the 8 phone shots there without new captures.

**More screenshots:** `screenshots/serves/`, `screenshots/gameplay/` and `screenshots/menus/` contain 45 additional 1920×1080 captures you can rotate in as A/B variants or use for social posts, the Play Store "promo video" still, or a press kit.

## 4. Store text (`store_text/`)

| Field | Limit | File | Length |
|---|---|---|---|
| App name | 30 chars | `app_title.txt` | 21 ✅ |
| Short description | 80 chars | `short_description.txt` | 72 ✅ |
| Full description | 4,000 chars | `full_description.txt` | 3,950 ✅ |
| Release notes (v1.0.0) | 500 chars | `release_notes_1.0.0.txt` | 437 ✅ |

Copy-paste each file directly into Play Console.

**ASO notes:** the short description front-loads the category's two highest-volume phrases (*Table Tennis 3D* + *Ping Pong*) and our strongest differentiators (*offline career*, *no ads*). The long description puts primary keywords in the first sentence and repeats them naturally across feature sections (see the keyword coverage map in `store_text/aso_variants.md`). That file also has three extra short-description variants and an optional title test (**Table Tennis Choppers 3D**, 24/30 chars) for Play Console store-listing A/B experiments.

## 5. Play Console setup answers

### App content

| Section | Answer |
|---|---|
| **Privacy policy** | `https://someshsampat2.github.io/table-tennis-choppers-privacy/` (public repo: `https://github.com/SomeshSampat2/table-tennis-choppers-privacy`, kept outside this private game repo) |
| **Ads** | No, my app does not contain ads |
| **App access** | All functionality is available without special access (no login, no accounts) |
| **Content rating** | Complete the IARC questionnaire: no violence, no blood, no sexuality, no nudity, no profanity, no controlled substances, no gambling, no user interaction, no sharing of location, no digital purchases → expected **Everyone / PEGI 3 / ESRB E** |
| **Target audience** | All ages (5+ band if required). The game is family-friendly and collects no data |
| **Data safety** | **No data collected or shared.** "Does your app collect or share any of the required user data types?" → **No**. No data types to select. No account creation. Data deletion: users can delete all local gameplay data in-game via **Settings → Reset Progress** or by uninstalling the app (not applicable to server-side data, since none exists) |
| **Government app** | No |
| **Financial features** | None |
| **Health** | Not a health app |
| **News app** | No |
| **COVID-19 contact tracing** | No |
| **Data deletion / account** | No accounts exist; no account-deletion URL needed |
| **Families policy** | If opting into Families, the game already complies (no ads, no IAP, no data collection, no external links, no social features) |

> Why no data is collected: the game is fully offline — no networking code, no analytics/ads/crash SDKs, Unity Analytics/Ads/Purchasing/CrashReporting all disabled in `ProjectSettings/UnityConnectSettings.asset`. The only persistence is the local save in Android app-private storage (`PlayerPrefs` key `TTC_Save_v2`). The APK declares Unity's default `INTERNET` permission but makes no network connections; the privacy policy discloses this explicitly.

### Store settings (suggested)

- **App category:** Games → Sports
- **Tags:** Table Tennis, Sports, Arcade, Offline, 3D
- **Contact email:** someshsampat1234@gmail.com
- **Release track:** Internal testing → Closed testing → Production (staged rollout recommended)

## 6. App icon, package & signing

| Item | Value |
|---|---|
| Package name | `com.innovatelabs.tabletennischoppers` |
| Version name / code | `1.0.0` / `100` |
| Min / target SDK | 26 (Android 8.0) / 37 |
| Architectures | ARMv7 + ARM64, IL2CPP |
| Orientation | Landscape (auto-rotate left/right) |
| Signing | Upload key alias `tabletennischoppers`, DN `CN=Innovate Labs, OU=Games, O=Innovate Labs, C=IN`; cert SHA-256 `e35028c4d34da4e7ba52523a72a502e08fac12c59afb22495e526fe09f73c82f`; secrets only in gitignored `Keystore/` |

## 7. Release artifacts (rebuilt with the new icon)

| Artifact | Path | Size | SHA-256 |
|---|---|---|---|
| Play upload bundle | `Builds/Android/TableTennisChoppers-1.0.0-release.aab` (gitignored, rebuilt Dec 21 2026) | 104,609,695 bytes (104.6 MB) | `3691dcccd640a2252a7d0cef547a1d9448e51d1dafb02162f4c4c469d3db4b77` |
| Signed release APK | `Builds/Android/TableTennisChoppers-1.0.0-release.apk` (committed, rebuilt Dec 21 2026) | 104,721,214 bytes (104.7 MB) | `8c0e1c1f9a935611f37c7b240038ac015f70ba4951a213a30aca29aefd7fc78f` |

Verified in the rebuilt artifacts:
- Both APK and AAB are signed with the Innovate Labs upload key (cert SHA-256 `e35028c4…73c82f`; `apksigner` v2 signature = true, `jarsigner` = verified).
- Package `com.innovatelabs.tabletennischoppers`, versionName `1.0.0`, versionCode `100`, minSdk 26, targetSdk 37, native code `arm64-v8a` + `armeabi-v7a` — unchanged.
- The adaptive icon (`res/Qu.xml` in the APK, `base/res/mipmap-*/ic_launcher_{background,foreground}.png` in the AAB) now carries the new art at all 6 densities (81/108/162/216/324/432 px), replacing Unity's placeholder layers.
- The only manifest permission remains Unity's default `android.permission.INTERNET` (documented in the privacy policy; the game makes no network calls).

## 8. Quick upload checklist

1. [ ] Play Console → Create app (name **Table Tennis Choppers**, default language English (India) or English (US), Game, Free)
2. [ ] Main store listing: paste `store_text/` files, upload `icon/play_store_icon_512.png`, `feature_graphic/feature_graphic_1024x500_titled.png`, and `screenshots/phone/01…08` in order
3. [ ] App content: privacy policy URL, ads = No, app access = unrestricted, content rating questionnaire (Everyone), target audience, Data safety = no data collected/shared
4. [ ] Internal testing: upload `TableTennisChoppers-1.0.0-release.aab`, add testers, install from Play, confirm launcher icon (adaptive mask), menus, touch controls and audio on a real device
5. [ ] Promote to production with staged rollout
