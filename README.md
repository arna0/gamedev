<div align="center">

<img src="KineticShadow/Media/ItchBanner-1920x1080.jpg" alt="Kinetic Shadow — Cyberpunk Physics Parkour" width="100%" />

# KINETIC SHADOW

**A 2D cyberpunk parkour game where real SI physics is the entire mechanic — no fake speed boosters, no scripted jump curves.**

<p>
  <a href="https://arna0.itch.io/kinetic-shadow"><img src="https://img.shields.io/badge/Play%20Free-itch.io-FA5C5C?style=for-the-badge&logo=itchdotio&logoColor=white" alt="Play on itch.io" /></a>
  <a href="https://itch.io/jam/nis-gamejam-2026"><img src="https://img.shields.io/badge/NIS%20GameJam%202026-Physics%20Theme-7C3AED?style=for-the-badge" alt="NIS GameJam 2026" /></a>
  <img src="https://img.shields.io/badge/Unity%206-6000.7.0f1%20%C2%B7%20URP%202D-181717?style=for-the-badge&logo=unity&logoColor=white" alt="Unity 6 URP 2D" />
  <img src="https://img.shields.io/badge/Play%20Mode%20Checks-672%20%2F%20672%20PASS-10B981?style=for-the-badge" alt="672/672 Passing Tests" />
</p>

<p>
  <a href="https://arna0.itch.io/kinetic-shadow"><strong>▶ Play / Download (Windows)</strong></a> ·
  <a href="KineticShadow/Presentation.pdf">Presentation (EN)</a> ·
  <a href="KineticShadow/Presentation-RU.pdf">Презентация (RU)</a> ·
  <a href="KineticShadow/Jury.pdf">Jury Handout</a> ·
  <a href="KineticShadow/README.md">Full Manual</a> ·
  <a href="KineticShadow/DEMO.md">5-Min Live Demo</a> ·
  <a href="KineticShadow/CREDITS.md">Credits & AI Disclosure</a>
</p>

</div>

---

## Story & Lore — Mara & Len

The upper towers rationed the city's grid and cut power to the lower districts. In a darkened pediatric ward at the edge of the Floodline, **Mara's younger brother, Len**, is hooked to a hospital wing running on its last dying backup battery—flashing a steady SOS from his window across the rain.

A former rooftop courier, **Mara** breaks into an Upper Tower depot and steals an experimental **kinetic spine**. Unlike corporate augmentations, the prototype creates zero free energy—it only harvests, redirects, and conserves the real momentum she builds with her own body. Before daybreak, Mara has to sprint across five hostile districts—the Floodline, Ironworks, River Ferry, Evacuation Rail Yard, and Relay Mast—to bring five grid relays back online and send power back to Len's ward.

<table>
  <tr>
    <td width="50%" valign="top">
      <strong>⚡ Mara — The Runner</strong><br/>
      Older sister and lower-city courier wearing the stolen kinetic spine. Every jump, Kong Vault, Cat-Hang, and Grav-Tether swing depends on preserving real kinetic energy—if she loses momentum, she stalls in the dark.
    </td>
    <td width="50%" valign="top">
      <strong>💡 Len — The Signal in the Ward</strong><br/>
      Mara's younger brother waiting inside the blackout zone. His ward light anchors all five chapters: every tactical choice—lighting the ward crosses, tripping the foundry switch, or spending a reserve dash on a 15 m blackout pulse—decides how much light reaches him by dawn.
    </td>
  </tr>
</table>

Play **5 story chapters** (with multi-layer procedural films and tactical decisions), an uninterrupted **640 m Full Run** chase, a pursuit-free **Practice** mode, or a 3-step **Reflex Training** drill.

---

## Parkour & Physics in Action

