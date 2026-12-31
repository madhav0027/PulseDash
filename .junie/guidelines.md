# PulseDash Project Guidelines

- **Engine & Target:** Unity 6 (URP), exporting primarily to WebGL (itch.io) and desktop.
- **Core Loop:** 90-second 3-lane rhythm runner. Never end a run early on collision — subtract multiplier/score instead so booth players always finish the full 90 seconds.
- **Audio Sync:** Always drive beat clocks, spawns, and timing windows from `AudioSettings.dspTime`, never `Time.deltaTime`.
- **Performance:** Pool obstacles and Beat Gates (`TrackSpawner`). Avoid per-frame allocations (`new`, LINQ, string concat) inside `Update()`.
- **IP & Assets:** 100% original assets, names, and audio only. Do not reference or imitate Riot Games IP, logos, or characters.
- **Namespace & Structure:** Place scripts under `Assets/_PulseDash/Scripts/` using namespace `PulseDash`.
