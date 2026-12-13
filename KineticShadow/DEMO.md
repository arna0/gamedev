# Kinetic Shadow · Five-minute live demonstration

**Opening line**

“We stole a spine that lets us change how the city moves. Every jump is a prediction. Every landing tells us whether we were right.”

| Time | Show | What to say |
| --- | --- | --- |
| 0:00–0:35 | Choose Start Run. Hold D. Slide with S. | “The first roof gives you time to learn before the Hunter arrives.” |
| 0:35–1:10 | Hold Space at the lip. Aim behind the runner and click. Dash through the pane with C. | “Recoil changes speed by impulse divided by mass. At 72 kg and 9 m/s the runner has 2.92 kJ of energy. That clears the 2.4 kJ pane.” |
| 1:10–2:05 | Show the red launch arc. Move Rise left until the arc turns green. Press Space. | “Same track, shorter rise, higher speed. The field is 14 metres from the other side. A precise landing earns another 6 m/s. Watch the predicted and measured distances.” |
| 2:05–2:55 | Show an incoming bolt or a strike. Wait for green and press F. | “We predict relative motion and check whether the threat will intersect the runner. Read the time and clearance, then duck, jump or wait for the counter window. A miss overhead leaves the camera alone.” |
| 2:55–4:05 | Cross Ironworks and Power Station. Choose an upper rail. Use R after a failed attempt. | “We can take a low route or carry speed onto the rail. The Hunter can fall behind. Reinforcements announce themselves before arrival.” |
| 4:05–4:35 | Finish the run or show the recorded ending. | “A clean run rewards precision, flow and escaping without damage. Practice removes the pursuit and keeps personal records separate.” |
| 4:35–5:00 | Show sector gravity and offer the controls. | “Civic Heights has weaker gravity than the Furnace District. Try the same curve in both. Which landing will be shorter?” |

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

Before the deadline, test the extracted package on the presentation laptop without networking. Verify keyboard layout, projection, sound, pause and retry. Keep a local copy of the tested build and source revision. If an attack misses in the live demo, use the recorded example.

Ask five new players to attempt a run without coaching. Log first hesitation, first death, understanding of the arc, response to the close-up, use of retry and completion. Check whether each person understands the difference between changing the launch curve and pressing F to time a counter.
