package caravan.app

import android.Manifest
import android.content.pm.PackageManager
import android.hardware.Sensor
import android.hardware.SensorEvent
import android.hardware.SensorEventListener
import android.hardware.SensorManager
import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import caravan.game.Game
import caravan.game.MAX_GLASSES_PER_DAY
import caravan.game.MIN_WALK_STEPS
import caravan.game.Outcome
import caravan.game.Save
import java.time.LocalDate

class MainActivity : ComponentActivity(), SensorEventListener {
    private lateinit var store: SaveStore
    private lateinit var sensors: SensorManager
    private var save by mutableStateOf(Save())
    private var message by mutableStateOf<String?>(null)
    private var meditationMinutes by mutableStateOf(0) // 0 = not meditating
    private var stepsAllowed by mutableStateOf(false)

    private val askSteps = registerForActivityResult(ActivityResultContracts.RequestPermission()) { granted ->
        stepsAllowed = granted
        if (granted) listenForSteps()
    }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        store = SaveStore(filesDir)
        save = store.load()
        sensors = getSystemService(SensorManager::class.java)
        stepsAllowed = checkSelfPermission(Manifest.permission.ACTIVITY_RECOGNITION) == PackageManager.PERMISSION_GRANTED
        if (!stepsAllowed) askSteps.launch(Manifest.permission.ACTIVITY_RECOGNITION)

        setContent {
            MaterialTheme {
                if (meditationMinutes > 0) {
                    MeditationScreen(meditationMinutes) { stillMinutes ->
                        meditationMinutes = 0
                        val (s, out) = Game.meditated(save, stillMinutes)
                        update(s)
                        message = describe(out)
                    }
                } else {
                    CaravanScreen(
                        save = save,
                        message = message,
                        stepsAllowed = stepsAllowed,
                        onAllowSteps = { askSteps.launch(Manifest.permission.ACTIVITY_RECOGNITION) },
                        onStartWalk = {
                            update(Game.startWalk(save))
                            message = "The scout heads out ahead of the caravan."
                        },
                        onEndWalk = {
                            val (s, out) = Game.endWalk(save)
                            update(s)
                            message = describe(out)
                        },
                        onWater = {
                            val (s, out) = Game.drinkWater(save, System.currentTimeMillis())
                            update(s)
                            message = describe(out)
                        },
                        onMeditate = { minutes -> meditationMinutes = minutes },
                    )
                }
            }
        }
    }

    override fun onResume() {
        super.onResume()
        val (s, out) = Game.newDay(save, LocalDate.now().toString())
        update(s)
        out?.let { message = describe(it) }
        if (stepsAllowed) listenForSteps()
    }

    override fun onPause() {
        super.onPause()
        sensors.unregisterListener(this)
    }

    /** The step counter keeps counting in hardware while the app is closed; registering delivers the current total. */
    private fun listenForSteps() {
        val counter = sensors.getDefaultSensor(Sensor.TYPE_STEP_COUNTER) ?: run {
            message = "This phone has no step counter."
            return
        }
        sensors.registerListener(this, counter, SensorManager.SENSOR_DELAY_NORMAL)
    }

    override fun onSensorChanged(event: SensorEvent) {
        update(Game.onStepReading(save, event.values[0].toLong()))
    }

    override fun onAccuracyChanged(sensor: Sensor?, accuracy: Int) = Unit

    private fun update(s: Save) {
        if (s == save) return
        save = s
        store.write(s)
    }

    private fun describe(out: Outcome): String = when (out) {
        is Outcome.ScoutReturned ->
            if (out.finds.isEmpty()) "The scout is back from a short stroll (${out.steps} steps). Walks of $MIN_WALK_STEPS+ steps bring back finds."
            else "The scout is back after ${out.steps} steps with: " +
                out.finds.groupingBy { it }.eachCount().entries.joinToString { "${it.value} ${it.key.name.lowercase()}" }
        is Outcome.DailyFind -> "A new day on the road. The crew found something common by the roadside."
        is Outcome.Watered -> "The garden drinks up. (${out.glassesToday} of $MAX_GLASSES_PER_DAY glasses today)"
        is Outcome.WaterCapped -> out.reason
        is Outcome.Meditated ->
            if (out.minutesCounted == 0) "The greenhouse got some air. (Today's meditation is already counted in full.)"
            else "The greenhouse was open for ${out.minutesCounted} still minutes."
    }
}