<table>
  <tr>
    <td width="50%" align="center">
      <img src="KineticShadow/Media/Deck/kong-vault.jpg" alt="Two-handed Kong Vault over rooftop obstacle" width="100%" /><br/>
      <sub><b>Two-Handed Kong Vault</b> — Speed-coupled obstacle vaults & tuck physics</sub>
    </td>
    <td width="50%" align="center">
      <img src="KineticShadow/Media/Deck/cat-grab.jpg" alt="Corner-locked Cat-Hang and momentum-conserving Climb-Up" width="100%" /><br/>
      <sub><b>Cat-Hang &amp; Climb-Up</b> — Corner-locked ledge grab, Cat-Kick &amp; snag-free mantle</sub>
    </td>
  </tr>
  <tr>
    <td width="50%" align="center">
      <img src="KineticShadow/Media/Deck/grapple-swing.jpg" alt="Gauntlet-anchored Grav-Tether swing with tangential pumping" width="100%" /><br/>
      <sub><b>Grav-Tether Swing (<code>E</code>)</b> — Gauntlet-anchored spring cable, tangential pumping &amp; slingshot launch</sub>
    </td>
    <td width="50%" align="center">
      <img src="KineticShadow/Media/Deck/ironworks-rail.jpg" alt="Magnetic Rail Kick redirecting speed into height" width="100%" /><br/>
      <sub><b>Magnetic Rail Kick</b> — Redirect horizontal kinetic speed into a 38° rising jump</sub>
    </td>
  </tr>
  <tr>
    <td width="50%" align="center">
      <img src="KineticShadow/Media/Deck/furnace-angle.jpg" alt="Furnace gravity 12.26 m/s² trajectory comparison" width="100%" /><br/>
      <sub><b>Real District Gravity (12.26 m/s²)</b> — 22° clears Floodline but misses Furnace; 38° makes the jump</sub>
    </td>
    <td width="50%" align="center">
      <img src="KineticShadow/Media/Deck/guided-counter.jpg" alt="0.2x close-up momentum interception counter" width="100%" /><br/>
      <sub><b>0.2× Momentum Counter (<code>F</code>)</b> — Real <code>p = mv</code> comparison decides clash vs. knockback</sub>
    </td>
  </tr>
</table>

---

## Why Physics Is the Core Mechanic

