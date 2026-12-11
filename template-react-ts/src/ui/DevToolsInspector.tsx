import type { CurvePlatformState, GameWorldState } from '../core/physicsSim'
import { computeTrailColor } from '../visuals/CyberCanvas'
import { CurveEditorPanel } from './CurveEditorPanel'

interface DevToolsInspectorProps {
  snapshot: GameWorldState
  onTogglePauseButton: () => void
  onJumpButton: () => void
  onRespawnButton: () => void
  onTestImpactButton: () => void
  onSelectPlatformFromHierarchy: (id: string | null) => void
  onMiddleKeyframeChange: (time: number, value: number) => void
}

export function DevToolsInspector({
  snapshot,
  onTogglePauseButton,
  onJumpButton,
  onRespawnButton,
  onTestImpactButton,
  onSelectPlatformFromHierarchy,
  onMiddleKeyframeChange,
}: DevToolsInspectorProps) {
  const selectedPlatform: CurvePlatformState | undefined = snapshot.platforms.find(
    (p) => p.id === snapshot.selectedPlatformId,
  )

  const playerSpeed = Math.hypot(snapshot.player.velocity.x, snapshot.player.velocity.y)
  const kineticEnergy = 0.5 * playerSpeed * playerSpeed
  const trailInfo = computeTrailColor(playerSpeed)

  return (
    <aside className="inspector-panel">
      <div className="panel-header">
        <span className="dot" />
        <span>UNITY DEVTOOLS // INSPECTOR</span>
      </div>

      {/* Phase 2: GameManager Time Control */}
      <section className="inspector-section">
        <h3>GameManager.cs (Phase 2)</h3>
        <div className="kv-grid">
          <span>isTacticalPause</span>
          <strong className={snapshot.isTacticalPause ? 'neon-green' : 'muted'}>
            {String(snapshot.isTacticalPause)}
          </strong>
          <span>Time.timeScale</span>
          <strong data-testid="time-scale">{snapshot.timeScale.toFixed(2)}f</strong>
          <span>Time.fixedDeltaTime</span>
          <strong data-testid="fixed-dt">{snapshot.fixedDeltaTime.toFixed(4)}s</strong>
          <span>selectedPlatform</span>
          <strong
            data-testid="selected-platform"
            className={selectedPlatform ? 'neon-green' : 'muted'}
          >
            {selectedPlatform ? selectedPlatform.name : 'null'}
          </strong>
          <span>Last Raycast2D</span>
          <strong>{snapshot.lastRaycastHit}</strong>
        </div>

        <div className="btn-row">
          <button type="button" onClick={onTogglePauseButton} data-testid="toggle-pause-btn">
            {snapshot.isTacticalPause ? 'Release Pause (1.0x)' : 'Tactical Pause (0.05x)'}
          </button>
          <button type="button" onClick={onJumpButton} data-testid="jump-btn">
            Jump (W/↑)
          </button>
          <button type="button" onClick={onRespawnButton} data-testid="respawn-btn">
            Respawn
          </button>
          <button
            type="button"
            className="btn-hot"
            onClick={onTestImpactButton}
            data-testid="test-impact-btn"
          >
            Test Launch Impact
          </button>
        </div>
      </section>

      {/* Phase 3: Runtime AnimationCurve UI Editor (Visible ONLY when selectedPlatform != null) */}
      <CurveEditorPanel
        selectedPlatform={selectedPlatform}
        onMiddleKeyframeChange={onMiddleKeyframeChange}
      />

      {/* Selected CurvePlatform Telemetry */}
      <section className="inspector-section">
        <h3>CurvePlatform.cs (Phase 1)</h3>
        {selectedPlatform ? (
          <div className="kv-grid">
            <span>Name</span>
            <strong className="neon-green">{selectedPlatform.name}</strong>
            <span>Curve State</span>
            <strong>{selectedPlatform.movementCurve.name}</strong>
            <span>currentTime / duration</span>
            <strong>
              {selectedPlatform.currentTime.toFixed(2)}s / {selectedPlatform.duration.toFixed(2)}s
            </strong>
            <span>Evaluated Value</span>
            <strong>{selectedPlatform.evaluatedValue.toFixed(3)}</strong>
            <span>Velocity (MovePos)</span>
            <strong>
              ({selectedPlatform.velocity.x.toFixed(2)}, {selectedPlatform.velocity.y.toFixed(2)})
            </strong>
            <span>Acceleration</span>
            <strong>
              ({selectedPlatform.acceleration.x.toFixed(1)},{' '}
              {selectedPlatform.acceleration.y.toFixed(1)})
            </strong>
          </div>
        ) : (
          <p className="hint-text">
            Hold <code>SPACE</code> (or click <strong>Tactical Pause</strong>) and click a moving
            platform on the canvas to open <code>CurveEditorUI.cs</code>.
          </p>
        )}

        <div className="hierarchy-list">
          <div className="sub-label">Hierarchy (Click in Pause):</div>
          {snapshot.platforms.map((p) => (
            <button
              key={p.id}
              type="button"
              className={`hierarchy-item ${snapshot.selectedPlatformId === p.id ? 'active' : ''}`}
              onClick={() => onSelectPlatformFromHierarchy(p.id)}
            >
              <span>{p.name}</span>
              <span className="tag">{p.movementCurve.name}</span>
            </button>
          ))}
        </div>
      </section>

      {/* Phase 4: Visual Polish & Kinetic Feedback */}
      <section className="inspector-section" data-testid="visual-feedback-panel">
        <h3>Visuals &amp; Kinetic Feedback (Phase 4)</h3>
        <div className="kv-grid">
          <span>TrailController Speed</span>
          <strong data-testid="trail-speed">{playerSpeed.toFixed(2)} u/s</strong>
          <span>Trail Heat / Width</span>
          <strong className="swatch-row">
            <span
              className="color-swatch"
              data-testid="trail-color-swatch"
              style={{ background: trailInfo.color, boxShadow: `0 0 8px ${trailInfo.color}` }}
            />
            <span data-testid="trail-heat">{(trailInfo.normalized * 100).toFixed(0)}%</span> /{' '}
            {trailInfo.width.toFixed(1)}px
          </strong>
          <span>Impact Shakes Fired</span>
          <strong
            data-testid="impact-count"
            className={snapshot.cameraShake.impactCount > 0 ? 'neon-hot' : 'muted'}
          >
            {snapshot.cameraShake.impactCount}
          </strong>
          <span>Last Impact Platform</span>
          <strong data-testid="last-impact-platform">
            {snapshot.cameraShake.lastImpactPlatform}
          </strong>
          <span>Last Force / Amp / Dur</span>
          <strong data-testid="last-impact-metrics">
            {snapshot.cameraShake.lastImpactForce.toFixed(1)} u/s ·{' '}
            {snapshot.cameraShake.lastAmplitude.toFixed(1)}px ·{' '}
            {snapshot.cameraShake.lastDuration.toFixed(2)}s
          </strong>
        </div>
      </section>

      {/* Phase 1: PlayerController Telemetry */}
      <section className="inspector-section">
        <h3>PlayerController.cs (Phase 1)</h3>
        <div className="kv-grid">
          <span>Position</span>
          <strong>
            ({snapshot.player.position.x.toFixed(2)}, {snapshot.player.position.y.toFixed(2)})
          </strong>
          <span>Velocity</span>
          <strong>
            ({snapshot.player.velocity.x.toFixed(2)}, {snapshot.player.velocity.y.toFixed(2)})
          </strong>
          <span>Kinetic Energy (½v²)</span>
          <strong className="cyan">{kineticEnergy.toFixed(2)} J</strong>
          <span>IsGrounded</span>
          <strong>{String(snapshot.player.isGrounded)}</strong>
        </div>
      </section>
    </aside>
  )
}
