package caravan.app

import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.animation.core.tween
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.safeDrawingPadding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.LinearProgressIndicator
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.drawscope.DrawScope
import androidx.compose.ui.unit.dp
import caravan.game.MAX_GLASSES_PER_DAY
import caravan.game.MAX_MEDITATION_MINUTES_PER_DAY
import caravan.game.MIN_WALK_STEPS
import caravan.game.Rarity
import caravan.game.Save

@Composable
fun CaravanScreen(
    save: Save,
    message: String?,
    stepsAllowed: Boolean,
    onAllowSteps: () -> Unit,
    onStartWalk: () -> Unit,
    onEndWalk: () -> Unit,
    onWater: () -> Unit,
    onMeditate: (Int) -> Unit,
) {
    Column(
        Modifier.fillMaxSize().safeDrawingPadding().verticalScroll(rememberScrollState()).padding(16.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
        CaravanScene(save)
        Text("%.2f miles on the road".format(save.caravanMiles), style = MaterialTheme.typography.titleMedium)
        message?.let { Text(it, style = MaterialTheme.typography.bodyMedium) }

        Card(Modifier.fillMaxWidth()) {
            Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                Text("Scout wagon", style = MaterialTheme.typography.titleMedium)
                if (!stepsAllowed) {
                    Text("Allow activity access so your steps move the caravan.")
                    Button(onAllowSteps) { Text("Allow step tracking") }
                } else if (save.scoutOut) {
                    Text("The scout is out: ${save.stepsThisWalk} steps this walk.")
                    Button(onEndWalk) { Text("Welcome the scout home") }
                } else {
                    Text("Every step moves the caravan. Send the scout on a walk of $MIN_WALK_STEPS+ steps for finds; longer walks find better things.")
                    Button(onStartWalk) { Text("Start a walk") }
                }
                Text(
                    "Finds: " + Rarity.entries.joinToString { "${save.finds[it] ?: 0} ${it.name.lowercase()}" },
                    style = MaterialTheme.typography.bodySmall,
                )
            }
        }

        Card(Modifier.fillMaxWidth()) {
            Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                Text("Garden wagon", style = MaterialTheme.typography.titleMedium)
                Text("${save.gardenBlooms} blooms so far")
                LinearProgressIndicator(progress = { save.gardenProgress }, modifier = Modifier.fillMaxWidth())
                OutlinedButton(onWater) { Text("I drank a glass of water (${save.glassesToday}/$MAX_GLASSES_PER_DAY today)") }
                Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                    OutlinedButton({ onMeditate(5) }) { Text("Meditate 5 min") }
                    OutlinedButton({ onMeditate(10) }) { Text("Meditate 10 min") }
                }
                Text(
                    "${save.meditationMinutesToday}/$MAX_MEDITATION_MINUTES_PER_DAY meditation minutes counted today",
                    style = MaterialTheme.typography.bodySmall,
                )
            }
        }
    }
}

/** Placeholder 2D scene: the road scrolls as steps come in. The Filament scene replaces this later. */
@Composable
private fun CaravanScene(save: Save) {
    val scroll by animateFloatAsState(save.totalSteps * 0.6f, tween(1500), label = "road")
    Canvas(Modifier.fillMaxWidth().height(220.dp)) {
        drawRect(Brush.verticalGradient(listOf(Color(0xFF9FD3E8), Color(0xFFF6E7C1))))
        val ground = size.height * 0.62f
        drawRect(Color(0xFF8DBF6A), Offset(0f, ground), Size(size.width, size.height - ground))
        drawRect(Color(0xFFD9B98A), Offset(0f, ground + 30f), Size(size.width, 70f))

        // Trees scroll left; the caravan stays centred.
        val spacing = 260f
        val shift = scroll % spacing
        var x = -shift
        while (x < size.width + spacing) {
            drawRect(Color(0xFF7A5434), Offset(x - 6f, ground - 40f), Size(12f, 45f))
            drawCircle(Color(0xFF4E8C43), 34f, Offset(x, ground - 60f))
            x += spacing
        }

        val y = ground + 10f
        val cx = size.width / 2
        wagon(cx + 40f, y, Color(0xFFB5523B)) // scout wagon leads
        if (!save.scoutOut) drawCircle(Color(0xFF3B3B58), 14f, Offset(cx + 100f, y - 30f))
        wagon(cx - 120f, y, Color(0xFF5E9E5A)) // garden wagon
        repeat(minOf(save.gardenBlooms + 1, 6)) { i ->
            drawCircle(Color(0xFFF2A1C0), 8f, Offset(cx - 150f + i * 14f, y - 58f))
        }
    }
}

private fun DrawScope.wagon(left: Float, y: Float, color: Color) {
    drawRoundRect(color, Offset(left, y - 50f), Size(110f, 50f), CornerRadius(12f))
    drawCircle(Color(0xFF4A3426), 14f, Offset(left + 22f, y + 6f))
    drawCircle(Color(0xFF4A3426), 14f, Offset(left + 88f, y + 6f))
}
