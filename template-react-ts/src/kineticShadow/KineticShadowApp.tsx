import { useEffect, useRef, useState } from 'react'
import {
  createKineticShadowWorld,
  requestJump,
  respawnOperative,
  stepKineticShadow,
  triggerBlastPushbackTest,
  triggerDash,
  triggerWallSlideTest,
  type KineticShadowWorld,
} from './physics'
import { SilhouetteCanvas } from './SilhouetteCanvas'
import { TerminalHUD } from './TerminalHUD'

export function KineticShadowApp() {
  const worldRef = useRef<KineticShadowWorld>(createKineticShadowWorld())
  const keysRef = useRef<{ left: boolean; right: boolean }>({ left: false, right: false })
  const [snapshot, setSnapshot] = useState<KineticShadowWorld>(() =>
    structuredClone(worldRef.current),
  )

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

      world.input.moveX = (keysRef.current.right ? 1 : 0) - (keysRef.current.left ? 1 : 0)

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
  }, [])

  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.code === 'KeyA' || e.code === 'ArrowLeft') {
        keysRef.current.left = true
      } else if (e.code === 'KeyD' || e.code === 'ArrowRight') {
        keysRef.current.right = true
      } else if (e.code === 'KeyW' || e.code === 'ArrowUp' || e.code === 'Space') {
        e.preventDefault()
        requestJump(worldRef.current)
      } else if (e.code === 'ShiftLeft' || e.code === 'ShiftRight') {
        e.preventDefault()
        triggerDash(worldRef.current)
        setSnapshot(structuredClone(worldRef.current))
      } else if (e.code === 'KeyR') {
        respawnOperative(worldRef.current)
        setSnapshot(structuredClone(worldRef.current))
      }
    }

    const onKeyUp = (e: KeyboardEvent) => {
      if (e.code === 'KeyA' || e.code === 'ArrowLeft') {
        keysRef.current.left = false
      } else if (e.code === 'KeyD' || e.code === 'ArrowRight') {
        keysRef.current.right = false
      }
    }

    window.addEventListener('keydown', onKeyDown)
    window.addEventListener('keyup', onKeyUp)
    return () => {
      window.removeEventListener('keydown', onKeyDown)
      window.removeEventListener('keyup', onKeyUp)
    }
  }, [])

  return (
    <div className="ks-shell">
      <header className="ks-topbar">
        <div className="ks-brand">
          <span className="ks-badge">URP 2D // SILHOUETTE</span>
          <h1>KINETIC SHADOW // PHASE 1 TRAVERSAL SANDBOX</h1>
        </div>
        <div className="ks-keys">
          <span>
            <kbd>A</kbd>/<kbd>D</kbd> Move (Force)
          </span>
          <span>
            <kbd>W</kbd>/<kbd>SPACE</kbd> Jump &amp; Wall-Jump
          </span>
          <span>
            <kbd>SHIFT</kbd> Physics Dash
          </span>
          <span>
            <kbd>R</kbd> Respawn
          </span>
        </div>
      </header>

      <main className="ks-workspace">
        <div className="ks-viewport">
          <div className="ks-tabbar">
            <span># SECTOR_01 // SILHOUETTE_PHYSICS_SANDBOX</span>
            <span className="ks-meta">PlayerController.cs + DashAbility.cs (Dynamic Rigidbody2D)</span>
          </div>
          <SilhouetteCanvas worldRef={worldRef} />
        </div>

        <TerminalHUD
          snapshot={snapshot}
          onJump={() => {
            requestJump(worldRef.current)
            setSnapshot(structuredClone(worldRef.current))
          }}
          onDash={() => {
            triggerDash(worldRef.current)
            setSnapshot(structuredClone(worldRef.current))
          }}
          onWallSlideTest={() => {
            triggerWallSlideTest(worldRef.current)
            setSnapshot(structuredClone(worldRef.current))
          }}
          onBlastTest={() => {
            triggerBlastPushbackTest(worldRef.current)
            setSnapshot(structuredClone(worldRef.current))
          }}
          onRespawn={() => {
            respawnOperative(worldRef.current)
            setSnapshot(structuredClone(worldRef.current))
          }}
        />
      </main>
    </div>
  )
}
