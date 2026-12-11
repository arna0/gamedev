import { useEffect, useRef, useState } from 'react'
import {
  createInitialWorld,
  raycastPickPlatform,
  respawnPlayer,
  selectPlatformById,
  setTacticalPause,
  stepFixedPhysics,
  triggerCatapultTest,
  triggerPlayerJump,
  updateSelectedPlatformMiddleKeyframe,
  updateVisualFeedback,
  type GameWorldState,
  type Vec2,
} from './core/physicsSim'
import { DevToolsInspector } from './ui/DevToolsInspector'
import { CyberCanvas } from './visuals/CyberCanvas'

export function App() {
  const worldRef = useRef<GameWorldState>(createInitialWorld())
  const [snapshot, setSnapshot] = useState<GameWorldState>(() => structuredClone(worldRef.current))
  const pauseLatchRef = useRef(false)

  useEffect(() => {
    let rafId = 0
    let lastTime = performance.now()
    let accumulator = 0
    let hudTimer = 0

    const loop = (now: number) => {
      const world = worldRef.current
      const rawDt = Math.min((now - lastTime) / 1000, 0.05)
      lastTime = now

      // Mirror Unity: scaled delta time stepped in FixedUpdate intervals (0.02 * timeScale)
      accumulator += rawDt * world.timeScale
      const stepDt = world.fixedDeltaTime
      let steps = 0
      while (accumulator >= stepDt && steps < 8) {
        stepFixedPhysics(world)
        accumulator -= stepDt
        steps++
      }

      // Phase 4: Unscaled camera shake & impact ring update
      updateVisualFeedback(world, rawDt)

      hudTimer += rawDt
      if (hudTimer >= 0.06) {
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
      const world = worldRef.current
      if (e.code === 'Space') {
        e.preventDefault()
        if (!world.isTacticalPause) {
          setTacticalPause(world, true)
          setSnapshot(structuredClone(world))
        }
      } else if (e.code === 'KeyW' || e.code === 'ArrowUp') {
        e.preventDefault()
        if (triggerPlayerJump(world)) {
          setSnapshot(structuredClone(world))
        }
      } else if (e.code === 'KeyR') {
        respawnPlayer(world)
        setSnapshot(structuredClone(world))
      }
    }

    const onKeyUp = (e: KeyboardEvent) => {
      if (e.code === 'Space') {
        e.preventDefault()
        const world = worldRef.current
        if (!pauseLatchRef.current) {
          setTacticalPause(world, false)
          setSnapshot(structuredClone(world))
        }
      }
    }

    window.addEventListener('keydown', onKeyDown)
    window.addEventListener('keyup', onKeyUp)
    return () => {
      window.removeEventListener('keydown', onKeyDown)
      window.removeEventListener('keyup', onKeyUp)
    }
  }, [])

  const handleCanvasClickWorld = (worldPoint: Vec2) => {
    const world = worldRef.current
    raycastPickPlatform(world, worldPoint)
    setSnapshot(structuredClone(world))
  }

  const handleTogglePauseButton = () => {
    const world = worldRef.current
    const next = !world.isTacticalPause
    pauseLatchRef.current = next
    setTacticalPause(world, next)
    setSnapshot(structuredClone(world))
  }

  const handleJumpButton = () => {
    const world = worldRef.current
    triggerPlayerJump(world)
    setSnapshot(structuredClone(world))
  }

  const handleRespawnButton = () => {
    const world = worldRef.current
    respawnPlayer(world)
    setSnapshot(structuredClone(world))
  }

  const handleTestImpactButton = () => {
    const world = worldRef.current
    pauseLatchRef.current = false
    triggerCatapultTest(world)
    setSnapshot(structuredClone(world))
  }

  const handleSelectFromHierarchy = (id: string | null) => {
    const world = worldRef.current
    if (!world.isTacticalPause) {
      pauseLatchRef.current = true
      setTacticalPause(world, true)
    }
    selectPlatformById(world, id)
    setSnapshot(structuredClone(world))
  }

  const handleMiddleKeyframeChange = (time: number, value: number) => {
    const world = worldRef.current
    updateSelectedPlatformMiddleKeyframe(world, time, value)
    setSnapshot(structuredClone(world))
  }

  return (
    <div className="editor-shell">
      <header className="editor-topbar">
        <div className="brand">
          <span className="badge">URP 2D // CYBER-DEVTOOLS</span>
          <h1>CURVE_KINETIC // PHASE 1–4 LIVE SANDBOX</h1>
        </div>
        <div className="controls-hint">
          <span>
            <kbd>W</kbd>/<kbd>↑</kbd> Jump (Impulse)
          </span>
          <span>
            Hold <kbd>SPACE</kbd> Tactical Pause (0.05x)
          </span>
          <span>
            <kbd>LMB</kbd> in Pause: Raycast Pick / Deselect
          </span>
          <span>
            <kbd>R</kbd> Respawn
          </span>
        </div>
      </header>

      <main className="editor-workspace">
        <div className="viewport-pane">
          <div className="pane-tabbar">
            <span className="tab active"># Scene // 2D Physics Runtime</span>
            <span className="tab-meta">
              Unity Mirror: Player + CurvePlatform + GameManager + CurveEditorUI + Trail + Shake
            </span>
          </div>
          <CyberCanvas worldRef={worldRef} onCanvasClickWorld={handleCanvasClickWorld} />
        </div>

        <DevToolsInspector
          snapshot={snapshot}
          onTogglePauseButton={handleTogglePauseButton}
          onJumpButton={handleJumpButton}
          onRespawnButton={handleRespawnButton}
          onTestImpactButton={handleTestImpactButton}
          onSelectPlatformFromHierarchy={handleSelectFromHierarchy}
          onMiddleKeyframeChange={handleMiddleKeyframeChange}
        />
      </main>
    </div>
  )
}

export default App
