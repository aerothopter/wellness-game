package caravan.game

import kotlinx.serialization.Serializable
import kotlinx.serialization.json.Json
import kotlin.random.Random

enum class Rarity { COMMON, UNCOMMON, RARE, EPIC, LEGENDARY }

/** The one save file. Nothing in it ever goes down except counters that reset each day. */
@Serializable
data class Save(
    val totalSteps: Long = 0,
    /** Last raw value of the phone's step counter (counts since boot). */
    val lastSensorReading: Long? = null,
    /** totalSteps when the scout left; null while the scout is with the caravan. */
    val walkStartSteps: Long? = null,
    val finds: Map<Rarity, Int> = emptyMap(),
    val rollsSinceRare: Int = 0,
    val lastDailyFindDay: String = "",
    val gardenGrowth: Int = 0,
    val day: String = "",
    val glassesToday: Int = 0,
    val lastGlassAtMillis: Long = 0,
    val meditationMinutesToday: Int = 0,
) {
    val caravanMiles: Double get() = totalSteps / STEPS_PER_MILE
    val scoutOut: Boolean get() = walkStartSteps != null
    val stepsThisWalk: Long get() = walkStartSteps?.let { totalSteps - it } ?: 0
    val gardenBlooms: Int get() = gardenGrowth / GROWTH_PER_BLOOM
    /** 0..1 progress toward the next bloom. */
    val gardenProgress: Float get() = (gardenGrowth % GROWTH_PER_BLOOM) / GROWTH_PER_BLOOM.toFloat()

    fun toJson(): String = json.encodeToString(serializer(), this)

    companion object {
        private val json = Json { ignoreUnknownKeys = true }
        fun fromJson(text: String): Save = json.decodeFromString(serializer(), text)
    }
}

// All tuning lives here.
const val STEPS_PER_MILE = 2000.0
const val MIN_WALK_STEPS = 1000L // short trips don't count (design doc: to tune)
const val STEPS_PER_EXTRA_ROLL = 2000L
const val MAX_ROLLS = 6
const val STEPS_FOR_BEST_ODDS = 6000L // ~an hour of walking; odds level off after this
const val PITY_ROLLS = 12
const val GROWTH_PER_BLOOM = 12
const val MAX_GLASSES_PER_DAY = 8
const val MIN_MILLIS_BETWEEN_GLASSES = 30 * 60 * 1000L
const val MAX_MEDITATION_MINUTES_PER_DAY = 20
const val MEDITATION_MINUTES_PER_GROWTH = 5

/** Base odds for a short walk and for a long one; rolls interpolate between them. */
private val SHORT_WALK_ODDS = doubleArrayOf(0.80, 0.17, 0.03, 0.0, 0.0)
private val LONG_WALK_ODDS = doubleArrayOf(0.40, 0.33, 0.18, 0.07, 0.02)

sealed interface Outcome {
    data class ScoutReturned(val steps: Long, val finds: List<Rarity>) : Outcome
    data class DailyFind(val rarity: Rarity) : Outcome
    data class Watered(val glassesToday: Int) : Outcome
    data class WaterCapped(val reason: String) : Outcome
    data class Meditated(val minutesCounted: Int) : Outcome
}

object Game {
    /** Fold a new raw step-counter value into the save. */
    fun onStepReading(save: Save, reading: Long): Save {
        val last = save.lastSensorReading
        val delta = when {
            last == null -> 0L // first reading only sets the baseline
            reading >= last -> reading - last
            else -> reading // counter reset on reboot; it restarted at 0
            // shortcut: steps between the last app open and a reboot are lost; Health Connect fixes this later.
        }
        return save.copy(totalSteps = save.totalSteps + delta, lastSensorReading = reading)
    }

    /** Resets the per-day honor caps when the date changes, and hands out the daily common find. */
    fun newDay(save: Save, today: String): Pair<Save, Outcome?> {
        var s = save
        if (s.day != today) s = s.copy(day = today, glassesToday = 0, meditationMinutesToday = 0)
        if (s.lastDailyFindDay == today) return s to null
        s = s.copy(lastDailyFindDay = today).addFinds(listOf(Rarity.COMMON))
        return s to Outcome.DailyFind(Rarity.COMMON)
    }

    fun startWalk(save: Save): Save =
        if (save.scoutOut) save else save.copy(walkStartSteps = save.totalSteps)

    fun endWalk(save: Save, rng: Random = Random): Pair<Save, Outcome.ScoutReturned> {
        val steps = save.stepsThisWalk
        var s = save.copy(walkStartSteps = null)
        if (steps < MIN_WALK_STEPS) return s to Outcome.ScoutReturned(steps, emptyList())

        val rolls = minOf(2 + (steps / STEPS_PER_EXTRA_ROLL).toInt(), MAX_ROLLS)
        val t = minOf(steps.toDouble() / STEPS_FOR_BEST_ODDS, 1.0)
        val odds = DoubleArray(5) { SHORT_WALK_ODDS[it] + (LONG_WALK_ODDS[it] - SHORT_WALK_ODDS[it]) * t }
        var pity = s.rollsSinceRare
        val finds = List(rolls) {
            val r = if (pity + 1 >= PITY_ROLLS) Rarity.RARE else roll(odds, rng)
            pity = if (r >= Rarity.RARE) 0 else pity + 1
            r
        }
        s = s.copy(rollsSinceRare = pity).addFinds(finds)
        return s to Outcome.ScoutReturned(steps, finds)
    }

    /** Honor system: capped per day and spaced out, so tapping more never pays. */
    fun drinkWater(save: Save, nowMillis: Long): Pair<Save, Outcome> {
        if (save.glassesToday >= MAX_GLASSES_PER_DAY)
            return save to Outcome.WaterCapped("The garden has had all it can drink today.")
        if (save.lastGlassAtMillis > 0 && nowMillis - save.lastGlassAtMillis < MIN_MILLIS_BETWEEN_GLASSES)
            return save to Outcome.WaterCapped("The soil is still damp. Try again in a little while.")
        val s = save.copy(
            glassesToday = save.glassesToday + 1,
            lastGlassAtMillis = nowMillis,
            gardenGrowth = save.gardenGrowth + 1,
        )
        return s to Outcome.Watered(s.glassesToday)
    }

    /** Credits still-time toward the daily cap; growth comes per full block of minutes. */
    fun meditated(save: Save, minutes: Int): Pair<Save, Outcome.Meditated> {
        val counted = minutes.coerceIn(0, MAX_MEDITATION_MINUTES_PER_DAY - save.meditationMinutesToday)
        val before = save.meditationMinutesToday / MEDITATION_MINUTES_PER_GROWTH
        val total = save.meditationMinutesToday + counted
        val after = total / MEDITATION_MINUTES_PER_GROWTH
        val s = save.copy(meditationMinutesToday = total, gardenGrowth = save.gardenGrowth + (after - before))
        return s to Outcome.Meditated(counted)
    }

    private fun roll(odds: DoubleArray, rng: Random): Rarity {
        var x = rng.nextDouble() * odds.sum()
        for (i in odds.indices) {
            x -= odds[i]
            if (x < 0) return Rarity.entries[i]
        }
        return Rarity.COMMON
    }

    private fun Save.addFinds(new: List<Rarity>): Save {
        val m = finds.toMutableMap()
        new.forEach { m[it] = (m[it] ?: 0) + 1 }
        return copy(finds = m)
    }
}
