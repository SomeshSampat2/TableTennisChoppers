using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TableTennisHigh
{
    /// <summary>Crisp in-match HUD: natural club scoreboard, 6-serve selector tray, momentum meter,
    /// smash button, intro cards, pause and result screens.</summary>
    public class MatchHUD : MonoBehaviour
    {
        GameApp app;
        MatchController mc;
        readonly List<Image> pPips = new List<Image>(), aPips = new List<Image>();

        RectTransform root, hud, introRoot, pauseRoot, resultRoot, bannerRt, smallRt, serveTrayRt, servePromptRt, hintRt, smashRt, heatRt;
        CanvasGroup hudGroup, introGroup, pauseGroup, resultGroup, bannerGroup, smallGroup, servePromptGroup, hintGroup, serveTrayGroup;
        Text pName, pSub, pScore, aName, aSub, aScore, matchInfo, vsTxt, centerStatus, gamePointTxt, serverTxt, arenaTag;
        Image aFlag, leftAccent, rightAccent, emblemImg, bannerPlate;
        Text bannerTitle, bannerSub, bannerLine;
        RectTransform bannerTitleRt;
        Text smallTxt; Image smallBg; RectTransform smallBgRt;
        // heat
        Image heatFill, heatIconBg, heatBarGlow;
        Text heatTitle, heatPct, heatState, heatIcon;
        // smash
        Button smashBtn;
        Image smashBg, smashGlow, smashCooldown;
        Text smashIcon, smashLabel, smashSub;
        // serve tray
        class ServeChip { public int index; public Button btn; public Image bg; public Text name, spin, key, icon; public RectTransform rt; public float lift; }
        readonly List<ServeChip> serveChips = new List<ServeChip>();
        Text serveTrayTitle, serveTrayHint;
        Text servePrompt;
        // spin call-out chip + dynamic control hint
        RectTransform spinChipRt;
        CanvasGroup spinChipGroup;
        Image spinChipIconBg;
        Text spinChipIcon, spinChipTitle, spinChipSub, hintTxt;
        int lastSpinSeq = -1;
        float spinChipT = 99f, hintShowT = 0f;
        // gesture intent chip (confirms the shot your flick registered before contact)
        RectTransform intentRt;
        CanvasGroup intentGroup;
        Image intentIconBg;
        Text intentIcon, intentTitle, intentSub;
        int lastIntentSeq = -1;
        float intentT = 99f;
        // intro
        Text introArena, introFmt, introOppName, introOppNick, introOppStyle, introOppRating, introPlayerName, introPlayerSub;
        Image introFlag;
        RectTransform introLeft, introRight, introVs;
        // result
        Text resTag, resTitle, resSub, resScore, resReward, resNext, resStarsLabel, resContinueLabel;
        RectTransform resPanel;
        readonly List<Text> resStatValues = new List<Text>(), resStarIcons = new List<Text>();
        Button resContinueBtn;

        bool visible;
        float introT = 0f; bool introOn = false;
        float bannerT = 99f, bannerDur = 1.5f;
        float smallT = 99f;
        float resultT = 0f;
        float hudT = 0f;
        bool pausedState;
        MatchResult lastResult;
        int lastPScore = -1, lastAScore = -1;
        float pPop = 0f, aPop = 0f;
        float heatShown = 0f;

        public void Init(GameApp a, MatchController controller)
        {
            app = a; mc = controller;
            root = UIFactory.NewRect("HUDCanvas", transform);
            root.Stretch();
            hudGroup = UIFactory.Group(root.gameObject, true);
            UIFactory.ImgFull(root, "Vignette", "UI/ui_vignette", new Color(0.03f, 0.08f, 0.06f, 0.45f));
            hud = UIFactory.NewRect("Hud", root);
            hud.Stretch();
            BuildHud();
            BuildBanner();
            BuildIntro();
            BuildPause();
            BuildResult();
            root.gameObject.SetActive(false);
        }

        // ==================================================================
        // BUILD: in-match HUD
        // ==================================================================
        void BuildHud()
        {
            // arena chip top-left
            var chip = UIFactory.Art(hud, "ArenaChip", "UI/ui_chip_dark", UIFactory.TL, UIFactory.TL, new Vector2(22, -18), new Vector2(360, 58));
            var chipIcBg = UIFactory.Img(chip.transform, "IcBg", "UI/ui_orb_gold", Color.white, UIFactory.ML, UIFactory.C, new Vector2(32, 0), new Vector2(42, 42));
            UIFactory.Txt(chipIcBg.transform, "Ic", Ico.publicIcon, UIFonts.Icon, 24, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(42, 42));
            arenaTag = UIFactory.Txt(chip.transform, "Txt", "MEADOW CLUB · SURREY", UIFonts.BodyBold, 20, UITheme.TextOnDark, TextAnchor.MiddleLeft, UIFactory.ML, UIFactory.ML, new Vector2(62, 0), new Vector2(290, 44));

            // pause button top-right
            var pauseBtn = UIFactory.ArtBtn(hud, "PauseBtn", "UI/ui_orb_cream", UIFactory.TR, UIFactory.TR, new Vector2(-20, -16), new Vector2(64, 64), () => app.TogglePause(), 1.07f);
            UIFactory.Txt(pauseBtn.transform, "Ic", Ico.pause, UIFonts.Icon, 34, UITheme.Ink, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(64, 64));

            // scoreboard
            var sb = UIFactory.NewRect("Scoreboard", hud);
            sb.Pin(UIFactory.TC, UIFactory.TC, new Vector2(0, -12), new Vector2(920, 118));
            var sbBg = UIFactory.Img(sb, "Bg", "UI/ui_card", Color.white, UIFactory.TL, UIFactory.TL, Vector2.zero, new Vector2(920, 118), true);
            sbBg.raycastTarget = false;
            leftAccent = UIFactory.Img(sb, "AccentL", "UI/ui_r12", UITheme.ForestMid, UIFactory.TL, UIFactory.C, new Vector2(4, -59), new Vector2(7, 82), true);
            rightAccent = UIFactory.Img(sb, "AccentR", "UI/ui_r12", UITheme.Coral, UIFactory.TR, UIFactory.C, new Vector2(-4, -59), new Vector2(7, 82), true);

            emblemImg = UIFactory.Img(sb, "PEmblem", "UI/brand_emblem", Color.white, UIFactory.TL, UIFactory.TL, new Vector2(18, 27), new Vector2(64, 64));
            pName = UIFactory.Txt(sb, "PName", "ACE", UIFonts.Display, 31, UITheme.Ink, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(92, 14), new Vector2(190, 38));
            pSub = UIFactory.Txt(sb, "PSub", "YOU · TEAM CHOPPERS", UIFonts.BodyBold, 15, UITheme.ForestMid, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(94, 54), new Vector2(190, 24));
            pScore = UIFactory.Txt(sb, "PScore", "0", UIFonts.Display, 74, UITheme.Ink, TextAnchor.MiddleCenter, UIFactory.TL, UIFactory.TL, new Vector2(282, 4), new Vector2(100, 102));
            pScore.rectTransform.pivot = new Vector2(0.5f, 0.5f); pScore.rectTransform.anchoredPosition = new Vector2(332, -60);

            matchInfo = UIFactory.Txt(sb, "MatchInfo", "GAME 1 · BEST OF 3", UIFonts.BodyBold, 16, UITheme.Muted, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -10), new Vector2(280, 22));
            vsTxt = UIFactory.Txt(sb, "VS", "VS", UIFonts.Display, 26, UITheme.GoldDark, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, new Vector2(0, 4), new Vector2(60, 34));
            for (int i = 0; i < 3; i++)
            {
                var pi = UIFactory.Img(sb, "PPip" + i, "UI/ui_diamond", new Color(0.84f, 0.79f, 0.68f, 1f), UIFactory.C, UIFactory.C, new Vector2(-34 - i * 23, 6), new Vector2(15, 15));
                pPips.Add(pi);
                var ai = UIFactory.Img(sb, "APip" + i, "UI/ui_diamond", new Color(0.84f, 0.79f, 0.68f, 1f), UIFactory.C, UIFactory.C, new Vector2(34 + i * 23, 6), new Vector2(15, 15));
                aPips.Add(ai);
            }
            serverTxt = UIFactory.Txt(sb, "ServerTxt", "YOUR SERVE", UIFonts.BodyBold, 16, UITheme.GoldDark, TextAnchor.MiddleCenter, UIFactory.BC, UIFactory.BC, new Vector2(0, 8), new Vector2(320, 24));

            aFlag = UIFactory.Img(sb, "AFlag", "UI/flag_jpn", Color.white, UIFactory.TR, UIFactory.TR, new Vector2(-18, 34), new Vector2(56, 38));
            aName = UIFactory.Txt(sb, "AName", "RIKU TANAKA", UIFonts.Display, 29, UITheme.Ink, TextAnchor.MiddleRight, UIFactory.TR, UIFactory.TR, new Vector2(-84, 14), new Vector2(270, 38));
            aSub = UIFactory.Txt(sb, "ASub", "RIVAL · 62 OVR", UIFonts.BodyBold, 16, UITheme.Muted, TextAnchor.MiddleRight, UIFactory.TR, UIFactory.TR, new Vector2(-84, 54), new Vector2(270, 24));
            aScore = UIFactory.Txt(sb, "AScore", "0", UIFonts.Display, 74, UITheme.Ink, TextAnchor.MiddleCenter, UIFactory.TR, UIFactory.TR, new Vector2(-282, 4), new Vector2(100, 102));
            aScore.rectTransform.pivot = new Vector2(0.5f, 0.5f); aScore.rectTransform.anchoredPosition = new Vector2(-332, -60);

            gamePointTxt = UIFactory.Txt(hud, "GamePoint", "", UIFonts.Display, 28, UITheme.Gold, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -138), new Vector2(600, 38));
            UIFactory.Outline(gamePointTxt, UITheme.ForestDark, 2f);
            UIFactory.Shadow(gamePointTxt, 2, -3, 0.45f);

            // spin call-out chip (top-left, under the arena chip): title + spin direction/RPM/behaviour
            spinChipRt = UIFactory.NewRect("SpinCallout", hud);
            spinChipRt.Pin(UIFactory.TL, UIFactory.TL, new Vector2(22, -84), new Vector2(640, 62));
            spinChipGroup = UIFactory.Group(spinChipRt.gameObject, false);
            spinChipGroup.alpha = 0f; spinChipGroup.blocksRaycasts = false; spinChipGroup.interactable = false;
            var spinBg = UIFactory.Img(spinChipRt, "Bg", "UI/ui_chip_dark", Color.white, UIFactory.TL, UIFactory.TL, Vector2.zero, new Vector2(640, 62), true);
            spinBg.raycastTarget = false;
            var spinStripe = UIFactory.Img(spinChipRt, "Stripe", "UI/ui_r12", UITheme.Gold, UIFactory.TL, UIFactory.C, new Vector2(0, -31), new Vector2(7, 42), true);
            spinStripe.raycastTarget = false;
            spinChipIconBg = UIFactory.Img(spinChipRt, "Orb", "UI/ui_orb_cream", Color.white, UIFactory.TL, UIFactory.C, new Vector2(10, 0), new Vector2(46, 46));
            spinChipIconBg.raycastTarget = false;
            spinChipIcon = UIFactory.Txt(spinChipIconBg.transform, "Ic", Ico.rotate_right, UIFonts.Icon, 27, UITheme.Ink, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(46, 46));
            spinChipTitle = UIFactory.Txt(spinChipRt, "Title", "YOUR TOPSPIN LOOP", UIFonts.BodyBold, 18, UITheme.TextOnDark, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(66, 6), new Vector2(300, 26));
            spinChipSub = UIFactory.Txt(spinChipRt, "Sub", "HEAVY TOPSPIN · 3,000 RPM · DIPS & KICKS FORWARD", UIFonts.BodyBold, 14, UITheme.TextOnDarkMuted, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(66, 31), new Vector2(560, 24));
            _ = spinStripe;

            // momentum panel bottom-left
            heatRt = UIFactory.NewRect("HeatPanel", hud);
            heatRt.Pin(UIFactory.BL, UIFactory.BL, new Vector2(26, 24), new Vector2(454, 114));
            var hbg = UIFactory.Img(heatRt, "Bg", "UI/ui_card_dark", Color.white, UIFactory.TL, UIFactory.TL, Vector2.zero, new Vector2(454, 114), true);
            hbg.raycastTarget = false;
            heatBarGlow = UIFactory.Img(heatRt, "BarGlow", "UI/ui_glow", new Color(1f, 0.8f, 0.32f, 0f), UIFactory.TL, UIFactory.TL, new Vector2(62, 20), new Vector2(380, 74));
            heatIconBg = UIFactory.Img(heatRt, "IconBg", "UI/ui_orb_gold", Color.white, UIFactory.TL, UIFactory.TL, new Vector2(16, 29), new Vector2(56, 56));
            heatIcon = UIFactory.Txt(heatIconBg.transform, "Ic", Ico.bolt, UIFonts.Icon, 34, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(56, 56));
            heatTitle = UIFactory.Txt(heatRt, "Title", "HIGH GEAR", UIFonts.Display, 27, UITheme.TextOnDark, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(82, 9), new Vector2(230, 36));
            heatState = UIFactory.Txt(heatRt, "State", "KEEP THE RALLY ALIVE", UIFonts.BodyBold, 15, UITheme.TextOnDarkMuted, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(84, 82), new Vector2(320, 22));
            heatPct = UIFactory.Txt(heatRt, "Pct", "0%", UIFonts.Num, 27, UITheme.Gold, TextAnchor.MiddleRight, UIFactory.TR, UIFactory.TR, new Vector2(-20, 10), new Vector2(100, 34));
            var barBg = UIFactory.Art(heatRt, "BarBg", "UI/ui_bar_bg", UIFactory.TL, UIFactory.TL, new Vector2(84, 48), new Vector2(350, 26));
            heatFill = UIFactory.Art(barBg.transform, "Fill", "UI/ui_bar_fill", UIFactory.TL, UIFactory.TL, new Vector2(3, 3), new Vector2(10, 20));
            heatFill.raycastTarget = false;

            // control hints bottom-center
            hintRt = UIFactory.NewRect("Hints", hud);
            hintRt.Pin(UIFactory.BC, UIFactory.BC, new Vector2(0, 24), new Vector2(940, 42));
            hintGroup = UIFactory.Group(hintRt.gameObject, false);
            var hintBg = UIFactory.Img(hintRt, "Bg", "UI/ui_chip_dark", Color.white, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(940, 44), true);
            hintBg.raycastTarget = false;
            hintTxt = UIFactory.Txt(hintRt, "Txt", "TAP = DROP SHOT  ·  SWIPE ↑ = TOPSPIN  ·  SWIPE ↓ = CHOP  ·  SWIPE ← → = DRIVE  ·  SMASH WHEN GOLD", UIFonts.BodyBold, 15, UITheme.TextOnDark, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(920, 38));

            // gesture intent chip: instant confirmation of the shot, direction and depth your flick registered
            intentRt = UIFactory.NewRect("ShotIntent", hud);
            intentRt.Pin(UIFactory.BC, UIFactory.BC, new Vector2(0, 82), new Vector2(560, 54));
            intentGroup = UIFactory.Group(intentRt.gameObject, false);
            intentGroup.alpha = 0f; intentGroup.blocksRaycasts = false; intentGroup.interactable = false;
            var intentBg = UIFactory.Img(intentRt, "Bg", "UI/ui_card_dark", Color.white, UIFactory.TL, UIFactory.TL, Vector2.zero, new Vector2(560, 54), true);
            intentBg.raycastTarget = false;
            intentIconBg = UIFactory.Img(intentRt, "Orb", "UI/ui_orb_cream", Color.white, UIFactory.TL, UIFactory.C, new Vector2(10, -27), new Vector2(40, 40));
            intentIconBg.raycastTarget = false;
            intentIcon = UIFactory.Txt(intentIconBg.transform, "Ic", Ico.swipe, UIFonts.Icon, 24, UITheme.Ink, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(40, 40));
            intentTitle = UIFactory.Txt(intentRt, "Title", "TOPSPIN LOOP", UIFonts.BodyBold, 18, UITheme.TextOnDark, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(60, 6), new Vector2(290, 24));
            intentSub = UIFactory.Txt(intentRt, "Sub", "AIM LEFT · DEEP", UIFonts.BodyBold, 15, UITheme.Gold, TextAnchor.MiddleRight, UIFactory.TR, UIFactory.TR, new Vector2(-16, 7), new Vector2(230, 22));

            // smash button bottom-right
            smashRt = UIFactory.NewRect("SmashArea", hud);
            smashRt.Pin(UIFactory.BR, UIFactory.BR, new Vector2(-26, 22), new Vector2(210, 214));
            smashGlow = UIFactory.Img(smashRt, "Glow", "UI/ui_glow", new Color(1f, 0.80f, 0.34f, 0f), UIFactory.C, UIFactory.C, new Vector2(0, 16), new Vector2(260, 260));
            smashBtn = UIFactory.Btn(smashRt, "SmashBtn", "UI/ui_orb_gold", Color.white, UIFactory.C, UIFactory.C, new Vector2(0, 20), new Vector2(140, 140), () => app.OnSmashButton(), 1.06f);
            smashBg = smashBtn.GetComponent<Image>();
            smashCooldown = UIFactory.Img(smashBtn.transform, "Cooldown", "UI/ui_circle", new Color(0.04f, 0.12f, 0.10f, 0.60f), UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(134, 134));
            smashCooldown.type = Image.Type.Filled; smashCooldown.fillMethod = Image.FillMethod.Radial360; smashCooldown.fillOrigin = (int)Image.Origin360.Top; smashCooldown.fillClockwise = false; smashCooldown.fillAmount = 0f;
            smashIcon = UIFactory.Txt(smashBtn.transform, "Icon", Ico.flash_on, UIFonts.Icon, 50, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, new Vector2(0, 14), new Vector2(64, 64));
            smashLabel = UIFactory.Txt(smashBtn.transform, "Label", "SMASH", UIFonts.Display, 24, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, new Vector2(0, -38), new Vector2(140, 32));
            smashSub = UIFactory.Txt(smashRt, "Sub", "SPACE / TAP", UIFonts.BodyBold, 15, UITheme.TextOnDark, TextAnchor.MiddleCenter, UIFactory.BC, UIFactory.BC, new Vector2(0, 10), new Vector2(200, 24));
            UIFactory.Shadow(smashSub, 1, -2, 0.55f);

            // serve tray (visible while the player serves)
            serveTrayRt = UIFactory.NewRect("ServeTray", hud);
            serveTrayRt.Pin(UIFactory.BC, UIFactory.BC, new Vector2(0, 76), new Vector2(956, 138));
            serveTrayGroup = UIFactory.Group(serveTrayRt.gameObject, true);
            var trayBg = UIFactory.Img(serveTrayRt, "Bg", "UI/ui_card_dark", Color.white, UIFactory.TL, UIFactory.TL, Vector2.zero, new Vector2(956, 138), true);
            trayBg.raycastTarget = false;
            serveTrayTitle = UIFactory.Txt(serveTrayRt, "Title", "YOUR SERVE  ·  PICK YOUR SPIN", UIFonts.BodyBold, 16, UITheme.Gold, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(18, 6), new Vector2(500, 24));
            serveTrayHint = UIFactory.Txt(serveTrayRt, "Hint", "TAP A CARD  ·  KEYS 1–6 / Z X", UIFonts.BodyBold, 14, UITheme.TextOnDarkMuted, TextAnchor.MiddleRight, UIFactory.TR, UIFactory.TR, new Vector2(-18, 7), new Vector2(420, 22));
            for (int i = 0; i < ServeCatalog.Count; i++)
            {
                var def = ServeCatalog.Get(i);
                int copy = i;
                var b = UIFactory.Btn(serveTrayRt, "ServeChip" + i, "UI/ui_chip", Color.white, UIFactory.TL, UIFactory.TL, new Vector2(12 + i * 156, 34), new Vector2(150, 94), null, 1.035f);
                b.onClick.AddListener(() => { if (app.match != null) app.match.SelectServe(copy); });
                var sc = new ServeChip { index = i, btn = b, bg = b.GetComponent<Image>(), rt = b.GetComponent<RectTransform>() };
                sc.icon = UIFactory.Txt(b.transform, "Ic", def.icon, UIFonts.Icon, 21, UITheme.White, TextAnchor.MiddleCenter, UIFactory.TL, UIFactory.TL, new Vector2(8, 7), new Vector2(24, 24));
                sc.key = UIFactory.Txt(b.transform, "Key", (i + 1).ToString(), UIFonts.BodyBold, 13, UITheme.Muted, TextAnchor.MiddleRight, UIFactory.TR, UIFactory.TR, new Vector2(-10, 8), new Vector2(26, 20));
                sc.name = UIFactory.Txt(b.transform, "Name", def.shortName, UIFonts.BodyBold, 16, UITheme.Ink, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -38), new Vector2(144, 24));
                sc.spin = UIFactory.Txt(b.transform, "Spin", def.spinShort, UIFonts.BodyBold, 12, UITheme.Muted, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -63), new Vector2(144, 20));
                serveChips.Add(sc);
            }

            // rival serve prompt chip
            servePromptRt = UIFactory.NewRect("ServePrompt", hud);
            servePromptRt.Pin(UIFactory.BC, UIFactory.BC, new Vector2(0, 92), new Vector2(560, 60));
            servePromptGroup = UIFactory.Group(servePromptRt.gameObject, false);
            var pbg = UIFactory.Img(servePromptRt, "Bg", "UI/ui_chip_dark", Color.white, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(560, 60), true);
            pbg.raycastTarget = false;
            servePrompt = UIFactory.Txt(servePromptRt, "Txt", "RIVAL SERVING", UIFonts.BodyBold, 21, UITheme.Gold, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(540, 48));
        }

        // ==================================================================
        // BANNERS
        // ==================================================================
        void BuildBanner()
        {
            bannerRt = UIFactory.NewRect("Banner", root);
            bannerRt.Pin(UIFactory.TC, UIFactory.TC, new Vector2(0, -158), new Vector2(860, 178));
            bannerGroup = UIFactory.Group(bannerRt.gameObject, false);
            bannerGroup.alpha = 0f; bannerGroup.blocksRaycasts = false; bannerGroup.interactable = false;
            bannerPlate = UIFactory.Img(bannerRt, "Plate", "UI/ui_card_dark", Color.white, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(860, 178), true);
            bannerLine = UIFactory.Txt(bannerRt, "Chip", "●", UIFonts.Icon, 20, UITheme.Gold, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -8), new Vector2(60, 24));
            bannerTitle = UIFactory.Txt(bannerRt, "Title", "POINT", UIFonts.Display, 78, UITheme.Gold, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -24), new Vector2(860, 96));
            bannerTitleRt = bannerTitle.rectTransform;
            bannerTitleRt.pivot = new Vector2(0.5f, 0.5f); bannerTitleRt.anchoredPosition = new Vector2(0, -64);
            UIFactory.Shadow(bannerTitle, 3, -4, 0.45f);
            bannerSub = UIFactory.Txt(bannerRt, "Sub", "", UIFonts.BodyBold, 24, UITheme.TextOnDark, TextAnchor.MiddleCenter, UIFactory.BC, UIFactory.BC, new Vector2(0, 20), new Vector2(800, 34));

            smallRt = UIFactory.NewRect("SmallNote", root);
            smallRt.Pin(new Vector2(0.5f, 0.44f), new Vector2(0.5f, 0.44f), Vector2.zero, new Vector2(420, 58));
            smallGroup = UIFactory.Group(smallRt.gameObject, false);
            smallGroup.alpha = 0f; smallGroup.blocksRaycasts = false;
            smallBg = UIFactory.Img(smallRt, "Bg", "UI/ui_chip_gold", Color.white, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(420, 58), true);
            smallBgRt = smallBg.rectTransform;
            smallTxt = UIFactory.Txt(smallRt, "Txt", "PERFECT!", UIFonts.Display, 28, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(410, 48));
        }

        // ==================================================================
        // INTRO CARDS
        // ==================================================================
        void BuildIntro()
        {
            introRoot = UIFactory.NewRect("Intro", root);
            introRoot.Stretch();
            introGroup = UIFactory.Group(introRoot.gameObject, false);
            UIFactory.ImgFull(introRoot, "Bg", null, new Color(0.035f, 0.09f, 0.075f, 0.62f), true);
            var topWash = UIFactory.ImgFull(introRoot, "Wash", "UI/ui_bottom_wash", new Color(0.03f, 0.08f, 0.065f, 0.55f)); topWash.rectTransform.localScale = new Vector3(1, -1, 1);

            // left player card
            introLeft = UIFactory.NewRect("Left", introRoot);
            introLeft.Pin(UIFactory.C, UIFactory.C, new Vector2(-450, -8), new Vector2(440, 448));
            var lbg = introLeft.gameObject.AddComponent<Image>(); lbg.sprite = UIFactory.S("UI/ui_card"); lbg.type = Image.Type.Sliced; lbg.color = Color.white;
            UIFactory.Txt(introLeft, "Tag", "PLAYER", UIFonts.BodyBold, 18, UITheme.ForestMid, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -24), new Vector2(300, 26));
            UIFactory.Img(introLeft, "Emblem", "UI/brand_emblem", Color.white, UIFactory.TC, UIFactory.TC, new Vector2(0, -82), new Vector2(136, 136));
            introPlayerName = UIFactory.Txt(introLeft, "Name", "ACE", UIFonts.Display, 58, UITheme.Ink, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -194), new Vector2(400, 68));
            introPlayerSub = UIFactory.Txt(introLeft, "Sub", "TEAM CHOPPERS  ·  YOU", UIFonts.BodyBold, 22, UITheme.ForestMid, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -264), new Vector2(400, 32));
            UIFactory.Txt(introLeft, "Rating", "ROAD TO HIGH  ·  NATURAL TOUR", UIFonts.BodySemi, 18, UITheme.Muted, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -304), new Vector2(400, 28));
            UIFactory.Img(introLeft, "DotLine", null, new Color(0.85f, 0.80f, 0.70f, 1f), UIFactory.TC, UIFactory.TC, new Vector2(0, -344), new Vector2(260, 2));

            // right rival card
            introRight = UIFactory.NewRect("Right", introRoot);
            introRight.Pin(UIFactory.C, UIFactory.C, new Vector2(450, -8), new Vector2(440, 448));
            var rbg = introRight.gameObject.AddComponent<Image>(); rbg.sprite = UIFactory.S("UI/ui_card"); rbg.type = Image.Type.Sliced; rbg.color = Color.white;
            UIFactory.Txt(introRight, "Tag", "RIVAL", UIFonts.BodyBold, 18, UITheme.Coral, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -24), new Vector2(300, 26));
            var flagFrame = UIFactory.Img(introRight, "FlagFrame", "UI/ui_r24", new Color(0.95f, 0.91f, 0.82f, 1f), UIFactory.TC, UIFactory.TC, new Vector2(0, -100), new Vector2(178, 120), true);
            introFlag = UIFactory.Img(flagFrame.transform, "Flag", "UI/flag_jpn", Color.white, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(140, 92));
            introOppName = UIFactory.Txt(introRight, "Name", "RIKU TANAKA", UIFonts.Display, 42, UITheme.Ink, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -202), new Vector2(420, 56));
            introOppNick = UIFactory.Txt(introRight, "Nick", "\"THE SPARK\"", UIFonts.BodyBold, 24, UITheme.ForestMid, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -250), new Vector2(400, 32));
            introOppRating = UIFactory.Txt(introRight, "Rating", "OVERALL 62  ·  JAPAN", UIFonts.BodyBold, 20, UITheme.Muted, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -288), new Vector2(400, 30));
            introOppStyle = UIFactory.Txt(introRight, "Style", "", UIFonts.BodySemi, 18, UITheme.InkSoft, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -336), new Vector2(380, 48), true);

            // centre VS orb
            introVs = UIFactory.NewRect("VsOrb", introRoot);
            introVs.Pin(UIFactory.C, UIFactory.C, new Vector2(0, 0), new Vector2(160, 160));
            var orb = introVs.gameObject.AddComponent<Image>(); orb.sprite = UIFactory.S("UI/ui_orb_gold");
            UIFactory.Txt(introVs, "VS", "VS", UIFonts.Display, 48, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, new Vector2(0, -2), new Vector2(120, 70));
            introtop();
            void introtop()
            {
                var chip = UIFactory.Art(introRoot, "ArenaChip", "UI/ui_chip_dark", UIFactory.TC, UIFactory.TC, new Vector2(0, -62), new Vector2(680, 62));
                introArena = UIFactory.Txt(chip.transform, "Txt", "MEADOW CLUB · SURREY", UIFonts.BodyBold, 24, UITheme.Gold, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(650, 46));
                var fmt = UIFactory.Art(introRoot, "FmtChip", "UI/ui_chip_dark", UIFactory.BC, UIFactory.BC, new Vector2(0, 102), new Vector2(700, 58));
                introFmt = UIFactory.Txt(fmt.transform, "Txt", "EXHIBITION · FIRST TO 11 · BEST OF 3", UIFonts.BodyBold, 21, UITheme.TextOnDark, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(670, 44));
            }
        }

        // ==================================================================
        // PAUSE
        // ==================================================================
        void BuildPause()
        {
            pauseRoot = UIFactory.NewRect("Pause", root);
            pauseRoot.Stretch();
            pauseGroup = UIFactory.Group(pauseRoot.gameObject, true);
            UIFactory.ImgFull(pauseRoot, "Dim", null, new Color(0.035f, 0.09f, 0.075f, 0.72f), true);
            var panel = UIFactory.NewRect("Panel", pauseRoot);
            panel.Pin(UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(580, 668));
            var bg = panel.gameObject.AddComponent<Image>(); bg.sprite = UIFactory.S("UI/ui_card"); bg.type = Image.Type.Sliced; bg.color = Color.white;
            UIFactory.Txt(panel, "Tag", "MATCH PAUSED", UIFonts.BodyBold, 20, UITheme.ForestMid, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -34), new Vector2(500, 28));
            UIFactory.Txt(panel, "Title", "PAUSED", UIFonts.Display, 76, UITheme.Ink, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -56), new Vector2(520, 90));
            UIFactory.Img(panel, "Accent", "UI/ui_chip_gold", Color.white, UIFactory.TC, UIFactory.TC, new Vector2(0, -146), new Vector2(140, 16));
            UIFactory.Txt(panel, "Sub", "Take a breath. The rally can wait.", UIFonts.BodySemi, 22, UITheme.Muted, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -172), new Vector2(500, 32));
            MakePanelButton(panel, "Btn_RESUME", "RESUME", Ico.play_arrow, "UI/ui_btn_gold", new Vector2(0, -216), new Vector2(456, 84), UITheme.GoldText, () => app.TogglePause());
            MakePanelButton(panel, "Btn_RESTART MATCH", "RESTART MATCH", Ico.refresh, "UI/ui_btn_teal", new Vector2(0, -314), new Vector2(456, 78), UITheme.White, () => app.Rematch());
            MakePanelButton(panel, "Btn_QUIT TO MENU", "QUIT TO MENU", Ico.exit_to_app, "UI/ui_btn_coral", new Vector2(0, -404), new Vector2(456, 78), UITheme.White, () => app.QuitToMenu());
            UIFactory.Txt(panel, "Hint", "Press ESC to resume", UIFonts.BodyBold, 18, UITheme.Muted, TextAnchor.MiddleCenter, UIFactory.BC, UIFactory.BC, new Vector2(0, 28), new Vector2(460, 26));
        }

        Button MakePanelButton(Transform parent, string name, string label, string icon, string sprite, Vector2 pos, Vector2 size, Color textCol, UnityEngine.Events.UnityAction onClick)
        {
            var b = UIFactory.ArtBtn(parent, name, sprite, UIFactory.TC, UIFactory.TC, pos, size, onClick, 1.03f);
            UIFactory.Txt(b.transform, "Ic", icon, UIFonts.Icon, 31, textCol, TextAnchor.MiddleLeft, UIFactory.ML, UIFactory.C, new Vector2(30, 0), new Vector2(36, 40));
            UIFactory.Txt(b.transform, "Label", label, UIFonts.Display, 31, textCol, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, new Vector2(12, 0), new Vector2(380, 46));
            return b;
        }

        // ==================================================================
        // RESULT
        // ==================================================================
        void BuildResult()
        {
            resultRoot = UIFactory.NewRect("Result", root);
            resultRoot.Stretch();
            resultGroup = UIFactory.Group(resultRoot.gameObject, true); resultGroup.alpha = 0f;
            UIFactory.ImgFull(resultRoot, "Dim", null, new Color(0.035f, 0.085f, 0.07f, 0.66f), true);
            resPanel = UIFactory.NewRect("Content", resultRoot);
            resPanel.Pin(UIFactory.C, UIFactory.C, new Vector2(0, 4), new Vector2(1060, 956));
            var bg = resPanel.gameObject.AddComponent<Image>(); bg.sprite = UIFactory.S("UI/ui_card"); bg.type = Image.Type.Sliced; bg.color = Color.white;
            resTag = UIFactory.Txt(resPanel, "Tag", "MATCH COMPLETE", UIFonts.BodyBold, 19, UITheme.ForestMid, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -24), new Vector2(600, 26));
            resTitle = UIFactory.Txt(resPanel, "Title", "VICTORY", UIFonts.Display, 120, UITheme.Gold, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -48), new Vector2(1000, 128));
            resTitle.rectTransform.pivot = new Vector2(0.5f, 0.5f); resTitle.rectTransform.anchoredPosition = new Vector2(0, -108);
            UIFactory.Outline(resTitle, UITheme.Forest, 3.5f); UIFactory.Shadow(resTitle, 5, -7, 0.35f, UITheme.ForestDark);
            resSub = UIFactory.Txt(resPanel, "Sub", "A statement win on the natural court.", UIFonts.BodySemi, 22, UITheme.InkSoft, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -172), new Vector2(980, 32));
            resScore = UIFactory.Txt(resPanel, "Score", "2 – 0", UIFonts.Display, 38, UITheme.ForestMid, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -200), new Vector2(500, 44));

            var panel = UIFactory.NewRect("Stats", resPanel);
            panel.Pin(UIFactory.TL, UIFactory.TL, new Vector2(50, 252), new Vector2(960, 252));
            var pbg = panel.gameObject.AddComponent<Image>(); pbg.sprite = UIFactory.S("UI/ui_r24"); pbg.type = Image.Type.Sliced; pbg.color = new Color(0.955f, 0.925f, 0.850f, 1f); pbg.raycastTarget = false;
            string[] labels = { "WINNERS", "SMASHES", "ACES", "LONGEST RALLY", "TOP BALL SPEED", "PERFECT HITS" };
            string[] icons = { Ico.emoji_events, Ico.flash_on, Ico.sports_tennis, Ico.timer, Ico.speed, Ico.auto_awesome };
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3, row = i / 3;
                Vector2 pos = new Vector2(14 + col * 312, 14 + row * 116);
                var cell = UIFactory.Img(panel, "Cell" + i, "UI/ui_card", Color.white, UIFactory.TL, UIFactory.TL, pos, new Vector2(304, 106), true);
                var icBg = UIFactory.Img(cell.transform, "IcBg", "UI/ui_orb_teal", Color.white, UIFactory.TL, UIFactory.TL, new Vector2(14, 16), new Vector2(40, 40));
                UIFactory.Txt(icBg.transform, "Ic", icons[i], UIFonts.Icon, 23, UITheme.White, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(40, 40));
                UIFactory.Txt(cell.transform, "Label", labels[i], UIFonts.BodyBold, 15, UITheme.Muted, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(64, 14), new Vector2(230, 22));
                var val = UIFactory.Txt(cell.transform, "Val", "0", UIFonts.Display, 38, UITheme.Ink, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(64, 38), new Vector2(230, 54));
                resStatValues.Add(val);
            }

            resReward = UIFactory.Txt(resPanel, "Reward", "+ 0 COINS", UIFonts.Display, 36, UITheme.GoldDark, TextAnchor.MiddleRight, UIFactory.TR, UIFactory.TR, new Vector2(-64, 538), new Vector2(420, 46));
            resStarsLabel = UIFactory.Txt(resPanel, "StarLbl", "", UIFonts.BodyBold, 20, UITheme.Muted, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(242, 558), new Vector2(360, 30));
            for (int i = 0; i < 3; i++)
            {
                var st = UIFactory.Txt(resPanel, "Star" + i, Ico.star, UIFonts.Icon, 54, new Color(0.85f, 0.80f, 0.70f, 1f), TextAnchor.MiddleCenter, UIFactory.TL, UIFactory.TL, new Vector2(58 + i * 58, 542), new Vector2(56, 56));
                resStarIcons.Add(st);
            }
            resNext = UIFactory.Txt(resPanel, "Next", "", UIFonts.BodyBold, 22, UITheme.ForestMid, TextAnchor.MiddleCenter, UIFactory.TC, UIFactory.TC, new Vector2(0, -632), new Vector2(980, 34));

            // buttons row
            var btnCont = UIFactory.ArtBtn(resPanel, "ContinueBtn", "UI/ui_btn_gold", UIFactory.TL, UIFactory.TL, new Vector2(54, 834), new Vector2(414, 84), () => app.ContinueAfterMatch(), 1.03f);
            UIFactory.Txt(btnCont.transform, "Ic", Ico.play_arrow, UIFonts.Icon, 32, UITheme.GoldText, TextAnchor.MiddleLeft, UIFactory.ML, UIFactory.C, new Vector2(32, 0), new Vector2(36, 40));
            resContinueLabel = UIFactory.Txt(btnCont.transform, "Label", "CONTINUE", UIFonts.Display, 34, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, new Vector2(16, 0), new Vector2(330, 48));
            resContinueBtn = btnCont;
            var btnRematch = UIFactory.ArtBtn(resPanel, "RematchBtn", "UI/ui_btn_teal", UIFactory.TL, UIFactory.TL, new Vector2(486, 834), new Vector2(298, 84), () => app.Rematch(), 1.03f);
            UIFactory.Txt(btnRematch.transform, "Ic", Ico.refresh, UIFonts.Icon, 29, UITheme.White, TextAnchor.MiddleLeft, UIFactory.ML, UIFactory.C, new Vector2(24, 0), new Vector2(32, 38));
            UIFactory.Txt(btnRematch.transform, "Label", "REMATCH", UIFonts.Display, 31, UITheme.White, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, new Vector2(14, 0), new Vector2(240, 46));
            var btnMenu = UIFactory.ArtBtn(resPanel, "MenuBtn", "UI/ui_btn_forest", UIFactory.TL, UIFactory.TL, new Vector2(802, 834), new Vector2(204, 84), () => app.QuitToMenu(), 1.03f);
            UIFactory.Txt(btnMenu.transform, "Ic", Ico.home, UIFonts.Icon, 28, UITheme.TextOnDark, TextAnchor.MiddleLeft, UIFactory.ML, UIFactory.C, new Vector2(20, 0), new Vector2(30, 38));
            UIFactory.Txt(btnMenu.transform, "Label", "MENU", UIFonts.Display, 29, UITheme.TextOnDark, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, new Vector2(14, 0), new Vector2(150, 46));
            _ = bannerPlate; _ = smallBgRt;
        }

        // ==================================================================
        // PUBLIC API
        // ==================================================================
        public void ShowForMatch(OpponentDef opp, ArenaDef arena, bool career, int neededGames)
        {
            visible = true;
            root.gameObject.SetActive(true);
            hudGroup.alpha = 1f; hudGroup.interactable = true; hudGroup.blocksRaycasts = true;
            hud.gameObject.SetActive(false);
            introRoot.gameObject.SetActive(true); introOn = true; introT = 0f; introGroup.alpha = 1f;
            pauseRoot.gameObject.SetActive(false); pausedState = false;
            resultRoot.gameObject.SetActive(false); resultGroup.alpha = 0f; resultT = 0f;
            bannerGroup.alpha = 0f; bannerT = 99f; smallGroup.alpha = 0f; smallT = 99f;
            serveTrayGroup.alpha = 0f; servePromptGroup.alpha = 0f;
            spinChipGroup.alpha = 0f; spinChipT = 99f; lastSpinSeq = -1; hintShowT = 0f; hintGroup.alpha = 0f;
            if (intentGroup != null) { intentGroup.alpha = 0f; intentT = 99f; } lastIntentSeq = -1;
            hudT = 0f; lastResult = null; lastPScore = -1; lastAScore = -1; pPop = aPop = 0f; heatShown = 0f;
            pName.text = "ACE"; pSub.text = "YOU · TEAM CHOPPERS";
            aName.text = opp.name; aSub.text = $"RIVAL · {opp.rating} OVR"; aFlag.sprite = UIFactory.S("UI/" + opp.flag);
            arenaTag.text = $"{arena.name} · {arena.city}";
            Color ac = Color.Lerp(opp.Paddle.accent, UITheme.Coral, 0.35f); ac.a = 1f;
            rightAccent.color = ac;
            matchInfo.text = $"GAME 1 · BEST OF {neededGames * 2 - 1}";
            serverTxt.text = ""; gamePointTxt.text = "";
            // intro
            introArena.text = $"{arena.name}  ·  {arena.city}";
            introFmt.text = $"{(career ? "ROAD TO HIGH" : "QUICK MATCH")}  ·  FIRST TO 11  ·  BEST OF {neededGames * 2 - 1}";
            introFlag.sprite = UIFactory.S("UI/" + opp.flag);
            introOppName.text = opp.name;
            introOppNick.text = $"\"{opp.nickname}\"";
            introOppRating.text = $"OVERALL {opp.rating}  ·  {opp.country}";
            introOppStyle.text = opp.style;
            pScore.text = "0"; aScore.text = "0"; pScore.color = UITheme.Ink; aScore.color = UITheme.Ink;
            UpdatePips(0, 0, neededGames);
            for (int i = 0; i < 3; i++) resStarIcons[i].gameObject.SetActive(false);
            for (int i = 0; i < serveChips.Count; i++)
            {
                serveChips[i].bg.sprite = UIFactory.S("UI/ui_chip"); serveChips[i].bg.color = Color.white; serveChips[i].lift = 0f;
            }
        }

        public void Hide()
        {
            visible = false;
            if (root != null) root.gameObject.SetActive(false);
        }

        public void SetPaused(bool p)
        {
            pausedState = p;
            if (pauseRoot != null) pauseRoot.gameObject.SetActive(p);
        }

        public void OnPoint(int winner, string title, string sub)
        {
            Color c = winner == 0 ? (title == "WINNER!" || title == "ACE!" ? UITheme.Gold : UITheme.TextOnDark) : UITheme.Coral;
            ShowBanner(title, sub, c, 1.35f);
        }

        public void OnNotice(string title, string sub)
        {
            Color c = UITheme.Gold;
            if (title.StartsWith("LET")) c = UITheme.Teal;
            else if (title == "HIGH GEAR OVER") c = new Color(0.80f, 0.86f, 0.82f);
            else if (title.StartsWith("GAME")) c = title.EndsWith("!") ? UITheme.Gold : UITheme.Coral;
            else if (title == "HIGH GEAR!") c = UITheme.Gold;
            ShowBanner(title, sub, c, title == "HIGH GEAR!" ? 1.20f : 1.45f);
        }

        public void OnSmallNote(string text)
        {
            smallT = 0f; smallTxt.text = text;
            float w = Mathf.Clamp(smallTxt.preferredWidth + 72f, 230f, 560f);
            smallRt.sizeDelta = new Vector2(w, 58); smallBgRt.sizeDelta = new Vector2(w, 58);
            smallTxt.rectTransform.sizeDelta = new Vector2(w - 20, 48);
        }

        public void ShowBanner(string title, string sub, Color col, float dur = 1.5f)
        {
            bannerTitle.text = title; bannerSub.text = sub; bannerTitle.color = col; bannerLine.color = col;
            bannerT = 0f; bannerDur = dur;
        }

        public void OnMatchEnd(MatchResult res)
        {
            lastResult = res; resultT = 0f;
            resultRoot.gameObject.SetActive(true); resultGroup.alpha = 0f;
            resTag.text = res.career ? (res.won ? "ROAD TO HIGH  ·  MATCH WON" : "ROAD TO HIGH  ·  MATCH LOST") : "QUICK MATCH  ·  COMPLETE";
            resContinueLabel.text = res.career && res.won && !res.unlockedNext && res.opp.careerOrder == GameData.CareerCount - 1 ? "CAREER" : "CONTINUE";
            resTitle.text = res.won ? "VICTORY" : "DEFEAT";
            resTitle.color = res.won ? UITheme.Gold : UITheme.Coral;
            resSub.text = res.won ? (res.career ? "The Road to High just got a little shorter. Brilliant table tennis!" : "A statement win on the natural court.") : "So close. Change your spin, move your feet and take the rematch.";
            resScore.text = $"{res.playerGames} – {res.aiGames}";
            resStatValues[0].text = res.winners.ToString();
            resStatValues[1].text = res.smashes.ToString();
            resStatValues[2].text = res.aces.ToString();
            resStatValues[3].text = res.maxRally + " hits";
            resStatValues[4].text = res.topSpeed.ToString("0.0") + " m/s";
            resStatValues[5].text = res.perfects.ToString();
            resReward.text = $"+ {res.coins:N0} COINS";
            resReward.color = res.won ? UITheme.GoldDark : UITheme.Muted;
            bool showStars = res.career;
            for (int i = 0; i < 3; i++)
            {
                resStarIcons[i].gameObject.SetActive(showStars);
                bool on = showStars && i < res.stars;
                resStarIcons[i].color = on ? UITheme.Gold : new Color(0.85f, 0.80f, 0.70f, 1f);
            }
            resStarsLabel.text = showStars ? (res.won ? (res.stars == 3 ? "FLAWLESS VICTORY" : "MATCH RATING") : "NO STARS EARNED") : "EXHIBITION MATCH";
            if (res.unlockedNext)
            {
                resNext.text = string.IsNullOrEmpty(res.nextOpponentName) ? "CAREER COMPLETE — You are the champion of Table Tennis Choppers!" : $"NEXT UP  ·  vs {res.nextOpponentName}";
                resNext.color = UITheme.ForestMid;
            }
            else if (res.career && res.won && res.opp.careerOrder == GameData.CareerCount - 1)
            {
                resNext.text = "CAREER COMPLETE — You are the champion of Table Tennis Choppers!";
                resNext.color = UITheme.GoldDark;
            }
            else if (res.career && !res.won)
            {
                resNext.text = "No progress lost — rematch when you're ready.";
                resNext.color = UITheme.Muted;
            }
            else { resNext.text = ""; }
            hud.gameObject.SetActive(false);
            pauseRoot.gameObject.SetActive(false);
            introRoot.gameObject.SetActive(false); introOn = false;
        }

        // ==================================================================
        // per-frame
        // ==================================================================
        void Update()
        {
            if (!visible) return;
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;

            if (introOn)
            {
                introT += dt;
                if (mc.phase != MatchController.Phase.Intro && introT > 0.8f) introT = Mathf.Max(introT, 1.55f);
                float inK = Mathf.Clamp01(introT / 0.42f);
                float outK = Mathf.Clamp01((introT - 1.48f) / 0.40f);
                float e = 1f - Mathf.Pow(1f - inK, 3f);
                introLeft.anchoredPosition = new Vector2(Mathf.Lerp(-820, -450, e), -8);
                introRight.anchoredPosition = new Vector2(Mathf.Lerp(820, 450, e), -8);
                introLeft.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-5f, 0f, e));
                introRight.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(5f, 0f, e));
                float vsK = Mathf.Clamp01((introT - 0.10f) / 0.30f);
                float vsE = 1f - Mathf.Pow(1f - vsK, 3f);
                float vsScale = Mathf.Lerp(0.3f, 1f, vsE) + 0.10f * Mathf.Sin(Mathf.Clamp01(vsK) * Mathf.PI);
                introVs.localScale = Vector3.one * vsScale;
                introVs.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 3.2f) * 4f);
                introGroup.alpha = 1f - outK;
                if (introT >= 1.94f) { introOn = false; introRoot.gameObject.SetActive(false); hud.gameObject.SetActive(true); }
            }

            if (bannerT < 90f)
            {
                bannerT += dt;
                float inK = Mathf.Clamp01(bannerT / 0.20f);
                float outK = Mathf.Clamp01((bannerT - (bannerDur - 0.32f)) / 0.32f);
                float e = 1f - Mathf.Pow(1f - inK, 3f);
                float eb = 1f + 0.10f * Mathf.Sin(Mathf.Clamp01(inK) * Mathf.PI);
                bannerGroup.alpha = Mathf.Min(e, 1f - outK);
                float s = Mathf.Lerp(0.86f, 1f, e) * eb + outK * 0.05f;
                if (bannerTitleRt != null) bannerTitleRt.localScale = Vector3.one * (1f + 0.07f * (1f - e));
                bannerRt.localScale = new Vector3(s, s, 1f);
                bannerRt.anchoredPosition = new Vector2(0, -158 + (1f - e) * 46f - outK * 20f);
                if (bannerT >= bannerDur) { bannerT = 99f; bannerGroup.alpha = 0f; }
            }

            if (smallT < 90f)
            {
                smallT += dt;
                float a = Mathf.Clamp01(smallT / 0.10f) * Mathf.Clamp01((0.85f - smallT) / 0.25f);
                smallGroup.alpha = a;
                smallRt.anchoredPosition = new Vector2(0, smallT * 42f);
                float s = Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(smallT / 0.15f));
                smallRt.localScale = new Vector3(s, s, 1f);
                if (smallT >= 0.88f) { smallT = 99f; smallGroup.alpha = 0f; }
            }

            if (resultRoot != null && resultRoot.gameObject.activeSelf && lastResult != null)
            {
                resultT += dt;
                float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(resultT / 0.36f), 3f);
                resultGroup.alpha = e;
                float s = Mathf.Lerp(0.90f, 1f, e) + 0.015f * Mathf.Sin(Mathf.Clamp01(resultT / 0.36f) * Mathf.PI);
                resPanel.localScale = new Vector3(s, s, 1f);
            }
        }

        void UpdatePips(int pg, int ag, int needed)
        {
            for (int i = 0; i < 3; i++)
            {
                bool show = i < needed;
                pPips[i].gameObject.SetActive(show); aPips[i].gameObject.SetActive(show);
                pPips[i].color = i < pg ? UITheme.ForestMid : new Color(0.84f, 0.79f, 0.68f, 1f);
                aPips[i].color = i < ag ? UITheme.Gold : new Color(0.84f, 0.79f, 0.68f, 1f);
            }
            if (mc != null) matchInfo.text = $"GAME {Mathf.Min(mc.playerGames + mc.aiGames + 1, mc.neededGames * 2 - 1)} · BEST OF {mc.neededGames * 2 - 1}";
        }

        public void UpdateHUD(MatchController m)
        {
            if (!visible || m == null || lastResult != null) return;
            mc = m;
            float t = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;
            hudT += dt;
            if (!hud.gameObject.activeSelf && !introOn) hud.gameObject.SetActive(true);

            // scores + pop animation
            if (lastPScore != m.playerScore) { if (lastPScore >= 0) pPop = 1f; lastPScore = m.playerScore; pScore.text = m.playerScore.ToString(); }
            if (lastAScore != m.aiScore) { if (lastAScore >= 0) aPop = 1f; lastAScore = m.aiScore; aScore.text = m.aiScore.ToString(); }
            pPop = Mathf.MoveTowards(pPop, 0f, dt * 3.4f); aPop = Mathf.MoveTowards(aPop, 0f, dt * 3.4f);
            pScore.rectTransform.localScale = Vector3.one * (1f + 0.24f * Mathf.Sin(pPop * Mathf.PI));
            aScore.rectTransform.localScale = Vector3.one * (1f + 0.24f * Mathf.Sin(aPop * Mathf.PI));
            pScore.color = m.playerScore >= 10 ? UITheme.GoldDark : UITheme.Ink;
            aScore.color = m.aiScore >= 10 ? UITheme.GoldDark : UITheme.Ink;
            UpdatePips(m.playerGames, m.aiGames, m.neededGames);

            // status
            if (m.phase == MatchController.Phase.Rally)
            {
                if (!string.IsNullOrEmpty(m.GamePointText)) { gamePointTxt.text = "● " + m.GamePointText + " ●"; gamePointTxt.color = UITheme.Gold; }
                else if (m.rallyHits >= 3) { gamePointTxt.text = $"RALLY ×{m.rallyHits}"; gamePointTxt.color = UITheme.TextOnDark; }
                else gamePointTxt.text = "";
                serverTxt.text = m.server == 0 ? "YOUR SERVE" : "RIVAL SERVE";
                serverTxt.color = UITheme.GoldDark;
            }
            else if (m.phase == MatchController.Phase.ServeSetup || m.phase == MatchController.Phase.ServeToss)
            {
                serverTxt.text = m.server == 0 ? "YOUR SERVE  ·  PICK YOUR SPIN" : "RIVAL SERVE  ·  " + ServeCatalog.Get((int)m.currentOppServe).name;
                serverTxt.color = UITheme.GoldDark;
                if (!string.IsNullOrEmpty(m.GamePointText)) { gamePointTxt.text = "● " + m.GamePointText + " ●"; gamePointTxt.color = UITheme.Gold; }
                else if (m.playerScore == 10 && m.aiScore == 10) { gamePointTxt.text = "DEUCE"; gamePointTxt.color = UITheme.Gold; }
                else gamePointTxt.text = "";
            }
            else if (m.phase == MatchController.Phase.GameBreak)
            {
                serverTxt.text = "GAME BREAK"; gamePointTxt.text = "";
            }
            else { serverTxt.text = ""; gamePointTxt.text = ""; }
            if (bannerT < 90f) gamePointTxt.text = "";
            float gpPulse = 0.82f + 0.18f * Mathf.Sin(t * 7f);
            if (!string.IsNullOrEmpty(gamePointTxt.text)) { var c = gamePointTxt.color; c.a = gpPulse; gamePointTxt.color = c; }

            // heat / high gear
            float heat01 = Mathf.Clamp01(m.heat / 100f);
            heatShown = Mathf.MoveTowards(heatShown, heat01, dt * 1.6f);
            heatFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(0f, 344f * heatShown), 20f);
            heatFill.color = m.highGear ? Color.Lerp(UITheme.Gold, Color.white, 0.35f + 0.3f * Mathf.Sin(t * 9f)) : Color.white;
            heatPct.text = Mathf.RoundToInt(m.heat) + "%";
            heatPct.color = m.highGear || heat01 >= 1f ? UITheme.Gold : UITheme.TextOnDark;
            if (m.highGear)
            {
                heatState.text = $"SUPERCHARGED  ·  {m.heat / 100f * m.highGearMax:0.0}s";
                heatState.color = UITheme.Gold;
                heatBarGlow.color = new Color(1f, 0.80f, 0.34f, 0.22f + 0.16f * Mathf.Sin(t * 9f));
            }
            else
            {
                heatState.text = heat01 >= 1f ? "HIGH GEAR READY!" : (heat01 > 0.65f ? "ALMOST THERE…" : (m.phase == MatchController.Phase.Rally ? "KEEP THE RALLY ALIVE" : "CHARGE IT UP WITH RALLIES"));
                heatState.color = heat01 >= 1f ? UITheme.Gold : UITheme.TextOnDarkMuted;
                heatBarGlow.color = new Color(1f, 0.80f, 0.34f, heat01 >= 1f ? 0.16f + 0.10f * Mathf.Sin(t * 8f) : 0f);
            }

            // smash / action button
            bool serving = m.IsPlayerServing;
            bool canSmash = m.smashAvailable && m.phase == MatchController.Phase.Rally;
            bool cooling = m.phase == MatchController.Phase.Rally && t < m.smashReadyTime;
            float colPulse = 0.5f + 0.5f * Mathf.Sin(t * 9f);
            if (serving)
            {
                bool tossPhase = m.phase == MatchController.Phase.ServeToss;
                smashBg.sprite = UIFactory.S(tossPhase ? "UI/ui_orb_gold" : "UI/ui_orb_green");
                smashIcon.text = tossPhase ? Ico.bolt : Ico.play_arrow;
                smashLabel.text = tossPhase ? "SERVE!" : "TOSS";
                Color ic = tossPhase ? UITheme.GoldText : UITheme.White;
                smashIcon.color = ic; smashLabel.color = ic;
                smashGlow.color = tossPhase ? new Color(1f, 0.82f, 0.38f, 0.35f + 0.25f * colPulse) : new Color(1f, 1f, 1f, 0f);
                smashCooldown.fillAmount = 0f;
                smashSub.text = tossPhase ? "TAP TO SERVE!" : "TAP TO TOSS";
            }
            else if (canSmash)
            {
                smashBg.sprite = UIFactory.S("UI/ui_orb_gold");
                smashIcon.text = Ico.flash_on; smashIcon.color = UITheme.GoldText;
                smashLabel.text = "SMASH"; smashLabel.color = UITheme.GoldText;
                smashGlow.color = new Color(1f, 0.82f, 0.38f, 0.55f + 0.35f * colPulse);
                smashCooldown.fillAmount = 0f;
                smashSub.text = "NOW!";
            }
            else
            {
                smashBg.sprite = UIFactory.S(cooling ? "UI/ui_orb_cream" : "UI/ui_orb_forest");
                smashIcon.text = Ico.flash_on; smashIcon.color = cooling ? UITheme.Muted : UITheme.TextOnDark;
                smashLabel.text = "SMASH"; smashLabel.color = cooling ? UITheme.Muted : UITheme.TextOnDark;
                smashGlow.color = new Color(1f, 0.82f, 0.38f, 0f);
                smashCooldown.fillAmount = cooling ? Mathf.Clamp01((m.smashReadyTime - t) / 1.15f) : 0f;
                smashSub.text = cooling ? "RECHARGING" : "SPACE / TAP";
            }
            smashRt.localScale = Vector3.one * (1f + (canSmash ? 0.045f + 0.03f * colPulse : 0f));

            // serve tray / rival prompt
            bool playerServe = serving;
            bool rivalServe = (m.phase == MatchController.Phase.ServeSetup || m.phase == MatchController.Phase.ServeToss) && m.server == 1;
            bool trayToss = m.phase == MatchController.Phase.ServeToss;
            float trayTargetAlpha = playerServe ? (trayToss ? 0.30f : 1f) : 0f;
            serveTrayGroup.alpha = Mathf.MoveTowards(serveTrayGroup.alpha, trayTargetAlpha, dt * 8f);
            serveTrayGroup.interactable = playerServe && !trayToss && serveTrayGroup.alpha > 0.5f;
            serveTrayGroup.blocksRaycasts = playerServe && !trayToss;
            if (playerServe)
            {
                bool toss = trayToss;
                serveTrayTitle.text = toss ? "TAP SERVE AS THE BALL PEAKS!  ·  NO AUTO SERVE" : "YOUR SERVE  ·  PICK YOUR SPIN";
                serveTrayTitle.color = toss ? UITheme.Gold : UITheme.TextOnDark;
                for (int i = 0; i < serveChips.Count; i++)
                {
                    var sc = serveChips[i];
                    bool sel = i == m.selectedServe;
                    sc.lift = Mathf.MoveTowards(sc.lift, sel ? 5f : 0f, dt * 60f);
                    sc.rt.anchoredPosition = new Vector2(12 + i * 156, 34 - sc.lift);
                    sc.bg.sprite = UIFactory.S(sel ? "UI/ui_chip_gold" : "UI/ui_chip");
                    sc.bg.color = Color.white;
                    sc.btn.interactable = !toss;
                    var def = ServeCatalog.Get(i);
                    Color icc = sel ? UITheme.GoldText : def.accent;
                    if (!sel) icc = Color.Lerp(def.accent, UITheme.Ink, 0.20f);
                    sc.icon.color = icc;
                    sc.name.color = sel ? UITheme.GoldText : UITheme.Ink;
                    sc.spin.color = sel ? new Color(0.36f, 0.25f, 0.05f, 0.9f) : UITheme.Muted;
                    sc.key.color = sel ? new Color(0.36f, 0.25f, 0.05f, 0.8f) : UITheme.Dim;
                }
            }
            servePromptGroup.alpha = Mathf.MoveTowards(servePromptGroup.alpha, rivalServe ? 1f : 0f, dt * 8f);
            if (rivalServe)
            {
                var rd = ServeCatalog.Get((int)m.currentOppServe);
                servePrompt.text = m.phase == MatchController.Phase.ServeToss ? $"RIVAL SERVING  ·  {rd.name}!" : $"RIVAL SERVE  ·  {rd.name}  —  GET READY";
                servePrompt.color = m.phase == MatchController.Phase.ServeToss ? Color.Lerp(UITheme.Gold, Color.white, 0.35f + 0.35f * colPulse) : UITheme.Gold;
            }

            // dynamic control hint that never claims shots are automatic
            if (hintTxt != null)
            {
                if (playerServe)
                {
                    hintTxt.text = trayToss ? "TAP SERVE OR PRESS SPACE AS THE BALL PEAKS — TAP LATE AND THE TOSS IS RETRIED"
                                            : "PICK A SERVE CARD  ·  TAP TOSS (SPACE)  ·  THEN TAP SERVE AS THE BALL PEAKS  ·  PLACEMENT FOLLOWS YOUR PADDLE";
                }
                else if (rivalServe)
                {
                    hintTxt.text = "RIVAL SERVING  ·  READ THE SPIN CALLOUT  ·  WATCH THE BOUNCE  ·  THEN TAP OR SWIPE TO RETURN";
                }
                else if (m.phase == MatchController.Phase.Rally)
                {
                    bool incoming = m.IsIncomingForHud;
                    hintTxt.text = incoming
                        ? "BALL INCOMING  ·  TAP DROP  ·  ↑ TOPSPIN  ·  ↓ CHOP  ·  ← → DRIVE  ·  SWIPE DIAGONALLY TO PLACE  ·  SMASH WHEN GOLD"
                        : "DRAG TO SLIDE YOUR PADDLE  ·  FLICK TO SWING: ↑ TOPSPIN · ↓ CHOP · ← → DRIVE · TAP DROP  ·  SMASH WHEN GOLD";
                }
                else hintTxt.text = "TAP = DROP SHOT  ·  SWIPE ↑ TOPSPIN  ·  SWIPE ↓ CHOP  ·  SWIPE ← → DRIVE  ·  SMASH WHEN GOLD";
            }
            // Show the control hint generously at the start of each match, then keep the HUD clean.
            hintGroup.alpha = hudT < 16f ? 0.95f : Mathf.Clamp01(1f - (hudT - 16f) / 2.5f);
            if (m.phase == MatchController.Phase.ServeSetup || m.phase == MatchController.Phase.ServeToss) hintGroup.alpha = Mathf.Max(hintGroup.alpha, 0.95f);

            // gesture intent chip
            if (intentGroup != null)
            {
                if (m.shotIntentSeq != lastIntentSeq)
                {
                    lastIntentSeq = m.shotIntentSeq;
                    intentT = 0f;
                    string aim = m.shotIntentDir < -0.25f ? "LEFT" : (m.shotIntentDir > 0.25f ? "RIGHT" : "CENTER");
                    string depth = m.shotIntentPower > 0.67f ? "DEEP" : (m.shotIntentPower < 0.34f ? "SHORT" : "MID");
                    string ttl, sub, ic; Color c;
                    switch (m.shotIntentKindInt)
                    {
                        case 1: ttl = "TOPSPIN LOOP"; sub = $"AIM {aim} · {depth}"; ic = Ico.trending_up; c = new Color(0.66f, 0.88f, 1.0f); break;
                        case 2: ttl = "BACKSPIN CHOP"; sub = $"AIM {aim} · {depth}"; ic = Ico.trending_down; c = new Color(0.70f, 0.96f, 0.80f); break;
                        case 4: ttl = "DROP SHOT"; sub = $"AIM {aim}"; ic = Ico.touch_app; c = new Color(0.76f, 0.96f, 0.90f); break;
                        case 3: ttl = "SMASH"; sub = "OPEN CORNER"; ic = Ico.flash_on; c = new Color(1.0f, 0.84f, 0.48f); break;
                        default: ttl = "DRIVE"; sub = $"AIM {aim} · {depth}"; ic = Ico.swipe; c = new Color(0.98f, 0.95f, 0.86f); break;
                    }
                    intentTitle.text = ttl; intentSub.text = sub; intentTitle.color = c; intentIcon.text = ic;
                }
                if (intentT < 9f) intentT += dt;
                float iIn = Mathf.Clamp01(intentT / 0.10f);
                float iOut = Mathf.Clamp01((intentT - 0.80f) / 0.22f);
                intentGroup.alpha = Mathf.Min(iIn, 1f - iOut);
                intentRt.anchoredPosition = new Vector2(0, 82 + (1f - iIn) * -8f);
                if (intentT >= 1.05f) { intentGroup.alpha = 0f; intentT = 99f; }
            }

            // spin call-out chip
            if (spinChipGroup != null)
            {
                if (m.spinCalloutSeq != lastSpinSeq)
                {
                    lastSpinSeq = m.spinCalloutSeq;
                    spinChipT = 0f;
                    spinChipTitle.text = m.spinCalloutTitle;
                    spinChipSub.text = m.spinCalloutSub;
                    Color c = m.spinCalloutColor;
                    spinChipTitle.color = Color.Lerp(c, Color.white, 0.35f);
                    spinChipIconBg.color = Color.Lerp(c, Color.white, 0.25f);
                    switch (m.spinCalloutKind)
                    {
                        case 1: spinChipIcon.text = Ico.rotate_right; break;
                        case 2: spinChipIcon.text = Ico.rotate_left; break;
                        case 3: spinChipIcon.text = Ico.flash_on; break;
                        case 4: spinChipIcon.text = Ico.sports_tennis; break;
                        default: spinChipIcon.text = Ico.speed; break;
                    }
                }
                if (spinChipT < 8f) spinChipT += dt;
                float inK = Mathf.Clamp01(spinChipT / 0.18f);
                float outK = Mathf.Clamp01((spinChipT - 2.15f) / 0.40f);
                float inE = 1f - Mathf.Pow(1f - inK, 3f);
                spinChipGroup.alpha = Mathf.Min(inE, 1f - outK);
                spinChipRt.anchoredPosition = new Vector2(22 - (1f - inE) * 36f, -84f);
                if (spinChipT > 2.6f) { spinChipGroup.alpha = 0f; spinChipT = 99f; }
            }
        }
    }
}
