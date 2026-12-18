using System;
using System.Collections.Generic;

namespace Caravan.Rules
{
    // Plain fields and lists only, so Unity's JsonUtility can save it and the wallpaper can read it.
    // Times are local ISO-8601 strings ("" = none).
    [Serializable]
    public class GameState
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public string startDay = "";        // yyyy-MM-dd of first launch, for "days on the road"
        public string day = "";             // the game day currently open
        public List<Pot> pots = new List<Pot>();
        public int bucketWater;
        public int glassesToday;
        public string lastGlassAt = "";
        public string meditationStartedAt = ""; // non-empty while in meditation mode
        public bool meditationCredited;         // the open session already earned its day's credit
        public bool meditatedToday;
        public List<ItemCount> inventory = new List<ItemCount>();
        public List<string> book = new List<string>();          // pressed flower ids
        public List<Decoration> decorations = new List<Decoration>();
    }

    public enum Stage { Empty = -1, Seed = 0, Sprout = 1, Bud = 2, Bloom = 3 }

    [Serializable]
    public class Pot
    {
        public int stage = (int)Stage.Empty;
        public string species = "";
        public string colour = "";
        public float chance;
        public bool wateredToday;

        public Stage Stage => (Stage)stage;
        public bool IsPlanted => stage != (int)Stage.Empty;
    }

    [Serializable]
    public class ItemCount
    {
        public string id;
        public int count;
    }

    [Serializable]
    public class Decoration
    {
        public string section;
        public string colourA;
        public string colourB;
    }
}
