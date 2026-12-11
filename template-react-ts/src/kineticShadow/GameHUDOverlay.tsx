interface GameHUDOverlayProps {
  speedMetersPerSec: number
  cursorPos: { x: number; y: number; visible: boolean }
  weaponKind: 'handcannon' | 'gravrifle'
  ammoText: string
  activeImplantsLabel: string
  showTerminal: boolean
  onOpenMenu: () => void
  onToggleTerminal: () => void
}

/**
 * Mirrors Unity's GameHUD.cs (Phase 4):
 * - Minimalist mouse-following crosshair overlay.
 * - Dynamic bottom-left velocity readout: "VEL: 14.2 m/s".
 */
export function GameHUDOverlay({
  speedMetersPerSec,
  cursorPos,
  weaponKind,
  ammoText,
  activeImplantsLabel,
  showTerminal,
  onOpenMenu,
  onToggleTerminal,
}: GameHUDOverlayProps) {
  const accentColor = weaponKind === 'handcannon' ? '#FF2A3C' : '#00F0FF'
  const velClass =
    speedMetersPerSec >= 12
      ? 'ks-vel-hot'
      : speedMetersPerSec >= 5.5
        ? 'ks-vel-cyan'
        : 'ks-vel-idle'

  return (
    <div className="ks-hud-layer" data-testid="ks-game-hud">
      {/* Minimalist Top-Right Controls */}
      <div className="ks-hud-top-right">
        <button
          type="button"
          className="ks-hud-raw-btn"
          onClick={onToggleTerminal}
          data-testid="ks-hud-toggle-terminal"
        >
          {showTerminal ? '[HIDE TERMINAL]' : '[DEV TERMINAL]'}
        </button>
        <button
          type="button"
          className="ks-hud-raw-btn"
          onClick={onOpenMenu}
          data-testid="ks-hud-open-menu"
        >
          [ESC // MENU]
        </button>
      </div>

      {/* Bottom-Left Dynamic Velocity Meter ("VEL: 14.2 m/s") */}
      <div className="ks-hud-bottom-left">
        <div className={`ks-vel-readout ${velClass}`} data-testid="ks-vel-meter">
          VEL: {speedMetersPerSec.toFixed(1)} m/s
        </div>
        <div className="ks-hud-subline" data-testid="ks-hud-loadout-line">
          {weaponKind === 'handcannon' ? 'HANDCANNON' : 'GRAV-RIFLE'} [{ammoText}] ·{' '}
          {activeImplantsLabel}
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
