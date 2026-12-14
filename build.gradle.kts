// Kotlin 2.2.10 is the version AGP 9.x bundles for built-in Kotlin, so every Kotlin plugin matches it.
plugins {
    id("com.android.application") version "9.5.0" apply false
    id("org.jetbrains.kotlin.jvm") version "2.2.10" apply false
    id("org.jetbrains.kotlin.plugin.compose") version "2.2.10" apply false
    id("org.jetbrains.kotlin.plugin.serialization") version "2.2.10" apply false
}
