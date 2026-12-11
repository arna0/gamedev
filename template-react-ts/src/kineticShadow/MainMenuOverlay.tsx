import { useState } from 'react'
import { BIOMES, type BiomeId } from './physics'

export type MenuPanel = 'MAIN' | 'LOADOUT' | 'LOCATIONS' | 'SETTINGS' | 'QUIT'
export type WeaponSelectionId = 'handcannon' | 'gravrifle'
export type ImplantSelectionId = 'densityAnchor' | 'momentumCapacitor' | 'frictionlessChassis'

export interface LoadoutSelectionData {
  selectedWeapon: WeaponSelectionId
  selectedImplants: [ImplantSelectionId, ImplantSelectionId]
}

interface MainMenuOverlayProps {
  currentLoadout: LoadoutSelectionData
  selectedBiomeId: BiomeId
  rainEnabled: boolean
  onSelectBiome: (id: BiomeId) => void
  onToggleRain: () => void
  onResetWorld: () => void
  onConfirmLoadout: (data: LoadoutSelectionData, deployNow: boolean) => void
  onPlay: () => void
}

const WEAPON_OPTIONS: { id: WeaponSelectionId; label: string }[] = [
  { id: 'handcannon', label: 'HEAVY KINETIC HANDCANNON' },
  { id: 'gravrifle', label: 'GRAV-TETHER RIFLE' },
]

const IMPLANT_OPTIONS: { id: ImplantSelectionId; label: string }[] = [
  { id: 'densityAnchor', label: 'DENSITY ANCHOR' },
  { id: 'momentumCapacitor', label: 'MOMENTUM CAPACITOR' },
  { id: 'frictionlessChassis', label: 'FRICTIONLESS CHASSIS' },
]

const BIOME_LIST: BiomeId[] = ['slums', 'spires', 'nexus']

