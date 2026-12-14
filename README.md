# Caravan (working title)

A cozy wellness game for Android: a travelling caravan moves when you walk, and other healthy habits each get their own wagon. Design doc: https://claude.ai/artifact/WbjDB8uzvdjVfNbjYgxcxW

This is the MVP prototype. It proves the native Kotlin stack: real steps from the phone, an honor-system cart with caps, and a save file that survives restarts.

## What's in it

- **Scout wagon (walking).** Every step moves the caravan. Tap **Start a walk** to send the scout out and **Welcome the scout home** when you're back. Walks of 1,000+ steps roll for finds; longer walks roll more often and with better odds, levelling off around 6,000 steps (about an hour). A pity counter guarantees a rare after 12 rolls without one. Everyone also gets one common find a day.
- **Garden wagon (water + meditation).** Honor system, so it's capped: 8 glasses a day, at least 30 minutes apart, and 20 meditation minutes a day. Meditation only counts while the phone lies still; picking it up pauses the timer. Growth never goes down.
- **Save file.** `save.json` in the app's private storage, written atomically on every change. The future wallpaper and background workers will read the same file.

Not in this build: the camp wagon (sleep), the Filament live wallpaper, Health Connect, and background step syncing.

## Run it on your Pixel

1. Install the latest stable [Android Studio](https://developer.android.com/studio).
2. **File > Open** and pick this folder. Let Gradle sync; the first sync downloads a few hundred MB.
3. On the phone: **Settings > About phone**, tap **Build number** seven times, then turn on **Developer options > USB debugging** (or Wireless debugging).
4. Plug the phone in, accept the prompt, pick it in the device menu at the top of Android Studio, and press **Run**.
5. Allow **Physical activity** when the app asks. Steps taken before the first launch don't count; it starts counting from then.

To run the game-rule tests: `./gradlew :game:test` (or right-click `game/src/test` > Run).

## Layout

- `game/`: pure Kotlin rules and save format, no Android. All tuning numbers are at the top of `Game.kt`.
- `app/`: the Android app (Jetpack Compose). The caravan scene is a placeholder 2D drawing until the Filament scene exists.

## Known limits

- Steps come from the phone's built-in step counter, read whenever the app is open. If the phone reboots before you open the app, the steps since your last visit are lost. Moving to Health Connect fixes this.
- Meditation only counts while the screen is on with the app open.
- Toolchain: Android Gradle plugin 9.5, Gradle 9.6, Kotlin 2.2.10, compile SDK 37.
