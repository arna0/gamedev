# Kinetic Shadow · Five-minute live demonstration

Mara stole a kinetic spine to restore power to the lower city. Her brother Len is keeping a hospital running on its last battery. Five relays separate them.

| Time | Demonstrate | Explain |
| --- | --- | --- |
| 0:00–0:35 | Open Story or replay Borrowed light in Chapters. Let Len speak, then use Enter to skip. | The suit turns movement into electricity. The player has to understand speed and gravity to restore the grid. |
| 0:35–1:05 | Hold D through each prompt. Slide with S, hold Space for the jump, dash with C. | The first rooftop waits for input. Doubling speed quadruples the kinetic energy available to break glass. |
| 1:05–2:00 | Edit the first launch. Compare the red, green and cyan paths. Ask a judge to pick a landing. | Shortening the rise makes the same displacement happen faster. Green grants a 6 m/s impulse. Cyan stores a second dash. H offers help without a bonus. Compare predicted and measured distance. |
| 2:00–2:45 | Finish the first relay, then press Enter. Let a close-up play. | Relative velocity and gravity predict contact. Move clear, wait for green and counter with F, or use G to store an incoming bolt. Music dips to reveal the warning. |
| 2:45–3:35 | Show the Power Station and express rail. Use an unlocked Chapters menu if needed. | A longer jump can miss the best takeoff point. We changed the express platform approach under weaker gravity after testing it. |
| 3:35–4:30 | Play through Daybreak. Watch the distance to the blackout shrink when stationary. | The blackout travels at 7.4 m/s. Editing and pausing stop the simulation. A checkpoint restores a 16 m lead. Show the restored city. |
| 4:30–5:00 | Return to Sectors and offer the keyboard to a judge. | Compare the same launch under different gravity. The suit applies 3.1 times field gravity during a normal jump. Invite a prediction before changing the slider. |

Rehearse once on the presentation profile to unlock every chapter. Use a second, fresh profile to demonstrate first-run guidance. If a specific encounter does not appear, use a recorded example or show the source for the contact forecast. The earlier full-course video predates the campaign.

## Judge questions

**Where does the game use physics?**

Show `KineticRunner.cs` for energy recovery, `Breakable.cs` for contact energy, `KineticCurvePlatform.cs` for the displacement curve and `ReflexWindow.cs` for the predicted contact. The route and scores are in `RunCourse.cs`.

**How does sound help the player?**

During an interception, listen for the warning as the beat gets quieter. The music keeps its tempo while the simulation slows. The 32-bar instrumental, *Night Circuit*, was synthesized for this game. Its score and instruments are in `Tools/score.mjs`.

**What is an estimate?**

The launch preview assumes level ground, the usual gravity and a fixed simulation step. The player may be above the pad or add another impulse. The interception display estimates the next 0.32 simulated seconds using current relative velocity and gravity. Sudden changes to movement can invalidate that estimate.

**What are the shortcuts?**

H sets a suggested launch. A manually tuned landing in the bright zone grants a boost. The assist makes the course accessible and records its use in the result.

**What did the team make?**

Bring the project history, the team's asset credits and dates, and a short explanation of AI assistance. State exactly which assets and mechanics were created during the event.

## Rehearsal

Test the extracted Windows player offline on the presentation laptop and keep the WebGL build as backup. Verify keyboard layout, projection, sound, pause and retry. Keep a local copy of the tested build and source revision. Press P during a run to check average FPS and frame time. Compare the same stretch with Low FX enabled. Reload the player once to confirm that settings persist.

If no close-up occurs during the demo, choose Reflex Training from the main menu. Let the first pass hit to demonstrate automatic retries. Hold S for the next pass. On the last two passes, tap F and then G during the warning. Relaxed queues an early press until the green interval. Classic requires timing the press. During a regular run, press T before a close-up to show time and clearance.

Ask five new players to attempt a run without coaching. Log first hesitation, first death, understanding of the arc, response to the close-up, use of retry and completion. Check whether each person understands the difference between changing the launch curve and pressing F to time a counter.
