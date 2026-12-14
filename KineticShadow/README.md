# Kinetic Shadow · Extraction

## Play

Use a desktop keyboard and mouse. Choose Story to help Mara restore power to a hospital through five relays. Full Run keeps the continuous 640 m chase, and Practice removes enemy pursuit.

**Relaxed** is the default pace. It runs at 68% speed with a steady camera and one main instruction at the bottom. The simulation still uses the same gravity and distances. Press Esc and click Pace to switch between Relaxed and Classic, or use Settings. Telemetry starts on. T toggles the readings. The game remembers your pace locally.

**Reflex Training** takes you straight to a safe roof. Hold S when the path appears. Press F to redirect on the second pass and G to store a dash on the third. A short run-up gives you enough momentum for the second exercise. A miss repeats that step without taking health or changing records. R restarts the drill.

**Windows offline build** Extract the entire Windows zip to a writable folder. Open `KineticShadow.exe` and keep its adjacent data folder and libraries in place.

**From a packaged WebGL build** install Node.js 22 or later, extract the entire folder, then run `Play Unity.cmd` on Windows or `node serve.mjs` on other systems. Visit [the local player](http://127.0.0.1:8080/). Keep the terminal open until you finish. The server supplies gzip and WebAssembly headers. Opening the HTML directly will fail.

**From source** open this folder in Unity 6000.7.0f1, open `Assets/_Project/Extraction.unity` and press Play. The scene references the sprite vault and the 2D renderer. The earlier scene in `Assets/Scenes` and its scene builder are separate prototypes. Use the checked-in Extraction scene.

| Control | Action |
| --- | --- |
| During a film | Space advances the line, P pauses or resumes, and Enter skips the film. Enter on a lesson skips the remaining lessons. |
| G during a bolt warning | Absorb the bolt to store a second dash if the reserve is empty. |
| G outside a warning in Daybreak | Spend the spare dash on a grid pulse. It sets the blackout back 15 m. |
| A / D or left / right | Run and brake |
| Hold Space, W or up | Full jump. Release early for a short hop. Jump while sliding to launch or against a wall to kick away. |
| Tap Space on a magnetic rail | Leave the rail by redirecting its speed into a rising jump. |
| Tap Space while descending from a launch field | Queue a rebound on the next roof. Holding the launch key alone does nothing. |
| S or down | Slide. Hold before landing for a roll. A roll takes priority over a queued rebound. |
| C or left Ctrl | Dash. Press again during cooldown to spend a stored dash. |
| Mouse and left click | Aim and fire. The recoil moves you opposite the aim direction. |
| F or right click | Melee and short parry. During a close-up, redirect a bolt or counter a strike. Your forward momentum must exceed the incoming value. |
| Q | Cycle the five available tools |
| Left Shift or 1 | Primary implant, initially Slipstream |
| E or 2 | Optional second implant, or Quick-Grapple onto overhead trusses when Slot 2 is empty (**A / D** pump, **Space** slingshot launch) |
| Mid-air ledge catch | Corner-locked **Cat-Hang** (**Space / W / D** climb up conserving momentum, **A + Space** cat-kick, **S** drop) |
| Tab | Edit the closest available platform. The spine link also opens on approach. |
| Left / right in launch editor | Set launch angle or drag its slider. |
| Space in editor | Launch immediately, even if the approach was too slow. |
| H in launch editor | Chapter 1 and Practice suggest an angle using your current energy. |
| T | Toggle the default energy and gravity readings |
| P | Toggle the one-second average FPS and frame time during play. Hidden during close-ups. |
| Esc | Close editor, pause or resume, back from menus |
| R | Retry from a checkpoint, or start a new run after success |

## Story and levels

The first scene opens on Len’s hospital window. Later chapters follow the damaged pump, the stranded ferry, the last train and the failing tower. Each has a distinct sound and its own challenge. P pauses a film, Space advances the shot and Enter skips it.

| Chapter | What to try |
| --- | --- |
| Borrowed light | In the ward corridor, slide for the first cross, jump for the second and keep speed through the pane to light the third. Power all three beds for a spare dash. |
| The night shift | Jump from the orange grates in the foundry to ride a steam jet over glass. In the switch house, push the weight hard enough to trip the 0.65 kJ switch or use the lower route. |
| Two live wires | Read the cyan arrows. A tailwind carries the first jump, a headwind shortens the second, and the river junction runs downwind again. The wind acts during flight. Launch energy still comes from your approach. |
| Last train | Race the lit cab to the signal at 68 m on the east platform. Riding the high rail helps. Win and the bridge extends. Otherwise, jump the gap. |
| Daybreak | Outrun the advancing dark. Keep your spare for a second dash or press G outside a reflex encounter to spend it on a 15 m blackout pulse. A precise last landing or recovered roll can bring extra light to the ending. |

Chapters lets you replay unlocked levels. Continue starts the latest unlocked chapter. Enter advances after a successful result and R replays it. Checkpoint retries preserve the run clock. The five chapters include 640 m of rooftops and 500 m of relay rooms. Full Run and Practice use the 640 m course without Story’s special challenges.

Run into the field with D. Choose an angle with the arrows or slider, then press Space. The full path is visible in Chapter 1 and Practice. Red falls short, violet clears, green boosts and cyan stores a dash. Elsewhere, only the first quarter of the path is visible. Use the gap markers and gravity reading.

The suit can hold one spare dash at a time. The reserve indicator disappears when you use it. The field preview estimates the landing, and the final reward depends on actual contact.

## Try the two landing routes

In Practice, aim for the first roof at the launch field. For a fast exit, hold S before impact. To bounce instead, let go of Space after the launch and tap it again on the way down. The suit returns 82% of the vertical impact speed on contact with a flat roof. Missing the roof still means falling. The rebound spends the impact once, so the same landing cannot also charge a roll.

On the purple rails, let the magnets accelerate you. Tap Space while riding to redirect the horizontal speed into a 38° jump. A faster approach buys more height. Keep holding D without tapping Space to ride to the end.

## Two controlled crossings

Run right from the start of the roof. The field at 55 m needs 16 m of range. At 10 m/s, without a banked roll or an elevated takeoff, no angle can reach the next roof in the Floodline. Retry with R and accelerate before the field. At 16.5 m/s, 22° reaches about 19 m.

Chapter 2 and Full Run share the Furnace link at 218 m. As you cross the warning stripes at 212 m the local field takes over at 12.26 m/s². The same 16.5 m/s and 22° now reach about 15 m, short of the 18 m landing. At 38° the range rises to about 21 m. Read the actual entry speed each time. A dash or a recovered roll changes it. After the crossing, the selected district gravity returns.

## Route and timing

**Practice** keeps the obstacles, removes pursuit and excludes the run from personal records. Settings save pace, hints, rain, camera shake, sound and Low FX on this device. In WebGL keep browser site storage enabled. Low FX uses a gentler close-up, targets 30 fps, disables post-processing, rain and camera shake, and reduces particle effects. Relaxed suppresses camera shake and speed flashes. In Classic, guidance briefly slows the first slide, jump and barrier approach.

| Section | Distance | Look for |
| --- | --- | --- |
| Rooftops | 0–145 m | Slide, jump, first glass and the 16 m energy check |
| Ironworks | 145–250 m | 18 m Furnace crossing at 218 m under 12.26 m/s² |
| Power Station | 250–385 m | Two different gaps. Compare the curves. |
| Transit | 385–490 m | High rail above the shield patrol |
| Extraction | 490–640 m | Last launch, pursuit and final glass |

In Relaxed, keep D held and tap Space when the jump prompt appears. The suit remembers the press in the last 5.5 m and jumps at the lip. Release S before dashing. If a pane stops you, face it and tap C when the dash is ready. In the launch editor, release the movement arrows. Choose the angle. Try 45 degrees for maximum range or use H in training. Confirm with Space and keep running with D.


During a close-up compare your momentum toward the threat with its opposing momentum. Press F when yours is higher. A slower counter pushes you back. Dodge with S or Space when offered. G stores a bolt in an empty reserve. Both paces accept a single tap and resolve the choice at contact.

Local bests use simulated seconds and separate Story, Full Run, gravity, pace and launch assistance. Switching pace during a run makes it unranked even if you switch back. A checkpoint retry keeps the clock. Training and Practice have no best times.

## Run music

**Night Circuit** is an original 80-second instrumental at 96 BPM. Its drum fills, bass, metallic keys and detuned chords were synthesized from oscillators and seeded noise. The track contains no external recordings, vocals or samples. It plays in practice and pursuit, softens during an interception or curve edit and pauses with the game.

The source project stores a stereo PCM WAV as `Assets/_Project/Resources/NightCircuit.bytes` so the browser can play it without an AAC decoder. Run `node Tools/score.mjs` from the project folder to regenerate it and write a standalone `Builds/NightCircuit.wav`. No music service or network connection is needed.

## Physics model

- One world unit is one metre. The runner's 1.2 engine mass units represent 72 kg. The anchor multiplies that by ten. Recoil speed is the configured impulse divided by current mass.
- Each district sets world gravity to 9.81, 7.85 or 12.26 m/s². Normal runner gravity is 3.1 times the district value for short parkour jumps. Dash, wall contact, the anchor and rails modify movement. Gap labels estimate a held, level jump from the lip without steering.
- A pane compares incoming motion with its threshold using `mass × speed² / 2000` in kJ. Special moves and shockwaves can also break glass. On a roll the outgoing horizontal speed is `sqrt(vx² + 0.85 × fallSpeed²)` before friction.
- The field redirects motion under district gravity. It takes ½mv² at entry plus energy saved from a roll. The roll already returned 85% of vertical impact energy to horizontal motion. Only the remaining 15% can be stored, bounded by the measured drop energy mgh. The next launch consumes it once. For a level crossing, range is approximately v² sin(2θ) / g. The game also accounts for launch height and Unity's 20 ms gravity step.
- Slipstream slows enemies, hostile projectiles and moving platforms toward 12% while the runner keeps control. Aiming slows time to 0.2× and holds the runner. Successful launches and redirects have a 40 ms hitstop. Lift editing still pauses simulation. The run clock excludes editing and pauses and carries over between checkpoint retries.

## Build and verify

Use Unity 6000.7.0f1 with Windows desktop support. Close the project in the editor and leave Hub signed in. In PowerShell from this directory run

```powershell
.\Test-Extraction.ps1 -Native -Soak
```

Run `.\Build-Windows.ps1` for the standalone x64 build on a Windows editor with desktop support. It packages under `Builds` with Medium managed stripping. Use `.\Verify-Windows.ps1` to extract a new copy and run the standalone tour. Add `-Rehearse` for two timed five-minute runs. Batch checks use isolated progress. For interactive testing, open the extracted executable without arguments.

The test script covers the five story chapters in all three gravity settings. Use `-Native` to stay on Windows. `-Soak` checks both paces and 20 consecutive full courses. Add `-RecordCourse` to capture the first scripted run at 30 frames per second in `Builds/Footage`. The editor mixes the music, wind and actual effect triggers into `mix.wav` alongside the frames. To make an MP4 with FFmpeg, start with an empty footage directory and run the following after recording.

```powershell
ffmpeg -framerate 30 -i Builds/Footage/%05d.jpg -i Builds/Footage/mix.wav -c:v libx264 -pix_fmt yuv420p -c:a aac -shortest Builds/Kinetic-Run.mp4
```

The build runs after successful tests. Logs are in `Logs/ExtractionChecks.log` and `Logs/ExtractionBuild.log`. To build manually select **Kinetic Shadow > Build WebGL**.

Serve the output with `node serve.mjs` and in a second terminal run `node --test test-webgl.mjs`. This checks the served files and validates the WebAssembly module. Play through the route separately to verify controls, rendering and sound.

Use `.\Package-Extraction.ps1` to put a dated offline zip in `Builds` after a successful build. The package includes the local server, launch script, smoke tests and demo notes. It requires Node on the target machine.

## Scene setup

Use the checked-in scene with the project settings and packages in this folder. The Kinetic Shadow object references the rooftop camera, TMP font, lit and unlit sprite materials and the sprite vault. Its runtime constructs the course, interface, audio listener if absent and input event system. The camera uses the URP 2D renderer. Set Extraction as the sole enabled scene if switching build profiles. Select WebGL and the KineticFullscreen template. The build script selects gzip. No per-obstacle Inspector setup is required.

## Credits and provenance

Runtime, procedural animation, effects and synthesized sound are under `Assets/_Project/Runtime`. The project uses Unity, URP 2D, Input System and TextMesh Pro. See `Packages/manifest.json` for dependencies. AI assisted with code, the score, test cases and documentation.

The existing project supplied the menu illustration, character sheets and equipment art under `Assets/Sprites`. Before submission, the team should record each source, creator and usage permission, confirm the development window for the core mechanics, and add team names. The repository alone does not establish those details.
