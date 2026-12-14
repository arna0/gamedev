# Kinetic Shadow | Five-minute live demo

Mara has five relays to power before her brother’s hospital loses its last battery. Her stolen suit redirects energy. The player decides where it goes.

## Before the clock

Extract the Windows ZIP. Open `KineticShadow.exe` and select Furnace District in Sectors. Keep telemetry on with T. Set Relaxed pace and check the keyboard, projection and audio. Keep `Assets/_Project/Runtime/RunCourse.cs` open in an editor behind the game. Use the same pace throughout.

| Time | Play | Say |
| --- | --- | --- |
| 0:00–0:50 | Start Practice in Furnace. Hold D. Slide with S, Kong Vault vents, press E under a truss to grapple-swing & tap Space to slingshot, break glass with C. At the first launch read `g_field`. Try 22° at ~15–16.5 m/s, then repeat with 38°. | “Gravity here is 12.26 m/s². The shallow arc that worked back home falls short. Aiming redirects conserved energy—I have to trade horizontal speed for airtime.” |
| 0:50–1:35 | Open Reflex Training. Hold S on pass one. On pass two point at the two momentum values, then press F. Use G on pass three. | “The close-up gives time to compare momentum (`p = mv`). If I’m slower, a frontal counter knocks me back. I can dodge or store a charge.” |
| 1:35–2:55 | Return to the Floodline and play Story Chapters 1–2 (Ward opening cutscene, Cat-Grab/rail kick, Foundry cutscene & steam vent jump). | “Every chapter has its own vignette and physics decision—ward lamps, steam lift, shifting river winds, racing the express train, and spending a spare dash to push back the blackout.” |
| 2:55–4:40 | Start Full Run. Release near 22° at 16.5 m/s in the Floodline. At 212 m call out the gravity change. Read the 18 m Furnace gap and adjust toward 38° at the same speed. | “After Chapter 1 the field shows only the first quarter of the vector. Watch the predicted vs. measured landing distance.” |
| 4:40–5:00 | Show the landing report or result screen and open `Presentation.pdf` slide 8 if needed. | “Speed sets the budget. Angle spends it. Gravity determines where I land. Momentum decides whether I can counter.” |

If a run-up is faster than expected, read the actual values aloud. At high enough speed even 22° can clear. Avoid a dash near the field for this comparison. If stuck, press R for a fresh run-up, or H for a suggested angle in Practice and Chapter 1 only. Exit to the menu with Esc and the menu control.

## Three-minute questions

1. **First minute, energy.** Open `RunCourse.cs` at `LaunchSpeed` and `LaunchField`. The actual speed is √(2 × (entry joules + recovered joules) / mass). Show `KineticRunner.cs` for the roll. It returns 85% of vertical impact energy to motion and banks at most the remaining 15%, capped by the measured drop. Release consumes the bank once. Motors and boost pads do external work.
2. **Second minute, gravity.** Show `UpdateFieldGravity` and `KineticCurvePlatform.cs` at `flightTime`. For a level crossing, R ≈ v² sin(2θ) / g. The game accounts for the actual launch height and discrete integration. Ordinary parkour uses the suit’s 3.1 multiplier. Ballistic launches use the local field directly.
3. **Third minute, counter.** Open `ReflexWindow.cs` at `CanCounter`. The game compares opposing horizontal momentum projected toward contact. A tie fails. The close-up changes the decision time. It does not override the threshold.

## Rehearsal notes

Run `.\Verify-Windows.ps1 -Rehearse` after packaging. The two automated tours exercise the play sequence and cue deadlines. They cannot assess spoken delivery or a human player's reaction time. Keep the controller and spoken pitch with one presenter and have a teammate track time if available.
