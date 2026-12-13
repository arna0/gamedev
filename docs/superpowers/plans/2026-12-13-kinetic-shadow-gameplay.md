# Kinetic Shadow Gameplay Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make the first encounter understandable, teach physics through consequences, and give each chapter a satisfying reason to play again.

**Architecture:** Extend the existing Unity components and partial classes. Use one source of truth for each action, separate transient presentation from simulation, and add bounded Story sequences using the current runner and physical interactions. Ship a playable P0 checkpoint before expanding Story.

**Tech Stack:** Unity 6000.7.0f1, C#, Unity 2D physics, URP 2D, Unity Input System, uGUI, TextMesh Pro, PowerShell, Node.js for the existing audio generator.

**Spec:** [Gameplay and jury review brief](../specs/2026-12-13-kinetic-shadow-gameplay.md). Read both files before editing. The brief contains the coverage map and player targets.

## Global Constraints

- Prefer native execution in one session for cost and continuity. Follow the current user's scope and permission rules. Planning does not authorize coding, delegation, publication, uploads or deployment.
- Work in `KineticShadow`. Open `Assets/_Project/Extraction.unity`. The scene in `Assets/Scenes` and the old gameplay under `Assets/Scripts` are separate prototypes. Keep them untouched. The existing Windows build entry point is an exception for invocation only.
- Start from the **current uncommitted Relaxed changes**, including `RouteGuide.cs` and its Unity metadata. Compare status with the brief. Never reset, clean, overwrite another person's edits or assume a checkout of `d6fa337` contains this work. Preserve existing GUIDs and include metadata for new assets.
- Preserve 640 m Full Run, pursuit-free Practice, optional Reflex Training, five existing chapter unlocks, three gravity profiles, all equipment, bindings and preferences. Preserve the unassisted Classic timing challenge. Core chapters must be completable without optional equipment use.
- Keep the 0.02 s normal physics step, existing short hit stop, 0.68 Relaxed pace, 1.0 Classic pace, 0.14 focus scale, 0.32 simulated second forecast and 0.145 simulated second counter interval as starting values. Measure before tuning. Use the actual collision solver for success.
- Preserve the silhouette style, typography family, violet environment and existing art. Use `Art` and `UIManager` theme values. Use one primary instruction, explicit input feedback, keyboard focus, and a restrained Low FX path. No HUD redesign or new visual language.
- Target the native Windows player. No WebGL build during iteration. Do not close a user's Unity session, stop an unrelated process or modify global Input System settings. Use a separate dated build folder and keep the existing preview available.
- Parameters below are initial tuning proposals. Record evidence for changes. Avoid broad rewrites of the runner, renderer, scene builder or UI. No scripted wins, teleporting over hazards, hidden invulnerability in ordinary play or awards for predicted landings.

## Review Focus

1. A held key enters a new prompt, pause or editor. It must not choose an action twice or apply a curve accidentally. Tasks 02–05.
2. A real hit, a second forecast and a checkpoint occur in adjacent physics steps. Only the selected encounter may consume an answer. Tasks 03 and 05.
3. A player retries after banking energy or changing pace. Keep previous saves intact, avoid free resources and prevent mixed records. Tasks 08 and 14.
4. A player crosses a trigger in one fast frame or lands on an elevated rail. Sample actual contact and advance once. Tasks 06, 08, 10 and 11.
5. A player relies on Low FX, keyboard-only controls, a small screen or an alternate keyboard binding. Keep every essential choice visible and usable. Tasks 04, 05, 12 and 15.

---

## Execution order and file ownership

Paths in task lists resolve from `KineticShadow/`. `R/` means `Assets/_Project/Runtime/` and `E/` means `Assets/_Project/Editor/`. Existing files are listed by exact basename. A plus sign designates a new file. New runtime code uses namespace `KineticShadow.Escape`. Names below are proposed interfaces, not assertions that these APIs already exist.

| Order | Ownership | Exit condition |
|---|---|---|
| 01 | Test harness and baseline | Repeatable native check with a preserved comparison build |
| 02–07 | P0 controls, guidance, first encounter, physics feedback and novice observation | An understandable vertical slice through Chapter 2 |
| 08–11 | P1 Story structure, progression, world interaction and finale | Five complete routes with distinct decisions |
| 12–14 | P1 motion, visual clarity, adaptive audio, records and replay | Stable presentation, comparable scores and meaningful route choice |
| 15 | Regression, human retest and handoff | Evidence for the exact Windows revision delivered |

