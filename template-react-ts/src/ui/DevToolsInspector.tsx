import { evaluateCurve } from '../core/animationCurve'
import type { CurvePlatformState, GameWorldState } from '../core/physicsSim'

interface DevToolsInspectorProps {
  snapshot: GameWorldState
  onTogglePauseButton: () => void
  onJumpButton: () => void
  onRespawnButton: () => void
  onSelectPlatformFromHierarchy: (id: string | null) => void
}

export function DevToolsInspector({
  snapshot,
  onTogglePauseButton,
  onJumpButton,
  onRespawnButton,
  onSelectPlatformFromHierarchy,
}: DevToolsInspectorProps) {
  const selectedPlatform: CurvePlatformState | undefined = snapshot.platforms.find(
    (p) => p.id === snapshot.selectedPlatformId,
  )

  const playerSpeed = Math.hypot(snapshot.player.velocity.x, snapshot.player.velocity.y)
  const kineticEnergy = 0.5 * playerSpeed * playerSpeed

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
        </div>
      </section>

      {/* Selected CurvePlatform Telemetry */}
      <section className="inspector-section">
        <h3>CurvePlatform.cs (Phase 1)</h3>
        {selectedPlatform ? (
          <>
            <div className="kv-grid">
              <span>Name</span>
              <strong className="neon-green">{selectedPlatform.name}</strong>
              <span>Curve Preset</span>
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
            <CurvePreviewSvg platform={selectedPlatform} />
          </>
        ) : (
          <p className="hint-text">
            Hold <code>SPACE</code> (or click <strong>Tactical Pause</strong>) and click a moving
            platform on the canvas to pick it via <code>Physics2D.GetRayIntersection</code>.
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

function CurvePreviewSvg({ platform }: { platform: CurvePlatformState }) {
  const w = 260
  const h = 84
  const pad = 8
  const points: string[] = []
  const samples = 40

  for (let i = 0; i <= samples; i++) {
    const t = i / samples
    const val = evaluateCurve(platform.movementCurve, t)
    const x = pad + t * (w - pad * 2)
    const y = h - pad - Math.max(0, Math.min(1, val)) * (h - pad * 2)
    points.push(`${x.toFixed(1)},${y.toFixed(1)}`)
  }

  const playX = pad + platform.normalizedTime * (w - pad * 2)
  const playY = h - pad - Math.max(0, Math.min(1, platform.evaluatedValue)) * (h - pad * 2)

  return (
    <svg className="curve-svg" viewBox={`0 0 ${w} ${h}`}>
      <rect x="0" y="0" width={w} height={h} fill="#05080D" stroke="#1E293B" />
      <line x1={pad} y1={h - pad} x2={w - pad} y2={h - pad} stroke="#1E293B" />
      <line x1={pad} y1={pad} x2={pad} y2={h - pad} stroke="#1E293B" />
      <polyline fill="none" stroke="#39FF14" strokeWidth="2" points={points.join(' ')} />
      <line x1={playX} y1={pad} x2={playX} y2={h - pad} stroke="rgba(57,255,20,0.4)" />
      <circle cx={playX} cy={playY} r="4" fill="#39FF14" />
    </svg>
  )
}
