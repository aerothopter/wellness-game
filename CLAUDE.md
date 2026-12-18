# Caravan wellness game (Unity MVP)

A cozy Android wellness game. A storybook greenhouse wagon rolls through fairy-tale woods. Drinking water and
meditating grow flowers. The full approved plan is https://claude.ai/artifact/BQbynUM3CCt6JWnd1S7Fzm. This file
holds what a session building it needs.

## Stack
- Unity 6.7 LTS (6000.7), Universal Render Pipeline, portrait, Android ARM64 + IL2CPP. Test phone: Pixel 11.
- The Unity project lives at this repo root (`Assets/`, `Packages/`, `ProjectSettings/`).
- `Assets/Scripts/Rules` is pure C# with no Unity types (`noEngineReferences`). Keep it that way. Its tests are
  in `RulesTests/`; run them with `dotnet test RulesTests`.
- Git: LF line endings and LFS for binary art (see `.gitattributes`). Commit `.meta` files.

## Current milestone: look test (no gameplay)
Build one scene that sells the look, then send screenshots to Zach for approval before any gameplay work.
- **Camera:** three-quarter view from above. Angle and field of view are on runtime sliders. The wagon and camera
  stay still while the ground scrolls underneath. Ground tiles recycle with new props.
- **Wagon:** greenhouse vardo built from separate parts: wheels, chassis, body, roof, bench, buckets, and a lamp on
  a crook. Each part is anchored to its parent and follows the parent's sway a beat later with overshoot, for a
  creaky, lumbering walk (inspiration: the walking castle in Howl's Moving Castle). The wheels bump in rhythm.
  Use placeholder primitives until Zach's models land in `Assets/Art/Caravan`.
- **Landscape:** a dirt path through German fairy-tale woods, with fir and broadleaf trees, bushes, rocks, grass
  tufts and hand-cut road signs. CC0 kits are fine for trees, rocks, grass and bushes. Placeholder textures for now.
- **Style:** storybook watercolour with Bavarian folk-art colours (pinks, greens, yellows, golds), flat-shaded
  low-poly meshes.
- **Lighting:** sun and moon only, with no dynamic lights. The lamp glows at night through emission and bloom.
  Time of day blends continuously between keyframes (dawn, day, golden hour, dusk, night) by the real clock,
  and the wagon keeps rolling at night.
- **Wildlife:** butterflies in fixed clusters by day, fireflies in the trees at night (bloom only).
- **Post-processing:** bloom, tilt-shift (a screen-space blur by screen height, no depth buffer), colour grading,
  and optional distance fog.
- **Settings menu (runtime):**
  - toggles: glass (tinted or hidden), real-time or painted shadows, bloom, tilt-shift, colour grading
  - 30 or 60 fps cap
  - sliders: camera angle, field of view, bloom intensity, fog and haze (off by default)
  - debug: force a time of day, jump the clock, reset the save
- No sound. No on-screen performance readout. Battery is measured with Perfetto.

## Working rules
- After each visual change, take a screenshot at Pixel 11 portrait resolution and share it with Zach.
- Zach builds the caravan models, the textures and all UI art. Asset sources and paths are tracked in
  https://claude.ai/artifact/KToMy9k4wDtJji8NF1X4qZ.
- Work on branch `claude/project-thread-az0sio` or a branch off it. Open PRs against `main`.