**Working rule for every numbered task.** Write the listed failing check first and observe the expected failure on the current revision. Use a small test fixture or an annotated visual comparison when a behavior cannot be asserted in code. Make the narrowest change, rerun the named check and adjacent regressions, then review the diff. Commit only owned, reviewed files if commits are within scope. Otherwise retain a scoped diff. Record the result for each task in `PLAYTEST.md` or a local test log. Capture which mode, gravity, checkpoint, frame rate and input sequence produced a failure. Never skip a failed test by loosening its expectation without documenting the design change.

### Task 01 — Establish a fast native baseline

**Files:** `Test-Extraction.ps1`, `E/EscapeChecks.cs`, `PLAYTEST.md`. Consume the existing `EscapeChecks.Run()` and `Suite(EscapeGame g)`. Produce a Windows editor path and selectable checks.

- [ ] Run `git status --short --branch` and `git diff --stat`. Inventory untracked project scripts and their metadata. Preserve working edits separately from the implementation diff. If the local Relaxed source is absent, recover that revision before attempting to build on it.
- [ ] Verify the current script hardcodes WebGL even for tests. Add `-Native` selecting `-buildTarget Win64` for checks, retaining the original default. Reject `-Native -Build` with a clear instruction to use `Build-Windows.ps1` for the standalone player. Do not run a browser build.
- [ ] Add `-Group` with `All`, `Controls`, `Reflex`, `Launch`, `Story`, `Records` and `Presentation`. Pass a dedicated argument to the editor. Extract fixtures incrementally from `Suite` with explicit setup and teardown. A group must run from a fresh load without inheriting unlocked chapters, devices or timers from earlier groups. Only mark success after at least one assertion in the selected group. Unknown groups fail.
- [ ] Run one deliberately failing check to verify a nonzero process result, then remove it. Run `.\Test-Extraction.ps1 -Native -Soak`. Preserve prior assertions and investigate differences against 489 checks, 15 chapter clears and 20 full clears. A changing test count is normal. Save baseline logs and 960×540 frames under `Logs/BeforeGameplay/`.
- [ ] Record real active time using unscaled frame deltas while movement is enabled, including focus. Track pauses, coaching, transitions, editor time and simulated run time separately. Keep measurement local. Never write test progress to the player's profile.

Use the following commands from the Unity project directory after this task. If add-on tooling is unavailable, run the equivalent cases in the open Unity editor. The current harness can run all checks before group selection exists.

```powershell
.\Test-Extraction.ps1 -Native -Group Reflex
.\Test-Extraction.ps1 -Native -Group Story
.\Test-Extraction.ps1 -Native -Soak
git diff --check
```

### Task 02 — Make dash and movement feedback truthful [P0]

**Files:** `R/KineticRunner.cs`, `R/RouteGuide.cs`, `R/UIManager.cs`, `R/RunCourse.cs`, `E/EscapeChecks.cs`. Consume `InputMove`, `ReadMovement`, `DashRemaining`, `Reserve` and `SpendReserve()`. Produce `DashState GetDashState()` on the runner.

- [ ] Add a table-driven test comparing the HUD verdict with a single C press during a slide, roll, low ceiling, airborne jump, locked launch, anchor, cooldown, spare, pause and editor. Reproduce the current false “Dash ready” label while `Low` or `InFlight`.
- [ ] Use one side-effect-free decision function in both HUDs and the execution path. Precedence is blocked game input, launch lock, anchor, insufficient headroom or low posture, cooldown with spare, cooldown alone, ready. Expose `Blocked`, `Launching`, `Anchored`, `StandFirst`, `SpareReady`, `Cooling` and `Ready`. Keep ordinary airborne dashes legal. A query may never spend energy.
- [ ] On an accepted dash, consume exactly one reserve only if ordinary cooldown is active. Preserve a 0.22 s buffer when releasing crouch and the final 0.16 s of cooldown. Clear pending movement on retry, level exit, conflicting actions and modal transitions. Verify a held C cannot drain both uses.
- [ ] Route every displayed binding through the same mapping as the accepted keys. Check D/right, S/down, Space/W/up and C/left Ctrl. A movement arrow already down on editor entry cannot edit a curve until released. Check that Space used to apply cannot also jump.
- [ ] Run `Controls` at 30 and 60 fps. Test single taps, sustained movement and releasing S and tapping C on the same frame. Retain the standstill glass and early jump regressions. Confirm a blocked dash shows a reason and never spends a spare.

### Task 03 — Make slow-motion choices reliable and deliberate [P0]

