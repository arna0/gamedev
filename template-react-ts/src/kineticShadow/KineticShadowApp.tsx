import { useEffect, useRef, useState } from 'react'
import { GameHUDOverlay } from './GameHUDOverlay'
import { MainMenuOverlay, type LoadoutSelectionData } from './MainMenuOverlay'
import {
  createKineticShadowWorld,
  equipWeapon,
  fireCurrentWeapon,
  getEquippedWeapon,
  overridePlayerMass,
  reloadCurrentWeapon,
  requestJump,
  respawnOperative,
  setBiomeLocation,
  setDensityAnchorHeld,
  setTacticalPauseHeld,
  stepKineticShadow,
  toggleFrictionlessChassis,
  triggerSlide,
  updateAimWorld,
  updateTimeController,
  type BiomeId,
  type KineticShadowWorld,
  type Vec2,
} from './physics'
import { SilhouetteCanvas } from './SilhouetteCanvas'

export function KineticShadowApp() {
  const worldRef = useRef<KineticShadowWorld>(createKineticShadowWorld('slums'))
  const keysRef = useRef<{ left: boolean; right: boolean }>({ left: false, right: false })

  const [inMenu, setInMenu] = useState(true)
  const [rainEnabled, setRainEnabled] = useState(true)
  const [selectedBiomeId, setSelectedBiomeId] = useState<BiomeId>('slums')
  const [loadout, setLoadout] = useState<LoadoutSelectionData>({
    selectedWeapon: 'handcannon',
    selectedImplants: ['densityAnchor', 'momentumCapacitor'],
  })
  const [cursorPos, setCursorPos] = useState({ x: 960, y: 540, visible: false })
  const [hudState, setHudState] = useState({
    speed: 0,
    timeScale: 1.0,
    weaponKind: 'handcannon' as 'handcannon' | 'gravrifle',
    ammoText: '6 / 6',
    biomeName: 'SECTOR 01: SLUMS',
  })

  useEffect(() => {
    let rafId = 0
    let lastTime = performance.now()
    let acc = 0
    let hudTimer = 0

    const loop = (now: number) => {
      const world = worldRef.current
      const rawDt = Math.min((now - lastTime) / 1000, 0.05)
      lastTime = now

      updateTimeController(world, rawDt)

      world.input.moveX = inMenu
        ? 0
        : (keysRef.current.right ? 1 : 0) - (keysRef.current.left ? 1 : 0)

      const stepDt = world.time.fixedDeltaTime
      acc += rawDt * world.time.timeScale
      let steps = 0
      while (acc >= stepDt && steps < 8) {
        stepKineticShadow(world, stepDt)
        acc -= stepDt
        steps++
      }

      hudTimer += rawDt
      if (hudTimer >= 0.05) {
        hudTimer = 0
        const w = getEquippedWeapon(world)
        setHudState({
          speed: Math.hypot(world.player.vx, world.player.vy),
          timeScale: world.time.timeScale,
          weaponKind: w.kind,
          ammoText: w.isReloading ? 'RELOAD' : `${w.ammo} / ${w.maxAmmo}`,
          biomeName: world.biome.name,
        })
      }

      rafId = requestAnimationFrame(loop)
    }

    rafId = requestAnimationFrame(loop)
    return () => cancelAnimationFrame(rafId)
  }, [inMenu])

  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.code === 'Escape') {
        setInMenu((prev) => !prev)
        return
      }
      if (inMenu) return

      const world = worldRef.current
      if (e.code === 'KeyA' || e.code === 'ArrowLeft') {
        keysRef.current.left = true
      } else if (e.code === 'KeyD' || e.code === 'ArrowRight') {
        keysRef.current.right = true
      } else if (e.code === 'KeyC' || e.code === 'ControlLeft') {
        triggerSlide(world)
      } else if (e.code === 'KeyS' || e.code === 'ArrowDown') {
        setDensityAnchorHeld(world, true)
        overridePlayerMass(world, 10.0, 1.2)
      } else if (e.code === 'KeyF') {
        toggleFrictionlessChassis(world)
      } else if (e.code === 'KeyW' || e.code === 'ArrowUp') {
        e.preventDefault()
        requestJump(world)
      } else if (e.code === 'Space' || e.code === 'ShiftLeft' || e.code === 'ShiftRight') {
        e.preventDefault()
        setTacticalPauseHeld(world, true)
      } else if (e.code === 'Digit1') {
        equipWeapon(world, 0)
      } else if (e.code === 'Digit2') {
        equipWeapon(world, 1)
      } else if (e.code === 'KeyR') {
        reloadCurrentWeapon(world)
      }
    }

    const onKeyUp = (e: KeyboardEvent) => {
      const world = worldRef.current
      if (e.code === 'KeyA' || e.code === 'ArrowLeft') keysRef.current.left = false
      else if (e.code === 'KeyD' || e.code === 'ArrowRight') keysRef.current.right = false
      else if (e.code === 'KeyS' || e.code === 'ArrowDown') {
        setDensityAnchorHeld(world, false)
      } else if (e.code === 'Space' || e.code === 'ShiftLeft' || e.code === 'ShiftRight') {
        setTacticalPauseHeld(world, false)
      }
    }

    window.addEventListener('keydown', onKeyDown)
    window.addEventListener('keyup', onKeyUp)
    return () => {
      window.removeEventListener('keydown', onKeyDown)
      window.removeEventListener('keyup', onKeyUp)
    }
  }, [inMenu])

  const handleSelectBiome = (id: BiomeId) => {
    setSelectedBiomeId(id)
    setBiomeLocation(worldRef.current, id)
  }

  const handleConfirmLoadout = (next: LoadoutSelectionData, deployNow: boolean) => {
    setLoadout(next)
    equipWeapon(worldRef.current, next.selectedWeapon === 'handcannon' ? 0 : 1)
    if (deployNow) setInMenu(false)
  }

  const handleMouseMoveWorld = (pt: Vec2) => {
    if (inMenu) return
    updateAimWorld(worldRef.current, pt)
  }

  const handleMouseDownFire = (pt: Vec2) => {
    if (inMenu) return
    updateAimWorld(worldRef.current, pt)
    fireCurrentWeapon(worldRef.current)
  }

  return (
    <div
      className={`ks-viewport-16x9-outer ${!inMenu ? 'ks-hide-cursor' : ''}`}
      onMouseMove={(e) => {
        setCursorPos({ x: e.clientX, y: e.clientY, visible: true })
      }}
      onMouseLeave={() => setCursorPos((prev) => ({ ...prev, visible: false }))}
    >
      <div className="ks-1080p-stage" data-testid="ks-1080p-stage">
        <SilhouetteCanvas
          worldRef={worldRef}
          rainEnabled={rainEnabled}
          inMenu={inMenu}
          onMouseMoveWorld={handleMouseMoveWorld}
          onMouseDownFire={handleMouseDownFire}
        />

        {inMenu ? (
          <MainMenuOverlay
            currentLoadout={loadout}
            selectedBiomeId={selectedBiomeId}
            rainEnabled={rainEnabled}
            onSelectBiome={handleSelectBiome}
            onToggleRain={() => setRainEnabled((v) => !v)}
            onResetWorld={() => respawnOperative(worldRef.current)}
            onConfirmLoadout={handleConfirmLoadout}
            onPlay={() => setInMenu(false)}
          />
        ) : (
          <GameHUDOverlay
            speedMetersPerSec={hudState.speed}
            timeScale={hudState.timeScale}
            cursorPos={cursorPos}
            weaponKind={hudState.weaponKind}
            ammoText={hudState.ammoText}
            biomeName={hudState.biomeName}
            onOpenMenu={() => {
              setTacticalPauseHeld(worldRef.current, false)
              setInMenu(true)
            }}
          />
        )}
      </div>
    </div>
  )
}
