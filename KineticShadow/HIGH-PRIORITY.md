# Kinetic Shadow • High-priority improvements

Baseline 35b9913. Keep the silhouette art, original score, existing control bindings, chapter saves, continuous run and pursuit-free practice. Avoid changes to the earlier submission branch.

| Priority | Work | Acceptance check |
| --- | --- | --- |
| 1. Teach the close-up | Add optional, repeatable training on the first roof. Use the real collision forecast, crouch, redirect and stored dash. Explain misses, retry just the missed action and keep training out of records. | Verify all three actions, an intentional miss, pause, restart and exit. No health loss, pursuit or campaign progress. |
| 2. Make focus readable | Put the decision ahead of telemetry. Show direction and distance, timing, reserve capacity and outcome. Hide secondary information during the decision. | Inspect the focus view and tutorial in a 960 × 540 player. Check timing, full reserve and early input. |
| 3. Improve movement and district identity | Blend the stride after a jump or slide, settle the courier at relay stops, and make each section identifiable from its skyline, lighting and motion. Preserve collision geometry. | Inspect sprint, entry and finish frames. Run all five chapters in three gravities, plus 20 uninterrupted courses. |
| 4. Support slower machines | Save comfort preferences, keep Low FX usable across launches and expose a brief frame-rate measurement for real hardware checks. | Exercise preferences and reduced effects. Check the WebGL player in Chromium, validate the exported files, and launch the packaged Windows executable. |
| 5. Prepare the handoff | Update controls and demonstration notes. Preserve the original build for comparison. | Record measured results and open items here. Keep human playtests, event eligibility, asset permissions and the presentation laptop separate from automated results. |

## Verification on 13 December 2026

- Unity 6000.7.0f1 passed 470 assertions. The suite completed 15 chapter runs across the three gravity settings and all 20 continuous 640 m runs. It exercised the drill through a deliberate miss, pause, all three actions, repeat and exit. It also verified storing and spending a dash. The full-reserve prompt and refusal to bank a second dash were checked in source only.
- Inspected 960 × 540 captures of the movement lessons, close-up, chapter openings and final relay. In headless Chromium, the drill completed with keyboard input and zero misses on Low FX. Low FX persisted across a reload. The campaign reached the launch editor. Browser audio instrumentation detected the looping 80-second track and short effects, with no reported playback exceptions.
- Both served-player checks passed against the extracted WebGL archive. The extracted Windows player started on a GeForce GTX 1650 with Direct3D 11 and reached scene initialization without a logged exception. This was a startup check.
- Software-rendered Chromium ran slowly while Unity was building. Measure performance with P on the presentation laptop, then play the Windows build through the finale and check the projector and sound. Run the five first-time player sessions in [PLAYTEST.md](PLAYTEST.md). Confirm the organizer's submission window, asset permissions and disclosure requirements separately.