**Files:** `R/ReflexWindow.cs`, `R/CombatSystem.cs`, `R/ReflexTraining.cs`, `R/EscapeGame.cs`, `R/KineticRunner.cs`, `R/KineticBolt.cs`, `R/Agent.cs`, `R/FocusUI.cs`, `E/EscapeChecks.cs`. Consume the existing forecast and choice queue. Produce `bool TryChoose(Choice choice, int encounterId)` and a read-only `EncounterId`. Keep `Intercept()` and `Capture()` as compatible entry points for existing callers.

- [ ] Reproduce two successive threats with F held from before the first warning. The current held-key fallback can handle later threats without a fresh decision. Add a second test where a queued response survives pause but the target leaves the path. Neither case may resolve the next threat.
- [ ] Issue an increasing ID when a forecast first becomes live. Collect F, right click and G in one input owner, once per rendered frame. Consume a fresh press during the current warning. Preserve ordinary melee outside focus and the tether’s normal release binding. Holding a key after a new press must still work for that encounter. A key held before onset must be released and pressed again. Show a short “Release F, then tap” hint if necessary.
- [ ] In Relaxed, acknowledge a valid early choice immediately, execute it once at the first valid physics step and clear it on resolution. A deliberate valid dodge cancels a pending counter. Use an explicit tie rule for simultaneous commands, with dodge before F before G. Never replace an accepted choice with an invalid one. In Classic, keep manual timing and allow a fresh green press after an early attempt.
- [ ] Check the actual hull and predicted contact. Offer S only for a clear crouched path and Space only when grounded with sufficient vertical clearance and headroom. G requires a live bolt and an empty reserve. Hide impossible actions. Confirm clearing the path using actual contact outcomes. Do not award a dodge for a projectile hitting scenery.
- [ ] End a forecast on miss, contact, despawn, target death, phase change, edit or retry. Preserve it on pause. If threats overlap, keep the current choice bound to its target. Prefer the earliest credible contact for an uncommitted warning. Never transfer a stored choice to another target. Log a dropped warning when reproducing edge cases.
- [ ] Run `Reflex` with one-frame keyboard and right-click inputs. Include high/low bolts, airborne state, melee, full reserve, edge-of-green inputs, two fixed steps in a frame, rejected G followed by F, missed target, held key across two threats and retry while queued. Assert health, returns, reserve, focus exit and restored pace. Preserve synthetic keyboard settings in `finally`.

### Task 04 — Give each screen one urgent instruction [P0]

**Files:** `R/RouteGuide.cs`, `R/StoryUI.cs`, `R/FocusUI.cs`, `R/UIManager.cs`, `R/RunCourse.cs`, `R/Comfort.cs`, `E/EscapeChecks.cs`. Produce `GuideMessage ResolveGuide()` with kind, primary copy, optional detail and expiry. Consume Tasks 02–03.

- [ ] Capture the current overlapping and suppressed messages. Add priority tests for a landing immediately followed by a gate, focus during a route cue, opening the editor while moving, and pause while learning.
- [ ] Resolve presentation once per frame. Order is results/film/pause, guided lesson, launch editor, live focus, imminent obstacle, action outcome, optional hint. Use typed events instead of comparing English strings in `ReadableHud`. Only the winning urgent instruction owns the main line. Preserve essential health, danger and input state. Queue an interrupted success for the next safe interval or the result recap.
- [ ] Default to one primary verb with its key. Example prompts are “Hold S under the beam”, “Tap F to redirect” and “F selected. Wait for green.” Put one optional alternative below, such as G when eligible. Keep every legal alternative discoverable through pause controls and T. Show “Too early”, “Reserve full” or the actual miss cause briefly. Remove generic failure messages when a cause is known.
- [ ] Use distance divided by approach speed and current pace to schedule warnings. Start with 1.2 real seconds for preparation. Display “now” only inside the valid input window. For a fast approach, cap warnings at the next relevant obstacle. Recompute after a stop, reversal, roll, dash or checkpoint. Optional bonuses must never hide a required command.
- [ ] Preserve an uncluttered Relaxed view and detailed T view. Hints off hides optional coaching only. R, Esc, T and P must not leak into other actions. Run `Controls` and `Presentation`. Inspect a 960×540 capture for each state and both key layouts.

### Task 05 — Teach the first response inside Chapter 2 [P0]

**Files:** `R/Campaign.cs`, `R/EscapeGame.cs`, `R/ReflexTraining.cs`, `R/ReflexWindow.cs`, `R/TimeController.cs`, `R/NPCDirector.cs`, `R/FocusUI.cs`, `E/EscapeChecks.cs`. Produce `bool ReflexLessonActive` and `void EndReflexLesson(bool completed)`. Reuse the real drill emitter and collision code.

