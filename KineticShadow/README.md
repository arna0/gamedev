# Kinetic Shadow · Extraction

## Play

Use a desktop keyboard and mouse. Choose Story to help Mara restore power to a hospital through five relays. Full Run keeps the continuous 640 m chase, and Practice removes enemy pursuit.

**Relaxed** is the default pace. It runs at 68% speed with a steady camera and one main instruction at the bottom. The simulation still uses the same gravity and distances. Press Esc and click Pace to switch between Relaxed and Classic, or use Settings. T reveals detailed measurements and equipment. The game remembers your pace locally.

**Reflex Training** takes you straight to a safe roof. Hold S when the path appears. Press F to redirect on the second pass and G to store a dash on the third. In Relaxed you can tap as soon as you see the prompt. In Classic wait for green. A miss repeats that step without taking health or changing records. R restarts the drill.

**Windows offline build** Extract the entire Windows zip to a writable folder. Open `KineticShadow.exe` and keep its adjacent data folder and libraries in place.

**From a packaged WebGL build** install Node.js 22 or later, extract the entire folder, then run `Play Unity.cmd` on Windows or `node serve.mjs` on other systems. Visit [the local player](http://127.0.0.1:8080/). Keep the terminal open until you finish. The server supplies gzip and WebAssembly headers. Opening the HTML directly will fail.

**From source** open this folder in Unity 6000.7.0f1, open `Assets/_Project/Extraction.unity` and press Play. The scene references the sprite vault and the 2D renderer. The earlier scene in `Assets/Scenes` and its scene builder are separate prototypes. Use the checked-in Extraction scene.

| Control | Action |
| --- | --- |
| Space during a film / Enter | Next line / skip the film. Enter on a lesson skips the remaining lessons. |
| G during a bolt warning | Absorb the bolt to store a second dash if the reserve is empty. |
| A / D or left / right | Run and brake |
| Hold Space, W or up | Full jump. Release early for a short hop. Jump while sliding to launch or against a wall to kick away. |
| S or down | Slide. Hold before landing for a roll. |
| C or left Ctrl | Dash. Press again during cooldown to spend a stored dash. |
| Mouse and left click | Aim and fire. The recoil moves you opposite the aim direction. |
| F or right click | Melee and short parry. During a close-up, redirect a bolt or counter a strike. In Classic wait for green. |
| Q | Cycle the five available tools |
| Left Shift or 1 | Primary implant, initially Slipstream |
| E or 2 | Optional second implant, selected in Neural Implants |
| Tab | Edit the closest available platform. The spine link also opens on approach. |
| Left / right in launch editor | Adjust rise time. You can also drag the two sliders. |
| Space in editor | Apply a viable curve. A red arc stays open. |
| H in launch editor | Request an assisted launch. Press Space to accept. |
| T | Toggle the detailed HUD with equipment and physics measurements |
| P | Toggle the one-second average FPS and frame time during play. Hidden during close-ups. |
| Esc | Close editor, pause or resume, back from menus |
| R | Retry from a checkpoint, or start a new run after success |

## Story and levels

Choose Chapters to replay an unlocked level. The campaign saves the highest unlocked chapter locally. Continue starts that chapter from the beginning. Enter on a successful result advances, and R replays the level. Each district has separate best times. A checkpoint retry within a mission keeps the run clock and score.

1. **Borrowed light** teaches D, S, Space and C. Keep D held as you follow each prompt. The world waits for the requested input. Turn hints off in Settings for an uninterrupted lesson-free replay.
2. **The night shift** introduces a slower Hunter, industrial hazards and glass. Build speed to pass through reinforced panes.
3. **Two live wires** requires two launches. Green gives 6 m/s on landing. Cyan stores a spare dash. A suggested launch with H does not earn a reward.
4. **Last train** offers a high rail near 446 m with a reserve reward, or a street route through the patrol.
5. **Daybreak** brings the Hunter to full speed and adds a moving blackout. Keep the displayed distance above zero. On retry it starts 16 m behind the checkpoint.

The suit can hold one spare dash at a time. The reserve indicator disappears when you use it. The field preview estimates the landing, and the final reward depends on actual contact.

## Route and timing

**Practice** keeps the obstacles, removes pursuit and excludes the run from personal records. Settings save pace, hints, rain, camera shake, sound and Low FX on this device. In WebGL keep browser site storage enabled. Low FX uses a gentler close-up, targets 30 fps, disables post-processing, rain and camera shake, and reduces particle effects. Relaxed suppresses camera shake and speed flashes. In Classic, guidance briefly slows the first slide, jump and barrier approach.

| Section | Distance | Look for |
| --- | --- | --- |
| Rooftops | 0–145 m | Slide, jump, first glass and the 14 m launch |
| Ironworks | 145–250 m | Reinforced panes and suspended weights |
| Power Station | 250–385 m | Two different gaps. Compare the curves. |
| Transit | 385–490 m | High rail above the shield patrol |
| Extraction | 490–640 m | Last launch, pursuit and final glass |

In Relaxed, keep D held and tap Space when the jump prompt appears. The suit remembers the press in the last 5.5 m and jumps at the lip. Release S before dashing. If a pane stops you, face it and tap C when the dash is ready. In the launch editor, release the movement arrows. Hold Left until you can reach the roof, or press H. Confirm with Space and keep running with D.

During a close-up the line shows the projected path. In Relaxed, tap F once to counter or redirect. For a bolt you can choose G instead if the reserve is empty. The suit remembers the choice for this encounter and performs it when the marker reaches green. If S appears, duck under the path. Space is offered when a jump can clear the predicted contact. In Classic, press F or G on green. An early tap can be retried. The vertical line shows the estimated clearance. T reveals the simulated time to contact and the distance in metres.

Each district stores its best time locally in Unity PlayerPrefs. The result panel also grades manual precision, flow, damage, retries and assistance. R restarts from a saved position with a fresh runner. Choosing Restart in the pause menu clears run statistics.

## Run music

**Night Circuit** is an original 80-second instrumental at 96 BPM. Its drum fills, bass, metallic keys and detuned chords were synthesized from oscillators and seeded noise. The track contains no external recordings, vocals or samples. It plays in practice and pursuit, softens during an interception or curve edit and pauses with the game.

The source project stores a stereo PCM WAV as `Assets/_Project/Resources/NightCircuit.bytes` so the browser can play it without an AAC decoder. Run `node Tools/score.mjs` from the project folder to regenerate it and write a standalone `Builds/NightCircuit.wav`. No music service or network connection is needed.

## Physics model

- One world unit is one metre. The runner's 1.2 engine mass units represent 72 kg. The anchor multiplies that by ten. Recoil speed is the configured impulse divided by current mass.
- Each district sets world gravity to 9.81, 7.85 or 12.26 m/s². Normal runner gravity is 3.1 times the district value for short parkour jumps. Dash, wall contact, the anchor and rails modify movement. Gap labels estimate a held, level jump from the lip without steering.
- A pane compares incoming motion with its threshold using `mass × speed² / 2000` in kJ. Special moves and shockwaves can also break glass. On a roll the outgoing horizontal speed is `sqrt(vx² + 0.85 × fallSpeed²)` before friction.
- The purple field uses a three-key displacement curve. Its sampled forward peak speed during the rise drives the launch along a fixed track, capped at 30.5 m/s. The preview includes the discrete gravity step and assumes a level takeoff. Extra impulses, a higher takeoff or an obstacle can change the landing.
- Slipstream slows enemies, hostile projectiles and moving platforms toward 12% while the runner keeps control. Curve editing pauses simulation. The run clock excludes editing and pauses and carries over between checkpoint retries.

## Build and verify

In Unity Hub install WebGL support for the editor above. Close the project in the editor and leave Hub signed in. In PowerShell from this directory run

```powershell
.\Test-Extraction.ps1 -Build
```

Run `.\Build-Windows.ps1` for the standalone x64 build on a Windows editor with desktop support. It packages under `Builds`.

The test script covers the five story chapters in all three gravity settings. Omit `-Build` to run only Play Mode checks. Add `-Soak` for 20 consecutive scripted runs across the three districts. Add `-RecordCourse` to capture the first scripted run at 30 frames per second in `Builds/Footage`. The editor mixes the music, wind and actual effect triggers into `mix.wav` alongside the frames. To make an MP4 with FFmpeg, start with an empty footage directory and run the following after recording.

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
