using System;
using System.Collections.Generic;
using System.Linq;
using Caravan.Rules;
using NUnit.Framework;

public class GreenhouseTests
{
    static readonly DateTime Day1 = new DateTime(2027, 1, 4, 9, 0, 0);

    // Feeds fixed rolls; repeats the last one when it runs out.
    class Rolls
    {
        readonly Queue<double> q;
        double last = 0.99;
        public Rolls(params double[] v) { q = new Queue<double>(v); }
        public double Next() => q.Count > 0 ? (last = q.Dequeue()) : last;
    }

    static Greenhouse Game(params double[] rolls)
    {
        var r = new Rolls(rolls);
        return new Greenhouse(Greenhouse.NewGame(Day1), r.Next);
    }

    [Test]
    public void GlassesAreCappedAtEightAndThirtyMinutesApart()
    {
        var g = Game();
        Assert.IsTrue(g.LogGlass(Day1));
        Assert.IsFalse(g.LogGlass(Day1.AddMinutes(29)));
        for (int i = 1; i < 8; i++) Assert.IsTrue(g.LogGlass(Day1.AddMinutes(30 * i)));
        Assert.IsFalse(g.LogGlass(Day1.AddHours(6)));
        Assert.AreEqual(8, g.State.bucketWater);
        Assert.IsNull(g.NextGlassAllowedAt(Day1.AddHours(6)));
        Assert.IsTrue(g.LogGlass(Day1.AddDays(1)), "cap resets the next day");
    }

    [Test]
    public void WateringUsesBucketWaterAndEachPotTakesOneADay()
    {
        var g = Game(0.0);
        g.Plant(0, Greenhouse.CommonSpecies, Day1);
        Assert.IsFalse(g.Water(0, Day1), "no water in the buckets yet");
        g.LogGlass(Day1);
        g.LogGlass(Day1.AddHours(1));
        Assert.IsTrue(g.Water(0, Day1.AddHours(1)));
        Assert.IsFalse(g.Water(0, Day1.AddHours(1)), "already watered today");
        Assert.IsFalse(g.Water(1, Day1.AddHours(1)), "empty pot");
        Assert.AreEqual(1, g.State.bucketWater);
    }

    [Test]
    public void LeftoverWaterAutoWatersAtMidnightAndStaysWhenNothingIsPlanted()
    {
        var g = Game(0.0, 0.99);           // plant colour, then rolls all miss
        g.Plant(0, Greenhouse.CommonSpecies, Day1);
        g.LogGlass(Day1); g.LogGlass(Day1.AddHours(1)); g.LogGlass(Day1.AddHours(2));
        g.Advance(Day1.AddDays(1));
        Assert.AreEqual(2, g.State.bucketWater, "one pot used one water, two stay");
        Assert.AreEqual(0.55f, g.State.pots[0].chance, 1e-6, "the auto-watered pot rolled and missed");
    }

    [Test]
    public void ChanceRisesFivePercentPerMissAndResetsOnAdvance()
    {
        var g = Game(0.0, 0.9, 0.9, 0.56);  // colour, miss, miss, hit at 60%
        g.Plant(0, Greenhouse.CommonSpecies, Day1);
        for (int d = 0; d < 3; d++)
        {
            var t = Day1.AddDays(d);
            g.LogGlass(t);
            g.Water(0, t);
        }
        g.Advance(Day1.AddDays(3));
        Assert.AreEqual(Stage.Sprout, g.State.pots[0].Stage);
        Assert.AreEqual(Greenhouse.BaseChance, g.State.pots[0].chance, 1e-6);
    }

    [Test]
    public void MeditationGivesEveryPlantedPotAnExtraRollButOnlyOneStageADay()
    {
        var g = Game(0.0, 0.0, 0.1, 0.1, 0.99);   // two colours, both rolls of pot 0 hit, pot 1 misses
        g.Plant(0, Greenhouse.CommonSpecies, Day1);
        g.Plant(1, Greenhouse.CommonSpecies, Day1);
        g.LogGlass(Day1);
        g.Water(0, Day1);
        g.StartMeditation(Day1.AddHours(4));
        Assert.IsTrue(g.EndMeditation(Day1.AddHours(4).AddMinutes(5)));
        g.Advance(Day1.AddDays(1));
        Assert.AreEqual(Stage.Sprout, g.State.pots[0].Stage, "two hits still move one stage");
        Assert.AreEqual(Stage.Seed, g.State.pots[1].Stage, "unwatered pot got the meditation roll, which missed");
        Assert.AreEqual(0.55f, g.State.pots[1].chance, 1e-6);
    }