- [ ] Write a fixture for the first guided Chapter 2 start. The current chapter can reach combat without teaching a counter. Check entry with guidance off, a Chapter 2 save from an older build, a previously completed lesson and a replay from Chapters.
- [ ] After the opening film, use the clear start roof before the first gate at 163 m. Keep pursuit dormant. Stage one real, harmless practice bolt at the actual runner height. Use a dedicated lesson flag. Do not call `StartTraining()` or reset Level, Practice, records or progression. Isolate scoring and health effects to this demonstration.
- [ ] Freeze simulation when the predicted path first appears. Keep UI and lesson input active on unscaled updates. Demonstrate one decision, F. In Relaxed, a fresh F queues the response and releases the freeze. In Classic, explain timing, use a separate continue input, then require F on green. Repeat a missed demonstration locally. Enter skips, Esc pauses and R restarts without a stuck time scale.
- [ ] Resume through one clock owner. Preserve the original runner position, leave no demonstration projectile or free reserve, and wait until movement resumes before pursuit. Mark completion only after success using `KS.lesson.reflex.v1` outside batch mode. Keep the separate three-step drill available. Offer a short reminder at the next natural warning. Do not force another freeze there.
- [ ] Run `Reflex` and `Story`. Check that waiting for 10 real seconds costs no distance, time, health or chase lead. Verify paused lesson, retry, skipped lesson, menu exit and first unassisted contact in both paces. A non-guided route must not block waiting for tutorial input.

### Task 06 — Make the physics visible without persistent telemetry [P0]

**Files:** `R/KineticCurvePlatform.cs`, `R/RunCourse.cs`, `R/Breakable.cs`, `R/KineticRunner.cs`, `R/RouteGuide.cs`, `R/UIManager.cs`, `R/StoryUI.cs`, `E/EscapeChecks.cs`. Produce `LandingReport` containing field ID, committed range, launch X, first contact X, actual range, signed error, assistance and earned outcome.

- [ ] Reproduce the missing Relaxed landing comparison. Test one manual green, cyan, safe, assisted and failed launch. Verify the report against the first actual supporting contact, including an elevated landing. A failed gap earns no reward.
- [ ] On commit, snapshot selected range and district gravity. On actual release sample launch X. Capture the first supporting contact in physics time, before subsequent motor motion. Compute `actual = contactX - launchX` and `error = actual - predicted`. Keep strip awards based on actual world position. Log starting height and impulse changes for diagnosis. No second award on bounce or retry.
- [ ] In the editor, teach one slider first. Show the needed distance, current range and a plain-language preview of the landing. Keep advanced peak adjustment available. Retain H assist and Space to apply. A red path explains which direction to move. An assisted path must never promise a bonus.
- [ ] Show “Predicted 16.9 m   Landed 17.4 m” for roughly 1.6 real seconds in a safe interval, using measured values. T adds signed error and gravity. Retain the last comparison on chapter results if the next hazard interrupts. Briefly show required versus actual kJ on the first pane and recovered kJ on a successful roll. Never cover the next obstacle.
- [ ] Run `Launch` across the 4 fields × 3 gravities × 2 paces. Record actual error for clean flat launches. Target ≤0.75 m absolute error in each controlled case. Investigate larger discrepancies in initial height, fixed step, contact sampling or external forces. Preserve the current prediction model unless evidence justifies a correction. Repeat with steering, assist, cancelled edit and retry. Report disturbed trajectories separately.

### Task 07 — Test the P0 slice with real players [P0]

**Files:** `PLAYTEST.md`, `E/EscapeChecks.cs`, `README.md`. Consume Tasks 01–06. Produce a reproducible first-play test and an anonymized observation sheet.

- [ ] Add a scripted novice route separate from the existing optimal bot. Drive it through input events, using only visible prompt transitions. Vary reaction delay across 180, 350 and 550 ms, include one deliberate early press, one delayed press and an accidental hold. Test one tap per decision. Keep the coordinate-driven bot for route coverage. A missed input must leave an actionable recovery.
- [ ] Run `Controls`, `Reflex`, `Launch` and the full native suite. Save a known-good local P0 snapshot before changing level structure.
- [ ] Observe five fresh players on an isolated profile. Do not erase the owner's saved progress. Ask them to begin Story with no coaching. Record the first hesitation, causal explanation, input attempts, first death, retry, first launch, first independent counter and voluntary replay. Then ask them to describe why their landing changed.
- [ ] Apply the brief’s targets. If two people stall at one obstacle, prioritize the advance cue or geometry and retest that point before adding another mechanic. If participants are unavailable, mark this gate **unverified**, retain the test script, and continue independent implementation. Never substitute automated runs for people.

