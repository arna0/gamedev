# Kinetic Shadow

You stole a prototype spine core from a corporate vault. Reach the extraction point 108 metres across the roofs before the retrieval squad catches you. The runner accelerates automatically. A clean chain raises the speed limit, while getting hit costs speed and one of three integrity points.

## Run the game

Open this folder in Unity **6000.7.0f1** with Web Build Support installed. Allow Package Manager to resolve the committed manifest and lockfile. Open `Assets/_Project/Extraction.unity` and press Play. The scene creates its camera-facing artwork, actor rigs, colliders, lights, UI and route at runtime. The edit view contains the camera and bootstrap object.

For a browser build, choose **Kinetic Shadow → Build WebGL**. Then double-click **Play Unity.cmd** on Windows or run `node serve.mjs` with Node 22 or later. Open [the local game](http://127.0.0.1:8080/). The server binds to loopback and sends the gzip and WebAssembly headers. A fresh clone needs a build before the launcher can serve it.

## Controls

| Input | Action |
| --- | --- |
| Space, W or ↑ | Jump, or kick away while running up a wall |
| S or ↓ | Hold to slide. Tap within 0.26 seconds of a hard landing to roll |
| Mouse, left click | Aim and use the selected weapon |
| F or right click | Strike or parry. Your stance selects a knee, slide kick or dropkick |
| Q | Cycle the arsenal |
| 1–6 | Overclock, Phase-Shift, Siphon, Anchor, Tether, Repulsor |
| E | Activate the implant selected in the menu |
| Left Shift / G | Overclock / detach the tether early |
| Esc | Pause, resume or leave a submenu |

Vaults and mantles use forward clearance probes. Run into a tall face to start a wall run. Slide under striped gates and shields. Jump just before the roof edge or tether to a truss. Anchor only works in the air. Overclock uses real time for its duration and recharge. The thin red bar shows shared energy. The six individual bars show recharge.

## Project layout

```text
Assets/_Project/
  Extraction.unity
  RooftopRenderer.asset
  Lit.mat, Unlit.mat
  Runtime/
    EscapeGame.cs, TimeController.cs, KineticRunner.cs
    Art.cs, ParallaxController.cs, Breakable.cs, KineticFXManager.cs
    FluidKineticAnimator.cs, EnforcerRagdoll.cs
    ImplantCore.cs, CombatSystem.cs, KineticBolt.cs
    NPCDirector.cs, Agent.cs
    UIManager.cs, MenuHover.cs
  Editor/
    EscapeSetup.cs, EscapeChecks.cs
Assets/Scripts/Editor/WebGLBuild.cs
Assets/WebGLTemplates/KineticFullscreen/
Packages/manifest.json, packages-lock.json
ProjectSettings/
Play Unity.cmd, serve.mjs, Test-Extraction.ps1
```

The original manual prototype remains in `Assets/Scenes/KineticShadow_Main.unity`. Its components use separate namespaces. The extraction scene is the only enabled build scene. The old setup menu can replace the build list, so check it before building.

## Inspector and URP checklist

The committed scene is wired. To regenerate it, save any custom changes separately and choose **Kinetic Shadow → Rebuild Extraction scene**. This replaces Extraction and sets its entry in Build Profiles.

1. Use URP 17.7.0, 2D Animation 17.0.4, Input System 6.7.0 and uGUI 2.7.0. In Player Settings select Input System Package. Set Web to 1920 × 1080, KineticFullscreen, gzip, fallback off.
2. On both Mobile and PC URP assets, keep the original renderer in slot 0 and put RooftopRenderer in slot 1. Use the 2D renderer's Multiply blend style in slot 0 and the URP runtime PostProcessData asset. Enable HDR. Set Rooftop Camera to orthographic size 3.05, solid color, renderer 1, post-processing enabled and Default volume mask. Gameplay changes size to 5.5.
3. On Kinetic Shadow assign EscapeGame's View to Rooftop Camera, Font to LiberationSans SDF, and Lit and Unlit to the two project materials. Other object references are assigned in Awake. KineticFXManager installs the global Volume with Bloom, Vignette and Chromatic Aberration, the overcast light and the transient point light.
4. Keep Physics 2D gravity at (0, −9.81), fixed step 0.02 and collision detection Continuous on the dynamic runner. The bootstrap configures these collision pairs at runtime. Keep Default and UI at their project defaults.

| Index | Layer | Enabled pairs within 8–14 |
| --- | --- | --- |
| 8 | Runner | Runner, Ground, Destructible, Projectile, Squad |
| 9 | Ground | Runner, Ground, Destructible, Projectile, Squad, Debris |
| 10 | Destructible | Runner, Ground, Destructible, Projectile, Squad |
| 11 | Projectile | Runner, Ground, Destructible, Squad |
| 12 | Squad | Runner, Ground, Destructible, Projectile |
| 13 | Anchor | None. Tether raycasts only |
| 14 | Debris | Ground |

Phase-Shift excludes layers 10 and 11 on the runner collider. Friendly shots exclude layer 8. The shield uses layer 10 until disarmed. The two three-transform IK chains per humanoid solve hip, knee and ankle against a foot target. Eight motorized hinges per human NPC follow the pose until release.

## Verification

Close the project in the editor and run `./Test-Extraction.ps1` from PowerShell. Use `-Editor` for another Unity executable path. Add `-Build` to build the browser player after the checks pass. The checks run in Play Mode with a fixed capture timestep. See `Logs/ExtractionChecks.log` and `Logs/ExtractionBuild.log` for diagnostics. Generated player binaries, caches and logs stay local.

With the local player running, use `node --test test-webgl.mjs` to verify the served assets against the build, gzip decoding, MIME types, WebAssembly validity and server routing.
