# Kinetic Shadow • Gameplay and jury review brief

13 December 2026 · Design target for the local Relaxed build

## Product decision

Help a new player save the hospital by mastering momentum. A player should learn one useful action at a time, see why it worked and get a fair second attempt. Preserve Mara, Len, the kinetic spine, the existing dark silhouettes, violet lighting, the 2D side view, Night Circuit and the original bindings. The most important interaction is the very first slow-motion encounter.

This brief translates the latest player feedback and review into proposed design targets. They are not event requirements or completed test results. The companion [implementation plan](../plans/2026-12-13-kinetic-shadow-gameplay.md) contains the work order and acceptance checks. The request is for planning only.

## Evidence and scope

The baseline is the **working tree** on `codex/comfortable-gameplay` descending from `d6fa337`. That commit alone lacks the newer gameplay changes. The local Windows preview reused player assets with recompiled scripts. The previous Unity run recorded 489 passing assertions, 15 chapter clears and 20 full courses. These are regression references. The bot knows obstacle locations and presses some actions repeatedly. Its success does not establish usability. No independent playtest results were supplied.

The first gravity profile recorded chapter times of 16.3, 7.8, 10.9, 8.9 and 13.3 simulated seconds. Pauses, the curve editor and films are excluded. Measure new active play in real seconds as well. Do not add dialogue or slow time to claim longer levels.

The supplied NIS GameJam PDF, section 8, awards 30 for theme, 15 for gameplay, 20 for originality, 15 for implementation, 5 for sound and 15 for visuals. Gameplay breaks a tie first, followed by theme. The announced theme is **physics as the basis of the game**. The 81/100 review is an estimate. A new score needs a fresh review. No score or placement is guaranteed.

## Acceptance targets

| Player outcome | Proposed evidence |
|---|---|
| Understand the goal | At least 4 of 5 fresh players describe the goal and start moving unaided within 10 seconds of gaining control. Log reading time separately. |
| See the physics early | At least 4 of 5 reach the first launch preview within 30 seconds of active play. At least 4 can explain which way to change the rise time and why the arc changes. |
| Read an encounter | At least 4 of 5 resolve the first uncoached threat after the guided example within two attempts. Track how many press a second time after a confirmed queue. |
| Learn from failure | At least 4 of 5 identify the cause of their last failure and choose the correct retry input. Zero unavoidable deaths during instruction or transition. |
| Finish and want to replay | At least 4 of 5 finish the first chapter unaided within three attempts. At least 3 of 5 voluntarily choose another chapter or replay when offered a stop. Record observations honestly. |
| Get meaningful play time | Each extended chapter adds a distinct playable sequence with at least two linked decisions. Target median 25–50 active seconds per chapter on a first successful Relaxed attempt. Report real time, simulated time and retry count separately. |
| Read the screen | At 960×540, an urgent instruction is readable without zoom. Every required color cue has a word, shape or icon equivalent. Low FX preserves paths, decision cues and hit feedback. |
| Run reliably | On the actual demo laptop, aim for 60 fps in normal mode and stable 30 in Low FX. Record frame times and long stalls. Software-rendered browser results do not substitute for native measurements. |

Use the targets to find weak spots, not to exclude inconvenient players. Five participants are formative evidence. Report raw counts and missing observations.

## Scope map

| Review finding | Plan tasks |
|---|---|
| P0 overload, first close-up, unreliable dodge/counter, hidden abilities | 02–05 |
| P0 physics visibility and learning from mistakes | 04, 06, 07 |
| P0 independent novice tests and regression quality | 01, 07, 15 |
| High severity short levels and difficulty progression | 08–11 |
| High severity false readiness and nonresponsive controls | 02, 03, 05 |
| Medium severity environmental interaction | 09, 10, 11 |
| Medium severity tiny typography and competing effects | 04, 06, 12 |
| Medium severity repetitive music | 13 |
| Medium severity emotional connection and stronger finale | 09–11, 13 |
| Medium severity replay value and fair scoring | 08, 10, 11, 14 |
| Medium severity running animation | 12 |
| P1 distinct chapters, polish and memorable final challenge | 08–13 |
| Native handoff, honest evaluation and submission risks | 01, 15 |

## Limits

Use existing physics and original or permission-cleared resources. No new required controls, online services, procedural level generation, redesign, paid dependencies, browser rebuild or public release in this plan. Preserve the existing continuous mode for comparison. If the event deadline has already passed, retain the submitted revision separately and treat subsequent work as post-event development. Confirm event terms, asset origins and team contributions before representing any revision as eligible.