**P0 checkpoint:** The player sees a valid next action, can resolve the first threat with one deliberate choice, learns from an actual landing and can retry immediately. Leave extra combat and equipment optional.

---

### Task 08 — Separate Story expansion from the continuous course [P1]

**Files:** `+R/StoryRoute.cs`, `+R/RelayRoom.cs`, `R/Campaign.cs`, `R/RunCourse.cs`, `R/EscapeGame.cs`, `R/ParallaxController.cs`, `R/NPCDirector.cs`, `R/DistrictLight.cs`, `R/StoryUI.cs`, `E/EscapeChecks.cs`. Produce `StoryLeg { Course, RelayRoom }`, `bool TryEnterRelayRoom()`, `float RemainingToRelay` and a leg-aware checkpoint.

**Chosen approach.** Keep all existing world coordinates for the 640 m course. Expand Story with short playable relay interiors at the chapter exits. Each interior uses its own local coordinates and the same running controls. The original 640 m refers to exterior rooftops. Report interior distance separately. Start with one playable prototype in Chapter 2. Keep the other chapters on their existing finish flow until their room is ready.

- [ ] Pin the existing `Course.Sectors`, `Pads`, `Gaps`, saves and chapter unlocks in tests. Confirm that reaching an exterior exit currently completes the chapter immediately. For the prototype, require completion of the interior first.
- [ ] Define an immutable room specification with chapter ID, length, checkpoint locations, required beats, optional route and completion condition. The phase transition must be idempotent. Check crossing using previous and current X, including a dash crossing the entire trigger. Do not use equality against a float.
- [ ] Build the room beneath a fresh stage root with the existing renderer and collision helpers. Disable the old root, threats and pending contacts before enabling the new one. Use a short camera transition, cold-start the runner at a safe entry and retain chapter stats, health, reserve, chosen equipment, pace and remaining cooldowns. Do not call a full-run reset. Keep one active clock, HUD, audio owner and runner.
- [ ] Route room updates through a dedicated method, bypassing exterior `Course.Area`, old gates, auto-launch indexing, saves, sector spawns and roof-only guidance. Reuse launch, rail, glass and landing services where applicable. Use chapter lighting inside rooms. Update `Won`, `Length`, `PadCount`, progress, rank and result text consistently. Allow exactly one completion and one unlock after the final objective.
- [ ] Store checkpoint leg, local X, objective state and resource snapshot. On death, restore that snapshot once, keep accumulated simulated time and retry count, and avoid duplicating a rewarded action. Preserve the existing restart-from-chapter behavior on application relaunch. Define a dedicated Chapter 5 pressure rule in Task 11.
- [ ] Run `Story` for every boundary in both directions, repeated crossings, room retry and quit. Verify no stage duplication after ten retries, and no early unlock. Full Run remains exactly 640 m with four launch fields. Practice and Reflex Training never enter rooms.

### Task 09 — Make Chapters 1 and 2 teach through play [P1]

**Files:** `R/StoryRoute.cs`, `R/RelayRoom.cs`, `R/Campaign.cs`, `R/Breakable.cs`, `R/KineticPendulum.cs`, `R/KineticProp.cs`, `R/StoryUI.cs`, `E/EscapeChecks.cs`. Consume the room contract. Produce the first two entries in `StoryRoute`.

| Chapter | Initial room layout in local metres | What the player learns |
|---|---|---|
| Borrowed light | 72 m. Safe approach, gate at 14, ordinary gap at 32, 2.4 kJ pane at 54, relay at 72. Checkpoint at 24. | Slide, release, jump, then carry momentum. The first relay lights the ward corridor. No pursuit. |
| The night shift | 92 m. Safe entry, checkpoint at 20, suspended weight at 34, breakable power switch beside its arc, 5 kJ pane on the direct route at 58, one marked encounter beyond 72. | A moving object can transfer energy. Either swing the weight to power the bypass or run and dash through the direct pane. |

- [ ] Add a single-input route test for each path. Verify success is possible without selecting equipment, using weapons, landing a perfect counter or taking damage.
- [ ] Start gap widths at 4 m for this room. Derive the viable approach from `KineticRunner.LevelJumpSpeed` under each gravity. Adjust run-up from measured attempts. Use the same geometry definitions to draw the guide, build colliders and place checkpoints. Keep entry and restart clear of sweep paths.
- [ ] Use the existing hinge and prop behavior. Accept an actual contact above a measured energy threshold on the switch, using the same mass convention as the colliding prop. Allow a shoulder bump through ordinary movement. The bypass must remain optional if the pendulum settles. Avoid another forced lesson here.
- [ ] Give Len one short line after each room clears. Example after Chapter 1, “Mara, the corridor lights just came back.” Pair it with a visible bank of windows lighting up. Maintain Space to advance and Enter to skip. Never show story text during a required reaction.
- [ ] Run `Story` for both chapters in all three gravities. Verify optional switch, direct pane, missed counter, checkpoint recovery and return to Chapters. Log durations against the brief and tune distance or obstacle spacing only where players report a weak stretch.

