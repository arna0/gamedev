import { useEffect, useRef, useState } from 'react'
import { GameHUDOverlay } from './GameHUDOverlay'
import { MainMenuOverlay, type LoadoutSelectionData } from './MainMenuOverlay'
import {
  absorbCapacitorEnergy,
  createKineticShadowWorld,
  equipWeapon,
  fireCurrentWeapon,
  getEquippedWeapon,
  reloadCurrentWeapon,
  requestJump,
  respawnOperative,
  setDensityAnchorHeld,
  stepKineticShadow,
  toggleFrictionlessChassis,
  triggerDash,
  triggerDensityAnchorSlamTest,
  triggerGravBlackHoleTest,
  triggerRecoilJumpTest,
  updateAimWorld,
  type KineticShadowWorld,
  type Vec2,
} from './physics'
import { SilhouetteCanvas } from './SilhouetteCanvas'
import { TerminalHUD } from './TerminalHUD'

export function KineticShadowApp() {
  const worldRef = useRef<KineticShadowWorld>(createKineticShadowWorld())
  const viewportRef = useRef<HTMLDivElement | null>(null)
  const keysRef = useRef<{ left: boolean; right: boolean }>({ left: false, right: false })

  const [snapshot, setSnapshot] = useState<KineticShadowWorld>(() =>
    structuredClone(worldRef.current),
  )
  const [inMenu, setInMenu] = useState(true)
  const [showTerminal, setShowTerminal] = useState(true)
  const [selectedLocation, setSelectedLocation] = useState('SECTOR_01 // RAIN SPIRE')
  const [loadout, setLoadout] = useState<LoadoutSelectionData>({
    selectedWeapon: 'handcannon',
    selectedImplants: ['densityAnchor', 'momentumCapacitor'],
  })
  const [cursorPos, setCursorPos] = useState({ x: 320, y: 200, visible: false })

  useEffect(() => {
    let rafId = 0
    let lastTime = performance.now()
    let acc = 0
    let hudTimer = 0
    const fixedDt = 1 / 60

    const loop = (now: number) => {
      const world = worldRef.current
      const rawDt = Math.min((now - lastTime) / 1000, 0.05)
      lastTime = now

      world.input.moveX = inMenu
        ? 0
        : (keysRef.current.right ? 1 : 0) - (keysRef.current.left ? 1 : 0)

      acc += rawDt
      let steps = 0
      while (acc >= fixedDt && steps < 6) {
        stepKineticShadow(world, fixedDt)
        acc -= fixedDt
        steps++
      }

      hudTimer += rawDt
      if (hudTimer >= 0.05) {
        hudTimer = 0
        setSnapshot(structuredClone(world))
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
      } else if (e.code === 'KeyS' || e.code === 'ArrowDown') {
        setDensityAnchorHeld(world, true)
      } else if (e.code === 'KeyF') {
        toggleFrictionlessChassis(world)
        setSnapshot(structuredClone(world))
      } else if (e.code === 'KeyW' || e.code === 'ArrowUp' || e.code === 'Space') {
        e.preventDefault()
        requestJump(world)
      } else if (e.code === 'ShiftLeft' || e.code === 'ShiftRight') {
        e.preventDefault()
        if (!world.player.isGrounded && world.dash.cooldownTimer > 0) {
          setDensityAnchorHeld(world, true)
        } else {
          triggerDash(world)
          setSnapshot(structuredClone(world))
        }
      } else if (e.code === 'Digit1') {
        equipWeapon(world, 0)
        setSnapshot(structuredClone(world))
      } else if (e.code === 'Digit2') {
        equipWeapon(world, 1)
        setSnapshot(structuredClone(world))
      } else if (e.code === 'KeyR') {
        reloadCurrentWeapon(world)
        setSnapshot(structuredClone(world))
      }
    }

    const onKeyUp = (e: KeyboardEvent) => {
      const world = worldRef.current
      if (e.code === 'KeyA' || e.code === 'ArrowLeft') keysRef.current.left = false
      else if (e.code === 'KeyD' || e.code === 'ArrowRight') keysRef.current.right = false
      else if (
        e.code === 'KeyS' ||
        e.code === 'ArrowDown' ||
        e.code === 'ShiftLeft' ||
        e.code === 'ShiftRight'
      ) {
        setDensityAnchorHeld(world, false)
      }
    }

    window.addEventListener('keydown', onKeyDown)
    window.addEventListener('keyup', onKeyUp)
    return () => {
      window.removeEventListener('keydown', onKeyDown)
      window.removeEventListener('keyup', onKeyUp)
    }
  }, [inMenu])

  const applyLoadoutToWorld = (next: LoadoutSelectionData, deployNow: boolean) => {
    setLoadout(next)
    const world = worldRef.current
    equipWeapon(world, next.selectedWeapon === 'handcannon' ? 0 : 1)
    setSnapshot(structuredClone(world))
    if (deployNow) {
      setInMenu(false)
    }
  }

  const handleMouseMoveWorld = (pt: Vec2) => {
    if (inMenu) return
    updateAimWorld(worldRef.current, pt)
  }

  const handleMouseDownFire = (pt: Vec2) => {
    if (inMenu) return
    updateAimWorld(worldRef.current, pt)
    fireCurrentWeapon(worldRef.current)
    setSnapshot(structuredClone(worldRef.current))
  }

  const handleViewportPointerMove = (e: React.MouseEvent<HTMLDivElement>) => {
    const rect = viewportRef.current?.getBoundingClientRect()
    if (!rect) return
    setCursorPos({
      x: e.clientX - rect.left,
      y: e.clientY - rect.top,
      visible: true,
    })
  }

  const equipped = getEquippedWeapon(snapshot)
  const playerSpeed = Math.hypot(snapshot.player.vx, snapshot.player.vy)
  const implantsShort = loadout.selectedImplants
    .map((i) =>
      i === 'densityAnchor' ? 'ANCHOR' : i === 'momentumCapacitor' ? 'CAPACITOR' : 'FRICTIONLESS',
    )
    .join(' + ')

  return (
    <div className="ks-shell">
      <header className="ks-topbar">
        <div className="ks-brand">
          <span className="ks-badge">URP 2D // SILHOUETTE</span>
          <h1>KINETIC SHADOW // PHASE 1–4 COMPLETE MVP</h1>
        </div>
        <div className="ks-keys">
          <span>
            <kbd>ESC</kbd> Menu
          </span>
          <span>
            <kbd>A</kbd>/<kbd>D</kbd> Move
          </span>
          <span>
            <kbd>W</kbd>/<kbd>SPACE</kbd> Jump
          </span>
          <span>
            <kbd>SHIFT</kbd> Dash
          </span>
          <span>
            <kbd>S</kbd> Anchor
          </span>
          <span>
            <kbd>F</kbd> Chassis
          </span>
          <span>
            <kbd>1</kbd>/<kbd>2</kbd> + <kbd>LMB</kbd> Fire
          </span>
        </div>
      </header>

      <main className={`ks-workspace ${!showTerminal || inMenu ? 'ks-workspace-full' : ''}`}>
        <div className="ks-viewport">
          <div className="ks-tabbar">
            <span># {selectedLocation}</span>
            <span className="ks-meta">
              MainMenuManager + LoadoutUI + GameHUD + Implants + Weapons + Physics
            </span>
          </div>

          <div
            ref={viewportRef}
            className={`ks-stage ${!inMenu ? 'ks-hide-cursor' : ''}`}
            onMouseMove={handleViewportPointerMove}
            onMouseLeave={() => setCursorPos((prev) => ({ ...prev, visible: false }))}
          >
            <SilhouetteCanvas
              worldRef={worldRef}
              onMouseMoveWorld={handleMouseMoveWorld}
              onMouseDownFire={handleMouseDownFire}
            />

            {inMenu ? (
              <MainMenuOverlay
                currentLoadout={loadout}
                selectedLocation={selectedLocation}
                showTerminalInGame={showTerminal}
                onSelectLocation={setSelectedLocation}
                onToggleShowTerminal={() => setShowTerminal((v) => !v)}
                onConfirmLoadout={applyLoadoutToWorld}
                onPlay={() => setInMenu(false)}
              />
            ) : (
              <GameHUDOverlay
                speedMetersPerSec={playerSpeed}
                cursorPos={cursorPos}
                weaponKind={equipped.kind}
                ammoText={equipped.isReloading ? 'RELOAD' : `${equipped.ammo}/${equipped.maxAmmo}`}
                activeImplantsLabel={implantsShort}
                showTerminal={showTerminal}
                onOpenMenu={() => setInMenu(true)}
                onToggleTerminal={() => setShowTerminal((v) => !v)}
              />
            )}
          </div>
        </div>

        {showTerminal && !inMenu && (
          <TerminalHUD
            snapshot={snapshot}
            onEquipWeapon={(idx) => {
              equipWeapon(worldRef.current, idx)
              setSnapshot(structuredClone(worldRef.current))
            }}
            onReload={() => {
              reloadCurrentWeapon(worldRef.current)
              setSnapshot(structuredClone(worldRef.current))
            }}
            onRecoilJumpTest={() => {
              triggerRecoilJumpTest(worldRef.current)
              setSnapshot(structuredClone(worldRef.current))
            }}
            onGravBlackHoleTest={() => {
              triggerGravBlackHoleTest(worldRef.current)
              setSnapshot(structuredClone(worldRef.current))
            }}
            onAnchorSlamTest={() => {
              triggerDensityAnchorSlamTest(worldRef.current)
              setSnapshot(structuredClone(worldRef.current))
            }}
            onChargeCapacitorTest={() => {
              absorbCapacitorEnergy(worldRef.current, 16.0, 'BLOCKED_SLUG')
              setSnapshot(structuredClone(worldRef.current))
            }}
            onToggleFrictionless={() => {
              toggleFrictionlessChassis(worldRef.current)
              setSnapshot(structuredClone(worldRef.current))
            }}
            onJump={() => {
              requestJump(worldRef.current)
              setSnapshot(structuredClone(worldRef.current))
            }}
            onDash={() => {
              triggerDash(worldRef.current)
              setSnapshot(structuredClone(worldRef.current))
            }}
            onRespawn={() => {
              respawnOperative(worldRef.current)
              setSnapshot(structuredClone(worldRef.current))
            }}
          />
        )}
      </main>
    </div>
  )
}
