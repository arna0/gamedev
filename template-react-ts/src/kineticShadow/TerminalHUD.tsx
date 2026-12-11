import type { KineticShadowWorld } from './physics'

interface TerminalHUDProps {
  snapshot: KineticShadowWorld
  onJump: () => void
  onDash: () => void
  onWallSlideTest: () => void
  onBlastTest: () => void
  onRespawn: () => void
}

export function TerminalHUD({
  snapshot,
  onJump,
  onDash,
  onWallSlideTest,
  onBlastTest,
  onRespawn,
}: TerminalHUDProps) {
  const { player, dash } = snapshot
  const speed = Math.hypot(player.vx, player.vy)
  const cooldownPct =
    dash.cooldownDuration > 0
      ? Math.round((1 - dash.cooldownTimer / dash.cooldownDuration) * 100)
      : 100

  return (
    <aside className="ks-terminal">
      <div className="ks-term-header">
        <span className="ks-led" />
        <span>TERMINAL // KINETIC_SHADOW</span>
      </div>

      <section className="ks-block">
        <h3>PlayerController.cs [STATE MACHINE]</h3>
        <div className="ks-kv">
          <span>CurrentState</span>
          <strong
            data-testid="ks-state"
            className={
              player.state === 'DASHING'
                ? 'ks-cyan'
                : player.state === 'WALLSLIDING'
                  ? 'ks-red'
                  : 'ks-bright'
            }
          >
            {player.state}
          </strong>
          <span>IsGrounded (BoxCast)</span>
          <strong data-testid="ks-grounded">{String(player.isGrounded)}</strong>
          <span>WallNormalX (Raycast)</span>
          <strong data-testid="ks-wall-normal">{player.wallNormalX}</strong>
          <span>PhysicsMat Friction</span>
          <strong data-testid="ks-friction">{player.materialFriction.toFixed(2)}</strong>
          <span>Linear Drag</span>
          <strong data-testid="ks-drag">{player.linearDrag.toFixed(2)}</strong>
          <span>Velocity (Dynamic)</span>
          <strong data-testid="ks-velocity">
            ({player.vx.toFixed(2)}, {player.vy.toFixed(2)}) · {speed.toFixed(1)} u/s
          </strong>
        </div>
      </section>

      <section className="ks-block">
        <h3>DashAbility.cs [IMPULSE + HOOK]</h3>
        <div className="ks-kv">
          <span>IsDashing</span>
          <strong data-testid="ks-dashing" className={dash.isDashing ? 'ks-cyan' : ''}>
            {String(dash.isDashing)}
          </strong>
          <span>OnDash Events Fired</span>
          <strong data-testid="ks-dash-count" className="ks-cyan">
            {dash.onDashCount}
          </strong>
          <span>Cooldown Charge</span>
          <strong data-testid="ks-dash-charge">{cooldownPct}%</strong>
        </div>
        <div className="ks-bar">
          <div className="ks-bar-fill" style={{ width: `${cooldownPct}%` }} />
        </div>
      </section>

      <section className="ks-block">
        <h3>Live Traversal Test Triggers</h3>
        <div className="ks-btn-grid">
          <button type="button" onClick={onJump} data-testid="ks-jump-btn">
            Jump / Wall-Jump
          </button>
          <button type="button" className="ks-btn-cyan" onClick={onDash} data-testid="ks-dash-btn">
            Dash (Shift)
          </button>
          <button type="button" onClick={onWallSlideTest} data-testid="ks-wallslide-btn">
            Test Wall-Slide
          </button>
          <button type="button" className="ks-btn-red" onClick={onBlastTest} data-testid="ks-blast-btn">
            Blast Pushback
          </button>
          <button type="button" onClick={onRespawn} data-testid="ks-respawn-btn">
            Respawn
          </button>
        </div>
      </section>

      <section className="ks-block">
        <h3>Event Log</h3>
        <div className="ks-log" data-testid="ks-event-log">
          {snapshot.eventLog.map((entry, idx) => (
            <div key={idx} className="ks-log-line">
              {entry}
            </div>
          ))}
        </div>
      </section>
    </aside>
  )
}
