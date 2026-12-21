using System;
using System.Collections.Generic;
using UnityEngine;

namespace TableTennisHigh
{
    public class ArenaDef
    {
        public string id, name, subtitle, city, tagline, ambience, sky, groundTex;
        public Color c1, c2, c3, glow, fogColor, ambientSky, ambientEquator, ambientGround, sunColor;
        public float fogDensity = 0.0045f, ambientIntensity = 1.0f, sunIntensity = 1.35f, skyExposure = 1f, skyRotation = 0f;
        public float bloom = 0.22f, exposure = 0.15f, saturation = 8f, contrast = 10f, vignette = 0.12f;
        public Vector3 sunEuler = new Vector3(45f, -35f, 0f);
        public Vector3 menuCamPos, menuCamTarget, introCamPos, introCamTarget;
        public float menuFov = 40f, introFov = 50f;
        // v2.2 art direction: sky haze, fill light, colour grading
        public float skySaturation = 1.1f, hazeStrength = 0.9f, hazeStart = 8f, hazeEnd = -1f;
        public float fillIntensity = 0.32f, shadowStrength = 0.84f;
        public Color fillColor = new Color(0.72f, 0.83f, 0.95f);
        public float wbTemp = 0f, wbTint = 0f, grain = 0.03f;
        public Color shadowGain = new Color(1f, 1f, 1f), midGain = new Color(1f, 1f, 1f), highGain = new Color(1f, 1f, 1f);
        public float seaLevel = -7.5f;
        // optional: elevate the key light above the HDRI sun disc (keeps sun glints/sky aligned while lighting the court richly)
        public float sunKeyElevation = -1f;
        public Color skyTint = Color.white;

        /// <summary>True direction toward the sun disc in the HDRI sky (for water glints & sun glow).</summary>
        public Vector3 SunDiscToward => -(Quaternion.Euler(sunEuler) * Vector3.forward).normalized;