### Task 10 — Make Chapters 3 and 4 reward different decisions [P1]

**Files:** `R/StoryRoute.cs`, `R/RelayRoom.cs`, `R/KineticCurvePlatform.cs`, `R/MagneticAcceleratorRail.cs`, `R/RunCourse.cs`, `R/RouteGuide.cs`, `R/RelayCity.cs`, `E/EscapeChecks.cs`. Consume `LandingReport`. Produce a stable exit route ID and optional mastery result.

- [ ] Demonstrate that neither an exact landing nor an already stored dash is required. Test the two chapter paths with an empty and full reserve, and with H assistance.
- [ ] **Two live wires, 104 m.** Give the player a safe run-up to a launch field at 22 m with a 12 m crossing. A green landing helps reach a faster upper platform. A cyan landing banks a dash for a lower glass path. Leave a slower, safe recovery path reachable from an assisted landing. At 72 m show the physical result of the chosen route by lighting the corresponding cable. Rejoin by 88 m. The new field has a unique room-local ID and does not change the global four-field array.
- [ ] **Last train, 112 m.** Show a high route and street route before the split at 24 m. Prototype a 2.2 m high rail and an ordinary lower gate. Add one moving platform synchronized to the passing train with safe waiting space on the low route. Supply a static alternate crossing if missed. Rejoin at 86 m. Reuse the existing rail motor. Identify rails by authored role instead of a hardcoded X position. Preserve the existing exterior express reward at 446 m.
- [ ] Keep the route decision meaningful through travel time, momentum or spare use. Make route choice visible on the chapter result. Limit each reward to one grant per unique objective. Give the train a brief story consequence from Len when the patients reach safety.
- [ ] Run `Launch` and `Story` across both paths and gravity profiles, including reversing, re-entering a rail, failing after a reward, pausing on a moving platform and Low FX. Verify release restores gravity and a missed platform cannot strand the player.

### Task 11 — Build an earned finale [P1]

**Files:** `R/Campaign.cs`, `R/StoryRoute.cs`, `R/RelayRoom.cs`, `R/RelayCity.cs`, `R/DistrictLight.cs`, `R/StoryUI.cs`, `R/RunCourse.cs`, `E/EscapeChecks.cs`. Consume the existing blackout, mast lighting, launch and roll. Produce one final restoration event.

- [ ] Write three routes under each gravity. A cautious assisted player should finish, a skilled player should retain more lead, and a stationary player should eventually lose once pressure is active.
- [ ] **Daybreak, 120 m.** At entry translate the blackout into room coordinates. Guarantee at least the existing 16 m retry lead. Start pressure only once the player regains control. Preserve 7.4 m/s as the initial pursuit speed. Stop it during pause, editing, transitions and coaching. Place a checkpoint on solid ground at 42 m, then a final launch at 60 m across a 14 m gap, a recovery roof and a final pane around 100 m. Keep the lower path recoverable by ordinary dash.
- [ ] Use the existing landing and impact measurements to light the mast in stages. A precise landing or recovered roll energy lights extra windows. An assisted clear must restore the hospital too. Show the player what their last action powered. Do not add a new currency, mandatory key, boss control scheme or surprise instant failure at the finish.
- [ ] Resolve a valid finish before blackout loss on the same frame. Freeze hostile activity, settle Mara on the actual support and trigger the existing epilogue exactly once. Let Len confirm the ward is online. Keep the final skyline visible long enough to read with skip available. Low FX substitutes steady light changes for pulses.
- [ ] Run `Story` with final retry, assisted launch, manual landing, missed roll, skipped epilogue and a simultaneous crossing. Verify one unlock, one final audio cue, correct best-time eligibility and a clean restart.

### Task 12 — Polish motion, silhouette and typography [P1]

**Files:** `R/FluidKineticAnimator.cs`, `R/KineticFXManager.cs`, `R/ParallaxController.cs`, `R/Art.cs`, `R/FocusUI.cs`, `R/UIManager.cs`, `R/StoryUI.cs`, `R/RouteGuide.cs`, `E/EscapeChecks.cs`. Consume `DashState` and the agreed HUD priorities. Produce before/after footage and a visual regression set.

