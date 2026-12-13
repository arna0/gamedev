# Kinetic Shadow

The upper towers have cut power to the lower city. Mara steals a kinetic spine to bring five relays back online while her brother Len keeps a hospital running on its last battery.

Play five story chapters, an uninterrupted 640 m chase, a practice course or a three-step reflex drill. Shape a displacement curve, recover energy from a fall and choose how to handle an incoming attack.

**[Launch and controls](KineticShadow/README.md)** · [Jury handout](KineticShadow/Jury.pdf) · [Five-minute live demonstration](KineticShadow/DEMO.md) · [Night Circuit score](KineticShadow/Tools/score.mjs)

The Unity entry is in **KineticShadow**. Open `Assets/_Project/Extraction.unity` in Unity 6000.7.0f1 and press Play. Other top-level prototypes are outside the submission. A packaged player includes a Windows launcher and a local Node server.

![The Story campaign after the first relay is restored](KineticShadow/Media/Campaign/campaign-saved.jpg)

## First run

- Choose **Story** for guided training, **Practice** for the course without pursuit, or **Full Run** for the continuous chase. Hold **D**, slide with **S**, then hold **Space** at the edge. **C** dashes.
- At a launch field, drag Rise left or hold the left arrow. A red arc falls short. Violet clears the gap. Green targets an immediate boost. Cyan stores an extra dash. Press **Space** to apply. **H** offers an assisted setting.
- Choose **Reflex Training** to rehearse dodging, redirecting and storing a dash. Mistakes repeat just that step. Press **P** during play to check FPS and frame time. Low FX and the other settings persist locally.
- When the view closes in, choose one response. **T** shows time and clearance. Duck or jump to dodge. In **Relaxed**, tap **F** as soon as the warning appears to counter, or **G** to store a bolt as a spare dash. For the original timing, switch Pace to **Classic** in Settings or Pause and press on green.
- Press **R** to retry from a checkpoint. **Esc** pauses and **T** switches on physics readings.

## Physics is the basis of the game

A shorter rise produces a faster launch along the same track. Moving the curve changes the landing point. In the Furnace District, gravity is stronger, so the same settings may fall short. The HUD compares predicted and measured travel on landing. Unassisted green landings give an extra 6 m/s. A manual cyan landing lets you dash again before cooldown ends.

The interception window also uses physics. The game projects the runner and the incoming threat forward, checks for a collision and estimates how far the runner must move. Dodges still have to clear the path.

## Source guide

- [Campaign, lessons and progression](KineticShadow/Assets/_Project/Runtime/Campaign.cs)
- [Physics, launch fields and city route](KineticShadow/Assets/_Project/Runtime/RunCourse.cs)
- [Predictive encounters](KineticShadow/Assets/_Project/Runtime/ReflexWindow.cs)
- [Play Mode and capture checks](KineticShadow/Assets/_Project/Editor/EscapeChecks.cs)
- [First-time player test sheet](KineticShadow/PLAYTEST.md) and [campaign plan](KineticShadow/CAMPAIGN-PLAN.md)
