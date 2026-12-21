using UnityEngine;

namespace TableTennisHigh
{
    public enum ServeType { Pendulum = 0, ReversePendulum = 1, Tomahawk = 2, Hook = 3, GhostChop = 4, FlickPunch = 5 }

    public class ServeDef
    {
        public ServeType type;
        public string id => type.ToString();
        public string name;        // display name
        public string shortName;   // compact chip/button name
        public string spinShort;   // short spin read-out
        public string desc;        // one line description
        public string icon;        // Material Icons glyph
        public Color accent;
        // physics recipe
        public float top;          // topspin (+) / backspin (-)
        public float side;         // + = curves right from server's view
        public float timeScale;    // <1 faster, >1 slower
        public float depthMin, depthMax; // target landing distance from net on receiver side (m)
        public float placementBias; // added lateral target bias (-1..1) * 0.25m
        public float tossScale = 1f; // toss height multiplier (low flick toss = 0.84)
        public Color trailColor;
        // readable spin call-out
        public string spinKind;    // TOPSPIN / BACKSPIN / SIDE
        public string spinFeel;    // behavioural hint shown in the spin call-out
    }

    public static class ServeCatalog
    {
        public static readonly ServeDef[] All =
        {
            new ServeDef
            {
                type = ServeType.Pendulum, name = "PENDULUM", shortName = "PENDULUM", spinShort = "SIDE + BACKSPIN",
                desc = "Forehand pendulum: bat brushes underneath the ball from right to left. Skids low and breaks away.",
                icon = "\ue8d4", accent = new Color(0.30f, 0.72f, 0.90f),
                top = -0.45f, side = -0.80f, timeScale = 1.04f, depthMin = 0.80f, depthMax = 0.96f, placementBias = 0f,
                trailColor = new Color(0.62f, 0.86f, 1.0f), spinKind = "SIDE + BACKSPIN", spinFeel = "SKIDS & BREAKS AWAY"
            },
            new ServeDef
            {
                type = ServeType.ReversePendulum, name = "REVERSE PENDULUM", shortName = "REV. PENDULUM", spinShort = "SIDE + BACKSPIN",
                desc = "Bat sweeps under and across the other way. The ball breaks in the opposite direction off the bounce.",
                icon = "\ue419", accent = new Color(0.35f, 0.82f, 0.76f),
                top = -0.42f, side = 0.80f, timeScale = 1.04f, depthMin = 0.80f, depthMax = 0.96f, placementBias = 0.08f,
                trailColor = new Color(0.62f, 0.98f, 0.88f), spinKind = "SIDE + BACKSPIN", spinFeel = "BREAKS THE OTHER WAY"
            },
            new ServeDef
            {
                type = ServeType.Tomahawk, name = "TOMAHAWK", shortName = "TOMAHAWK", spinShort = "TOPSPIN + SIDE",
                desc = "Axe action from high right over the top of the ball. Fast, deep kick that attacks the body.",
                icon = "\uea0b", accent = new Color(0.96f, 0.67f, 0.24f),
                top = 0.55f, side = -0.55f, timeScale = 0.92f, depthMin = 1.02f, depthMax = 1.20f, placementBias = -0.05f,
                trailColor = new Color(1.0f, 0.84f, 0.58f), spinKind = "TOPSPIN + SIDE", spinFeel = "DIPS & KICKS FORWARD"
            },
            new ServeDef
            {
                type = ServeType.Hook, name = "HOOK", shortName = "HOOK", spinShort = "HEAVY SIDESPIN",
                desc = "Upright blade hooks around the side of the ball. Vicious sidespin that swings wide off the table.",
                icon = "\ue41a", accent = new Color(0.64f, 0.54f, 0.92f),
                top = -0.12f, side = 0.95f, timeScale = 1.02f, depthMin = 0.68f, depthMax = 0.86f, placementBias = 0.12f,
                trailColor = new Color(0.86f, 0.78f, 1.0f), spinKind = "HEAVY SIDESPIN", spinFeel = "SWINGS WIDE IN THE AIR"
            },
            new ServeDef
            {
                type = ServeType.GhostChop, name = "GHOST CHOP", shortName = "GHOST CHOP", spinShort = "HEAVY BACKSPIN",
                desc = "High-to-low slice straight under the ball. It floats over, checks up and barely crawls off the table.",
                icon = "\ue8e3", accent = new Color(0.42f, 0.76f, 0.56f),
                top = -1.05f, side = 0.0f, timeScale = 1.14f, depthMin = 0.50f, depthMax = 0.66f, placementBias = 0f,
                trailColor = new Color(0.64f, 0.96f, 0.78f), spinKind = "HEAVY BACKSPIN", spinFeel = "FLOATS, CHECKS & CRAWLS"
            },
            new ServeDef
            {
                type = ServeType.FlickPunch, name = "FLICK PUNCH", shortName = "FLICK", spinShort = "FAST TOPSPIN",
                desc = "Short backhand flick: low toss, quick brush over the top, sudden pace into the deep corners.",
                icon = "\ue3e7", accent = new Color(0.94f, 0.46f, 0.34f),
                top = 0.65f, side = 0.20f, timeScale = 0.86f, depthMin = 1.08f, depthMax = 1.24f, placementBias = 0f, tossScale = 0.84f,
                trailColor = new Color(1.0f, 0.80f, 0.64f), spinKind = "FAST TOPSPIN", spinFeel = "SNAPS FORWARD & DEEP"
            }
        };

        public static int Count => All.Length;

        public static ServeDef Get(ServeType type) => All[Mathf.Clamp((int)type, 0, All.Length - 1)];
        public static ServeDef Get(int index) => All[Mathf.Clamp(index, 0, All.Length - 1)];
    }
}
