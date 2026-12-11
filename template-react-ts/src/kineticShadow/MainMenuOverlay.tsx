import { useState } from 'react'

export type MenuPanel = 'MAIN' | 'LOADOUT' | 'LOCATIONS' | 'SETTINGS' | 'QUIT'
export type WeaponSelectionId = 'handcannon' | 'gravrifle'
export type ImplantSelectionId = 'densityAnchor' | 'momentumCapacitor' | 'frictionlessChassis'

export interface LoadoutSelectionData {
  selectedWeapon: WeaponSelectionId
  selectedImplants: [ImplantSelectionId, ImplantSelectionId]
}

interface MainMenuOverlayProps {
  currentLoadout: LoadoutSelectionData
  selectedLocation: string
  showTerminalInGame: boolean
  onSelectLocation: (loc: string) => void
  onToggleShowTerminal: () => void
  onConfirmLoadout: (data: LoadoutSelectionData, deployNow: boolean) => void
  onPlay: () => void
}

const WEAPON_OPTIONS: { id: WeaponSelectionId; label: string; spec: string }[] = [
  { id: 'handcannon', label: 'KINETIC HANDCANNON', spec: 'MASS 2.5kg // RECOIL 19.5 N·s' },
  { id: 'gravrifle', label: 'GRAV-TETHER RIFLE', spec: 'ZERO-G // SPRINGJOINT2D VORTEX' },
]

const IMPLANT_OPTIONS: { id: ImplantSelectionId; label: string; spec: string }[] = [
  { id: 'densityAnchor', label: 'DENSITY ANCHOR', spec: 'ACTIVE // MASS 10x, GRAV 5x SLAM' },
  { id: 'momentumCapacitor', label: 'MOMENTUM CAPACITOR', spec: 'PASSIVE // STORE & DISCHARGE KE' },
  { id: 'frictionlessChassis', label: 'FRICTIONLESS CHASSIS', spec: 'TOGGLE // FRICTION 0.0, BOUNCE 0.95' },
]

const LOCATIONS = [
  'SECTOR_01 // RAIN SPIRE',
  'SECTOR_02 // GRAV FOUNDRY',
  'SECTOR_03 // MONOLITH SHAFT',
]

