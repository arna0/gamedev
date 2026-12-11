import { getEquippedWeapon, type KineticShadowWorld } from './physics'

interface TerminalHUDProps {
  snapshot: KineticShadowWorld
  onEquipWeapon: (index: number) => void
  onReload: () => void
  onRecoilJumpTest: () => void
  onGravBlackHoleTest: () => void
  onAnchorSlamTest: () => void
  onChargeCapacitorTest: () => void
  onToggleFrictionless: () => void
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
  onAnchorSlamTest,
  onChargeCapacitorTest,
  onToggleFrictionless,
  onJump,
  onDash,
  onRespawn,
}: TerminalHUDProps) {
  const { player, weapons, cyberware } = snapshot
  const equipped = getEquippedWeapon(snapshot)
  const capPct = Math.round((cyberware.capacitorStored / cyberware.capacitorMax) * 100)

  return (
    <aside className="ks-terminal">
      <div className="ks-term-header">
        <span className="ks-led" />
        <span>TERMINAL // KINETIC_SHADOW</span>
      </div>

      {/* Phase 3: ImplantManager + 3 Cyberware Implants */}
      <section className="ks-block">
        <h3>ImplantManager.cs [CYBERWARE]</h3>
        <div className="ks-kv">
          <span>Mass / GravityScale</span>
          <strong
            data-testid="ks-mass-grav"
            className={cyberware.isAnchored ? 'ks-amber' : 'ks-bright'}
          >
            {player.mass.toFixed(1)}kg / {player.gravityScale.toFixed(1)}g
          </strong>
          <span>Density Anchor Slams</span>
          <strong data-testid="ks-slam-stats" className={cyberware.anchorSlamCount > 0 ? 'ks-amber' : ''}>
            {cyberware.anchorSlamCount} (last hit: {cyberware.lastSlamTargetsHit})
          </strong>
          <span>Momentum Capacitor</span>
          <strong
            data-testid="ks-capacitor-stored"
            className={cyberware.capacitorStored > 0 ? 'ks-violet' : ''}
          >
            {cyberware.capacitorStored.toFixed(1)} / {cyberware.capacitorMax.toFixed(0)} N·s (
            {cyberware.capacitorDischarges}x)
          </strong>
          <span>Frictionless Chassis</span>
          <strong
            data-testid="ks-chassis-status"
            className={cyberware.frictionlessActive ? 'ks-cyan' : ''}
          >
            {cyberware.frictionlessActive ? 'ACTIVE' : 'OFF'} (f={player.materialFriction.toFixed(2)},
            b={player.restitution.toFixed(2)})
          </strong>
        </div>

        <div className="ks-bar">
          <div className="ks-bar-fill ks-bar-violet" style={{ width: `${capPct}%` }} />
        </div>

        <div className="ks-btn-grid">
          <button
            type="button"
            className="ks-btn-amber"
            onClick={onAnchorSlamTest}
            data-testid="ks-anchor-slam-btn"
          >
            Anchor Slam (Hold S)
          </button>
          <button
            type="button"
            className="ks-btn-violet"
            onClick={onChargeCapacitorTest}
            data-testid="ks-charge-cap-btn"
          >
            Block Hit (+Cap)
          </button>
          <button
            type="button"
            className={cyberware.frictionlessActive ? 'ks-btn-cyan active' : 'ks-btn-cyan'}
            onClick={onToggleFrictionless}
            data-testid="ks-chassis-btn"
          >
            {cyberware.frictionlessActive ? 'Chassis: ON (F)' : 'Chassis: OFF (F)'}
          </button>
          <button type="button" onClick={onRespawn} data-testid="ks-respawn-btn">
            Reset Arena
          </button>
        </div>
      </section>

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
          <span>Equipped / Ammo</span>
          <strong
            data-testid="ks-weapon-ammo"
            className={equipped.kind === 'handcannon' ? 'ks-red' : 'ks-cyan'}
          >
            {equipped.isReloading ? 'RELOADING...' : `${equipped.ammo}/${equipped.maxAmmo}`}
          </strong>
          <span>SpringJoint2D Tethers</span>
          <strong data-testid="ks-active-joints" className={weapons.activeSpringJoints > 0 ? 'ks-cyan' : ''}>
            {weapons.activeSpringJoints} active ({weapons.singularitiesCreated})
          </strong>
        </div>

        <div className="ks-btn-grid">
          <button type="button" className="ks-btn-red" onClick={onRecoilJumpTest} data-testid="ks-recoil-jump-btn">
            Recoil Jump
          </button>
          <button type="button" className="ks-btn-cyan" onClick={onGravBlackHoleTest} data-testid="ks-grav-vortex-btn">
            Grav-Vortex
          </button>
          <button type="button" onClick={onJump} data-testid="ks-jump-btn">
            Jump (W/Spc)
          </button>
          <button type="button" onClick={onDash} data-testid="ks-dash-btn">
            Dash (Shift)
          </button>
        </div>
        <button type="button" onClick={onReload} data-testid="ks-reload-btn" style={{ display: 'none' }}>
          Reload
        </button>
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