    [Test]
    public void UnwateredPotWithoutMeditationWaitsAndKeepsItsChance()
    {
        var g = Game(0.0);
        g.Plant(0, Greenhouse.CommonSpecies, Day1);
        g.Advance(Day1.AddDays(5));
        Assert.AreEqual(Stage.Seed, g.State.pots[0].Stage);
        Assert.AreEqual(Greenhouse.BaseChance, g.State.pots[0].chance, 1e-6);
    }

    [Test]
    public void ShortMeditationEarnsNothing()
    {
        var g = Game();
        g.StartMeditation(Day1);
        Assert.IsFalse(g.EndMeditation(Day1.AddMinutes(4)));
        Assert.IsFalse(g.State.meditatedToday);
        Assert.IsFalse(g.InMeditation);
    }

    [Test]
    public void SessionCrossingMidnightCountsForTheDayItStarted()
    {
        var g = Game(0.0, 0.1);             // colour, then the meditation roll hits
        g.Plant(0, Greenhouse.CommonSpecies, Day1);
        var start = Day1.Date.AddHours(23).AddMinutes(58);
        g.StartMeditation(start);
        Assert.IsTrue(g.EndMeditation(start.AddMinutes(10)));
        Assert.AreEqual(Stage.Sprout, g.State.pots[0].Stage, "day 1 rolled with the meditation credit");
        Assert.IsFalse(g.State.meditatedToday, "the new day has no credit yet");
    }

    [Test]
    public void HarvestPressGrindAndPaint()
    {
        var g = Game(0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0);
        g.Plant(0, Greenhouse.CommonSpecies, Day1);
        Assert.IsNull(g.Harvest(0, Day1), "not in bloom");
        for (int d = 0; d < 3; d++) { g.LogGlass(Day1.AddDays(d)); g.Water(0, Day1.AddDays(d)); }
        Assert.AreEqual(new[] { 0 }, g.HarvestablePots(Day1.AddDays(3)).ToArray());

        string red = g.Harvest(0, Day1.AddDays(3));
        Assert.AreEqual("flower:common:red", red);
        Assert.IsFalse(g.State.pots[0].IsPlanted);

        Assert.IsTrue(g.Press(red));
        Assert.AreEqual(0, g.Count(red), "pressing uses the flower");
        g.State.inventory.Add(new ItemCount { id = red, count = 1 });
        Assert.IsFalse(g.Press(red), "only the first of a colour goes in the book");

        Assert.IsTrue(g.Grind(red));
        Assert.AreEqual(1, g.Count(Greenhouse.DyeId("red")));
        Assert.IsFalse(g.Paint("side", "red", "blue"), "no blue dye");
        Assert.IsFalse(g.Paint("side", "red", "red"), "two different colours");
        g.State.inventory.Add(new ItemCount { id = Greenhouse.DyeId("blue"), count = 1 });
        Assert.IsTrue(g.Paint("side", "red", "blue"));
        Assert.AreEqual(0, g.Count(Greenhouse.DyeId("red")));
        Assert.AreEqual(1, g.State.decorations.Count);
    }

    [Test]
    public void PlantablePotsAndDaysOnRoad()
    {
        var g = Game(0.5);
        g.Plant(3, Greenhouse.CommonSpecies, Day1);
        Assert.AreEqual(7, g.PlantablePots(Day1).Count());
        Assert.IsFalse(g.Plant(3, Greenhouse.CommonSpecies, Day1));
        Assert.AreEqual("yellow", g.State.pots[3].colour);
        Assert.AreEqual(3, g.DaysOnRoad(Day1.AddDays(2)));
    }
}
