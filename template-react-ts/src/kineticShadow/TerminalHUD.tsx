import { getEquippedWeapon, type KineticShadowWorld } from './physics'

interface TerminalHUDProps {
  snapshot: KineticShadowWorld
  onEquipWeapon: (index: number) => void
  onReload: () => void
  onRecoilJumpTest: () => void
  onGravBlackHoleTest: () => void
  onJump: () => void
  onDash: () => void
  onRespawn: () => void
}

export function TerminalHUD({
  snapshot,
  onEquipWeapon,
  onReload,
  onRecoilJumpTest,
  onGravBlackHoleTest,
  onJump,
  onDash,
  onRespawn,
}: TerminalHUDProps) {
  const { player, dash, weapons } = snapshot
  const equipped = getEquippedWeapon(snapshot)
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

      {/* Phase 2: Modular WeaponController + IWeapon */}
      <section className="ks-block">
        <h3>WeaponController.cs [IWeapon]</h3>
        <div className="ks-btn-grid">
          <button
            type="button"
            className={weapons.equippedIndex === 0 ? 'ks-btn-red active' : ''}
            onClick={() => onEquipWeapon(0)}
            data-testid="ks-equip-handcannon"
          >
            [1] Handcannon
          </button>
          <button
            type="button"
            className={weapons.equippedIndex === 1 ? 'ks-btn-cyan active' : ''}
            onClick={() => onEquipWeapon(1)}
            data-testid="ks-equip-gravrifle"
          >
            [2] Grav-Rifle
          </button>
        </div>

        <div className="ks-kv">
          <span>Equipped IWeapon</span>
          <strong
            data-testid="ks-weapon-name"
            className={equipped.kind === 'handcannon' ? 'ks-red' : 'ks-cyan'}
          >
            {equipped.name}
          </strong>
          <span>Ammo / Status</span>
          <strong data-testid="ks-weapon-ammo">
            {equipped.isReloading ? 'RELOADING...' : `${equipped.ammo} / ${equipped.maxAmmo}`}
          </strong>
          <span>Recoil Launches</span>
          <strong data-testid="ks-recoil-launches" className="ks-red">
            {weapons.recoilLaunches}
          </strong>
          <span>Knockback Hits</span>
          <strong data-testid="ks-knockback-hits">{weapons.knockbackHits}</strong>
          <span>SpringJoint2D Tethers</span>
          <strong
            data-testid="ks-active-joints"
            className={weapons.activeSpringJoints > 0 ? 'ks-cyan' : ''}
          >
            {weapons.activeSpringJoints} active ({weapons.singularitiesCreated} total)
          </strong>
        </div>

        <div className="ks-btn-grid">
          <button
            type="button"
            className="ks-btn-red"
            onClick={onRecoilJumpTest}
            data-testid="ks-recoil-jump-btn"
          >
            Recoil Rocket-Jump
          </button>
          <button
            type="button"
            className="ks-btn-cyan"
            onClick={onGravBlackHoleTest}
            data-testid="ks-grav-vortex-btn"
          >
            Fire Grav-Vortex
          </button>
          <button type="button" onClick={onReload} data-testid="ks-reload-btn">
            Reload (R)
          </button>
          <button type="button" onClick={onRespawn} data-testid="ks-respawn-btn">
            Reset Arena
          </button>
        </div>
      </section>

      {/* Phase 1: Traversal Physics */}
      <section className="ks-block">
        <h3>PlayerController + Dash (Phase 1)</h3>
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
          <span>Velocity (Dynamic)</span>
          <strong data-testid="ks-velocity">
            ({player.vx.toFixed(1)}, {player.vy.toFixed(1)}) · {speed.toFixed(1)} u/s
          </strong>
          <span>Friction / Drag</span>
          <strong data-testid="ks-friction">
            {player.materialFriction.toFixed(2)} / {player.linearDrag.toFixed(2)}
          </strong>
          <span>Dash Charge</span>
          <strong data-testid="ks-dash-charge">{cooldownPct}%</strong>
        </div>
        <div className="ks-btn-grid">
          <button type="button" onClick={onJump} data-testid="ks-jump-btn">
            Jump (W/Space)
          </button>
          <button type="button" className="ks-btn-cyan" onClick={onDash} data-testid="ks-dash-btn">
            Dash (Shift)
          </button>
        </div>
      </section>

      <section className="ks-block">
        <h3>Physics Event Log</h3>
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
