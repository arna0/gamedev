interface GameHUDOverlayProps {
  speedMetersPerSec: number
  timeScale: number
  cursorPos: { x: number; y: number; visible: boolean }
  weaponKind: 'handcannon' | 'gravrifle'
  ammoText: string
  biomeName: string
  onOpenMenu: () => void
}

/**
 * Pure ultra-minimalist in-game HUD matching the silhouette aesthetic:
 * - Mouse-following crosshair
 * - Bottom-left dynamic velocity meter ("VEL: 14.2 m/s")
 * - Subtle top-left ESC/MENU whisper
 */
export function GameHUDOverlay({
  speedMetersPerSec,
  timeScale,
  cursorPos,
  weaponKind,
  ammoText,
  biomeName,
  onOpenMenu,
}: GameHUDOverlayProps) {
  const accentColor = weaponKind === 'handcannon' ? '#FF2A3C' : '#00F0FF'
  const velClass =
    speedMetersPerSec >= 14
      ? 'ks-vel-hot'
      : speedMetersPerSec >= 6
        ? 'ks-vel-cyan'
        : 'ks-vel-idle'

  return (
    <div className="ks-hud-layer" data-testid="ks-game-hud">
      {/* Faint top-left MENU trigger (no box) */}
      <div className="ks-hud-top-left">
        <button
          type="button"
          className="ks-hud-whisper-btn"
          onClick={onOpenMenu}
          data-testid="ks-hud-open-menu"
        >
          MENU
        </button>
        <span className="ks-hud-biome" data-testid="ks-hud-biome">
          {biomeName}
        </span>
      </div>

      {/* Bottom-Left Dynamic Velocity Meter + Tactical TimeScale */}
      <div className="ks-hud-bottom-left">
        <div className={`ks-vel-readout ${velClass}`} data-testid="ks-vel-meter">
          VEL: {speedMetersPerSec.toFixed(1)} m/s
        </div>
        <div className="ks-hud-subline" data-testid="ks-hud-ammo">
          {weaponKind === 'handcannon' ? 'HANDCANNON' : 'GRAV-TETHER'} · {ammoText}
          {timeScale < 0.9 ? (
            <span className="ks-hud-slowmo" data-testid="ks-timescale-hud">
              {' '}
              · TIME {timeScale.toFixed(2)}x
            </span>
          ) : null}
        </div>
      </div>

      {/* Minimalist Mouse-Following Crosshair */}
      {cursorPos.visible && (
        <div
          className="ks-reticle"
          data-testid="ks-crosshair"
          style={{
            left: `${cursorPos.x}px`,
            top: `${cursorPos.y}px`,
            borderColor: accentColor,
          }}
        >
          <span className="ks-reticle-dot" style={{ background: accentColor }} />
        </div>
      )}
    </div>
  )
}