- [ ] Capture at identical camera positions and velocities before tuning. Include idle to sprint, full-speed foot plant, turn, crouch release, slide-jump, roll, wall landing, rail dismount and airborne finish. Test 30 and 60 fps, normal and Low FX. Compare at full speed and quarter speed.
- [ ] Drive stride by actual ground travel relative to the moving support. Keep the leading foot on re-entry. Record contact from the rig's ankle markers and nearby supporting surface. Clamp visual correction to avoid stretching limbs. Target less than 0.10 m of relative slip per planted interval on a flat roof. Check both feet on slopes. Never move the physics body to fix a pose.
- [ ] Align step sound, splash and landing compression to a single contact transition. Suppress repetitions during continuous contact, freeze, rail travel and airborne frames. Blend acceleration, braking and the first post-roll stride over an initial 80–140 ms. Preserve responsive input and no added gameplay latency.
- [ ] Reserve strong highlights for hazards, valid paths and Mara. Reduce background contrast behind the run line, keep decorative rails distinct from solid ones and suppress nonessential flashes during decisions. Offer shape differences for boost and reserve strips. Verify a monochrome frame remains understandable.
- [ ] At the existing 1920×1080 reference size, start primary guidance at 34–38 units and important secondary text at 26–28. Enlarge the editor panel only as needed. Check actual rendered size at 960×540 and 1280×720. Test long chapter names, decimal commas, full reserve, largest distance and two-line labels. No clipped text, overlap, flashing prompt replacement or hidden trajectory endpoints.
- [ ] Run `Presentation` and compare clips. Check off-contact foot drift, extra step sounds, camera jumps and obstruction of the next landing. Record human judgment separately from automated checks.

### Task 13 — Add musical variety and readable sound cues [medium]

**Files:** `Tools/score.mjs`, `R/KineticAudio.cs`, `R/Campaign.cs`, `E/EscapeChecks.cs`, `CREDITS.md`. Existing asset `Assets/_Project/Resources/NightCircuit.bytes`. Produce `ScoreState { Explore, Pursuit, Finale }` and `SetScoreState(ScoreState state)`. Keep focus as a temporary mix override.

- [ ] Record the current loop, pause/resume, close-up, landing, stored dash and finale. Identify masked cues and repeated tune sounds. Preserve original synth sources and the 80-second, 96 BPM base arrangement.
- [ ] Start with two short deterministic percussion or harmony variations produced by the existing generator or synthesized in memory. Use whole-bar loops, initially four bars each, phase-aligned to the master. Avoid three full replacement tracks. Measure memory and load-time changes. Fall back to the existing loop if an optional layer is unavailable.
- [ ] Change musical layers on a bar boundary and crossfade over one beat. Suppress rapid toggling during short chase gaps. Duck immediately for focus without changing pitch. Give queue acceptance, actual counter, stored dash, refusal and success distinct unobtrusive cues. Avoid a second confirmation tone when the same event already played one. No added input required by sound alone.
- [ ] Run `Presentation`. Verify loop seam, mute, paused layers, chapter restart, low frame rate, rapid consecutive cues and one finale sting. Listen to a native recording on headphones and laptop speakers. Check headroom during concurrent dash, glass and alert effects. Retain a source and permission record for every added asset.

### Task 14 — Make replay and records fair [medium, required before P1 release]

**Files:** `R/RunCourse.cs`, `R/Campaign.cs`, `R/Comfort.cs`, `R/StoryUI.cs`, `R/UIManager.cs`, `E/EscapeChecks.cs`. Produce `string BestKey(RunCategory category)` and `bool EligibleForBest`. Consume the route version, starting pace, gravity, chapter, assist usage and optional objective state.

- [ ] Reproduce a Relaxed run and Classic run reading the same best. Test a pace change and change back during pause. Record which comparisons are currently misleading.
- [ ] Use a versioned key such as `KS.best.v2.{mode}.{routeVersion}.{chapterOrFull}.{gravity}.{startPace}.{assistClass}`. Use stable culture-independent IDs. Keep prior keys readable as legacy history without awarding them to either new category. Preserve all existing story unlocks and comfort settings.
- [ ] Snapshot pace and route at run start. Latch a mixed-pace flag on the first mid-run change, even if switched back. Let the player finish and unlock chapters. Exclude mixed runs, drills, Practice and automated tests from best writes. Separate assisted and manual results. Use simulated seconds consistently and label them. Retries retain accumulated run time. Compare only within one category.
- [ ] Put one clear accomplishment on the result screen, then offer continue and replay. Examples are a clean pane break, an unassisted landing, the express route or a saved dash used under pressure. Show the optional objective before replay. Do not count a full reserve overflow as a new stored dash. Prevent repeated rewards on trigger re-entry and checkpoint reload.
- [ ] Run `Records` with an isolated preference store. Cover migration, a clean install, batch mode, chapter replay, two alternatives, both paces, all gravities, assistance and multiple retries. Verify persistent differences after relaunch. Never erase the user's actual keys.

