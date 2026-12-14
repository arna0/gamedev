import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';

const ks = path.resolve(import.meta.dirname, '..');
const deckDir = path.join(ks, 'Media', 'Deck');
fs.mkdirSync(deckDir, { recursive: true });

const imgs = [
  'story1.jpg', 'story2.jpg', 'story3.jpg', 'story4.jpg', 'story5.jpg',
  'epilogue.jpg', 'kong-vault.jpg', 'cat-grab.jpg', 'grapple-swing.jpg',
  'ironworks-rail.jpg', 'guided-counter.jpg', 'furnace-angle.jpg'
];
for (const name of imgs) {
  const src = path.join(ks, 'Logs', name);
  const dst = path.join(deckDir, name);
  if (fs.existsSync(src)) fs.copyFileSync(src, dst);
}
const b64 = (name) => {
  const p = fs.existsSync(path.join(deckDir, name))
    ? path.join(deckDir, name)
    : path.join(ks, 'Media', name);
  return 'data:image/jpeg;base64,' + fs.readFileSync(p).toString('base64');
};

const edge = 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe';
const tmpDir = path.join(ks, 'Logs', 'docs-tmp');
fs.mkdirSync(tmpDir, { recursive: true });

const deckHtml = `<!doctype html>
<html>
<head>
<meta charset="utf-8">
<title>Kinetic Shadow — NIS GameJam Presentation</title>
<style>
  @page { size: 1280px 720px; margin: 0; }
  * { box-sizing: border-box; margin: 0; padding: 0; }
  body { font-family: 'Segoe UI', system-ui, sans-serif; background: #090711; color: #F5F2FC; -webkit-print-color-adjust: exact; print-color-adjust: exact; }
  .slide {
    width: 1280px; height: 720px; position: relative; overflow: hidden;
    page-break-after: always; background: #0B0814;
    padding: 46px 56px 42px; display: flex; flex-direction: column;
  }
  .slide:last-child { page-break-after: auto; }
  .topbar { display: flex; justify-content: space-between; align-items: center; margin-bottom: 18px; }
  .eyebrow { font-size: 13px; letter-spacing: 0.14em; text-transform: uppercase; color: #C792FF; font-weight: 700; }
  .num { font-size: 13px; color: #8A7EA3; font-weight: 600; }
  h1 { font-size: 56px; font-weight: 800; letter-spacing: -0.02em; line-height: 1.05; color: #FFFFFF; }
  h2 { font-size: 36px; font-weight: 800; letter-spacing: -0.015em; line-height: 1.12; color: #FFFFFF; margin-bottom: 14px; }
  .lead { font-size: 19px; color: #C9C1DA; line-height: 1.42; max-width: 980px; }
  .accent-line { width: 88px; height: 4px; background: #A855F7; margin: 14px 0 18px; border-radius: 2px; }
  .grid2 { display: grid; grid-template-columns: 1fr 1fr; gap: 26px; flex: 1; align-items: stretch; }
  .grid3 { display: grid; grid-template-columns: repeat(3, 1fr); gap: 18px; }
  .grid4 { display: grid; grid-template-columns: repeat(4, 1fr); gap: 14px; }
  .grid5 { display: grid; grid-template-columns: repeat(5, 1fr); gap: 12px; }
  .card {
    background: #141022; border: 1px solid #2A2242; border-radius: 10px;
    padding: 18px 20px; display: flex; flex-direction: column; gap: 8px;
  }
  .card h3 { font-size: 17px; font-weight: 700; color: #E2C6FF; }
  .card p, .card li { font-size: 14px; color: #C8C0DA; line-height: 1.42; }
  .card ul { padding-left: 18px; display: flex; flex-direction: column; gap: 6px; }
  .shot { width: 100%; aspect-ratio: 16 / 9; border-radius: 8px; border: 1px solid #30254D; display: block; object-fit: contain; background: #07040F; }
  .tag { display: inline-block; padding: 3px 9px; border-radius: 4px; font-size: 12px; font-weight: 700; letter-spacing: 0.04em; }
  .tag-p { background: rgba(168,85,247,0.2); color: #D8B4FE; border: 1px solid rgba(168,85,247,0.45); }
  .tag-g { background: rgba(52,211,153,0.16); color: #6EE7B7; border: 1px solid rgba(52,211,153,0.45); }
  .tag-r { background: rgba(244,63,94,0.18); color: #FDA4AF; border: 1px solid rgba(244,63,94,0.45); }
  table { width: 100%; border-collapse: collapse; margin-top: 8px; font-size: 14px; }
  th { text-align: left; color: #C792FF; font-weight: 700; padding: 8px 10px; border-bottom: 2px solid #2F254A; font-size: 12px; text-transform: uppercase; letter-spacing: 0.06em; }
  td { padding: 8px 10px; border-bottom: 1px solid #221B36; color: #EAE4F7; }
  .ok { color: #5EEAD4; font-weight: 700; }
  .bad { color: #FB7185; font-weight: 700; }
  .formula { font-family: Consolas, monospace; font-size: 15px; background: #0E0B1A; border-left: 3px solid #A855F7; padding: 8px 12px; color: #E9D5FF; border-radius: 4px; }
  .footer { margin-top: auto; padding-top: 14px; border-top: 1px solid #221B36; display: flex; justify-content: space-between; font-size: 12px; color: #8A7EA3; }
  .cover-hero { display: grid; grid-template-columns: 1.08fr 1.12fr; gap: 34px; flex: 1; align-items: center; }
  .stat-row { display: grid; grid-template-columns: repeat(4, 1fr); gap: 14px; margin-top: 18px; }
  .stat { background: #141022; border: 1px solid #2A2242; border-radius: 8px; padding: 14px 16px; }
  .stat .big { font-size: 24px; font-weight: 800; color: #FFFFFF; white-space: nowrap; }
  .stat .lbl { font-size: 12px; color: #A89BC2; margin-top: 2px; }
</style>
</head>
<body>

<!-- SLIDE 1: COVER -->
<section class="slide">
  <div class="topbar">
    <span class="eyebrow">NIS GameJam · Theme: Physics — The Basis of the Game</span>
    <span class="num">01 / 08</span>
  </div>
  <div class="cover-hero">
    <div>
      <h1>KINETIC<br>SHADOW</h1>
      <div class="accent-line"></div>
      <p class="lead">The upper towers cut power to the lower city. Mara steals a kinetic spine to bring five relays back online across 640 metres while her brother Len signals from a hospital on its last battery.</p>
      <div class="stat-row">
        <div class="stat"><div class="big">5</div><div class="lbl">Unique Chapters</div></div>
        <div class="stat"><div class="big">640 m</div><div class="lbl">Continuous Chase</div></div>
        <div class="stat"><div class="big">672</div><div class="lbl">Automated Checks</div></div>
        <div class="stat"><div class="big">108 MB</div><div class="lbl">Offline Win64 Build</div></div>
      </div>
    </div>
    <div>
      <img class="shot" src="${b64('story1.jpg')}" style="margin-bottom:12px;">
      <div style="display:flex; gap:10px; flex-wrap:wrap;">
        <span class="tag tag-p">Unity 6 URP 2D</span>
        <span class="tag tag-g">Energy Conservation</span>
        <span class="tag tag-p">Momentum Counters</span>
        <span class="tag tag-g">Procedural Parkour Rig</span>
      </div>
    </div>
  </div>
  <div class="footer"><span>Kinetic Shadow · Unity 6000.7.0f1 · Offline Windows Release</span><span>github.com/arna0/gamedev</span></div>
</section>

<!-- SLIDE 2: THEME FIT — REAL PHYSICS -->
<section class="slide">
  <div class="topbar">
    <span class="eyebrow">Theme Fit (30 pts) · Physics Drives Every Decision</span>
    <span class="num">02 / 08</span>
  </div>
  <h2>No Fake Boosters. Real SI Energy, Gravity &amp; Momentum.</h2>
  <div class="grid2" style="margin-top:8px;">
    <div style="display:flex; flex-direction:column; gap:12px;">
      <div class="card">
        <h3>1. Energy-Conserving Launch Fields</h3>
        <div class="formula">v_launch = √(2 · (E_kinetic + E_recovered) / m)</div>
        <p>Launch pads redirect incoming kinetic energy plus unspent drop energy into angle only — aiming cannot inject free joules. A slow approach falls short at any angle.</p>
      </div>
      <div class="card">
        <h3>2. Gravity Adaptation (Floodline vs. Furnace)</h3>
        <table>
          <tr><th>Crossing</th><th>Field g</th><th>Angle</th><th>Range</th><th>Outcome</th></tr>
          <tr><td>Floodline (16 m)</td><td>9.81 m/s²</td><td>22°</td><td>18.98 m</td><td class="ok">Clears</td></tr>
          <tr><td>Furnace (18 m)</td><td>12.26 m/s²</td><td>22°</td><td>15.13 m</td><td class="bad">Falls short</td></tr>
          <tr><td>Furnace (18 m)</td><td>12.26 m/s²</td><td>38°</td><td>21.29 m</td><td class="ok">Clears</td></tr>
        </table>
      </div>
      <div class="card">
        <h3>3. Break-Fall Roll, Friction &amp; Elastic Rebound</h3>
        <p>Rolling converts <b>85% of vertical fall kJ</b> into horizontal velocity. Cryo strips drop friction to <b>μ = 0.03</b>; grip strips boost traction to <b>μ = 1.40</b>. Tap Space descending to rebound at <b>e = 0.82</b>.</p>
      </div>
    </div>
    <div style="display:flex; flex-direction:column; gap:12px;">
      <img class="shot" src="${b64('furnace-angle.jpg')}" style="height:310px;">
      <div class="card" style="flex:1;">
        <h3>No Color-Slider Cheat After Training</h3>
        <ul>
          <li><b>Chapter 1 &amp; Practice</b> reveal the full predicted trajectory so new players build physical intuition.</li>
          <li><b>Chapters 2–5 &amp; Full Run</b> fade out after the first 25% launch vector — players must read speed, gravity (<code>g_field</code>), and crosswind themselves.</li>
          <li><b>Live HUD Telemetry (on by default):</b> real-time <code>RUN m/s</code>, <code>E (J)</code>, <code>g_field (m/s²)</code>, and <code>p (N·s)</code>, plus post-landing predicted vs. measured distance.</li>
        </ul>
      </div>
    </div>
  </div>
  <div class="footer"><span>Source proof: RunCourse.cs · KineticCurvePlatform.cs · KineticRunner.cs</span><span>Physics as the basis of play</span></div>
</section>

<!-- SLIDE 3: FIVE CHAPTERS, FIVE DECISIONS -->
<section class="slide">
  <div class="topbar">
    <span class="eyebrow">Originality &amp; Story · Five Distinct Chapters</span>
    <span class="num">03 / 08</span>
  </div>
  <h2>Every Chapter Has Its Own Cutscene, Sound Cue &amp; Mechanic</h2>
  <p class="lead" style="margin-bottom:14px;">Procedural vector cinema frames each relay mission with distinct environments, lighting, and a gameplay decision tied to the setting.</p>
  <div class="grid5" style="flex:1;">
    <div class="card" style="padding:10px;">
      <img class="shot" src="${b64('story1.jpg')}">
      <span class="tag tag-p">01 · Floodline</span>
      <h3>Borrowed Light</h3>
      <p>Len flashes from the dark ward. Slide, jump &amp; smash glass to light all 3 ward crosses for a spare dash.</p>
    </div>
    <div class="card" style="padding:10px;">
      <img class="shot" src="${b64('story2.jpg')}">
      <span class="tag tag-r">02 · Furnace</span>
      <h3>The Night Shift</h3>
      <p>Molten steel &amp; 12.26 m/s² gravity. Ride orange steam vents over glass or swing the weight into the 0.65 kJ switch.</p>
    </div>
    <div class="card" style="padding:10px;">
      <img class="shot" src="${b64('story3.jpg')}">
      <span class="tag tag-g">03 · River</span>
      <h3>Two Live Wires</h3>
      <p>A stranded medical ferry drifts below snapped cables. Crosswind reverses between tailwind (+1.65) and headwind (-1.25 m/s²).</p>
    </div>
    <div class="card" style="padding:10px;">
      <img class="shot" src="${b64('story4.jpg')}">
      <span class="tag tag-p">04 · Transit</span>
      <h3>Last Train</h3>
      <p>Race the lit evacuation cab along the elevated rail to hit the 68 m signal and extend the track bridge.</p>
    </div>
    <div class="card" style="padding:10px;">
      <img class="shot" src="${b64('story5.jpg')}">
      <span class="tag tag-r">05 · Spire</span>
      <h3>Daybreak</h3>
      <p>Outrun the rolling blackout. Spend a spare dash with <b>G</b> to push the dark back 15 m, or save it for a final sprint.</p>
    </div>
  </div>
  <div class="footer"><span>Plus an interactive dawn epilogue reflecting your saved power and precision landings</span><span>WardWindow.cs · FoundryRiverFilm.cs · TrainMastFilm.cs · ChapterPlay.cs</span></div>
</section>

<!-- SLIDE 4: PRO PARKOUR & PROCEDURAL ANIMATION -->
<section class="slide">
  <div class="topbar">
    <span class="eyebrow">Gameplay &amp; Visuals · Realistic Tactical Parkour</span>
    <span class="num">04 / 08</span>
  </div>
  <h2>Pro Traceur Movement, Grabbing &amp; 60-FPS Procedural Rig</h2>
  <div class="grid4" style="margin-bottom:14px;">
    <div class="card" style="padding:10px;">
      <img class="shot" src="${b64('kong-vault.jpg')}">
      <h3>Kong &amp; Speed Vaults</h3>
      <p>High-speed approach or jump triggers a two-handed horizontal Kong dive-tuck with shockwave &amp; foley; moderate pace chains a one-hand Speed Vault.</p>
    </div>
    <div class="card" style="padding:10px;">
      <img class="shot" src="${b64('cat-grab.jpg')}">
      <h3>Cat-Hang &amp; Climb-Up</h3>
      <p>Corner-locked ledge grabs brace boots on the wall. <b>Space/W/D</b> climbs up conserving entry momentum, <b>A+Space</b> cat-kicks off, <b>S</b> drops.</p>
    </div>
    <div class="card" style="padding:10px;">
      <img class="shot" src="${b64('grapple-swing.jpg')}">
      <h3>E Quick-Grapple Swing</h3>
      <p>Press <b>E</b> under trusses for gauntlet-anchored IK spring swings. Pump with <b>A/D</b>, reel with <b>W/S</b>, tap <b>Space</b> to slingshot launch.</p>
    </div>
    <div class="card" style="padding:10px;">
      <img class="shot" src="${b64('ironworks-rail.jpg')}">
      <h3>Rail Kicks &amp; Wall Flow</h3>
      <p>Tap <b>Space</b> on magnetic rails to redirect tangential speed upward over glass. Chain vertical Wall-Runs, Wall-Slides, and Tic-Tac Wall-Kicks.</p>
    </div>
  </div>
  <div class="grid3">
    <div class="card"><h3>Zero Foot-Skate IK</h3><p>Analytical 2-bone leg IK locks the planted boot in surface space (verified at <b>0.00 cm drift</b> across 30 Hz and 60 Hz steps).</p></div>
    <div class="card"><h3>Tactical Ninja/Military Silhouette</h3><p>Low forward sprint drive, cloth-simulated scarf ribbon, braced landings, and Slipstream afterimage trails in black-and-violet style.</p></div>
    <div class="card"><h3>Dedicated Parkour Foley</h3><p>Distinct synthesized SFX for Cat-Grab hand slap, Kong double-palm pop, Wall-Slide scrape, Grapple zip, and surface-dependent footfalls.</p></div>
  </div>
  <div class="footer"><span>FluidKineticAnimator.cs · KineticRunner.cs · ImplantCore.cs · KineticAudio.cs</span><span>Verified visually &amp; mechanically</span></div>
</section>

<!-- SLIDE 5: MOMENTUM COUNTERS -->
<section class="slide">
  <div class="topbar">
    <span class="eyebrow">Combat Physics · Predictive Interception Window</span>
    <span class="num">05 / 08</span>
  </div>
  <h2>Momentum Counters (p = mv), Not Timing QTEs</h2>
  <div class="grid2" style="margin-top:8px;">
    <img class="shot" src="${b64('guided-counter.jpg')}" style="height:430px;">
    <div style="display:flex; flex-direction:column; gap:14px;">
      <div class="card">
        <h3>Real Collision Projection</h3>
        <p><code>ReflexWindow.cs</code> projects both Mara and the incoming threat forward in time, computes exact impact ETA and duck clearance, and smoothly ramps time to <b>0.2×</b> with a camera close-up.</p>
      </div>
      <div class="card">
        <h3>Three Physically Grounded Choices</h3>
        <ul>
          <li><b>Counter (F):</b> Deflects or breaks through <i>only</i> if Mara’s forward momentum exceeds the threat’s momentum (<code>p_mara &gt; p_threat</code>). A slower frontal counter recoils her backward.</li>
          <li><b>Evade (S / Space):</b> Duck under high bolts or leap melee lunges — hitboxes still physically resolve clearance.</li>
          <li><b>Absorb (G):</b> Capture an incoming bolt’s impulse to bank one spare dash when your reserve is empty.</li>
        </ul>
      </div>
      <div class="card">
        <h3>Dedicated Reflex Training Drill</h3>
        <p>Three-step interactive rehearsal (dodge → redirect → store dash) lets any player or judge master the close-up without penalty.</p>
      </div>
    </div>
  </div>
  <div class="footer"><span>ReflexWindow.cs · ReflexTraining.cs · EncounterLesson.cs</span><span>Physical outcomes over button-mashing</span></div>
</section>

<!-- SLIDE 6: TECHNICAL IMPLEMENTATION -->
<section class="slide">
  <div class="topbar">
    <span class="eyebrow">Technical Implementation (15 pts) · Engineering &amp; QA</span>
    <span class="num">06 / 08</span>
  </div>
  <h2>Built for Reliability: 672 Automated Checks &amp; 108 MB Build</h2>
  <div class="grid2" style="margin-top:8px;">
    <div style="display:flex; flex-direction:column; gap:14px;">
      <div class="card">
        <h3>Architecture Highlights</h3>
        <ul>
          <li><b>Engine:</b> Unity 6000.7.0f1 (URP 2D, Input System, TextMesh Pro).</li>
          <li><b>Zero-Dependency Procedural Audio:</b> Original 32-bar soundtrack (<code>NightCircuit</code> via <code>Tools/score.mjs</code>) + runtime SFX synthesizer — 100% copyright-free.</li>
          <li><b>Accessibility &amp; Comfort:</b> Persistent Relaxed / Classic pace toggle, Low FX 30/60 FPS mode, live FPS counter (<b>P</b>), skippable/pausable chapter films, checkpoint retries.</li>
          <li><b>Clean Repo &amp; Compliance:</b> Template clutter removed, zero third-party IP names, transparent AI &amp; asset provenance in <code>CREDITS.md</code>.</li>
        </ul>
      </div>
      <div class="card">
        <h3>Build Optimization</h3>
        <p>Stripped unused engine modules and optimized assets to bring the extracted standalone Windows package down from 132.5 MB to <b>108.2 MB</b> (~42 MiB ZIP), verified offline from a fresh extraction.</p>
      </div>
    </div>
    <div class="card">
      <h3>Automated Verification Matrix</h3>
      <table>
        <tr><th>Verification Suite</th><th>Result</th></tr>
        <tr><td>Full native Unity Play Mode checks</td><td class="ok">672 / 672 PASS</td></tr>
        <tr><td>5 Story chapters × 3 district sectors</td><td class="ok">15 / 15 PASS</td></tr>
        <tr><td>Full 640 m course &amp; launch accuracy</td><td class="ok">3 / 3 PASS</td></tr>
        <tr><td>Kong Vault, Cat-Grab → Climb-Up, Grapple release</td><td class="ok">3 / 3 PASS</td></tr>
        <tr><td>Foot-skate drift (30 Hz &amp; 60 Hz)</td><td class="ok">0.00 cm</td></tr>
        <tr><td>Fresh-extraction Windows standalone tour</td><td class="ok">TOUR COMPLETE (0 errors)</td></tr>
      </table>
      <div class="formula" style="margin-top:12px;">Test-Extraction.ps1 -Native → Build-Windows.ps1 → Verify-Windows.ps1</div>
    </div>
  </div>
  <div class="footer"><span>Automated verification guarantees zero crashes or broken references on stage</span><span>EscapeChecks.cs · GameplayChecks.cs · WindowsTour.cs</span></div>
</section>

<!-- SLIDE 7: 5-MINUTE LIVE DEMO PLAN -->
<section class="slide">
  <div class="topbar">
    <span class="eyebrow">Defense Plan (Section 7) · 5-Minute Demo + 3-Minute Q&amp;A</span>
    <span class="num">07 / 08</span>
  </div>
  <h2>Live Stage Demonstration Roadmap</h2>
  <div class="card" style="margin-top:4px; margin-bottom:16px;">
    <table>
      <tr><th style="width:130px;">Window</th><th style="width:360px;">Live Action in KineticShadow.exe</th><th>What the Jury Sees</th></tr>
      <tr><td><b>0:00 – 0:50</b></td><td>Practice (Furnace District): run-up, slide, Kong Vault, E-Grapple, then launch at <b>22°</b> (misses) vs <b>38°</b> (clears).</td><td>Proves gravity shift (<code>12.26 m/s²</code>), energy budget, and parkour feel immediately.</td></tr>
      <tr><td><b>0:50 – 1:35</b></td><td>Reflex Training: Step 1 duck (<b>S</b>), Step 2 momentum counter (<b>F</b>), Step 3 bolt capture (<b>G</b>).</td><td>Proves <code>p = mv</code> threshold physics and clean readability in slow motion.</td></tr>
      <tr><td><b>1:35 – 2:55</b></td><td>Story Chapters 1–2 preview (Ward cutscene, Cat-Grab/rail kick, Foundry cutscene &amp; steam vent).</td><td>Showcases unique per-chapter art, story stakes, and distinct level mechanics.</td></tr>
      <tr><td><b>2:55 – 4:40</b></td><td>Full Run (640 m): Floodline 22° launch → Furnace gravity shift → hidden trajectory prediction → landing report.</td><td>Demonstrates mastery without color-slider crutches and predicted vs. actual range.</td></tr>
      <tr><td><b>4:40 – 5:00</b></td><td>Result summary &amp; closing takeaway.</td><td>“Speed sets the budget. Angle spends it. Gravity sets the landing. Momentum decides the counter.”</td></tr>
    </table>
  </div>
  <div class="grid3">
    <div class="card"><h3>Q&amp;A #1 — Energy</h3><p>Open <code>RunCourse.cs</code> (<code>LaunchSpeed</code>) &amp; <code>KineticRunner.cs</code> (<code>RollSpeed</code>): exact <code>√(2E/m)</code> and 85% roll conversion.</p></div>
    <div class="card"><h3>Q&amp;A #2 — Gravity</h3><p>Open <code>KineticCurvePlatform.cs</code>: discrete 0.02 s ballistic integration vs. suit parkour downforce.</p></div>
    <div class="card"><h3>Q&amp;A #3 — Counters</h3><p>Open <code>ReflexWindow.cs</code> (<code>CanCounter</code>): strict directional momentum comparison, zero hidden QTE override.</p></div>
  </div>
  <div class="footer"><span>See KineticShadow/DEMO.md for exact presenter cues and fallback hotkeys</span><span>Offline verified build</span></div>
</section>

<!-- SLIDE 8: CONTROLS & CLOSING -->
<section class="slide">
  <div class="topbar">
    <span class="eyebrow">Ready to Play · Hands-On Jury Guide</span>
    <span class="num">08 / 08</span>
  </div>
  <div class="cover-hero" style="grid-template-columns: 1.05fr 1fr;">
    <div style="display:flex; flex-direction:column; gap:14px;">
      <h2>Try Kinetic Shadow Offline</h2>
      <div class="card">
        <h3>Core Controls</h3>
        <table>
          <tr><td><b>A / D</b></td><td>Run, brake, pump grapple swing</td></tr>
          <tr><td><b>Space / W</b></td><td>Jump, Kong Vault, Climb-Up, Rail Kick, Rebound, Grapple Launch</td></tr>
          <tr><td><b>S</b></td><td>Power Slide, Break-Fall Roll (85% energy), Ledge Drop</td></tr>
          <tr><td><b>C</b></td><td>Kinetic Dash (breaks reinforced glass)</td></tr>
          <tr><td><b>E</b></td><td>Quick-Grapple on overhead trusses (or Slot 2 implant)</td></tr>
          <tr><td><b>F / G</b></td><td>Momentum Counter (F) · Store Bolt / Blackout Pulse (G)</td></tr>
          <tr><td><b>Left / Right · Space</b></td><td>Aim launch angle at fields · Commit trajectory</td></tr>
          <tr><td><b>T · P · R · Esc</b></td><td>Telemetry · Pause Film / FPS · Retry · Menu</td></tr>
        </table>
      </div>
    </div>
    <div style="display:flex; flex-direction:column; gap:14px;">
      <img class="shot" src="${b64('epilogue.jpg')}" style="height:290px;">
      <div class="card">
        <h3>Launch Instructions</h3>
        <p>Extract the Windows release ZIP and run <b>KineticShadow.exe</b> offline — no internet, server, or extra runtime required. Source opens directly in Unity <code>6000.7.0f1</code> (<code>Assets/_Project/Extraction.unity</code>).</p>
      </div>
      <div style="display:flex; gap:10px; flex-wrap:wrap;">
        <span class="tag tag-g">Zero Runtime Errors</span>
        <span class="tag tag-p">100% Original Audio</span>
        <span class="tag tag-g">NIS GameJam Compliant</span>
      </div>
    </div>
  </div>
  <div class="footer"><span>Kinetic Shadow · Thank you to the NIS GameJam Jury</span><span>github.com/arna0/gamedev</span></div>
</section>

</body>
</html>`;

