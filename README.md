# Kinetic Shadow

A courier steals a cybernetic spine and has 640 metres of rooftops to escape. Shape a displacement curve to cross a gap, recover energy from a fall, and read a split-second warning to dodge or redirect an incoming attack.

**[Launch and controls](KineticShadow/README.md)** · [Five-minute live demonstration](KineticShadow/DEMO.md) · [Night Circuit score](KineticShadow/Tools/score.mjs)

The Unity entry is in **KineticShadow**. Open `Assets/_Project/Extraction.unity` in Unity 6000.7.0f1 and press Play. Other top-level prototypes are outside the submission. A packaged player includes a Windows launcher and a local Node server.

## First run

- Choose **Practice** for an empty course or **Start Run** for pursuit. Hold **D**, slide with **S**, then hold **Space** at the edge. **C** dashes.
- At a launch field, drag Rise left or hold the left arrow. A red arc falls short. Violet clears the gap. Green targets the precision strip. Press **Space** to apply. **H** offers an assisted setting.
- When the view closes in, read the time and required vertical clearance. Duck or jump to dodge. Press **F** when the marker reaches green to return a bolt or counter a strike.
- Press **R** to retry from a checkpoint. **Esc** pauses and **T** switches on physics readings.

## Physics is the basis of the game

A shorter rise produces a faster launch along the same track. Moving the curve changes the landing point. In the Furnace District, gravity is stronger, so the same settings may fall short. The HUD compares predicted and measured travel on landing. Unassisted precision landings give an extra 6 m/s impulse.

The interception window also uses physics. The game projects the runner and the incoming threat forward, checks for a collision and estimates how far the runner must move. Dodges still have to clear the path.