export function MainMenuOverlay({
  currentLoadout,
  selectedBiomeId,
  rainEnabled,
  onSelectBiome,
  onToggleRain,
  onResetWorld,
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
      if (prev.includes(id)) return prev.filter((item) => item !== id)
      if (prev.length >= 2) return [prev[1], id]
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
    if (!deployNow) setActivePanel('MAIN')
  }

  return (
    <div className="ks-menu-backdrop" data-testid="ks-main-menu-overlay">
      {/* Top-Right Minimal Status Whisper matching design reference */}
      <div className="ks-menu-top-right">
        BUILD 1.0.4 // REGION: {BIOMES[selectedBiomeId].name} // 60 FPS
      </div>

      {/* Main Menu — Matches Uploaded Main Menu Design */}
      <nav
        className={`ks-slide-panel ${activePanel === 'MAIN' ? 'visible' : 'hidden'}`}
        aria-label="Main Menu"
        data-testid="ks-panel-main"
      >
        <div className="ks-menu-title-block">
          <h1 className="ks-menu-title">KINETIC</h1>
          <div className="ks-menu-sub">// PARKOUR ACTION</div>
        </div>

        <div className="ks-raw-menu-list">
          <button
            type="button"
            className="ks-raw-btn ks-raw-primary"
            onClick={onPlay}
            data-testid="ks-menu-play"
          >
            • START RUN
          </button>
          <button
            type="button"
            className="ks-raw-btn"
            onClick={() => setActivePanel('LOCATIONS')}
            data-testid="ks-menu-locations"
          >
            • SECTORS &amp; LOCATIONS
          </button>
          <button
            type="button"
            className="ks-raw-btn"
            onClick={() => setActivePanel('LOADOUT')}
            data-testid="ks-menu-loadout"
          >
            • NEURAL IMPLANTS
          </button>
          <button
            type="button"
            className="ks-raw-btn"
            onClick={() => setActivePanel('LOADOUT')}
            data-testid="ks-menu-arsenal"
          >
            • ARSENAL
          </button>
          <button
            type="button"
            className="ks-raw-btn"
            onClick={() => setActivePanel('SETTINGS')}
            data-testid="ks-menu-settings"
          >
            • SETTINGS
          </button>
          <button
            type="button"
            className="ks-raw-btn ks-raw-btn-dim"
            onClick={() => setActivePanel('QUIT')}
            data-testid="ks-menu-quit"
          >
            • QUIT
          </button>
        </div>
      </nav>

      {/* Loadout / Arsenal & Neural Implants */}
      <section
        className={`ks-slide-panel ${activePanel === 'LOADOUT' ? 'visible' : 'hidden'}`}
        data-testid="ks-panel-loadout"
      >
        <h2 className="ks-panel-heading">ARSENAL &amp; IMPLANTS</h2>

        <div className="ks-loadout-group">
          <div className="ks-loadout-label">WEAPON [1/1]</div>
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
                {selected ? `• ${w.label}` : `  ${w.label}`}
              </button>
            )
          })}
        </div>

        <div className="ks-loadout-group">
          <div className="ks-loadout-label">NEURAL IMPLANTS [{implantsDraft.length}/2]</div>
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
                {selected ? `• ${imp.label}` : `  ${imp.label}`}
              </button>
            )
          })}
        </div>

        <div className="ks-loadout-status" data-testid="ks-loadout-summary">
          {isLoadoutValid
            ? `${weaponDraft.toUpperCase()} / ${implantsDraft.join(' + ').toUpperCase()}`
            : `SELECT 2 IMPLANTS (${implantsDraft.length}/2)`}
        </div>

        <div className="ks-raw-actions">
          <button
            type="button"
            className="ks-raw-btn ks-raw-confirm"
            disabled={!isLoadoutValid}
            onClick={() => handleConfirm(true)}
            data-testid="ks-loadout-deploy"
          >
            START RUN
          </button>
          <button
            type="button"
            className="ks-raw-btn ks-raw-btn-dim"
            onClick={() => setActivePanel('MAIN')}
            data-testid="ks-loadout-back"
          >
            BACK
          </button>
        </div>
      </section>

      {/* Sectors & Locations */}
      <section
        className={`ks-slide-panel ${activePanel === 'LOCATIONS' ? 'visible' : 'hidden'}`}
        data-testid="ks-panel-locations"
      >
        <h2 className="ks-panel-heading">SECTORS &amp; LOCATIONS</h2>
        <div className="ks-loadout-group">
          {BIOME_LIST.map((id) => {
            const b = BIOMES[id]
            const selected = id === selectedBiomeId
            return (
              <button
                key={id}
                type="button"
                className={`ks-raw-btn ks-raw-option ${selected ? 'selected' : ''}`}
                onClick={() => onSelectBiome(id)}
                data-testid={`ks-biome-${id}`}
              >
                <span>{selected ? `• ${b.name}` : `  ${b.name}`}</span>
                <small>
                  GRAVITY {b.gravityModifier.toFixed(2)}G · FOG {(b.fogDensity * 100).toFixed(1)}%
                </small>
              </button>
            )
          })}
        </div>
        <div className="ks-raw-actions">
          <button type="button" className="ks-raw-btn ks-raw-confirm" onClick={onPlay}>
            ENTER SECTOR
          </button>
          <button
            type="button"
            className="ks-raw-btn ks-raw-btn-dim"
            onClick={() => setActivePanel('MAIN')}
          >
            BACK
          </button>
        </div>
      </section>

      {/* Settings */}
      <section
        className={`ks-slide-panel ${activePanel === 'SETTINGS' ? 'visible' : 'hidden'}`}
        data-testid="ks-panel-settings"
      >
        <h2 className="ks-panel-heading">SETTINGS</h2>
        <div className="ks-loadout-group">
          <button
            type="button"
            className={`ks-raw-btn ks-raw-option ${rainEnabled ? 'selected' : ''}`}
            onClick={onToggleRain}
            data-testid="ks-toggle-rain"
          >
            {rainEnabled ? '• RAIN: ON' : '  RAIN: OFF'}
          </button>
          <button
            type="button"
            className="ks-raw-btn ks-raw-option"
            onClick={() => {
              onResetWorld()
              onPlay()
            }}
            data-testid="ks-settings-reset"
          >
            {'  RESET SECTOR'}
          </button>
        </div>
        <button
          type="button"
          className="ks-raw-btn ks-raw-btn-dim"
          onClick={() => setActivePanel('MAIN')}
        >
          BACK
        </button>
      </section>

      {/* Quit */}
      <section
        className={`ks-slide-panel ${activePanel === 'QUIT' ? 'visible' : 'hidden'}`}
        data-testid="ks-panel-quit"
      >
        <h2 className="ks-panel-heading">DISCONNECTED</h2>
        <button type="button" className="ks-raw-btn" onClick={() => setActivePanel('MAIN')}>
          RECONNECT
        </button>
      </section>

      {/* Bottom 4 Overview Cards matching uploaded Main Menu Reference */}
      {activePanel === 'MAIN' && (
        <div className="ks-menu-bottom-bar">
          <button
            type="button"
            className="ks-info-card"
            onClick={() => setActivePanel('LOCATIONS')}
          >
            <div className="ks-card-title">LOCATIONS //</div>
            <div className="ks-card-body">
              SECTOR 01: SLUMS • SECTOR 02: CORPORATE SPIRES • SECTOR 03: UNDERGROUND NEXUS
            </div>
          </button>
          <button
            type="button"
            className="ks-info-card"
            onClick={() => setActivePanel('LOADOUT')}
          >
            <div className="ks-card-title">IMPLANTS //</div>
            <div className="ks-card-body">
              DENSITY ANCHOR • MOMENTUM CAPACITOR • FRICTIONLESS CHASSIS
            </div>
          </button>
          <button
            type="button"
            className="ks-info-card"
            onClick={() => setActivePanel('LOADOUT')}
          >
            <div className="ks-card-title">WEAPONS //</div>
            <div className="ks-card-body">
              HEAVY KINETIC HANDCANNON • GRAV-TETHER RIFLE • SHOCK BATON
            </div>
          </button>
          <button type="button" className="ks-info-card" onClick={onPlay}>
            <div className="ks-card-title">ABILITIES //</div>
            <div className="ks-card-body">
              WALL-KICK • SLIDE [C] • DASH [SHIFT] • RECOIL LAUNCH • RAIL GRIND
            </div>
          </button>
        </div>
      )}
    </div>
  )
}