export function MainMenuOverlay({
  currentLoadout,
  selectedLocation,
  showTerminalInGame,
  onSelectLocation,
  onToggleShowTerminal,
  onConfirmLoadout,
  onPlay,
}: MainMenuOverlayProps) {
  const [activePanel, setActivePanel] = useState<MenuPanel>('MAIN')
  const [weaponDraft, setWeaponDraft] = useState<WeaponSelectionId>(currentLoadout.selectedWeapon)
  const [implantsDraft, setImplantsDraft] = useState<ImplantSelectionId[]>([
    ...currentLoadout.selectedImplants,
  ])

  const toggleImplant = (id: ImplantSelectionId) => {
    setImplantsDraft((prev) => {
      if (prev.includes(id)) {
        return prev.filter((item) => item !== id)
      }
      if (prev.length >= 2) {
        return [prev[1], id]
      }
      return [...prev, id]
    })
  }

  const isLoadoutValid = implantsDraft.length === 2

  const handleConfirm = (deployNow: boolean) => {
    if (!isLoadoutValid) return
    onConfirmLoadout(
      {
        selectedWeapon: weaponDraft,
        selectedImplants: [implantsDraft[0], implantsDraft[1]],
      },
      deployNow,
    )
    if (!deployNow) {
      setActivePanel('MAIN')
    }
  }

  return (
    <div className="ks-menu-backdrop" data-testid="ks-main-menu-overlay">
      <div className="ks-menu-scrim" />

      {/* Panel 1: Main Menu (Left-Aligned, Raw Monospace Text Only) */}
      <nav
        className={`ks-slide-panel ${activePanel === 'MAIN' ? 'visible' : 'hidden'}`}
        aria-label="Main Menu"
        data-testid="ks-panel-main"
      >
        <div className="ks-menu-title-block">
          <div className="ks-menu-kicker">UNIT_09 // SILHOUETTE PROTOCOL</div>
          <h2 className="ks-menu-title">KINETIC SHADOW</h2>
          <div className="ks-menu-sub">
            {selectedLocation} · {currentLoadout.selectedWeapon.toUpperCase()}
          </div>
        </div>

        <div className="ks-raw-menu-list">
          <button
            type="button"
            className="ks-raw-btn"
            onClick={onPlay}
            data-testid="ks-menu-play"
          >
            PLAY
          </button>
          <button
            type="button"
            className="ks-raw-btn"
            onClick={() => setActivePanel('LOADOUT')}
            data-testid="ks-menu-loadout"
          >
            LOADOUT
          </button>
          <button
            type="button"
            className="ks-raw-btn"
            onClick={() => setActivePanel('LOCATIONS')}
            data-testid="ks-menu-locations"
          >
            LOCATIONS
          </button>
          <button
            type="button"
            className="ks-raw-btn"
            onClick={() => setActivePanel('SETTINGS')}
            data-testid="ks-menu-settings"
          >
            SETTINGS
          </button>
          <button
            type="button"
            className="ks-raw-btn ks-raw-btn-dim"
            onClick={() => setActivePanel('QUIT')}
            data-testid="ks-menu-quit"
          >
            QUIT
          </button>
        </div>
      </nav>

      {/* Panel 2: LoadoutUI (Select 1 Weapon + 2 Implants) */}
      <section
        className={`ks-slide-panel ${activePanel === 'LOADOUT' ? 'visible' : 'hidden'}`}
        data-testid="ks-panel-loadout"
      >
        <div className="ks-menu-kicker">LOADOUT_UI.CS // PRE-RUN CONFIGURATION</div>
        <h2 className="ks-panel-heading">LOADOUT</h2>

        <div className="ks-loadout-group">
          <div className="ks-loadout-label">PRIMARY WEAPON [1/1]</div>
          {WEAPON_OPTIONS.map((w) => {
            const selected = weaponDraft === w.id
            return (
              <button
                key={w.id}
                type="button"
                className={`ks-raw-btn ks-raw-option ${selected ? 'selected' : ''}`}
                onClick={() => setWeaponDraft(w.id)}
                data-testid={`ks-loadout-weapon-${w.id}`}
              >
                <span>{selected ? `> [X] ${w.label}` : `  [ ] ${w.label}`}</span>
                <small>{w.spec}</small>
              </button>
            )
          })}
        </div>

        <div className="ks-loadout-group">
          <div className="ks-loadout-label">
            CYBERWARE IMPLANTS [{implantsDraft.length}/2]
          </div>
          {IMPLANT_OPTIONS.map((imp) => {
            const selected = implantsDraft.includes(imp.id)
            return (
              <button
                key={imp.id}
                type="button"
                className={`ks-raw-btn ks-raw-option ${selected ? 'selected' : ''}`}
                onClick={() => toggleImplant(imp.id)}
                data-testid={`ks-loadout-implant-${imp.id}`}
              >
                <span>{selected ? `> [X] ${imp.label}` : `  [ ] ${imp.label}`}</span>
                <small>{imp.spec}</small>
              </button>
            )
          })}
        </div>

        <div className="ks-loadout-status" data-testid="ks-loadout-summary">
          {isLoadoutValid
            ? `READY // ${weaponDraft.toUpperCase()} + ${implantsDraft.join(' + ')}`
            : `SELECT EXACTLY 2 IMPLANTS (${implantsDraft.length}/2)`}
        </div>

        <div className="ks-raw-actions">
          <button
            type="button"
            className="ks-raw-btn ks-raw-confirm"
            disabled={!isLoadoutValid}
            onClick={() => handleConfirm(true)}
            data-testid="ks-loadout-deploy"
          >
            &gt; DEPLOY LOADOUT
          </button>
          <button
            type="button"
            className="ks-raw-btn ks-raw-btn-dim"
            onClick={() => setActivePanel('MAIN')}
            data-testid="ks-loadout-back"
          >
            &lt; BACK
          </button>
        </div>
      </section>

      {/* Panel 3: Locations */}
      <section
        className={`ks-slide-panel ${activePanel === 'LOCATIONS' ? 'visible' : 'hidden'}`}
        data-testid="ks-panel-locations"
      >
        <div className="ks-menu-kicker">SECTOR_SELECT // MONOCHROME ARCHIVE</div>
        <h2 className="ks-panel-heading">LOCATIONS</h2>
        <div className="ks-loadout-group">
          {LOCATIONS.map((loc) => {
            const selected = loc === selectedLocation
            return (
              <button
                key={loc}
                type="button"
                className={`ks-raw-btn ks-raw-option ${selected ? 'selected' : ''}`}
                onClick={() => onSelectLocation(loc)}
              >
                <span>{selected ? `> [X] ${loc}` : `  [ ] ${loc}`}</span>
              </button>
            )
          })}
        </div>
        <button
          type="button"
          className="ks-raw-btn ks-raw-btn-dim"
          onClick={() => setActivePanel('MAIN')}
        >
          &lt; BACK
        </button>
      </section>

      {/* Panel 4: Settings */}
      <section
        className={`ks-slide-panel ${activePanel === 'SETTINGS' ? 'visible' : 'hidden'}`}
        data-testid="ks-panel-settings"
      >
        <div className="ks-menu-kicker">SYSTEM_CONFIG // RUNTIME OPTIONS</div>
        <h2 className="ks-panel-heading">SETTINGS</h2>
        <div className="ks-loadout-group">
          <button
            type="button"
            className={`ks-raw-btn ks-raw-option ${showTerminalInGame ? 'selected' : ''}`}
            onClick={onToggleShowTerminal}
          >
            <span>
              {showTerminalInGame
                ? '> [X] IN-GAME DEV TERMINAL SIDEBAR'
                : '  [ ] IN-GAME DEV TERMINAL SIDEBAR'}
            </span>
          </button>
        </div>
        <button
          type="button"
          className="ks-raw-btn ks-raw-btn-dim"
          onClick={() => setActivePanel('MAIN')}
        >
          &lt; BACK
        </button>
      </section>

      {/* Panel 5: Quit */}
      <section
        className={`ks-slide-panel ${activePanel === 'QUIT' ? 'visible' : 'hidden'}`}
        data-testid="ks-panel-quit"
      >
        <div className="ks-menu-kicker">TERMINAL_HALT</div>
        <h2 className="ks-panel-heading">SESSION STANDBY</h2>
        <p className="ks-menu-sub">Unity Application.Quit() hooked in MainMenuManager.cs.</p>
        <button
          type="button"
          className="ks-raw-btn"
          onClick={() => setActivePanel('MAIN')}
        >
          &lt; RECONNECT TO MENU
        </button>
      </section>
    </div>
  )
}