Every jump, roll, rebound, glass breach, and melee clash is computed in real SI units (`1 Unity unit = 1 m`, Mara's mass `m = 72 kg`) and displayed live on the HUD (`E [J]` · `g_field [m/s²]` · `p [N·s]`):

| System | Real Equation / Invariant | How You Feel It in Play |
| :--- | :--- | :--- |
| **Energy-Conserving Launch Fields** | $E = \tfrac{1}{2}mv^2 + mgh$, range $\approx \frac{v^2 \sin(2\theta)}{g}$ | Speed entering the launch pad + banked drop energy sets your exact flight budget. No free boosts. |
| **Variable District Gravity** | $g \in \{7.85,\; 9.81,\; 12.26\}\;\text{m/s}^2$ | Entering Furnace (`12.26 m/s²`) at `16.5 m/s` and `22°` falls short of the 18 m gap—re-aiming to `38°` clears it. |
| **Roll Energy Recovery** | $v_{\text{out}} = \sqrt{v_x^2 + 0.85\,v_{\text{fall}}^2}$ | Hold `S` before landing to convert 85% of vertical drop speed into forward sprint speed and bank the rest. |
| **Elastic Roof Rebound** | $v_{y,\text{out}} = 0.82\,|v_{y,\text{in}}|$ | Tap `Space` on descent to bounce across rooftops—choosing vertical height over a horizontal roll. |
| **Kinetic Glass Breach** | $E_k = \tfrac{1}{2}mv^2 \ge 5.0\;\text{kJ}$ | Shatter reinforced panes with pure speed and mass; arriving too slowly stops you cold. |
| **Momentum Interception** | $p = m \cdot v$ (0.2× tactical slow-mo) | Tap `F` to counter only when your forward momentum exceeds the threat—otherwise dodge (`S` / `Space`) or absorb (`G`). |

---

## Five Chapters, Five Decisions

| # | Chapter | Environment & Core Physics Challenge |
| :-: | :--- | :--- |
| **01** | **Borrowed Light** | Len's hospital ward & Floodline (`9.81 m/s²`) — carry speed through reinforced glass and power all 3 ward crosses for a spare dash. |
| **02** | **The Night Shift** | Heavy Ironworks (`12.26 m/s²`) — ride steam vents over panes, adapt launch angles to higher gravity, or swing a heavy foundry weight (`0.65 kJ`) into a pump switch. |
| **03** | **Two Live Wires** | Stranded River Ferry — read live tailwind/headwind vectors and compensate mid-air launch trajectories as crosswinds reverse. |
| **04** | **Last Train** | Evacuation Express — ride overhead magnetic rails to beat the cab to the 68 m signal and extend the track bridge, or clear the gap manually. |
| **05** | **Daybreak** | Hospital Relay Mast — outrun the rolling blackout; spend your reserve dash (`G`) on a 15 m grid pulse or save it for the final sprint. |

---

## Quick Controls

| Input | Action |
| :--- | :--- |
| **`A` / `D`** | Run, brake, and pump momentum while grappling |
| **`Space` / `W`** | Jump (hold for full arc, tap early for hop), Wall-Kick, Magnetic Rail Kick, or queue Elastic Rebound on descent |
| **`S`** | Slide, or hold before impact for an energy-recovering Roll |
| **`C` / `Left Ctrl`** | Kinetic Dash (press again on cooldown to burn a stored reserve dash) |
| **`E`** | **Quick-Grapple** overhead trusses (**`A`/`D`** swing pump, **`Space`** slingshot launch) or trigger Slot 2 implant |
| **Mid-air Ledge Contact** | Automatic **Cat-Hang** — **`Space`/`W`/`D`** momentum Climb-Up, **`A` + `Space`** Cat-Kick, **`S`** drop |
| **`F` / `Right Click`** | Melee & **Momentum Counter** during 0.2× interception windows |
| **`G`** | Absorb incoming bolt into reserve dash, or trigger a 15 m Blackout Grid Pulse in Chapter 5 |
| **`Left` / `Right` + `Space`** | Aim & fire inside Launch Fields (`H` shows physics hint in Chapter 1 & Practice) |
| **`Shift`** / **`Q`** / **`LMB`** | Activate **Slipstream** slow-time / Cycle tools / Aim & fire (with physical recoil) |
| **`T`** / **`P`** / **`R`** / **`Esc`** | Toggle SI telemetry / FPS overlay / Checkpoint retry / Pause & Pace settings (`Alt+Enter` fullscreen) |

---

## Run, Build & Verify

### Play Immediately (Windows Offline)
Download `KineticShadow-Windows.zip` from **[arna0.itch.io/kinetic-shadow](https://arna0.itch.io/kinetic-shadow)**, extract the entire folder, and run `KineticShadow.exe` — zero internet connection or runtime installer required.

### Open in Unity
1. Open the **`KineticShadow/`** folder in **Unity `6000.7.0f1`** (URP 2D).
2. Open `Assets/_Project/Extraction.unity` and press **Play**.

### Automated Verification & Packaging (PowerShell)
```powershell
cd KineticShadow

# Run 672 native Unity Play Mode checks (physics invariants, all 5 chapters, parkour, soak)
powershell -ExecutionPolicy Bypass -File .\Test-Extraction.ps1 -Native

# Build standalone Windows x64 release and verify extracted runtime tour
powershell -ExecutionPolicy Bypass -File .\Build-Windows.ps1
powershell -ExecutionPolicy Bypass -File .\Verify-Windows.ps1
```

---

## Architecture & Source Guide

Everything gameplay-critical is built procedurally in C# under `KineticShadow/Assets/_Project/` — zero external audio samples, zero third-party asset packs:

- **[KineticRunner.cs](KineticShadow/Assets/_Project/Runtime/KineticRunner.cs)** — SI movement physics, Kong/Speed Vaults, corner-locked Cat-Hang, snag-free 2-stage Climb-Up mantle, Wall-Slide/Wall-Kick, rolls, and elastic rebounds.
- **[ImplantCore.cs](KineticShadow/Assets/_Project/Runtime/ImplantCore.cs)** — Slipstream time dilation, Grav-Tether spring cable with active swing pumping & slingshot release, and recoil tools.
- **[FluidKineticAnimator.cs](KineticShadow/Assets/_Project/Runtime/FluidKineticAnimator.cs)** — Procedural silhouette rig with hand-locked grapple IK, vault dive-tuck, 3-phase mantle, and speed-reactive cape/spine glow.
- **[RunCourse.cs](KineticShadow/Assets/_Project/Runtime/RunCourse.cs)** & **[Campaign.cs](KineticShadow/Assets/_Project/Runtime/Campaign.cs)** — 640 m continuous city course, energy-conserving launch fields, variable district gravity, crosswinds, and 5-chapter story progression.
- **[ReflexWindow.cs](KineticShadow/Assets/_Project/Runtime/ReflexWindow.cs)** — Predictive collision projection & 0.2× `p = mv` momentum counter encounters.
- **[KineticAudio.cs](KineticShadow/Assets/_Project/Runtime/KineticAudio.cs)** & **[score.mjs](KineticShadow/Tools/score.mjs)** — 100% procedurally synthesized parkour foley and the original 80-second *Night Circuit* soundtrack.
- **[GameplayChecks.cs](KineticShadow/Assets/_Project/Editor/GameplayChecks.cs)** & **[EscapeChecks.cs](KineticShadow/Assets/_Project/Editor/EscapeChecks.cs)** — Automated Play Mode verification suite (672 checks).

---

<div align="center">
  <sub>Built for <b>NIS GameJam 2026</b> by <a href="https://github.com/arna0">Arnur Tailan (@arna0)</a> · Full asset provenance & AI disclosure in <a href="KineticShadow/CREDITS.md">CREDITS.md</a></sub>
</div>
