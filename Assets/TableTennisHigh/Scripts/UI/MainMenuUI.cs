using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TableTennisHigh
{
    public enum MenuScreen { Main, Quick, Career, Locker, Settings, HowTo }

    /// <summary>Crisp, light "clubhouse card" menus inspired by Chroma Hide's clarity, in a warm natural palette.</summary>
    public class MainMenuUI : MonoBehaviour
    {
        GameApp app;
        RectTransform root, topBar, mainRoot, screensRoot;
        Text coinText, topRankText, tipText;
        int tipIdx = 0; float tipTimer = 0f;
        readonly string[] tips =
        {
            "Pick your serve before the toss — tap TOSS, then tap SERVE as the ball peaks. Every serve shows its own bat motion and spin.",
            "Nothing swings on its own: tap or click as the ball arrives to play a drive, and drag to move your paddle.",
            "Swipe UP (or press Q / Shift) to loop a heavy topspin: the bat dips under the ball and brushes up over the top.",
            "Swipe DOWN (or press E / Ctrl) for a backspin chop: the bat rises above the ball and slices down underneath it.",
            "Watch the ball's roll, trail colour and spin call-out — cyan is topspin, green is backspin.",
            "When the SMASH button glows gold, press it (or SPACE) to finish the point at the open corner.",
            "Ghost Chop is pure backspin — the ball floats over, checks up and barely crawls off the table.",
            "Win by 2 after 10–10. Serve alternates every 2 points, and every point at deuce.",
        };

        // main screen refs
        Image nextFlag; Text nextTag, nextTitle, nextSub, nextBtnLabel; Button nextBtn; Button careerMainBtn; Text careerMainSub;
        RectTransform logoHigh;
        // screens
        RectTransform quickScreen, careerScreen, lockerScreen, settingsScreen, howtoScreen;
        // career
        class CareerCard { public int order, venue; public Image bg, stroke; public Text[] stars = new Text[3]; public Text badge; public Button btn; }
        readonly List<CareerCard> careerCards = new List<CareerCard>();
        Text careerDetailName, careerDetailSub, careerPlayLabel, careerHeaderProg, careerDetailTag;
        Button careerPlayBtn; Image careerPlayImg;
        Text[] careerVenueProg = new Text[3];
        int selectedCareerOrder = 0;
        // quick
        class QuickCard { public int index; public Image bg, stroke; public Text name; public Button btn; }
        readonly List<QuickCard> quickCards = new List<QuickCard>();
        Text quickDetailName, quickDetailQuote, quickDetailMeta;
        int selectedQuickIndex = 2;
        public int SelectedCareerOrder => selectedCareerOrder;
        public int SelectedQuickIndex => selectedQuickIndex;
        // locker
        class LockerCard { public int index; public Image stroke, tile, btnImg; public Text btnLabel; public Button btn; }
        readonly List<LockerCard> lockerCards = new List<LockerCard>();
        Text lockerCoinsText;
        // settings
        Text resetBtnLabel, sfxVal; float resetConfirmT = 0f; bool resetArmed = false;
        // howto
        bool hasBuilt;

        public void Init(GameApp a)
        {
            app = a;
            root = UIFactory.NewRect("MainMenu", transform);
            root.Stretch();
            UIFactory.Group(root.gameObject, true);

            topBar = UIFactory.NewRect("TopBar", root);
            topBar.Stretch();
            BuildTopBar();
            mainRoot = UIFactory.NewRect("MainScreen", root);
            mainRoot.Stretch();
            BuildMain();
            screensRoot = UIFactory.NewRect("Screens", root);
            screensRoot.Stretch();
            BuildCareer();
            BuildQuick();
            BuildLocker();
            BuildSettings();
            BuildHowTo();
            hasBuilt = true;
            root.gameObject.SetActive(false);
        }

        // ==================================================================
        // shared widgets
        // ==================================================================
        void BuildTopBar()
        {
            UIFactory.Img(topBar, "Emblem", "UI/brand_emblem", Color.white, UIFactory.TL, UIFactory.TL, new Vector2(38, -18), new Vector2(68, 68));
            var brand = UIFactory.Txt(topBar, "Brand", "TABLE TENNIS CHOPPERS", UIFonts.Display, 36, UITheme.White, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(116, -28), new Vector2(470, 46));
            UIFactory.Outline(brand, UITheme.ForestDark, 2f);
            UIFactory.Shadow(brand, 2, -3, 0.45f, UITheme.ForestDark);
            var pill = UIFactory.Art(topBar, "SeasonPill", "UI/ui_chip_dark", UIFactory.TL, UIFactory.TL, new Vector2(584, -25), new Vector2(168, 56));
            UIFactory.Txt(pill.transform, "Txt", "SEASON 01", UIFonts.BodyBold, 19, UITheme.Gold, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(160, 46));

            var rankPill = UIFactory.Art(topBar, "RankPill", "UI/ui_chip_dark", UIFactory.TR, UIFactory.TR, new Vector2(-248, -20), new Vector2(356, 62));
            UIFactory.Txt(rankPill.transform, "Ic", Ico.military_tech, UIFonts.Icon, 30, UITheme.Gold, TextAnchor.MiddleCenter, UIFactory.ML, UIFactory.C, new Vector2(32, 0), new Vector2(36, 36));
            topRankText = UIFactory.Txt(rankPill.transform, "Txt", "ROOKIE · 0/11 WINS", UIFonts.BodyBold, 21, UITheme.TextOnDark, TextAnchor.MiddleLeft, UIFactory.ML, UIFactory.ML, new Vector2(66, 0), new Vector2(280, 44));

            var coinPill = UIFactory.Art(topBar, "CoinPill", "UI/ui_chip_dark", UIFactory.TR, UIFactory.TR, new Vector2(-38, -20), new Vector2(198, 62));
            var coinIcBg = UIFactory.Img(coinPill.transform, "CoinIcBg", "UI/ui_orb_gold", Color.white, UIFactory.ML, UIFactory.C, new Vector2(34, 0), new Vector2(44, 44));
            UIFactory.Txt(coinIcBg.transform, "CoinIc", Ico.monetization_on, UIFonts.Icon, 26, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(44, 44));
            coinText = UIFactory.Txt(coinPill.transform, "Txt", "300", UIFonts.Num, 29, UITheme.TextOnDark, TextAnchor.MiddleLeft, UIFactory.ML, UIFactory.ML, new Vector2(66, 0), new Vector2(120, 44));
        }

        // ---- main menu chunky buttons
        Button MainBigButton(string name, string sprite, Vector2 pos, Vector2 size, string icon, string label, string sub, Color textCol, Color subCol, Color iconCol, string orbSprite, UnityEngine.Events.UnityAction onClick, out Text subText, bool arrow = true)
        {
            var b = UIFactory.ArtBtn(mainRoot, name, sprite, UIFactory.TL, UIFactory.TL, pos, size, onClick, 1.022f);
            float orbSize = size.y >= 108 ? 82f : 74f;
            var orb = UIFactory.Img(b.transform, "Orb", orbSprite, Color.white, UIFactory.ML, UIFactory.C, new Vector2(18 + orbSize * 0.5f, 0), new Vector2(orbSize, orbSize));
            UIFactory.Txt(orb.transform, "Ic", icon, UIFonts.Icon, Mathf.RoundToInt(orbSize * 0.52f), iconCol, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(orbSize, orbSize));
            float lx = 18 + orbSize + 18;
            UIFactory.Txt(b.transform, "Label", label, UIFonts.Display, size.y >= 108 ? 46 : 40, textCol, TextAnchor.MiddleLeft, UIFactory.ML, UIFactory.ML, new Vector2(lx, 15), new Vector2(size.x - lx - 70, 56));
            subText = UIFactory.Txt(b.transform, "Sub", sub, UIFonts.BodyBold, size.y >= 108 ? 20 : 19, subCol, TextAnchor.MiddleLeft, UIFactory.ML, UIFactory.ML, new Vector2(lx + 2, -25), new Vector2(size.x - lx - 70, 30));
            if (arrow) UIFactory.Txt(b.transform, "Arrow", Ico.arrow_forward, UIFonts.Icon, 40, textCol, TextAnchor.MiddleCenter, UIFactory.MR, UIFactory.C, new Vector2(-36, 0), new Vector2(44, 44));
            return b;
        }

        Button MainTile(string name, string sprite, Vector2 pos, Vector2 size, string icon, string label, string sub, Color labelCol, Color subCol, Color iconCol, string orbSprite, UnityEngine.Events.UnityAction onClick)
        {
            var b = UIFactory.ArtBtn(mainRoot, name, sprite, UIFactory.TL, UIFactory.TL, pos, size, onClick, 1.035f);
            var orb = UIFactory.Img(b.transform, "Orb", orbSprite, Color.white, UIFactory.ML, UIFactory.C, new Vector2(14 + 31f, 0), new Vector2(62, 62));
            UIFactory.Txt(orb.transform, "Ic", icon, UIFonts.Icon, 34, iconCol, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(62, 62));
            UIFactory.Txt(b.transform, "Label", label, UIFonts.Display, 31, labelCol, TextAnchor.MiddleLeft, UIFactory.ML, UIFactory.ML, new Vector2(90, 15), new Vector2(size.x - 100, 36));
            UIFactory.Txt(b.transform, "Sub", sub, UIFonts.BodyBold, 15, subCol, TextAnchor.MiddleLeft, UIFactory.ML, UIFactory.ML, new Vector2(92, -18), new Vector2(size.x - 104, 24));
            return b;
        }

        // ---- sub-screen frame
        RectTransform MakeSubScreen(string name, out Transform panel, string title, string subtitle)
        {
            var screen = UIFactory.NewRect(name, screensRoot);
            screen.Stretch();
            screen.gameObject.AddComponent<UIPopIn>();
            var shadow = UIFactory.Img(screen, "PanelShadow", "UI/ui_shadow", new Color(1, 1, 1, 0.55f), UIFactory.TL, UIFactory.TL, new Vector2(40, -82), new Vector2(1490, 972));
            shadow.raycastTarget = false;
            var pr = UIFactory.NewRect(name + "Panel", screen);
            pr.Pin(UIFactory.TL, UIFactory.TL, new Vector2(48, -92), new Vector2(1470, 952));
            var bg = pr.gameObject.AddComponent<Image>(); bg.sprite = UIFactory.S("UI/ui_card"); bg.type = Image.Type.Sliced; bg.color = Color.white; bg.raycastTarget = true;
            var back = UIFactory.ArtBtn(pr, "BackBtn", "UI/ui_orb_cream", UIFactory.TL, UIFactory.TL, new Vector2(24, 22), new Vector2(66, 66), () => ShowScreen(MenuScreen.Main), 1.08f);
            UIFactory.Txt(back.transform, "Ic", Ico.arrow_back, UIFonts.Icon, 34, UITheme.Ink, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(66, 66));
            UIFactory.Txt(pr, "Title", title, UIFonts.Display, 50, UITheme.Ink, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(108, 20), new Vector2(860, 58));
            UIFactory.Txt(pr, "Sub", subtitle, UIFonts.BodySemi, 22, UITheme.Muted, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(110, 80), new Vector2(1120, 30));
            UIFactory.Img(pr, "Divider", null, new Color(0.85f, 0.80f, 0.69f, 0.85f), UIFactory.TL, UIFactory.TL, new Vector2(30, 124), new Vector2(1410, 2));
            panel = pr;
            return screen;
        }

        void HeaderChip(Transform panel, string sprite, Vector2 pos, Vector2 size, out Text txt, string defaultText, Color textCol)
        {
            var chip = UIFactory.Art(panel, "HeaderChip", sprite, UIFactory.TR, UIFactory.TR, pos, size);
            txt = UIFactory.Txt(chip.transform, "Txt", defaultText, UIFonts.Num, 24, textCol, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(size.x - 20, size.y - 10));
        }

        Button GoldActionButton(Transform parent, string name, Vector2 pos, Vector2 size, string label, UnityEngine.Events.UnityAction onClick, out Text labelText, float anchorRight = 0f)
        {
            Button b;
            if (anchorRight > 0f) b = UIFactory.ArtBtn(parent, name, "UI/ui_btn_gold", UIFactory.TR, UIFactory.TR, pos, size, onClick, 1.035f);
            else b = UIFactory.ArtBtn(parent, name, "UI/ui_btn_gold", UIFactory.TL, UIFactory.TL, pos, size, onClick, 1.035f);
            UIFactory.Txt(b.transform, "Ic", Ico.play_arrow, UIFonts.Icon, 32, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.ML, UIFactory.C, new Vector2(24, 0), new Vector2(34, 38));
            labelText = UIFactory.Txt(b.transform, "Label", label, UIFonts.Display, 31, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, new Vector2(14, 0), new Vector2(size.x - 56, 44));
            return b;
        }

        // ==================================================================
        // MAIN SCREEN
        // ==================================================================
        void BuildMain()
        {
            var badge = UIFactory.Art(mainRoot, "SeasonBadge", "UI/ui_chip_gold", UIFactory.TL, UIFactory.TL, new Vector2(64, -104), new Vector2(336, 52));
            UIFactory.Txt(badge.transform, "T", "SEASON 01  ·  WORLD TOUR", UIFonts.BodyBold, 20, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(320, 44));

            var t1 = UIFactory.Txt(mainRoot, "LogoTableTennis", "TABLE TENNIS", UIFonts.DisplaySemi, 60, UITheme.White, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(68, -156), new Vector2(700, 64));
            UIFactory.Outline(t1, UITheme.ForestDark, 2f);
            UIFactory.Shadow(t1, 2, -3, 0.42f, UITheme.ForestDark);
            var logoBox = UIFactory.NewRect("LogoBox", mainRoot);
            logoBox.Pin(UIFactory.TL, UIFactory.TL, new Vector2(48, -200), new Vector2(748, 186));
            logoHigh = logoBox;
            var logoWord = UIFactory.Txt(logoBox, "Choppers", "CHOPPERS", UIFonts.Display, 146, UITheme.Gold, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(0, 0), new Vector2(748, 184));
            UIFactory.Outline(logoWord, UITheme.Forest, 4f);
            UIFactory.Shadow(logoWord, 7, -9, 0.45f, UITheme.ForestDark);

            // playful sticker badge (Chroma-inspired), slightly tilted
            var sticker = UIFactory.Art(mainRoot, "Sticker", "UI/ui_chip_coral", UIFactory.TL, UIFactory.TL, new Vector2(508, -166), new Vector2(262, 52));
            sticker.rectTransform.localRotation = Quaternion.Euler(0, 0, 4f);
            UIFactory.Txt(sticker.transform, "T", "PLAY THE CHOPPERS GAME", UIFonts.BodyBold, 17, UITheme.Ink, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(250, 44));

            var tagline = UIFactory.Txt(mainRoot, "Tagline", "Natural courts. Six wicked serves. One road to the top.", UIFonts.BodySemi, 24, UITheme.White, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(70, -396), new Vector2(700, 34));
            UIFactory.Outline(tagline, UITheme.ForestDark, 1.5f);
            UIFactory.Shadow(tagline, 2, -3, 0.42f, UITheme.ForestDark);

            var carSub = UITheme.GoldText; carSub.a = 0.82f;
            careerMainBtn = MainBigButton("CareerBtn", "UI/ui_btn_gold", new Vector2(64, -440), new Vector2(700, 112), Ico.emoji_events, "CAREER", "ROAD TO HIGH · MATCH 1 OF 11", UITheme.GoldText, carSub, UITheme.GoldText, "UI/ui_orb_cream", () => ShowScreen(MenuScreen.Career), out careerMainSub, true);
            var qsub = UITheme.TextOnDark; qsub.a = 0.88f;
            MainBigButton("QuickBtn", "UI/ui_btn_green", new Vector2(64, -564), new Vector2(700, 102), Ico.bolt, "QUICK MATCH", "PLAY ANY RIVAL · EXHIBITION", UITheme.White, qsub, UITheme.Forest, "UI/ui_orb_cream", () => ShowScreen(MenuScreen.Quick), out _, true);

            MainTile("LockerBtn", "UI/ui_btn_teal", new Vector2(64, -678), new Vector2(342, 104), Ico.shopping_bag, "LOCKER", "PADDLES & GEAR", UITheme.White, UITheme.TextOnDarkMuted, UITheme.Forest, "UI/ui_orb_cream", () => ShowScreen(MenuScreen.Locker));
            MainTile("HowBtn", "UI/ui_btn_blue", new Vector2(422, -678), new Vector2(342, 104), Ico.sports_tennis, "PLAYBOOK", "CONTROLS & SERVES", UITheme.White, UITheme.TextOnDarkMuted, UITheme.Forest, "UI/ui_orb_cream", () => ShowScreen(MenuScreen.HowTo));
            MainTile("SettingsBtn", "UI/ui_btn_forest", new Vector2(64, -794), new Vector2(342, 104), Ico.settings, "SETTINGS", "AUDIO & ASSISTS", UITheme.White, UITheme.TextOnDarkMuted, UITheme.Forest, "UI/ui_orb_cream", () => ShowScreen(MenuScreen.Settings));
            MainTile("QuitBtn", "UI/ui_btn_cream", new Vector2(422, -794), new Vector2(342, 104), Ico.exit_to_app, "QUIT", "EXIT GAME", UITheme.Ink, UITheme.Muted, UITheme.White, "UI/ui_orb_coral", () => app.QuitGame());

            // tip card
            var tipCard = UIFactory.Art(mainRoot, "TipCard", "UI/ui_card", UIFactory.TL, UIFactory.TL, new Vector2(64, -916), new Vector2(700, 88));
            var tipPill = UIFactory.Art(tipCard.transform, "Pill", "UI/ui_chip_gold", UIFactory.ML, UIFactory.C, new Vector2(16, 0), new Vector2(64, 44));
            UIFactory.Txt(tipPill.transform, "T", "TIP", UIFonts.BodyBold, 17, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(58, 38));
            tipText = UIFactory.Txt(tipCard.transform, "Txt", "", UIFonts.BodySemi, 19, UITheme.InkSoft, TextAnchor.MiddleLeft, UIFactory.ML, UIFactory.ML, new Vector2(92, 0), new Vector2(592, 70), true);

            // next match card (bottom right)
            var next = UIFactory.Art(mainRoot, "NextCard", "UI/ui_card", UIFactory.BR, UIFactory.BR, new Vector2(-42, 42), new Vector2(604, 172));
            nextTag = UIFactory.Txt(next.transform, "Tag", "NEXT MATCH  ·  ROAD TO HIGH", UIFonts.BodyBold, 18, UITheme.ForestMid, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(24, 16), new Vector2(420, 26));
            var flagBg = UIFactory.Art(next.transform, "FlagBg", "UI/ui_chip", UIFactory.TL, UIFactory.TL, new Vector2(22, 52), new Vector2(100, 70));
            nextFlag = UIFactory.Img(flagBg.transform, "Flag", "UI/flag_jpn", Color.white, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(80, 54));
            nextTitle = UIFactory.Txt(next.transform, "Title", "RIKU TANAKA", UIFonts.Display, 33, UITheme.Ink, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(136, 48), new Vector2(310, 40));
            nextSub = UIFactory.Txt(next.transform, "Sub", "\"THE SPARK\" · 62 OVR · MEADOW CLUB", UIFonts.BodySemi, 18, UITheme.Muted, TextAnchor.UpperLeft, UIFactory.TL, UIFactory.TL, new Vector2(138, 90), new Vector2(300, 50), true);
            nextBtn = UIFactory.ArtBtn(next.transform, "PlayBtn", "UI/ui_btn_gold", UIFactory.TR, UIFactory.TR, new Vector2(-18, 48), new Vector2(136, 78), OnNextCardPlay, 1.05f);
            UIFactory.Txt(nextBtn.transform, "Ic", Ico.play_arrow, UIFonts.Icon, 26, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.ML, UIFactory.C, new Vector2(16, 0), new Vector2(26, 30));
            nextBtnLabel = UIFactory.Txt(nextBtn.transform, "Label", "PLAY", UIFonts.Display, 28, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, new Vector2(16, 0), new Vector2(92, 40));
        }

        void OnNextCardPlay()
        {
            int idx = SaveData.D.careerIndex;
            if (idx < GameData.CareerCount) app.StartSelected(GameData.GetOpponentByOrder(idx), true);
            else ShowScreen(MenuScreen.Quick);
        }

        // ==================================================================
        // CAREER SCREEN
        // ==================================================================
        void BuildCareer()
        {
            careerScreen = MakeSubScreen("CareerScreen", out var panel, "ROAD TO HIGH", "Win matches, earn stars and climb from Meadow Club to the Alpine Pines final.");
            HeaderChip(panel, "UI/ui_chip_gold", new Vector2(-34, 28), new Vector2(196, 56), out careerHeaderProg, "0 / 11 WON", UITheme.GoldText);
            careerHeaderProg.font = UIFonts.Num; careerHeaderProg.fontSize = 24;
            int[] venueCounts = new int[GameData.Arenas.Count];
            foreach (var o in GameData.Opponents) for (int a = 0; a < GameData.Arenas.Count; a++) if (o.arenaId == GameData.Arenas[a].id) { venueCounts[a]++; break; }
            for (int s = 0; s < 3; s++)
            {
                var arena = GameData.Arenas[s];
                float sy = 142 + s * 188;
                var dot = UIFactory.Img(panel, "VDot" + s, "UI/ui_diamond", Color.Lerp(arena.c1, arena.glow, 0.25f), UIFactory.TL, UIFactory.TL, new Vector2(38, sy + 8), new Vector2(20, 20));
                UIFactory.Txt(panel, "VName" + s, arena.name, UIFonts.Display, 25, UITheme.Ink, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(68, sy - 10), new Vector2(440, 36));
                UIFactory.Txt(panel, "VSub" + s, arena.subtitle.ToUpper(), UIFonts.BodyBold, 15, UITheme.Muted, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(70, sy + 22), new Vector2(460, 22));
                var vp = UIFactory.Txt(panel, "VProg" + s, "0 / " + venueCounts[s], UIFonts.Num, 24, UITheme.ForestMid, TextAnchor.MiddleRight, UIFactory.TR, UIFactory.TR, new Vector2(-40, sy + 2), new Vector2(140, 32));
                careerVenueProg[s] = vp;
                int placed = 0;
                for (int o = 0; o < GameData.Opponents.Length; o++)
                {
                    var opp = GameData.Opponents[o];
                    if (opp.arenaId != arena.id) continue;
                    float cw = venueCounts[s] >= 5 ? 266f : 338f;
                    float step = venueCounts[s] >= 5 ? 276f : 356f;
                    float x0 = venueCounts[s] >= 5 ? 48f : 34f;
                    float cx = x0 + placed * step;
                    var cardGo = UIFactory.ArtBtn(panel, "CCard" + o, "UI/ui_card_soft", UIFactory.TL, UIFactory.TL, new Vector2(cx, sy + 50), new Vector2(cw, 126), null, 1.025f);
                    cardGo.GetComponent<UIBtnFx>().liftOnHover = true;
                    var cc = new CareerCard { order = o, venue = s, btn = cardGo, bg = cardGo.GetComponent<Image>() };
                    int orderCopy = o;
                    cardGo.onClick.AddListener(() => SelectCareer(orderCopy));
                    cc.stroke = UIFactory.Img(cardGo.transform, "Stroke", "UI/ui_outline", new Color(1, 1, 1, 0), UIFactory.TL, UIFactory.TL, Vector2.zero, new Vector2(128, 128), true);
                    cc.stroke.rectTransform.Stretch();
                    var flagBg = UIFactory.Img(cardGo.transform, "FlagBg", "UI/ui_r12", new Color(1, 1, 1, 0.75f), UIFactory.TL, UIFactory.TL, new Vector2(12, 10), new Vector2(62, 42), true);
                    UIFactory.Img(flagBg.transform, "Flag", "UI/" + opp.flag, Color.white, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(54, 36));
                    UIFactory.Txt(cardGo.transform, "Ovr", opp.rating + " OVR", UIFonts.NumSemi, 19, UITheme.ForestMid, TextAnchor.MiddleRight, UIFactory.TR, UIFactory.TR, new Vector2(-14, 14), new Vector2(100, 26));
                    UIFactory.Txt(cardGo.transform, "Name", opp.name, UIFonts.Display, venueCounts[s] >= 5 ? 21 : 23, UITheme.Ink, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(14, 50), new Vector2(cw - 26, 30));
                    UIFactory.Txt(cardGo.transform, "Nick", "\"" + opp.nickname + "\"", UIFonts.BodyBold, 16, UITheme.InkSoft, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(14, 79), new Vector2(cw - 40, 24));
                    for (int k = 0; k < 3; k++)
                        cc.stars[k] = UIFactory.Txt(cardGo.transform, "Star" + k, Ico.star, UIFonts.Icon, 22, new Color(0.82f, 0.77f, 0.66f, 1f), TextAnchor.MiddleLeft, UIFactory.BL, UIFactory.BL, new Vector2(12 + k * 23, 6), new Vector2(24, 24));
                    cc.badge = UIFactory.Txt(cardGo.transform, "Badge", "", UIFonts.BodyBold, 16, UITheme.ForestMid, TextAnchor.MiddleRight, UIFactory.BR, UIFactory.BR, new Vector2(-12, 10), new Vector2(120, 24));
                    careerCards.Add(cc);
                    placed++;
                }
            }
            // detail bar
            var detail = UIFactory.Art(panel, "CareerDetail", "UI/ui_card_dark", UIFactory.TL, UIFactory.TL, new Vector2(32, 738), new Vector2(1406, 194));
            careerDetailTag = UIFactory.Txt(detail.transform, "Tag", "RIVAL FILE", UIFonts.BodyBold, 16, UITheme.Gold, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(28, 16), new Vector2(300, 22));
            careerDetailName = UIFactory.Txt(detail.transform, "DName", "", UIFonts.Display, 31, UITheme.TextOnDark, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(28, 40), new Vector2(980, 40));
            careerDetailSub = UIFactory.Txt(detail.transform, "DSub", "", UIFonts.BodySemi, 19, UITheme.TextOnDarkMuted, TextAnchor.UpperLeft, UIFactory.TL, UIFactory.TL, new Vector2(30, 86), new Vector2(1020, 98), true);
            careerPlayBtn = GoldActionButton(detail.transform, "PlayCareer", new Vector2(-24, 58), new Vector2(270, 78), "PLAY MATCH", OnCareerPlay, out careerPlayLabel, 1f);
            careerPlayImg = careerPlayBtn.GetComponent<Image>();
        }

        void SelectCareer(int order)
        {
            if (order > SaveData.D.careerIndex) { AudioManager.I?.Ui("back", 0.45f); return; }
            selectedCareerOrder = order;
            var opp = GameData.GetOpponentByOrder(order);
            app.PreviewOpponent(opp);
            RefreshCareer();
            AudioManager.I?.Ui("click", 0.45f);
        }

        void OnCareerPlay()
        {
            if (SaveData.D.careerIndex >= GameData.CareerCount) return;
            if (selectedCareerOrder > SaveData.D.careerIndex) return;
            app.StartSelected(GameData.GetOpponentByOrder(selectedCareerOrder), true);
        }

        void RefreshCareer()
        {
            int ci = SaveData.D.careerIndex;
            selectedCareerOrder = Mathf.Clamp(selectedCareerOrder, 0, GameData.CareerCount - 1);
            if (ci < GameData.CareerCount && selectedCareerOrder > ci) selectedCareerOrder = ci;
            careerHeaderProg.text = $"{ci} / {GameData.CareerCount} WON";
            int[] venueTotal = new int[3], venueDone = new int[3];
            foreach (var c0 in careerCards) venueTotal[c0.venue]++;
            foreach (var c0 in careerCards) if (c0.order < ci) venueDone[c0.venue]++;
            for (int s = 0; s < 3; s++) careerVenueProg[s].text = $"{venueDone[s]} / {venueTotal[s]}";
            foreach (var c in careerCards)
            {
                bool completed = c.order < ci;
                bool current = c.order == ci;
                bool locked = c.order > ci;
                bool selected = c.order == selectedCareerOrder;
                c.bg.sprite = UIFactory.S(selected ? "UI/ui_card" : "UI/ui_card_soft");
                c.bg.color = locked ? new Color(0.93f, 0.90f, 0.83f, 0.80f) : Color.white;
                c.stroke.color = selected ? UITheme.ForestMid : new Color(1, 1, 1, 0);
                int st = SaveData.D.stars[c.order];
                for (int k = 0; k < 3; k++)
                {
                    c.stars[k].gameObject.SetActive(!locked);
                    c.stars[k].color = k < st ? UITheme.Gold : new Color(0.82f, 0.77f, 0.66f, 1f);
                }
                if (locked)
                {
                    c.badge.text = Ico.lockIcon; c.badge.font = UIFonts.Icon; c.badge.fontSize = 22; c.badge.color = UITheme.Dim;
                }
                else if (current)
                {
                    c.badge.text = "NEXT UP"; c.badge.font = UIFonts.BodyBold; c.badge.fontSize = 16; c.badge.color = UITheme.GoldDark;
                }
                else
                {
                    c.badge.text = "CLEARED"; c.badge.font = UIFonts.BodyBold; c.badge.fontSize = 16; c.badge.color = UITheme.Green;
                }
                c.btn.interactable = !locked;
                var fx = c.btn.GetComponent<UIBtnFx>(); if (fx != null) fx.enabled = !locked;
            }
            var o = GameData.GetOpponentByOrder(selectedCareerOrder);
            bool allDone = ci >= GameData.CareerCount;
            careerDetailName.text = $"VS {o.name}   ·   \"{o.nickname}\"   ·   {o.rating} OVR";
            string status = selectedCareerOrder < ci ? "Cleared — replay for bonus coins." : (selectedCareerOrder == ci ? "Next challenge on the Road to High." : "Win the previous match to unlock.");
            careerDetailSub.text = $"{o.style}  ·  {o.Arena.name}  ·  Win reward: {o.reward}+ coins\n“{o.quote}”\n{status}";
            if (allDone)
            {
                careerPlayLabel.text = "CAREER COMPLETE"; careerPlayBtn.interactable = false; careerPlayImg.color = new Color(0.78f, 0.78f, 0.74f, 0.9f);
            }
            else
            {
                careerPlayBtn.interactable = true; careerPlayImg.color = Color.white;
                careerPlayLabel.text = selectedCareerOrder < ci ? "REPLAY MATCH" : "PLAY MATCH";
            }
        }

        // ==================================================================
        // QUICK MATCH SCREEN
        // ==================================================================
        void BuildQuick()
        {
            quickScreen = MakeSubScreen("QuickScreen", out var panel, "QUICK MATCH", "Pick any rival for an exhibition match. Each rival brings their own natural home court and paddle.");
            for (int i = 0; i < GameData.Opponents.Length; i++)
            {
                var opp = GameData.Opponents[i];
                int col = i % 6, row = i / 6;
                Vector2 pos = new Vector2(46 + col * 232, 138 + row * 300);
                var b = UIFactory.ArtBtn(panel, "QCard" + i, "UI/ui_card_soft", UIFactory.TL, UIFactory.TL, pos, new Vector2(222, 286), null, 1.025f);
                b.GetComponent<UIBtnFx>().liftOnHover = true;
                var qc = new QuickCard { index = i, btn = b, bg = b.GetComponent<Image>() };
                int copy = i;
                b.onClick.AddListener(() => SelectQuick(copy));
                qc.stroke = UIFactory.Img(b.transform, "Stroke", "UI/ui_outline", new Color(1, 1, 1, 0), UIFactory.TL, UIFactory.TL, Vector2.zero, new Vector2(128, 128), true);
                qc.stroke.rectTransform.Stretch();
                var pd = opp.Paddle;
                var tile = UIFactory.Img(b.transform, "Tile", "UI/ui_r20", Color.Lerp(new Color(0.96f, 0.92f, 0.82f, 1f), pd.accent, 0.26f), UIFactory.TL, UIFactory.TL, new Vector2(10, 10), new Vector2(202, 88), true);
                UIFactory.Img(tile.transform, "FlagFrame", "UI/ui_r12", new Color(1f, 1f, 1f, 0.95f), UIFactory.TL, UIFactory.TL, new Vector2(6, 6), new Vector2(76, 50), true);
                UIFactory.Img(tile.transform, "Flag", "UI/" + opp.flag, Color.white, UIFactory.TL, UIFactory.TL, new Vector2(11, 11), new Vector2(66, 40));
                UIFactory.Txt(tile.transform, "Ovr", opp.rating + " OVR", UIFonts.BodyBold, 16, UITheme.Ink, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(8, 61), new Vector2(96, 22));
                UIFactory.Img(tile.transform, "Paddle", "UI/paddle_preview_" + opp.paddleIndex, Color.white, UIFactory.TR, UIFactory.TR, new Vector2(0, -10), new Vector2(70, 88));
                qc.name = UIFactory.Txt(b.transform, "Name", opp.name, UIFonts.Display, 21, UITheme.Ink, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(12, 104), new Vector2(200, 28));
                UIFactory.Txt(b.transform, "Nick", "\"" + opp.nickname + "\"", UIFonts.BodyBold, 15, UITheme.ForestMid, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(12, 133), new Vector2(202, 22));
                UIFactory.Img(b.transform, "Line", null, new Color(0.86f, 0.81f, 0.72f, 0.8f), UIFactory.TL, UIFactory.TL, new Vector2(12, 161), new Vector2(198, 2));
                string shortStyle = opp.style;
                int dotIdx = opp.style.IndexOf(" · ");
                if (dotIdx >= 0) shortStyle = opp.style.Substring(dotIdx + 3);
                UIFactory.Txt(b.transform, "Style", shortStyle, UIFonts.BodySemi, 15, UITheme.InkSoft, TextAnchor.UpperLeft, UIFactory.TL, UIFactory.TL, new Vector2(12, 170), new Vector2(200, 42), true);
                UIFactory.Txt(b.transform, "Arena", Ico.publicIcon + "  " + opp.Arena.name, UIFonts.BodyBold, 14, UITheme.ForestMid, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(12, 222), new Vector2(202, 22));
                UIFactory.Txt(b.transform, "Reward", "WIN +" + (120 + opp.rating) + " COINS", UIFonts.BodyBold, 13, UITheme.Muted, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(12, 248), new Vector2(200, 20));
                quickCards.Add(qc);
            }
            // detail bar
            var detail = UIFactory.Art(panel, "QuickDetail", "UI/ui_card_dark", UIFactory.TL, UIFactory.TL, new Vector2(32, 768), new Vector2(1406, 160));
            quickDetailName = UIFactory.Txt(detail.transform, "DName", "", UIFonts.Display, 32, UITheme.TextOnDark, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(28, 14), new Vector2(1040, 42));
            quickDetailMeta = UIFactory.Txt(detail.transform, "DMeta", "", UIFonts.BodyBold, 20, UITheme.Gold, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(30, 58), new Vector2(1020, 28));
            quickDetailQuote = UIFactory.Txt(detail.transform, "DQuote", "", UIFonts.BodySemi, 20, UITheme.TextOnDarkMuted, TextAnchor.UpperLeft, UIFactory.TL, UIFactory.TL, new Vector2(30, 94), new Vector2(1010, 52), true);
            var play = GoldActionButton(detail.transform, "PlayQuick", new Vector2(-24, 41), new Vector2(270, 78), "PLAY MATCH", () => app.StartSelected(GameData.Opponents[selectedQuickIndex], false), out _, 1f);
            _ = play;
        }

        void SelectQuick(int index)
        {
            selectedQuickIndex = Mathf.Clamp(index, 0, GameData.Opponents.Length - 1);
            app.PreviewOpponent(GameData.Opponents[selectedQuickIndex]);
            RefreshQuick();
            AudioManager.I?.Ui("click", 0.45f);
        }

        void RefreshQuick()
        {
            for (int i = 0; i < quickCards.Count; i++)
            {
                bool sel = i == selectedQuickIndex;
                quickCards[i].bg.sprite = UIFactory.S(sel ? "UI/ui_card" : "UI/ui_card_soft");
                quickCards[i].bg.color = Color.white;
                quickCards[i].stroke.color = sel ? UITheme.ForestMid : new Color(1, 1, 1, 0);
            }
            var opp = GameData.Opponents[selectedQuickIndex];
            quickDetailName.text = $"{opp.name}   ·   \"{opp.nickname}\"";
            quickDetailMeta.text = $"{opp.style}   ·   {opp.rating} OVR   ·   {opp.Arena.name}   ·   Win reward {120 + opp.rating} coins";
            quickDetailQuote.text = $"“{opp.quote}”";
        }

        // ==================================================================
        // LOCKER SCREEN
        // ==================================================================
        void BuildLocker()
        {
            lockerScreen = MakeSubScreen("LockerScreen", out var panel, "LOCKER", "Unlock and equip pro paddles. Every paddle has its own rubber, grip and playing feel.");
            HeaderChip(panel, "UI/ui_chip_gold", new Vector2(-34, 26), new Vector2(214, 56), out lockerCoinsText, "COINS 300", UITheme.GoldText);
            lockerCoinsText.font = UIFonts.Num; lockerCoinsText.fontSize = 24;
            for (int i = 0; i < GameData.Paddles.Length; i++)
            {
                var pd = GameData.Paddles[i];
                int col = i % 2, row = i / 2;
                Vector2 pos = new Vector2(34 + col * 712, 142 + row * 238);
                var bgo = UIFactory.NewRect("LockerCard" + i, panel);
                bgo.Pin(UIFactory.TL, UIFactory.TL, pos, new Vector2(692, 224));
                var bg = bgo.gameObject.AddComponent<Image>(); bg.sprite = UIFactory.S("UI/ui_card_soft"); bg.type = Image.Type.Sliced; bg.color = Color.white; bg.raycastTarget = false;
                var lc = new LockerCard { index = i };
                lc.stroke = UIFactory.Img(bgo, "Stroke", "UI/ui_outline", new Color(1, 1, 1, 0), UIFactory.TL, UIFactory.TL, Vector2.zero, new Vector2(128, 128), true);
                lc.stroke.rectTransform.Stretch();
                lc.tile = UIFactory.Img(bgo, "PreviewTile", "UI/ui_r20", Color.Lerp(new Color(0.96f, 0.92f, 0.82f, 1f), pd.accent, 0.28f), UIFactory.TL, UIFactory.TL, new Vector2(14, 14), new Vector2(188, 196), true);
                UIFactory.Img(lc.tile.transform, "Preview", "UI/paddle_preview_" + i, Color.white, UIFactory.C, UIFactory.C, new Vector2(0, 4), new Vector2(170, 208));
                UIFactory.Txt(bgo, "Name", pd.name, UIFonts.Display, 31, UITheme.Ink, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(220, 12), new Vector2(456, 40));
                UIFactory.Txt(bgo, "Desc", pd.desc, UIFonts.BodySemi, 19, UITheme.InkSoft, TextAnchor.UpperLeft, UIFactory.TL, UIFactory.TL, new Vector2(222, 52), new Vector2(452, 52), true);
                // stat sheet: one tidy row per stat on the left, CTA button anchored bottom-right (no overlap)
                float[] stats = { pd.power, pd.spin, pd.control };
                string[] slabs = { "POWER", "SPIN", "CONTROL" };
                for (int s = 0; s < 3; s++)
                {
                    float sy = 112 + s * 30;
                    UIFactory.Txt(bgo, "SL" + s, slabs[s] + "  " + Mathf.RoundToInt(stats[s] * 100), UIFonts.BodyBold, 15, UITheme.Muted, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(222, sy - 1), new Vector2(104, 26));
                    var barBg = UIFactory.Art(bgo, "SB" + s, "UI/ui_bar_track", UIFactory.TL, UIFactory.TL, new Vector2(326, sy), new Vector2(160, 24));
                    var fill = UIFactory.Art(barBg.transform, "Fill", "UI/ui_bar_fill", UIFactory.TL, UIFactory.TL, new Vector2(3, 3), new Vector2(Mathf.Max(20, 154 * stats[s]), 18));
                    fill.raycastTarget = false;
                }
                lc.btn = UIFactory.Btn(bgo, "Action", "UI/ui_btn_gold", Color.white, UIFactory.BR, UIFactory.BR, new Vector2(-16, 16), new Vector2(174, 70), null, 1.045f);
                int copy = i;
                lc.btn.onClick.AddListener(() => OnLockerAction(copy));
                lc.btnImg = lc.btn.GetComponent<Image>();
                lc.btnLabel = UIFactory.Txt(lc.btn.transform, "Label", "UNLOCK", UIFonts.Display, 25, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(164, 42));
                lockerCards.Add(lc);
            }
            UIFactory.Txt(panel, "Foot", "Win Career matches fastest — 3-star wins pay bonus coins. Equipped paddle is shown in every match.", UIFonts.BodySemi, 19, UITheme.Muted, TextAnchor.MiddleLeft, UIFactory.BL, UIFactory.BL, new Vector2(40, 28), new Vector2(900, 30));
            var done = UIFactory.ArtBtn(panel, "DoneBtn", "UI/ui_btn_gold", UIFactory.BR, UIFactory.BR, new Vector2(-36, 18), new Vector2(240, 76), () => ShowScreen(MenuScreen.Main), 1.04f);
            UIFactory.Txt(done.transform, "Label", "DONE", UIFonts.Display, 32, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(220, 48));
        }

        void OnLockerAction(int index)
        {
            var pd = GameData.Paddles[index];
            if (SaveData.IsPaddleUnlocked(index))
            {
                if (SaveData.D.equippedPaddle == index) return;
                SaveData.D.equippedPaddle = index; SaveData.Save();
                AudioManager.I?.Ui("confirm", 0.7f);
                app.RefreshPlayerAppearance();
            }
            else
            {
                if (SaveData.D.coins >= pd.cost)
                {
                    SaveData.D.coins -= pd.cost; SaveData.UnlockPaddle(index); SaveData.D.equippedPaddle = index; SaveData.Save();
                    AudioManager.I?.Ui("coin", 0.8f); AudioManager.I?.Ui("confirm", 0.55f);
                    app.RefreshPlayerAppearance();
                }
                else
                {
                    AudioManager.I?.Ui("back", 0.7f);
                    return;
                }
            }
            RefreshLocker();
            RefreshTop();
        }

        void RefreshLocker()
        {
            lockerCoinsText.text = "COINS  " + UIFactory.Money(SaveData.D.coins);
            for (int i = 0; i < lockerCards.Count; i++)
            {
                var lc = lockerCards[i];
                var pd = GameData.Paddles[i];
                bool unlocked = SaveData.IsPaddleUnlocked(i);
                bool equipped = SaveData.D.equippedPaddle == i;
                lc.stroke.color = equipped ? UITheme.Gold : (unlocked ? new Color(0.15f, 0.35f, 0.30f, 0.55f) : new Color(1, 1, 1, 0));
                lc.btnImg.sprite = UIFactory.S("UI/ui_btn_gold");
                lc.btnLabel.color = UITheme.GoldText;
                if (equipped)
                {
                    lc.btnImg.sprite = UIFactory.S("UI/ui_btn_green"); lc.btnLabel.text = "EQUIPPED"; lc.btnLabel.color = UITheme.White;
                    lc.btnLabel.fontSize = 23; lc.btn.interactable = true;
                }
                else if (unlocked)
                {
                    lc.btnImg.sprite = UIFactory.S("UI/ui_btn_teal"); lc.btnLabel.text = "EQUIP"; lc.btnLabel.color = UITheme.White;
                    lc.btnLabel.fontSize = 25; lc.btn.interactable = true;
                }
                else
                {
                    bool afford = SaveData.D.coins >= pd.cost;
                    lc.btnImg.sprite = UIFactory.S(afford ? "UI/ui_btn_gold" : "UI/ui_btn_gray");
                    lc.btnLabel.text = UIFactory.Money(pd.cost); lc.btnLabel.color = afford ? UITheme.GoldText : UITheme.White;
                    lc.btnLabel.fontSize = 23; lc.btn.interactable = true;
                }
                lc.btnImg.color = Color.white;
            }
        }

        // ==================================================================
        // SETTINGS SCREEN
        // ==================================================================
        void BuildSettings()
        {
            settingsScreen = MakeSubScreen("SettingsScreen", out var panel, "SETTINGS", "Tune sound effects, gameplay assists and your local save data.");
            UIFactory.Txt(panel, "SecAudio", "AUDIO", UIFonts.BodyBold, 20, UITheme.ForestMid, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(42, 140), new Vector2(300, 26));
            MakeSettingIcon(panel, Ico.touch_app, "UI/ui_orb_gold", UITheme.GoldText, 44, 170);
            UIFactory.Txt(panel, "SfxL", "SOUND FX", UIFonts.Display, 27, UITheme.Ink, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(118, 164), new Vector2(420, 34));
            UIFactory.Txt(panel, "SfxD", "Bat, table, ball and net hits only. No ambience, waves or wind.", UIFonts.BodySemi, 18, UITheme.Muted, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(118, 200), new Vector2(590, 26));
            UIFactory.MakeSlider(panel, new Vector2(730, 180), 420, SaveData.D.sfxVol, v => { SaveData.D.sfxVol = v; SaveData.Save(); }, out sfxVal);
            UIFactory.Img(panel, "Div1", null, new Color(0.86f, 0.81f, 0.71f, 0.85f), UIFactory.TL, UIFactory.TL, new Vector2(42, 264), new Vector2(1386, 2));

            UIFactory.Txt(panel, "SecGame", "GAMEPLAY", UIFonts.BodyBold, 20, UITheme.ForestMid, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(42, 282), new Vector2(300, 26));
            MakeSettingIcon(panel, Ico.speed, "UI/ui_orb_coral", UITheme.White, 44, 316);
            UIFactory.Txt(panel, "ShakeL", "SCREEN SHAKE", UIFonts.Display, 27, UITheme.Ink, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(118, 310), new Vector2(430, 34));
            UIFactory.Txt(panel, "ShakeD", "Subtle camera shake and zoom kicks on smashes.", UIFonts.BodySemi, 18, UITheme.Muted, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(118, 346), new Vector2(560, 26));
            UIFactory.MakeToggle(panel, new Vector2(730, 314), SaveData.D.screenShake == 1, v => { SaveData.D.screenShake = v ? 1 : 0; SaveData.Save(); });
            MakeSettingIcon(panel, Ico.open_with, "UI/ui_orb_green", UITheme.White, 44, 390);
            UIFactory.Txt(panel, "AssistL", "HIT ASSIST", UIFonts.Display, 27, UITheme.Ink, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(118, 384), new Vector2(430, 34));
            UIFactory.Txt(panel, "AssistD", "Slides your paddle to the ball when idle — you still flick to swing.", UIFonts.BodySemi, 18, UITheme.Muted, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(118, 420), new Vector2(590, 26));
            UIFactory.MakeToggle(panel, new Vector2(730, 388), SaveData.D.hitAssist == 1, v => { SaveData.D.hitAssist = v ? 1 : 0; SaveData.Save(); });
            UIFactory.Img(panel, "Div2", null, new Color(0.86f, 0.81f, 0.71f, 0.85f), UIFactory.TL, UIFactory.TL, new Vector2(42, 466), new Vector2(1386, 2));

            // controls card
            var ctrl = UIFactory.NewRect("ControlsCard", panel);
            ctrl.Pin(UIFactory.TL, UIFactory.TL, new Vector2(42, 484), new Vector2(1386, 146));
            var cbg = ctrl.gameObject.AddComponent<Image>(); cbg.sprite = UIFactory.S("UI/ui_r24"); cbg.type = Image.Type.Sliced; cbg.color = new Color(0.955f, 0.925f, 0.850f, 1f); cbg.raycastTarget = false;
            UIFactory.Txt(ctrl, "Title", "CONTROLS", UIFonts.BodyBold, 20, UITheme.ForestMid, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(24, 12), new Vector2(300, 26));
            UIFactory.Txt(ctrl, "L1", "Mobile:  drag to slide  ·  tap = drop shot  ·  swipe ↑ topspin  ·  swipe ↓ chop  ·  swipe ← → drive  ·  SMASH  ·  TOSS then SERVE", UIFonts.BodySemi, 19, UITheme.InkSoft, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(24, 44), new Vector2(1336, 26));
            UIFactory.Txt(ctrl, "L2", "Desktop:  A D move  ·  W/↑ topspin  ·  S/↓ chop  ·  F drive  ·  C drop  ·  mouse flick or click  ·  SPACE smash  ·  1–6 serve  ·  ESC pause", UIFonts.BodySemi, 19, UITheme.InkSoft, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(24, 74), new Vector2(1336, 26));
            UIFactory.Txt(ctrl, "L3", "Shots follow your finger: flick direction aims the ball (↑ topspin, ↓ chop, ← → drive, tap = drop shot), and longer flicks land deeper.", UIFonts.BodySemi, 19, UITheme.InkSoft, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(24, 104), new Vector2(1336, 26));

            UIFactory.Txt(panel, "SaveNote", "Settings save automatically to this device.", UIFonts.BodySemi, 18, UITheme.Muted, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(42, 656), new Vector2(600, 26));
            var reset = UIFactory.ArtBtn(panel, "ResetBtn", "UI/ui_btn_coral", UIFactory.TL, UIFactory.TL, new Vector2(42, 716), new Vector2(310, 76), OnResetClicked, 1.035f);
            resetBtnLabel = UIFactory.Txt(reset.transform, "Label", "RESET PROGRESS", UIFonts.Display, 25, UITheme.White, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(300, 46));
            var done = UIFactory.ArtBtn(panel, "DoneBtn", "UI/ui_btn_gold", UIFactory.BR, UIFactory.BR, new Vector2(-36, 18), new Vector2(250, 76), () => { SaveData.Save(); ShowScreen(MenuScreen.Main); }, 1.04f);
            UIFactory.Txt(done.transform, "Label", "DONE", UIFonts.Display, 32, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(230, 48));
        }

        void MakeSettingIcon(Transform panel, string icon, string orbSprite, Color iconCol, float x, float y)
        {
            var orb = UIFactory.Img(panel, "SetIcon", orbSprite, Color.white, UIFactory.TL, UIFactory.TL, new Vector2(x, y), new Vector2(56, 56));
            UIFactory.Txt(orb.transform, "Ic", icon, UIFonts.Icon, 30, iconCol, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(56, 56));
        }

        void OnResetClicked()
        {
            if (!resetArmed)
            {
                resetArmed = true; resetConfirmT = 3.5f; resetBtnLabel.text = "TAP AGAIN TO CONFIRM";
                AudioManager.I?.Ui("back", 0.6f);
            }
            else
            {
                resetArmed = false; resetBtnLabel.text = "RESET PROGRESS";
                SaveData.ResetAll();
                selectedCareerOrder = 0; selectedQuickIndex = 0;
                app.RefreshPlayerAppearance();
                app.PreviewOpponent(GameData.Opponents[0]);
                RefreshAll();
                AudioManager.I?.Ui("confirm", 0.7f);
            }
        }

        // ==================================================================
        // HOW TO PLAY (Playbook)
        // ==================================================================
        void BuildHowTo()
        {
            howtoScreen = MakeSubScreen("HowToScreen", out var panel, "PLAYBOOK", "Tap to drop, flick up for topspin, down to chop, sideways to drive. First to 11, win by 2.");
            string[] titles = { "MOVE & SLIDE", "SWIPE ↑ · TOPSPIN", "SWIPE ↓ · CHOP", "TAP · DROP SHOT", "← → DRIVE & SMASH", "AIM & HIGH GEAR" };
            string[] icons = { Ico.open_with, Ico.trending_up, Ico.trending_down, Ico.touch_app, Ico.swipe, Ico.emoji_events };
            string[] descs =
            {
                "Drag left or right on the court to slide your paddle with your finger. Hit Assist gently lines it up whenever you rest. Nothing swings on its own — every shot needs your flick or tap, and your gesture waits over a second for the ball to arrive.",
                "Flick UP as the ball arrives to loop a heavy topspin. Flick up-left or up-right to steer it into that corner, and flick longer for a deeper, faster loop. The ball dips over the net and kicks forward off the bounce.",
                "Flick DOWN to chop. The bat slices under the ball and sends it over with heavy backspin that floats, checks and sits up off the bounce. Angle the flick down-left or down-right to place it, and keep it short for a real problem ball.",
                "A quick TAP is a soft drop shot that floats over the net and dies near the front of the table — tap on the left or right half of the screen to aim it. The rival has to stretch forward, so a weak reply often pops up for your smash.",
                "Flick LEFT or RIGHT for a flat drive to that side. When the SMASH button glows gold, tap it (or SPACE) for a flat winner aimed at the open corner; it plays a steady drive when not glowing. Desktop keys: F drive, W/↑ topspin, S/↓ chop, C drop, hold A/D to steer.",
                "Direction places the ball, flick length sets depth. Keep rallies alive to fill HIGH GEAR — at 100% every shot supercharges for a few seconds. Read incoming spin by colour: cyan topspin, green backspin, mint drop shot. First to 11, win by 2 at 10–10."
            };
            Color[] cols = { UITheme.Teal, UITheme.Gold, UITheme.Blue, UITheme.Green, UITheme.Coral, UITheme.ForestMid };
            string[] orbs = { "UI/ui_orb_teal", "UI/ui_orb_gold", "UI/ui_orb_blue", "UI/ui_orb_green", "UI/ui_orb_coral", "UI/ui_orb_forest" };
            Color[] iconCols = { UITheme.White, UITheme.GoldText, UITheme.White, UITheme.White, UITheme.White, UITheme.White };
            for (int i = 0; i < 6; i++)
            {
                int c = i % 3, r = i / 3;
                var card = UIFactory.Art(panel, "Tile" + i, "UI/ui_card_soft", UIFactory.TL, UIFactory.TL, new Vector2(42 + c * 468, 142 + r * 322), new Vector2(450, 310));
                var orb = UIFactory.Img(card.transform, "Orb", orbs[i], Color.white, UIFactory.TL, UIFactory.TL, new Vector2(20, 18), new Vector2(60, 60));
                UIFactory.Txt(orb.transform, "Ic", icons[i], UIFonts.Icon, 33, iconCols[i], TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(60, 60));
                var num = UIFactory.Txt(card.transform, "Num", "0" + (i + 1), UIFonts.Display, 30, new Color(0.84f, 0.79f, 0.69f, 1f), TextAnchor.MiddleRight, UIFactory.TR, UIFactory.TR, new Vector2(-20, 20), new Vector2(70, 36));
                UIFactory.Txt(card.transform, "Title", titles[i], UIFonts.Display, 27, UITheme.Ink, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(94, 28), new Vector2(330, 40));
                UIFactory.Txt(card.transform, "Desc", descs[i], UIFonts.BodySemi, 19, UITheme.InkSoft, TextAnchor.UpperLeft, UIFactory.TL, UIFactory.TL, new Vector2(24, 94), new Vector2(404, 200), true);
                _ = num; _ = cols;
            }
            UIFactory.Txt(panel, "Foot", "Tip: pause any time from the top-right button or ESC. Change sound effects and assists in Settings.", UIFonts.BodySemi, 20, UITheme.Muted, TextAnchor.MiddleLeft, UIFactory.TL, UIFactory.TL, new Vector2(46, 800), new Vector2(1000, 30));
            var done = UIFactory.ArtBtn(panel, "DoneBtn", "UI/ui_btn_gold", UIFactory.BR, UIFactory.BR, new Vector2(-36, 18), new Vector2(250, 76), () => ShowScreen(MenuScreen.Main), 1.04f);
            UIFactory.Txt(done.transform, "Label", "GOT IT", UIFonts.Display, 32, UITheme.GoldText, TextAnchor.MiddleCenter, UIFactory.C, UIFactory.C, Vector2.zero, new Vector2(230, 48));
        }

        // ==================================================================
        // state / refresh
        // ==================================================================
        public void Show(MenuScreen screen)
        {
            root.gameObject.SetActive(true);
            RefreshAll();
            ShowScreen(screen, true);
        }

        public void Hide()
        {
            if (root != null) root.gameObject.SetActive(false);
        }

        public void ShowScreen(MenuScreen screen, bool silent = false)
        {
            if (screen != MenuScreen.Settings) SaveData.Save();
            topBar.gameObject.SetActive(screen == MenuScreen.Main);
            mainRoot.gameObject.SetActive(screen == MenuScreen.Main);
            quickScreen.gameObject.SetActive(screen == MenuScreen.Quick);
            careerScreen.gameObject.SetActive(screen == MenuScreen.Career);
            lockerScreen.gameObject.SetActive(screen == MenuScreen.Locker);
            settingsScreen.gameObject.SetActive(screen == MenuScreen.Settings);
            howtoScreen.gameObject.SetActive(screen == MenuScreen.HowTo);
            if (screen == MenuScreen.Career) selectedCareerOrder = Mathf.Min(SaveData.D.careerIndex, GameData.CareerCount - 1);
            if (screen == MenuScreen.Quick) selectedQuickIndex = Mathf.Clamp(selectedQuickIndex, 0, GameData.Opponents.Length - 1);
            if (screen == MenuScreen.Locker) lockerCoinsText.text = "COINS  " + UIFactory.Money(SaveData.D.coins);
            RefreshAll();
            if (app != null) app.OnScreenShown(screen);
            if (!silent) AudioManager.I?.Ui("click", 0.40f);
        }

        public void RefreshAll()
        {
            if (!hasBuilt) return;
            RefreshTop();
            RefreshMain();
            RefreshCareer();
            RefreshQuick();
            RefreshLocker();
        }

        void RefreshTop()
        {
            coinText.text = UIFactory.Money(SaveData.D.coins);
            int ci = SaveData.D.careerIndex;
            string rank = ci <= 2 ? "ROOKIE" : (ci <= 5 ? "CONTENDER" : (ci <= 8 ? "ELITE" : (ci < GameData.CareerCount ? "FINALIST" : "CHAMPION")));
            topRankText.text = $"{rank} · {ci}/{GameData.CareerCount} WINS";
        }

        void RefreshMain()
        {
            int ci = SaveData.D.careerIndex;
            if (careerMainSub != null) careerMainSub.text = ci >= GameData.CareerCount ? "ROAD TO HIGH · CAREER COMPLETE" : $"ROAD TO HIGH · MATCH {ci + 1} OF {GameData.CareerCount}";
            if (ci < GameData.CareerCount)
            {
                var opp = GameData.GetOpponentByOrder(ci);
                nextTag.text = "NEXT MATCH  ·  ROAD TO HIGH";
                nextFlag.sprite = UIFactory.S("UI/" + opp.flag);
                nextTitle.text = opp.name; nextTitle.fontSize = 33;
                nextSub.text = $"\"{opp.nickname}\"  ·  {opp.rating} OVR  ·  {opp.Arena.name}";
                nextBtnLabel.text = "PLAY";
            }
            else
            {
                nextTag.text = "CAREER COMPLETE";
                nextFlag.sprite = UIFactory.S("UI/brand_emblem");
                nextTitle.text = "CHOPPERS CHAMPION"; nextTitle.fontSize = 28;
                nextSub.text = "Every rival beaten — play Quick Match to stay sharp.";
                nextBtnLabel.text = "PLAY";
            }
        }

        void Update()
        {
            if (!root.gameObject.activeSelf) return;
            float dt = Time.unscaledDeltaTime;
            tipTimer += dt;
            if (tipTimer > 7f) { tipTimer = 0f; tipIdx = (tipIdx + 1) % tips.Length; tipText.text = tips[tipIdx]; }
            if (tipText != null && string.IsNullOrEmpty(tipText.text)) tipText.text = tips[0];
            if (resetArmed)
            {
                resetConfirmT -= dt;
                if (resetConfirmT <= 0f) { resetArmed = false; resetBtnLabel.text = "RESET PROGRESS"; }
            }
            // gentle logo bob + sticker life
            if (mainRoot != null && mainRoot.gameObject.activeSelf && logoHigh != null)
                logoHigh.localScale = Vector3.one * (1f + 0.012f * Mathf.Sin(Time.unscaledTime * 2.1f));
        }
    }

    /// <summary>Crisp pop-in animation for menu panels (unscaled time).</summary>
    public class UIPopIn : MonoBehaviour
    {
        CanvasGroup cg;
        float t;
        void OnEnable()
        {
            cg = GetComponent<CanvasGroup>();
            if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f; t = 0f;
            transform.localScale = Vector3.one * 0.975f;
        }
        void Update()
        {
            if (cg == null) return;
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / 0.24f);
            float e = 1f - Mathf.Pow(1f - u, 3f);
            cg.alpha = e;
            float s = Mathf.LerpUnclamped(0.975f, 1f, e);
            transform.localScale = new Vector3(s, s, 1f);
            if (u >= 1f) { cg.alpha = 1f; transform.localScale = Vector3.one; enabled = false; }
        }
    }
}