        /// <summary>Direction toward the key light (HDRI sun, or same azimuth raised to sunKeyElevation).</summary>
        public Vector3 KeySunToward
        {
            get
            {
                Vector3 t = SunDiscToward;
                if (sunKeyElevation < 0f) return t;
                float az = Mathf.Atan2(t.x, t.z);
                float el = sunKeyElevation * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el));
            }
        }
    }

    public class OpponentDef
    {
        public string id, name, nickname, country, flag, arenaId, quote, style;
        public int rating, number, careerOrder, reward, paddleIndex, favoriteServe;
        public float reaction = 0.22f, moveSpeed = 2.6f, errorRate = 0.16f, smashChance = 0.15f, topspinChance = 0.35f, aggression = 0.5f, speedMul = 1.0f, reach = 0.40f;
        public ArenaDef Arena => GameData.GetArena(arenaId);
        public PaddleDef Paddle => GameData.Paddles[Mathf.Clamp(paddleIndex, 0, GameData.Paddles.Length - 1)];
    }

    public class PaddleDef
    {
        public string id, name, desc, texture, backTexture, label;
        public int cost;
        public Color accent, handle;
        public float power, spin, control;
    }

    public static class GameData
    {
        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h.StartsWith("#") ? h : "#" + h, out var c);
            return c;
        }

        /// <summary>Number of rivals on the Road to High career ladder (careerOrder 0..CareerCount-1).</summary>
        public const int CareerCount = 11;

        public static readonly List<ArenaDef> Arenas = new List<ArenaDef>
        {
            new ArenaDef
            {
                id = "meadow", name = "MEADOW CLUB", subtitle = "Garden Court · Surrey", city = "SURREY", tagline = "Fresh cut grass. Pure focus.",
                ambience = "amb_meadow", sky = "sky_meadow", groundTex = "ground_grass",
                c1 = Hex("2D6A4F"), c2 = Hex("E9C46A"), c3 = Hex("1D4B3F"), glow = Hex("F2C35A"),
                fogColor = Hex("D7E6EE"), ambientSky = new Color(0.52f, 0.66f, 0.86f), ambientEquator = new Color(0.46f, 0.56f, 0.42f), ambientGround = new Color(0.20f, 0.25f, 0.16f),
                sunColor = new Color(1.0f, 0.93f, 0.80f), sunIntensity = 1.56f, sunEuler = new Vector3(47.5f, -75.2f, 0f), skyExposure = 0.86f, skyRotation = 70f,
                fogDensity = 0.0021f, ambientIntensity = 1.0f, bloom = 0.0f, exposure = 0.09f, saturation = 3.8f, contrast = 11f, vignette = 0.12f,
                skySaturation = 1.18f, hazeStrength = 0.90f, hazeStart = 9f, hazeEnd = -1f,
                fillColor = new Color(0.70f, 0.82f, 1.0f), fillIntensity = 0.46f, shadowStrength = 0.86f,
                wbTemp = 3f, wbTint = 0f, grain = 0.028f,
                shadowGain = new Color(0.95f, 0.99f, 1.06f), midGain = new Color(1f, 1f, 1f), highGain = new Color(1.04f, 1.01f, 0.96f),
                menuCamPos = new Vector3(2.55f, 1.72f, -4.55f), menuCamTarget = new Vector3(-0.72f, 0.95f, 0.42f), menuFov = 42f,
                introCamPos = new Vector3(2.35f, 2.25f, -4.75f), introCamTarget = new Vector3(-0.15f, 0.95f, 0.35f), introFov = 50f
            },
            new ArenaDef
            {
                id = "coast", name = "COASTAL LINKS", subtitle = "Seaside Links · Cornwall", city = "CORNWALL", tagline = "Sea breeze. Wide open skies.",
                ambience = "amb_coast", sky = "sky_coast", groundTex = "ground_links",
                c1 = Hex("1E6B7A"), c2 = Hex("F2A65A"), c3 = Hex("234B3E"), glow = Hex("F6B45E"),
                fogColor = Hex("EDBB94"), ambientSky = new Color(0.46f, 0.52f, 0.80f), ambientEquator = new Color(0.58f, 0.44f, 0.42f), ambientGround = new Color(0.20f, 0.19f, 0.20f),
                sunColor = new Color(1.0f, 0.72f, 0.44f), sunIntensity = 1.9f, sunEuler = new Vector3(6.8f, 152.2f, 0f), skyExposure = 0.80f, skyRotation = 282f,
                fogDensity = 0.0026f, ambientIntensity = 1.0f, bloom = 0.0f, exposure = 0.085f, saturation = 4.6f, contrast = 11f, vignette = 0.14f,
                skySaturation = 1.16f, hazeStrength = 0.90f, hazeStart = 7f, hazeEnd = -1f,
                fillColor = new Color(0.94f, 0.78f, 0.86f), fillIntensity = 0.78f, shadowStrength = 0.82f,
                wbTemp = 8f, wbTint = 2f, grain = 0.028f,
                shadowGain = new Color(0.92f, 0.96f, 1.10f), midGain = new Color(1.02f, 0.99f, 0.97f), highGain = new Color(1.07f, 1.01f, 0.92f),
                seaLevel = -7.5f, sunKeyElevation = 30f,
                menuCamPos = new Vector3(2.75f, 1.70f, -4.55f), menuCamTarget = new Vector3(-0.78f, 0.95f, 0.48f), menuFov = 42f,
                introCamPos = new Vector3(2.45f, 2.22f, -4.80f), introCamTarget = new Vector3(-0.15f, 0.95f, 0.40f), introFov = 50f
            },
            new ArenaDef
            {
                id = "alpine", name = "ALPINE PINES", subtitle = "Mountain Clearing · Banff", city = "BANFF", tagline = "Crisp mountain air. Quiet intensity.",
                ambience = "amb_alpine", sky = "sky_alpine", groundTex = "ground_grass",
                c1 = Hex("285A4A"), c2 = Hex("E6C36A"), c3 = Hex("1C3F35"), glow = Hex("F0C86B"),
                fogColor = Hex("C6D9EE"), ambientSky = new Color(0.48f, 0.64f, 0.92f), ambientEquator = new Color(0.40f, 0.50f, 0.44f), ambientGround = new Color(0.16f, 0.21f, 0.17f),
                sunColor = new Color(1.0f, 0.96f, 0.88f), sunIntensity = 1.80f, sunEuler = new Vector3(52f, 135f, 0f), skyExposure = 0.82f, skyRotation = 132f,
                fogDensity = 0.0009f, ambientIntensity = 1.0f, bloom = 0.0f, exposure = 0.075f, saturation = 4.8f, contrast = 11f, vignette = 0.12f,
                skySaturation = 1.34f, hazeStrength = 0.80f, hazeStart = 6f, hazeEnd = -1f, skyTint = new Color(0.88f, 0.96f, 1.12f),
                fillColor = new Color(0.68f, 0.82f, 1.0f), fillIntensity = 0.55f, shadowStrength = 0.86f,
                wbTemp = 0f, wbTint = 0f, grain = 0.028f,
                shadowGain = new Color(0.93f, 0.98f, 1.08f), midGain = new Color(1f, 1f, 1f), highGain = new Color(1.04f, 1.02f, 0.97f),
                menuCamPos = new Vector3(2.60f, 1.72f, -4.60f), menuCamTarget = new Vector3(-0.74f, 0.95f, 0.44f), menuFov = 42f,
                introCamPos = new Vector3(2.40f, 2.24f, -4.80f), introCamTarget = new Vector3(-0.15f, 0.95f, 0.36f), introFov = 50f
            }
        };

        // Career: 0-2 Meadow Club, 3-5 Coastal Links, 6-10 Alpine Pines (Volkov then Mehta final boss)
        public static readonly OpponentDef[] Opponents =
        {
            new OpponentDef
            {
                id = "riku", name = "RIKU TANAKA", nickname = "THE SPARK", country = "JAPAN", flag = "flag_jpn", arenaId = "meadow", careerOrder = 0, rating = 62, number = 4,
                paddleIndex = 0, favoriteServe = (int)ServeType.Pendulum,
                quote = "Quick hands, quicker serves. Riku opens with a razor pendulum and never lets you settle.", style = "Speedster · Fast pendulum serves", reward = 180,
                reaction = 0.26f, moveSpeed = 2.45f, errorRate = 0.21f, smashChance = 0.08f, topspinChance = 0.28f, aggression = 0.42f, speedMul = 0.92f, reach = 0.40f
            },
            new OpponentDef
            {
                id = "luca", name = "LUCA VEGA", nickname = "EL FUEGO", country = "BRAZIL", flag = "flag_bra", arenaId = "meadow", careerOrder = 1, rating = 70, number = 7,
                paddleIndex = 2, favoriteServe = (int)ServeType.Tomahawk,
                quote = "Heavy topspin looper with a fiery tomahawk serve and a showman's follow-through. Watch the high bounce.", style = "Topspin looper · Tomahawk serve", reward = 220,
                reaction = 0.24f, moveSpeed = 2.65f, errorRate = 0.18f, smashChance = 0.13f, topspinChance = 0.55f, aggression = 0.52f, speedMul = 1.0f, reach = 0.41f
            },
            new OpponentDef
            {
                id = "jade", name = "JADE CARTER", nickname = "SHOWTIME", country = "USA", flag = "flag_usa", arenaId = "meadow", careerOrder = 2, rating = 76, number = 9,
                paddleIndex = 1, favoriteServe = (int)ServeType.Hook,
                quote = "A counter-attacker with a deceptive hook serve and a lethal backhand chop. Stay patient.", style = "Counter-attacker · Hook serve", reward = 260,
                reaction = 0.22f, moveSpeed = 2.75f, errorRate = 0.16f, smashChance = 0.17f, topspinChance = 0.30f, aggression = 0.55f, speedMul = 1.01f, reach = 0.42f
            },
            new OpponentDef
            {
                id = "astrid", name = "ASTRID LIND", nickname = "ICE WALL", country = "SWEDEN", flag = "flag_swe", arenaId = "coast", careerOrder = 3, rating = 79, number = 2,
                paddleIndex = 5, favoriteServe = (int)ServeType.GhostChop,
                quote = "Nothing gets past her. Astrid returns everything, floats heavy backspin and waits for your mistake.", style = "Defender · Unbreakable wall", reward = 320,
                reaction = 0.20f, moveSpeed = 2.85f, errorRate = 0.13f, smashChance = 0.12f, topspinChance = 0.30f, aggression = 0.42f, speedMul = 1.0f, reach = 0.43f
            },
            new OpponentDef
            {
                id = "amelie", name = "AMÉLIE LAURENT", nickname = "LA TEMPÊTE", country = "FRANCE", flag = "flag_fra", arenaId = "coast", careerOrder = 4, rating = 83, number = 5,
                paddleIndex = 0, favoriteServe = (int)ServeType.FlickPunch,
                quote = "Elegant footwork, stormy forehand. She will move you corner to corner, then flick a serve past you.", style = "All-court · Flick serves", reward = 360,
                reaction = 0.18f, moveSpeed = 3.0f, errorRate = 0.115f, smashChance = 0.22f, topspinChance = 0.42f, aggression = 0.62f, speedMul = 1.04f, reach = 0.43f
            },
            new OpponentDef
            {
                id = "minjun", name = "MIN-JUN PARK", nickname = "LIGHTNING", country = "SOUTH KOREA", flag = "flag_kor", arenaId = "coast", careerOrder = 5, rating = 86, number = 3,
                paddleIndex = 1, favoriteServe = (int)ServeType.ReversePendulum,
                quote = "Blink and the point is gone. Min-jun plays at supersonic tempo with rapid reverse pendulum serves.", style = "Rapid-fire · Reverse pendulum", reward = 420,
                reaction = 0.16f, moveSpeed = 3.15f, errorRate = 0.10f, smashChance = 0.26f, topspinChance = 0.45f, aggression = 0.70f, speedMul = 1.07f, reach = 0.44f
            },
            new OpponentDef
            {
                id = "jonas", name = "JONAS BRANDT", nickname = "THE MACHINE", country = "GERMANY", flag = "flag_ger", arenaId = "alpine", careerOrder = 6, rating = 88, number = 6,
                paddleIndex = 3, favoriteServe = (int)ServeType.Tomahawk,
                quote = "Precision in every movement. Jonas gives you nothing for free — every serve lands on a dime.", style = "Percentages · Clinical drives", reward = 500,
                reaction = 0.15f, moveSpeed = 3.1f, errorRate = 0.085f, smashChance = 0.26f, topspinChance = 0.45f, aggression = 0.66f, speedMul = 1.07f, reach = 0.45f
            },
            new OpponentDef
            {
                id = "sofia", name = "SOFIA REYES", nickname = "LA REINA", country = "SPAIN", flag = "flag_esp", arenaId = "alpine", careerOrder = 7, rating = 91, number = 8,
                paddleIndex = 4, favoriteServe = (int)ServeType.Hook,
                quote = "Spin doctor. Her hook and reverse pendulum serves are a nightmare — read the wrist or lose the point.", style = "Spin doctor · Heavy sidespin", reward = 560,
                reaction = 0.14f, moveSpeed = 3.2f, errorRate = 0.075f, smashChance = 0.29f, topspinChance = 0.50f, aggression = 0.72f, speedMul = 1.09f, reach = 0.45f
            },
            new OpponentDef
            {
                id = "mei", name = "MEI LIN", nickname = "DRAGON WALL", country = "CHINA", flag = "flag_chn", arenaId = "alpine", careerOrder = 8, rating = 94, number = 1,
                paddleIndex = 2, favoriteServe = (int)ServeType.GhostChop,
                quote = "The world number one. Perfect balance, relentless pressure, ghost serves and zero hesitation.", style = "Complete player · Ghost serves", reward = 680,
                reaction = 0.125f, moveSpeed = 3.35f, errorRate = 0.06f, smashChance = 0.33f, topspinChance = 0.55f, aggression = 0.78f, speedMul = 1.12f, reach = 0.46f
            },
            new OpponentDef
            {
                id = "volkov", name = "SERGEI VOLKOV", nickname = "THE TSAR", country = "SERBIA", flag = "flag_srb", arenaId = "alpine", careerOrder = 9, rating = 98, number = 0,
                paddleIndex = 3, favoriteServe = (int)ServeType.FlickPunch,
                quote = "The penultimate wall of the Road to High. Out-hit the Tsar and only one summit remains.", style = "Title enforcer · Raw power", reward = 1000,
                reaction = 0.11f, moveSpeed = 3.5f, errorRate = 0.05f, smashChance = 0.38f, topspinChance = 0.48f, aggression = 0.86f, speedMul = 1.15f, reach = 0.47f
            },
            new OpponentDef
            {
                id = "arjun", name = "ARJUN MEHTA", nickname = "THE BENGAL TIGER", country = "INDIA", flag = "flag_ind", arenaId = "alpine", careerOrder = 10, rating = 99, number = 11,
                paddleIndex = 4, favoriteServe = (int)ServeType.FlickPunch,
                quote = "The new final boss of Table Tennis Choppers. Arjun prowls the table with lightning footwork and a flick serve that skids off the edge — beat him to be crowned champion of Table Tennis Choppers.", style = "Final boss · Unstoppable attack", reward = 1200,
                reaction = 0.10f, moveSpeed = 3.55f, errorRate = 0.042f, smashChance = 0.40f, topspinChance = 0.52f, aggression = 0.88f, speedMul = 1.16f, reach = 0.48f
            }
        };

        public static readonly PaddleDef[] Paddles =
        {
            new PaddleDef { id = "crimson", name = "CLASSIC CRIMSON", label = "CRIMSON", desc = "Tournament-grade sticky red rubber with a balanced five-ply blade.", cost = 0, texture = "rubber_front_0", backTexture = "rubber_back_0", accent = Hex("F2C56A"), handle = Hex("8A5A2E"), power = 0.72f, spin = 0.72f, control = 0.86f },
            new PaddleDef { id = "azure", name = "AZURE TIDE", label = "AZURE", desc = "Cool blue rubber tuned for fast counter-attacks and clean blocks.", cost = 450, texture = "rubber_front_1", backTexture = "rubber_back_1", accent = Hex("75D8E8"), handle = Hex("0F3B54"), power = 0.80f, spin = 0.76f, control = 0.80f },
            new PaddleDef { id = "solar", name = "SOLAR FLARE", label = "SOLAR", desc = "Aggressive orange sheet with explosive bounce for power loopers.", cost = 650, texture = "rubber_front_2", backTexture = "rubber_back_2", accent = Hex("FFD66B"), handle = Hex("5E2E12"), power = 0.90f, spin = 0.78f, control = 0.68f },
            new PaddleDef { id = "apex", name = "GOLDEN APEX", label = "APEX", desc = "Championship gold weave built for precision placement and spin.", cost = 950, texture = "rubber_front_3", backTexture = "rubber_back_3", accent = Hex("FFE08A"), handle = Hex("2D2618"), power = 0.86f, spin = 0.86f, control = 0.84f },
            new PaddleDef { id = "violet", name = "ULTRA VIOLET", label = "VIOLET", desc = "High-grip violet rubber engineered for heavy, dipping spin.", cost = 1300, texture = "rubber_front_4", backTexture = "rubber_back_4", accent = Hex("D8B7FF"), handle = Hex("2A1B46"), power = 0.86f, spin = 0.94f, control = 0.78f },
            new PaddleDef { id = "ice", name = "CHAMPION'S ICE", label = "ICE", desc = "Limited edition pearl-white sheet. Pure showmanship, total control.", cost = 1900, texture = "rubber_front_5", backTexture = "rubber_back_5", accent = Hex("7FD7E4"), handle = Hex("D7E0E4"), power = 0.95f, spin = 0.92f, control = 0.90f }
        };

        public static ArenaDef GetArena(string id)
        {
            foreach (var a in Arenas) if (a.id == id) return a;
            return Arenas[0];
        }

        public static OpponentDef GetOpponent(string id)
        {
            foreach (var o in Opponents) if (o.id == id) return o;
            return Opponents[0];
        }

        public static OpponentDef GetOpponentByOrder(int order)
        {
            foreach (var o in Opponents) if (o.careerOrder == order) return o;
            return Opponents[0];
        }

        public static int StarsForWin(int playerGamesLost, int pointDiff)
        {
            int stars = 2;
            if (playerGamesLost == 0 || pointDiff >= 14) stars = 3;
            return stars;
        }
    }

    [Serializable]
    public class SaveModel
    {
        public int careerIndex = 0;
        public int coins = 300;
        public int[] stars = new int[GameData.CareerCount];
        public int paddleMask = 1;
        public int equippedPaddle = 0;
        public float ambVol = 0.55f;
        public float sfxVol = 0.85f;
        public int screenShake = 1;
        public int hitAssist = 1;
        public int hintsSeen = 0;
        public int totalWins = 0;
        public int totalMatches = 0;
        public int bestRally = 0;
        public int serveSel = 0;
    }

    public static class SaveData
    {
        const string Key = "TTC_Save_v2";
        const string LegacyKeyV1 = "TTH_Save_v1";
        const string LegacyKeyV2 = "TTH_Save_v2";
        static SaveModel data;
        public static SaveModel D
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static void Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            // migrate saves written under the old game name (keep career progress / coins / paddles)
            if (string.IsNullOrEmpty(json)) json = PlayerPrefs.GetString(LegacyKeyV2, "");
            if (string.IsNullOrEmpty(json)) json = PlayerPrefs.GetString(LegacyKeyV1, "");
            bool loaded = false;
            if (!string.IsNullOrEmpty(json))
            {
                try { data = JsonUtility.FromJson<SaveModel>(json); loaded = data != null; } catch { data = null; }
            }
            if (data == null) data = new SaveModel();
            if (data.stars == null || data.stars.Length != GameData.CareerCount)
            {
                // v2.1 saves had 10 rivals; the Indian rival (Arjun Mehta) is appended as careerOrder 10,
                // so existing star indices stay valid and the new final slot simply starts empty.
                var arr = new int[GameData.CareerCount];
                if (data.stars != null) Array.Copy(data.stars, arr, Mathf.Min(GameData.CareerCount, data.stars.Length));
                data.stars = arr;
            }
            data.careerIndex = Mathf.Clamp(data.careerIndex, 0, GameData.CareerCount);
            data.equippedPaddle = Mathf.Clamp(data.equippedPaddle, 0, GameData.Paddles.Length - 1);
            data.serveSel = Mathf.Clamp(data.serveSel, 0, ServeCatalog.Count - 1);
            if (data.ambVol <= 0.001f) data.ambVol = 0.55f;
            if (data.sfxVol <= 0.001f) data.sfxVol = 0.85f;
            if ((data.paddleMask & 1) == 0) data.paddleMask |= 1;
            _ = loaded;
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(D));
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            data = new SaveModel();
            Save();
        }

        public static bool IsPaddleUnlocked(int index) => (D.paddleMask & (1 << index)) != 0;

        public static void UnlockPaddle(int index)
        {
            D.paddleMask |= (1 << index);
            Save();
        }
    }
}
