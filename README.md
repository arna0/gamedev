# Kinetic Shadow

The upper towers have cut power to the lower city. Mara steals a kinetic spine to bring five relays back online while her brother Len signals from a hospital running on its last battery.

Play five story chapters, an uninterrupted 640 m chase, a practice course or a three-step reflex drill. Build speed and choose a launch angle, recover energy from a fall and choose how to handle an incoming attack.

**[Launch and controls](KineticShadow/README.md)** · **[Presentation deck](KineticShadow/Presentation.pdf)** · [Jury handout](KineticShadow/Jury.pdf) · [Five-minute live demonstration](KineticShadow/DEMO.md) · [Asset & team record](KineticShadow/CREDITS.md) · [Night Circuit score](KineticShadow/Tools/score.mjs)

The Unity entry is in **KineticShadow**. Open `Assets/_Project/Extraction.unity` in Unity 6000.7.0f1 and press Play. For the Windows release, extract the whole ZIP and run `KineticShadow.exe` offline.

![Len signals to Mara across the city in Borrowed Light](KineticShadow/Media/Campaign/ward.jpg)

## First run

- Choose **Story** for guided training, **Practice** for the course without pursuit, or **Full Run** for the continuous chase. Hold **D**, slide with **S**, then hold **Space** at the edge. **C** dashes.
- Run through the last 12 m before a launch. Use **Left / Right** to aim, then **Space** to commit. Only Chapter 1 and Practice show a full path and offer **H** for help. Use **R** for a fresh approach.
- Choose **Reflex Training** to rehearse dodging, redirecting and storing a dash. Mistakes repeat just that step. Press **P** during play to check FPS and frame time. Low FX and the other settings persist locally.
- In a close-up compare your forward momentum with the incoming value. Tap **F** to counter when yours is higher. A weaker counter knocks you back. Duck, jump, or press **G** to store a bolt when your reserve is empty.
- Press **R** to retry from a checkpoint. **Esc** pauses and **T** toggles the default physics readings.
- On the way down from a launch, tap **Space** again for a rebound or hold **S** for a roll. On a rail, tap **Space** to trade speed for height.
- Parkour grabbing & vaults: catch ledges mid-air into a **Cat-Hang** (**Space / W / D** to climb up, **A + Space** to cat-kick off, **S** to drop), chain fast **Kong Vaults** over low obstacles at sprint speed, **Wall-Run / Wall-Slide** into **Wall-Kicks**, and press **E** under overhead trusses to **Grav-Tether** swing (**A / D** to pump, **Space** to slingshot launch).
- **P** pauses the chapter films. **Space** advances a line and **Enter** skips the film.

## Five chapters, five decisions

| Scene | What changes in play |
| --- | --- |
| Len’s hospital window | Collect the ward crosses by sliding, jumping and carrying speed through glass. |
| The steelworks | Jump off a steam grille or route the foundry weight into its switch. |
| The stranded ferry | Change the launch angle as the crosswind reverses. |
| The evacuation train | Beat the cab to the signal for a bridge across the track gap. |
| The hospital mast | Spend a spare dash with **G** to push the blackout back by 15 m, or keep it for a sprint. |

## Physics is the basis of the game

At the field, a fast approach and energy recovered from a drop set the available speed. A steep angle increases airtime. A shallow angle keeps more horizontal speed. Furnace gravity pulls Mara down sooner. The HUD compares predicted and measured distance after landing. Green gives a speed boost on contact and the segmented cyan strip stores a dash.

The interception window also uses physics. The game projects the runner and the incoming threat forward, checks for a collision and estimates how far the runner must move. Dodges still have to clear the path.

![Mara preparing to kick off the magnetic rail in Ironworks](KineticShadow/Media/Campaign/ironworks-rail.jpg)

## Two jumps to try

In Chapter 1, the 16 m crossing needs a run-up. At 10 m/s on level ground in the Floodline, even the best angle reaches only about 10 m. Chapter 2 and Full Run add the 18 m Furnace link at 218 m. Its gravity rises to 12.26 m/s² when entering from the Floodline. A 16.5 m/s approach at 22° clears the first crossing and falls short here. Try 38° with that same entry speed.

Only Chapter 1 and Practice show the full trajectory and offer H. In later Story chapters and Full Run the short launch vector fades out. The field conserves the available energy at release. Outside the field, the motor, dash, boost pads and drag can change it.

## Source guide

- [Campaign, lessons and progression](KineticShadow/Assets/_Project/Runtime/Campaign.cs)
- [Physics, launch fields and city route](KineticShadow/Assets/_Project/Runtime/RunCourse.cs)
- [Predictive encounters](KineticShadow/Assets/_Project/Runtime/ReflexWindow.cs)
- [Play Mode and capture checks](KineticShadow/Assets/_Project/Editor/EscapeChecks.cs)
- [First-time player test sheet](KineticShadow/PLAYTEST.md) and [campaign plan](KineticShadow/CAMPAIGN-PLAN.md)