### Task 15 — Prove the improvement on the exact handoff build

**Files:** `E/EscapeChecks.cs`, `Test-Extraction.ps1`, `Build-Windows.ps1`, `README.md`, `../README.md`, `PLAYTEST.md`, `DEMO.md`, `CREDITS.md` and `Jury.pdf`. Consume P0 and P1 acceptance evidence and produce a native release checklist. Updating presentation material is follow-up work only if release preparation is requested.

- [ ] Run all groups on a clean editor load. Keep the original 15 chapter/gravity combinations and run the second pace as well for 30 chapter cases. Cover a minimum of 20 complete 640 m courses split evenly by pace, all room alternatives, guidance on/off, fresh save, advanced save and assisted/manual paths. Give the longer campaign an explicit time budget derived from level length. A timeout must report the phase, position and last prompt.
- [ ] Require zero unhandled exceptions, failed assertions, missing assets, permanent time freezes, stale warnings or duplicate rewards. Confirm every original test remains meaningful. Keep the unassisted input scenarios separate from the optimized route bot. Report exact pass counts and every skipped or unverified check.
- [ ] Run `.\Build-Windows.ps1` once for the candidate after the native soak passes. Extract into a fresh folder and play from the extracted executable offline. Verify new game, Chapter 2 tutorial, a miss and recovery, the two Chapter 4 routes, finale, chapter unlock persistence and local records. Test repeated retries, alt-tab during a warning and a fresh launch. A recompiled DLL in an older player is only a preview.
- [ ] Measure native performance using the same 60-second route on the demo laptop with and without Low FX after warm-up. Record resolution, GPU, median FPS, p95 frame time and stalls over 100 ms. Investigate p95 above 22 ms in normal or 40 ms in Low FX. Check memory after 10 retries and chapter changes. A stable plateau is expected.
- [ ] Repeat the novice protocol with new players after substantial changes. Keep the findings separate from automated measurements. Ask which decision felt unfair and what the last relay powered. Compare raw outcomes and stalled locations with Task 07.
- [ ] Reconcile the controls, Story distance, pace, practice status, first warning, records and launch instructions across the two READMEs and demo materials. Show the trajectory comparison on the default HUD. Check the five-minute demo uses a prepared local profile without overwriting personal saves. Reserve three minutes for questions. The one-page handout and script do not establish whether the organizer's presentation requirement is satisfied.
- [ ] Before any actual event handoff, verify asset origins, allowed development dates, AI disclosure and the exact eligible version. Keep a revision identifier, archive hash, test log and open issues. Do not publish, push, replace a prior submission or declare a score based solely on this plan.

## Decision rules when time is tight

1. Preserve the last green playable build. Complete 01–07 before starting any expansion. The first independent slow-motion decision is the most valuable playtest.
2. Prototype the Chapter 2 room once. If it cannot survive retry or creates a second tutorial burden, keep the P0 build playable, fix the lifecycle, then extend the same room pattern. Do not duplicate five broken implementations.
3. Finish score separation before presenting competitive records. If it slips, disable comparison for incompatible runs and mark the requirement open.
4. If the expanded content is too long for the demonstration, use chapter selection. Do not reduce the actual game to fit five minutes. Cut optional musical layers and extra decoration first if the performance budget is exceeded.
5. When a check fails, reproduce with the smallest fixture and fix its cause. If human evidence contradicts a bot clear, prioritize the observed human failure and add a targeted regression. Never manufacture observations, licenses, benchmarks or participant results.

## Copyable execution prompt

> Read the companion specification and this entire plan. Verify the local Relaxed changes exist. Work natively, one numbered task at a time, from the first unchecked task. Preserve unrelated edits and the established silhouette art. Begin with a failing behavioral check. Implement only that task, verify it, and update its checklist with evidence and any open risks. Prioritize the first uncoached counter and real single presses. Keep Full Run at 640 m. Run targeted Windows checks during iteration and the soak at milestones. Do not spend time on WebGL. Continue independent work while human feedback is pending. Keep automated evidence separate from subjective results. Follow the active user's authorization for commits and distribution. End with the exact revision, changed paths, test outcomes and remaining issues.
