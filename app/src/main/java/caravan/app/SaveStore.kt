package caravan.app

import android.util.AtomicFile
import caravan.game.Save
import java.io.File

/** The one save file the game (and later the wallpaper and background workers) reads. */
class SaveStore(dir: File) {
    private val file = AtomicFile(File(dir, "save.json"))

    fun load(): Save =
        if (!file.baseFile.exists()) Save()
        else Save.fromJson(file.readFully().decodeToString()) // a corrupt file throws rather than silently resetting progress

    fun write(save: Save) {
        val out = file.startWrite()
        try {
            out.write(save.toJson().encodeToByteArray())
            file.finishWrite(out)
        } catch (e: Exception) {
            file.failWrite(out)
            throw e
        }
    }
}
