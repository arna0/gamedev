# Kinetic Shadow — Asset, Licensing & Team Record

| Category | Origin, License & Provenance |
| --- | --- |
| **Gameplay, Physics & Level Code** | Original C# gameplay, 2D physics simulation, procedural silhouette rigging, district parallax, chapter cutscenes, and automated test suite authored in Unity under `KineticShadow/Assets/_Project/` during the NIS GameJam window. |
| **Original Soundtrack** | **Night Circuit** — original 32-bar procedural instrumental synthesized deterministically by `Tools/score.mjs` (oscillators, filtered percussion, and envelopes) plus two runtime layers in `KineticAudio.cs`. Zero third-party audio samples, recordings, or copyrighted tracks. |
| **Sound Effects & Parkour Foley** | 100% procedurally synthesized at runtime in `KineticAudio.cs` (footsteps, landings, glass shatter, slides, rebounds, Cat-Grab hand slap, Kong Vault impact, Wall-Slide friction, Grapple cable zip, and chapter cues). |
| **Visuals & Cutscenes** | Procedural vector geometry and multi-layer chapter films (`WardWindow.cs`, `FoundryRiverFilm.cs`, `TrainMastFilm.cs`) plus custom stylized cyberpunk silhouettes and key art in `Assets/Sprites/` created for this project. All third-party trademarked IP terms have been removed. |
| **Engine & Packages** | Unity `6000.7.0f1`, Universal Render Pipeline (URP), TextMesh Pro, and Unity Input System (used under standard Unity Personal / package licenses per Section 4.1–4.2). |
| **AI Tooling Disclosure (Section 5)** | AI coding and design assistants were used for prototyping assistance, code generation, procedural art/audio synthesis, test automation, and documentation review in accordance with Section 5 of the NIS GameJam rules. All mechanics, tuning, playtesting, and final submission decisions were directed and verified by the team. |

## Build & Eligibility Notes
- **Entry folder:** `KineticShadow/` (standalone offline Windows build packaged via `Build-Windows.ps1` and verified via `Verify-Windows.ps1`).
- **Automated verification:** 670+ Unity Play Mode checks (`Test-Extraction.ps1 -Native`) covering physics invariants, all 5 story chapters, parkour grabbing/vaults/grappling, and standalone runtime stability.
