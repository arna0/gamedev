# Kinetic Shadow • Campaign plan

The review baseline is commit 5592682. Keep its full 640 m course, practice mode, controls, art and original score. Work on the campaign branch so the previous submission stays available.

## Critical work in order

1. Protect the submission. Keep the old player intact. Check the development window, permissions and author credits separately from technical readiness. Preserve the previous full-course tests. Never infer that a passing build proves eligibility.
2. Make the physics legible. Show field gravity and effective runner acceleration separately. Give a player a choice between a quick precision launch and a longer landing that stores a charge. Make the charge useful during a sprint. Give the close-up a defensive alternative to the timed return. Test the reward, consumption, intercept timing and invalid-launch guard.
3. Teach one action at a time. Start the story with a safe roof. Stop at each lesson until the player supplies the requested movement, then return control immediately. Explain the first curve, how to skip lessons and how to replay. Verify progress, pause, retry and a clean start without guidance.
4. Build toward a climax. Divide the city into five separately playable missions with different pressure, local checkpoints, scores and saved unlocks. Give the final level a visible approaching blackout, a time budget that resets fairly on retry and an on-screen payoff. Test real movement through each mission, every transition and the timeout.
5. Test comprehension. On five uncoached first attempts, record time to first successful slide, first death, curve explanation, choice during focus, retries and finish. Keep actual participant results distinct from scripted runs. Revise the first unclear prompt before adding more controls.

## Supporting work

6. Tell the story with short, skippable shots using the existing world and runner. Use district silhouettes, lighting and motion to distinguish each location. Keep the red warning and green timing signal readable. Simplify the HUD during an intercept. Refine posture, arm motion, camera comfort and sound intensity. Compare real frames at 960 × 540.
7. Give the judges a reliable player. Keep a reduced-effects setting, test Chromium, verify the zipped build, package an offline launch path and check which native targets are installed. Include controls, source map, asset register, presentation outline and a five-minute demonstration. Check the real presentation laptop before claiming hardware readiness.

## Release checks

- Complete the original three-district suite and campaign suite with zero failed assertions. Test actual start and finish positions, retries, skip controls, scores and progression.
- Test a new browser profile, movement inputs, audio, pause, resume and the tutorial. Inspect the saved campaign state and confirm practice cannot unlock missions.
- Keep the tested player, source revision and evidence together. Leave human playtesting, event dates, asset ownership and hardware sign-off visibly open until verified.

## Verification record • 13 December 2026

- Unity Play Mode passed 460 assertions. Fifteen story runs completed the five levels under the three district gravity settings. The original course passed 20 consecutive 640 m runs. The runner reached the long landing and express rail in each district. The stationary blackout test failed the mission as intended, and retry restored a safe lead.
- Chromium completed Borrowed light with keyboard input, assistance on the launch and no retry. A reload showed chapter one cleared, chapter two available and the remaining three locked. The smoke check reported no browser errors. Both HTTP tests passed against the extracted WebGL player.
- The extracted x64 Windows build initialized its scene in batch mode on a GTX 1650. Direct3D 12 reported an info-queue query failure but reached scene initialization. A second launch with `-force-d3d11` reached the scene with no logged errors. These are startup checks, not a native playthrough.
- Results are from automated play. The five-player worksheet, presentation-device measurements, team credits, permissions and event eligibility still need real evidence.

### Screens captured in Chromium

| Opening transmission | Interactive tutorial |
| --- | --- |
| ![Opening transmission](Media/Campaign/campaign-film.jpg) | ![First movement prompt](Media/Campaign/campaign-coach.jpg) |
| **Trajectory editor** | **Saved progress after reload** |
| ![Two landing choices](Media/Campaign/campaign-curve.jpg) | ![Second chapter unlocked](Media/Campaign/campaign-saved.jpg) |
