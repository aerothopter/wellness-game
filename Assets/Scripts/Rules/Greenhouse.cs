using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Caravan.Rules
{
    // All game rules for the MVP. No Unity types, so it runs under plain .NET tests.
    // Every action first rolls the calendar forward to `now`, so a day missed while the app was closed
    // is settled (auto-water, growth rolls) before anything new happens.
    public class Greenhouse
    {
        public const int PotCount = 8;
        public const int GlassCap = 8;
        public static readonly TimeSpan GlassGap = TimeSpan.FromMinutes(30);
        public static readonly TimeSpan MeditationMinimum = TimeSpan.FromMinutes(5);
        public const float BaseChance = 0.5f;
        public const float ChanceStep = 0.05f;
        public const string CommonSpecies = "common";
        public static readonly string[] CommonColours = { "red", "yellow", "blue" };
        public static readonly string[] Sections = { "side", "front", "roof", "wheels", "bench" };

        const string DayFormat = "yyyy-MM-dd";
        const string TimeFormat = "yyyy-MM-ddTHH:mm:ss";

        public GameState State { get; }
        readonly Func<double> rng;

        // rng returns a value in [0, 1).
        public Greenhouse(GameState state, Func<double> rng)
        {
            State = state;
            this.rng = rng;
            while (State.pots.Count < PotCount) State.pots.Add(new Pot());
        }

        public static GameState NewGame(DateTime now)
        {
            var s = new GameState { startDay = FormatDay(now), day = FormatDay(now) };
            for (int i = 0; i < PotCount; i++) s.pots.Add(new Pot());
            return s;
        }

        public int DaysOnRoad(DateTime now) => (now.Date - ParseDay(State.startDay)).Days + 1;

        // ---------- Calendar ----------

        public void Advance(DateTime now)
        {
            while (ParseDay(State.day) < now.Date)
            {
                EndDay();
                State.day = FormatDay(ParseDay(State.day).AddDays(1));
            }
        }

        void EndDay()
        {
            DateTime dayEnd = ParseDay(State.day).AddDays(1);
            // A session still open at midnight counts for the day it started, once it has run 5 minutes.
            if (InMeditation && !State.meditationCredited
                && ParseTime(State.meditationStartedAt).Date == ParseDay(State.day)
                && dayEnd - ParseTime(State.meditationStartedAt) >= MeditationMinimum)
            {
                State.meditatedToday = true;
                State.meditationCredited = true;
            }

            // Leftover bucket water waters the unwatered growing pots, picked at random.
            var thirsty = State.pots.Where(p => NeedsWater(p)).ToList();
            while (State.bucketWater > 0 && thirsty.Count > 0)
            {
                int i = (int)(rng() * thirsty.Count);
                thirsty[i].wateredToday = true;
                thirsty.RemoveAt(i);
                State.bucketWater--;
            }

            foreach (var pot in State.pots)
            {
                if (!pot.IsPlanted || pot.Stage == Stage.Bloom) { pot.wateredToday = false; continue; }
                int rolls = (pot.wateredToday ? 1 : 0) + (State.meditatedToday ? 1 : 0);
                if (rolls > 0)
                {
                    bool hit = false;
                    for (int r = 0; r < rolls; r++) hit |= rng() < pot.chance;
                    if (hit) { pot.stage++; pot.chance = BaseChance; }
                    else pot.chance = Math.Min(1f, pot.chance + ChanceStep);
                }
                pot.wateredToday = false;
            }

            State.glassesToday = 0;
            State.meditatedToday = false;
            // An open session's credit belonged to the day that just ended; the new day can't reuse it.
        }

        // ---------- Water ----------

        public bool CanLogGlass(DateTime now)
        {
            Advance(now);
            if (State.glassesToday >= GlassCap) return false;
            return State.lastGlassAt == "" || now - ParseTime(State.lastGlassAt) >= GlassGap;
        }

        // Used by the in-app button and by drinks the notification receiver saved while the game was closed.
        public bool LogGlass(DateTime at)
        {
            if (!CanLogGlass(at)) return false;
            State.glassesToday++;
            State.lastGlassAt = FormatTime(at);
            State.bucketWater++;
            return true;
        }

        public DateTime? NextGlassAllowedAt(DateTime now)
        {
            Advance(now);
            if (State.glassesToday >= GlassCap) return null;
            if (State.lastGlassAt == "") return now;
            var next = ParseTime(State.lastGlassAt) + GlassGap;
            return next > now ? next : now;
        }

        static bool NeedsWater(Pot p) => p.IsPlanted && p.Stage != Stage.Bloom && !p.wateredToday;

        public bool CanWater(int pot, DateTime now)
        {
            Advance(now);
            return State.bucketWater > 0 && NeedsWater(State.pots[pot]);
        }

        public bool Water(int pot, DateTime now)
        {
            if (!CanWater(pot, now)) return false;
            State.pots[pot].wateredToday = true;
            State.bucketWater--;
            return true;
        }

        // ---------- Plant and harvest ----------

        public IEnumerable<int> PlantablePots(DateTime now)
        {
            Advance(now);
            return Enumerable.Range(0, PotCount).Where(i => !State.pots[i].IsPlanted);
        }

        public IEnumerable<int> HarvestablePots(DateTime now)
        {
            Advance(now);
            return Enumerable.Range(0, PotCount).Where(i => State.pots[i].Stage == Stage.Bloom);
        }

        public bool Plant(int pot, string species, DateTime now)
        {
            Advance(now);
            var p = State.pots[pot];
            if (p.IsPlanted) return false;
            p.stage = (int)Stage.Seed;
            p.species = species;
            p.colour = CommonColours[(int)(rng() * CommonColours.Length)];
            p.chance = BaseChance;
            p.wateredToday = false;
            return true;
        }

        public string Harvest(int pot, DateTime now)
        {
            Advance(now);
            var p = State.pots[pot];
            if (p.Stage != Stage.Bloom) return null;
            string id = FlowerId(p.species, p.colour);
            Add(id, 1);
            State.pots[pot] = new Pot();
            return id;
        }

        // ---------- Meditation ----------

        public bool InMeditation => State.meditationStartedAt != "";

        public void StartMeditation(DateTime now)
        {
            Advance(now);
            if (InMeditation) return;
            State.meditationStartedAt = FormatTime(now);
            State.meditationCredited = false;
        }

        // Returns true if this session earned the day's meditation credit.
        public bool EndMeditation(DateTime now)
        {
            if (!InMeditation) return false;
            DateTime start = ParseTime(State.meditationStartedAt);
            // Credit the start day before rolling the calendar, so a session crossing midnight still counts.
            if (!State.meditationCredited && now - start >= MeditationMinimum && ParseDay(State.day) == start.Date)
            {
                State.meditatedToday = true;
                State.meditationCredited = true;
            }
            Advance(now);
            bool earned = State.meditationCredited;
            State.meditationStartedAt = "";
            State.meditationCredited = false;
            return earned;
        }

        // ---------- Inventory, book, dye, decorating ----------

        public static string FlowerId(string species, string colour) => "flower:" + species + ":" + colour;
        public static string DyeId(string colour) => "dye:" + colour;

        public int Count(string id) => State.inventory.FirstOrDefault(i => i.id == id)?.count ?? 0;

        void Add(string id, int n)
        {
            var item = State.inventory.FirstOrDefault(i => i.id == id);
            if (item == null) State.inventory.Add(item = new ItemCount { id = id });
            item.count += n;
            if (item.count <= 0) State.inventory.Remove(item);
        }

        public bool CanPress(string flowerId) => Count(flowerId) > 0 && !State.book.Contains(flowerId);

        public bool Press(string flowerId)
        {
            if (!CanPress(flowerId)) return false;
            Add(flowerId, -1);
            State.book.Add(flowerId);
            return true;
        }

        public bool Grind(string flowerId)
        {
            if (!flowerId.StartsWith("flower:") || Count(flowerId) <= 0) return false;
            Add(flowerId, -1);
            Add(DyeId(flowerId.Substring(flowerId.LastIndexOf(':') + 1)), 1);
            return true;
        }

        public bool Paint(string section, string colourA, string colourB)
        {
            if (!Sections.Contains(section) || colourA == colourB) return false;
            if (Count(DyeId(colourA)) < 1 || Count(DyeId(colourB)) < 1) return false;
            Add(DyeId(colourA), -1);
            Add(DyeId(colourB), -1);
            State.decorations.RemoveAll(d => d.section == section);
            State.decorations.Add(new Decoration { section = section, colourA = colourA, colourB = colourB });
            return true;
        }

        // ---------- Formatting ----------

        static string FormatDay(DateTime t) => t.ToString(DayFormat, CultureInfo.InvariantCulture);
        static string FormatTime(DateTime t) => t.ToString(TimeFormat, CultureInfo.InvariantCulture);
        static DateTime ParseDay(string s) => DateTime.ParseExact(s, DayFormat, CultureInfo.InvariantCulture);
        static DateTime ParseTime(string s) => DateTime.ParseExact(s, TimeFormat, CultureInfo.InvariantCulture);
    }
}
