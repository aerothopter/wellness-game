package caravan.app

import android.hardware.Sensor
import android.hardware.SensorEvent
import android.hardware.SensorEventListener
import android.hardware.SensorManager
import androidx.activity.compose.BackHandler
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.DisposableEffect
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableLongStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.LocalView
import androidx.compose.ui.unit.dp
import kotlinx.coroutines.delay
import kotlin.math.abs
import kotlin.math.sqrt

/**
 * Calm, near-empty screen. Time only counts while the phone lies still; moving it pauses the count
 * (nothing is taken away). Credits whole still minutes when it ends, early or not.
 */
@Composable
fun MeditationScreen(minutes: Int, onDone: (stillMinutes: Int) -> Unit) {
    val context = LocalContext.current
    val view = LocalView.current
    var lastMovedAt by remember { mutableLongStateOf(0L) }
    var stillSeconds by remember { mutableIntStateOf(0) }

    DisposableEffect(Unit) {
        view.keepScreenOn = true
        val sensors = context.getSystemService(SensorManager::class.java)
        val listener = object : SensorEventListener {
            override fun onSensorChanged(e: SensorEvent) {
                val (x, y, z) = e.values
                // Off from gravity by more than this means the phone is being handled.
                if (abs(sqrt(x * x + y * y + z * z) - SensorManager.GRAVITY_EARTH) > 0.6f)
                    lastMovedAt = System.currentTimeMillis()
            }
            override fun onAccuracyChanged(s: Sensor?, a: Int) = Unit
        }
        sensors.getDefaultSensor(Sensor.TYPE_ACCELEROMETER)?.let {
            sensors.registerListener(listener, it, SensorManager.SENSOR_DELAY_UI)
        }
        onDispose {
            sensors.unregisterListener(listener)
            view.keepScreenOn = false
        }
    }

    // shortcut: only counts while this screen is open; a foreground service would let the screen turn off.
    LaunchedEffect(Unit) {
        while (stillSeconds < minutes * 60) {
            delay(1000)
            if (System.currentTimeMillis() - lastMovedAt > 2000) stillSeconds++
        }
        onDone(minutes)
    }
    BackHandler { onDone(stillSeconds / 60) }

    val still = System.currentTimeMillis() - lastMovedAt > 2000
    Column(
        Modifier.fillMaxSize().background(Color(0xFF1E2B24)),
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.spacedBy(24.dp, Alignment.CenterVertically),
    ) {
        Text("The greenhouse is open.", color = Color(0xFFB9D3C2))
        Text(if (still) "Set the phone down and breathe." else "Resting the phone lets the air in.", color = Color(0xFF6F8A7B))
        TextButton({ onDone(stillSeconds / 60) }) { Text("End", color = Color(0xFF6F8A7B)) }
    }
}
