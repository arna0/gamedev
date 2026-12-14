# Kinetic Shadow • First five runs

Use a fresh local profile or replay Borrowed light from Chapters. Start on the home screen and let the player choose. Do not demonstrate the controls. Ask permission before recording. Write down the first point of hesitation, not the player's name.

| Attempt | First slide time | First failure and cause | Can explain the arc? | Close-up choice | Retries | Chapter completed? |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | | | | | | |
| 2 | | | | | | |
| 3 | | | | | | |
| 4 | | | | | | |
| 5 | | | | | | |

## Questions after play

- Why did changing the angle move your landing? What would happen under stronger gravity?
- What did the cyan strip do? When would you choose it over green?
- Did the warning give you enough time to decide? Which instruction did you notice first?
- What was Mara trying to save? Which obstacle would you change?

If two players stall at the same point, change the preceding instruction or improve the obstacle silhouette and retest with new players. If a participant does not reach combat, record that question as unobserved.

## Actual presentation laptop

Record machine, graphics mode, browser or Windows player version and display resolution. Test offline with the extracted package. Play through a focus event, a manual landing, pause and retry. Check text at projection distance and compare normal and Low FX performance. Test whether unlocks persist on relaunch. Keep the standalone player, web backup and a video on the laptop.

No participant results or hardware measurements are filled in by scripted tests.

## Reflex follow-up

After the uncoached run, ask the player to try Reflex Training. Record the first missed step and whether the player recovered without help. Ask what the marker means and whether knockback at low momentum made sense. Check the default telemetry before the next warning and ask what the countdown and vertical distance mean. Check whether they can spend the stored dash with C during cooldown in a subsequent run.

## Comparing the two paces

1. Start The night shift in Relaxed. Check that the first gate is readable before the Hunter arrives. Watch whether the player keeps holding D when the warning appears.
2. Ask the player to choose one action per warning. Watch for repeated F presses after a counter is queued. Check whether the result of G is clear when the reserve is full.
3. Switch to Classic from the pause screen and retry the same chapter. Ask which side has more momentum and when the player would choose a dodge.
4. Start Borrowed light using the right arrow for movement. Keep it held as the launch editor opens. Verify that the angle stays still until the arrow is released and pressed again. Check whether the player can tell why pressing Space with a slow approach falls short.
5. Ask which pace the player would choose for another run. Note any place where advance notice felt too short, including the display size and measured FPS.

## Native comparison sheet

Start on a separate local profile with permission. Do not reset the owner's progress. Give no key instructions before the first attempt. Afterward ask which choice felt unfair, why the arc changed and what the final relay powered. Repeat after substantial changes with new participants. Record each missing observation as unobserved. Automated runs never populate this table.

| Session | Revision and pace | Goal/move within 10 s | Active seconds to first arc | Explains launch angle | First independent counter attempts | Repeated key while queued | Failure cause and retry | Chapter 1 attempts | Chooses more play |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | | | | | | | | | |
| 2 | | | | | | | | | |
| 3 | | | | | | | | | |
| 4 | | | | | | | | | |
| 5 | | | | | | | | | |

Record active, simulated, coaching, editing, pause and film seconds separately. Compare median first clear per chapter with 25–50 active seconds. Target four of five for comprehension, reaching the arc within 30 active seconds, an independent response within two attempts, understanding failure and clearing Chapter 1 within three attempts. Track whether three of five voluntarily replay. Log stalled location, device, display and observed FPS. Two stalls at the same point merit a focused retest.

## Phase 2 animation checks in Unity

Run `./Test-Extraction.ps1 -Native -Group Presentation` from the project directory. Use `./Test-Extraction.ps1 -Native -Soak` for all chapter and full-run checks. These automated results are separate from the player sessions above.

| Steady sprint on a flat roof | Worst planted ankle drift before | After |
| --- | ---: | ---: |
| 30 Hz simulation, standard / Low FX | 19.86 / 19.88 cm | 0.00 / 0.00 cm |
| 60 Hz simulation, standard / Low FX | 17.27 / 16.54 cm | 0.00 / 0.00 cm |

Drift measures horizontal displacement during the planted part of a step, rounded to 0.01 cm. The test also checks camera bounds during a running reversal and jump, requires a landing, and pauses a live trail and shockwave before resuming. Inspect moving platforms separately at normal speed.

The 960 × 540 Unity Editor render probe on a GTX 1650 recorded median / 95th percentile times of 20.7 / 25.0 ms with standard effects and 16.7 / 19.6 ms with Low FX. Each 90-frame sample includes a forced render and synchronous pixel readback. Measure standalone frame rate separately.
