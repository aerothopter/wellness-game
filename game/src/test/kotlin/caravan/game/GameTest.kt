package caravan.game

import kotlin.random.Random
import kotlin.test.Test
import kotlin.test.assertEquals
import kotlin.test.assertTrue

class GameTest {
    @Test fun stepsAccumulateAndSurviveReboot() {
        var s = Game.onStepReading(Save(), 5000) // baseline only
        assertEquals(0, s.totalSteps)
        s = Game.onStepReading(s, 5600)
        assertEquals(600, s.totalSteps)
        s = Game.onStepReading(s, 40) // reboot reset the counter
        assertEquals(640, s.totalSteps)
    }

    @Test fun shortWalkFindsNothingButTakesNothing() {
        val s = Game.startWalk(Save(totalSteps = 100)).copy(totalSteps = 500)
        val (after, out) = Game.endWalk(s)
        assertTrue(out.finds.isEmpty())
        assertEquals(500, after.totalSteps)
        assertTrue(!after.scoutOut)
    }

    @Test fun longerWalksRollMoreAndBetter() {
        fun avgRank(steps: Long): Double {
            val rng = Random(1)
            var sum = 0.0; var n = 0
            repeat(2000) {
                val (_, out) = Game.endWalk(Save(totalSteps = steps, walkStartSteps = 0), rng)
                out.finds.forEach { sum += it.ordinal; n++ }
            }
            return sum / n
        }
        assertEquals(2, Game.endWalk(Save(totalSteps = 1000, walkStartSteps = 0)).second.finds.size)
        assertEquals(MAX_ROLLS, Game.endWalk(Save(totalSteps = 50_000, walkStartSteps = 0)).second.finds.size)
        assertTrue(avgRank(6000) > avgRank(1000) + 0.3)
        assertEquals(avgRank(6000), avgRank(20_000), 0.05) // odds level off after ~an hour
    }

    @Test fun pityGuaranteesRare() {
        val alwaysCommon = object : Random() { override fun nextBits(bitCount: Int) = 0 }
        val s = Save(totalSteps = 1000, walkStartSteps = 0, rollsSinceRare = PITY_ROLLS - 2)
        val (after, out) = Game.endWalk(s, alwaysCommon)
        assertEquals(listOf(Rarity.COMMON, Rarity.RARE), out.finds)
        assertEquals(0, after.rollsSinceRare)
    }

    @Test fun waterIsCappedAndSpaced() {
        var s = Save()
        var now = 1L
        repeat(20) { s = Game.drinkWater(s, now).first; now += MIN_MILLIS_BETWEEN_GLASSES }
        assertEquals(MAX_GLASSES_PER_DAY, s.glassesToday)
        assertEquals(MAX_GLASSES_PER_DAY, s.gardenGrowth)
        val (same, out) = Game.drinkWater(Save(lastGlassAtMillis = 1000), 2000)
        assertTrue(out is Outcome.WaterCapped)
        assertEquals(0, same.gardenGrowth)
    }

    @Test fun meditationCappedPerDayAndResetsNextDay() {
        var s = Game.meditated(Save(day = "d1"), 12).first
        assertEquals(2, s.gardenGrowth)
        s = Game.meditated(s, 60).first
        assertEquals(MAX_MEDITATION_MINUTES_PER_DAY, s.meditationMinutesToday)
        assertEquals(4, s.gardenGrowth)
        s = Game.newDay(s, "d2").first
        assertEquals(0, s.meditationMinutesToday)
        assertEquals(4, s.gardenGrowth) // growth never goes back
    }

    @Test fun dailyFindOncePerDay() {
        val (s1, o1) = Game.newDay(Save(), "d1")
        val (s2, o2) = Game.newDay(s1, "d1")
        assertTrue(o1 is Outcome.DailyFind && o2 == null)
        assertEquals(1, s2.finds[Rarity.COMMON])
    }

    @Test fun saveRoundTrips() {
        val s = Save(totalSteps = 42, finds = mapOf(Rarity.EPIC to 1), walkStartSteps = 10)
        assertEquals(s, Save.fromJson(s.toJson()))
    }
}