const juryHtml = `<!doctype html>
<html>
<head>
<meta charset="utf-8">
<title>Kinetic Shadow — Jury Handout</title>
<style>
  @page { size: A4 portrait; margin: 0; }
  * { box-sizing: border-box; margin: 0; padding: 0; }
  body { width: 210mm; height: 297mm; font-family: 'Segoe UI', system-ui, sans-serif; background: #FAF9FD; color: #12101B; -webkit-print-color-adjust: exact; print-color-adjust: exact; display: flex; flex-direction: column; }
  .hdr { background: #110D1C; color: #F9F7FF; padding: 18px 26px 16px; }
  .hdr .ey { font-size: 10px; letter-spacing: 0.14em; text-transform: uppercase; color: #D5B4FF; font-weight: 700; }
  .hdr h1 { font-size: 32px; font-weight: 800; margin: 2px 0 4px; }
  .hdr p { font-size: 12px; color: #D7D0E6; }
  .banner { display: grid; grid-template-columns: repeat(3, 1fr); gap: 0; border-bottom: 3px solid #9333EA; background: #0B0814; }
  .banner img { width: 100%; height: 112px; object-fit: cover; object-position: center 44%; display: block; }
  .body { padding: 16px 26px 12px; flex: 1; display: flex; flex-direction: column; gap: 11px; }
  h2 { font-size: 16px; font-weight: 800; color: #12101B; margin-bottom: 3px; }
  p { font-size: 11px; line-height: 1.42; color: #443D52; }
  table { width: 100%; border-collapse: collapse; font-size: 11px; margin-top: 4px; }
  th { text-align: left; color: #621BA0; font-size: 10px; text-transform: uppercase; letter-spacing: 0.05em; padding: 4px 6px; border-bottom: 1.5px solid #D5CFDF; }
  td { padding: 4.5px 6px; border-bottom: 1px solid #E6E1EF; }
  .ok { color: #156345; font-weight: 700; }
  .bad { color: #A92047; font-weight: 700; }
  .cols { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; }
  .box { background: #F1EEF8; border-left: 3px solid #7E22CE; padding: 9px 11px; border-radius: 4px; }
  .box h3 { font-size: 12px; font-weight: 800; color: #1A1429; margin-bottom: 3px; }
  .ftr { background: #110D1C; color: #D5B4FF; padding: 11px 26px; font-size: 10px; font-weight: 700; display: flex; justify-content: space-between; margin-top: auto; }
</style>
</head>
<body>
  <div class="hdr">
    <div class="ey">NIS GameJam · Physics — The Basis of the Game</div>
    <h1>Kinetic Shadow</h1>
    <p>Mara has 640 metres and five chapters to bring five relays back online before her brother Len’s hospital loses its last battery.</p>
  </div>
  <div class="banner">
    <img src="${b64('story1.jpg')}">
    <img src="${b64('story2.jpg')}">
    <img src="${b64('grapple-swing.jpg')}">
  </div>
  <div class="body">
    <div>
      <h2>Can the same jump clear both roofs?</h2>
      <p>At 16.5 m/s, a 22° launch clears the Floodline gap. In the Furnace District, field gravity rises to 12.26 m/s² and pulls the exact same trajectory down early. Aiming redirects conserved kinetic + recovered drop energy (½mv² + mgh) without adding free speed.</p>
      <table>
        <tr><th>Crossing</th><th>Field g</th><th>Angle</th><th>Predicted Range</th><th>Result</th></tr>
        <tr><td><b>Floodline</b></td><td>9.81 m/s²</td><td>22°</td><td>18.98 m</td><td class="ok">Clears 16 m</td></tr>
        <tr><td><b>Furnace</b></td><td>12.26 m/s²</td><td>22°</td><td>15.13 m</td><td class="bad">Misses 18 m</td></tr>
        <tr><td><b>Furnace</b></td><td>12.26 m/s²</td><td>38°</td><td>21.29 m</td><td class="ok">Clears 18 m</td></tr>
      </table>
    </div>
    <div>
      <h2>Five unique chapters, five physics decisions</h2>
      <table>
        <tr><th>Chapter</th><th>Opening Scene</th><th>Signature Gameplay Mechanic</th></tr>
        <tr><td><b>01 Borrowed light</b></td><td>Len’s ward window</td><td>Slide, jump &amp; smash glass to light all 3 ward crosses for a spare dash.</td></tr>
        <tr><td><b>02 The night shift</b></td><td>Foundry crucible</td><td>Ride orange steam grilles over glass or swing the weight into the 0.65 kJ switch.</td></tr>
        <tr><td><b>03 Two live wires</b></td><td>Stranded medical ferry</td><td>Adapt launch angle as crosswind flips between tailwind (+1.65) and headwind (-1.25 m/s²).</td></tr>
        <tr><td><b>04 Last train</b></td><td>Evacuation subway</td><td>Race the lit express cab to the 68 m signal on the rail to extend the track bridge.</td></tr>
        <tr><td><b>05 Daybreak</b></td><td>Hospital storm mast</td><td>Outrun the blackout; spend a spare dash (<b>G</b>) for a 15 m pulse or save it to sprint.</td></tr>
      </table>
    </div>
    <div class="cols">
      <div class="box">
        <h3>Momentum Counters (Close-Up)</h3>
        <p>The interception window projects trajectories forward and slows time to 0.2×. Press <b>F</b> only when Mara’s forward momentum exceeds the incoming threat (p = mv); a weaker counter knocks her back. Duck (<b>S</b>), jump (<b>Space</b>), or capture a bolt (<b>G</b>) to store a dash.</p>
      </div>
      <div class="box">
        <h3>Pro Parkour &amp; Grabbing</h3>
        <p>Catch ledges into a <b>Cat-Hang</b> (<b>Space/W/D</b> climb-up conserving approach speed, <b>A+Space</b> cat-kick, <b>S</b> drop). Sprint into low obstacles for a two-handed <b>Kong Vault</b>, press <b>E</b> under overhead trusses to <b>Grapple Swing</b> (<b>Space</b> slingshots), or hold <b>S</b> on drops to recover 85% fall energy.</p>
      </div>
    </div>
    <div>
      <h2>Quick jury test path (offline Windows build)</h2>
      <p>Run <b>KineticShadow.exe</b> offline. Try <b>Practice → Furnace District</b> (22° vs 38° + <b>E</b> grapple on trusses), <b>Reflex Training</b> (3-step momentum drill), and <b>Story</b> (Chapter 1 &amp; 2 cutscenes and relay rooms). Press <b>T</b> for telemetry, <b>R</b> to retry, <b>P</b> to pause films/toggle FPS. Verified by <b>672 automated Unity checks</b> and a zero-error standalone tour.</p>
    </div>
  </div>
  <div class="ftr">
    <span>Unity 6 URP 2D · Keyboard &amp; Mouse · 108 MB Offline Build</span>
    <span>KineticShadow.exe · Presentation.pdf · github.com/arna0/gamedev</span>
  </div>
</body>
</html>`;

const deckHtmlPath = path.join(tmpDir, 'presentation.html');
const juryHtmlPath = path.join(tmpDir, 'jury.html');
fs.writeFileSync(deckHtmlPath, deckHtml, 'utf8');
fs.writeFileSync(juryHtmlPath, juryHtml, 'utf8');

const renderPdf = (htmlPath, outPdf) => {
  execFileSync(edge, [
    '--headless=new',
    '--disable-gpu',
    '--no-pdf-header-footer',
    `--print-to-pdf=${outPdf}`,
    'file:///' + htmlPath.replace(/\\/g, '/')
  ], { stdio: 'inherit' });
};

renderPdf(deckHtmlPath, path.join(ks, 'Presentation.pdf'));
renderPdf(juryHtmlPath, path.join(ks, 'Jury.pdf'));
console.log('Generated Presentation.pdf and Jury.pdf cleanly.');
