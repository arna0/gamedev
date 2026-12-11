import { useEffect, useRef } from 'react'
import type { GameWorldState, Vec2 } from '../core/physicsSim'

interface CyberCanvasProps {
  worldRef: React.RefObject<GameWorldState>
  onCanvasClickWorld: (worldPoint: Vec2) => void
}

const NEON_GREEN = '#39FF14'

export function CyberCanvas({ worldRef, onCanvasClickWorld }: CyberCanvasProps) {
  const canvasRef = useRef<HTMLCanvasElement | null>(null)

  useEffect(() => {
    let rafId = 0

    const render = () => {
      const canvas = canvasRef.current
      const world = worldRef.current
      if (canvas && world) {
        const ctx = canvas.getContext('2d')
        if (ctx) {
          drawScene(ctx, canvas.width, canvas.height, world)
        }
      }
      rafId = requestAnimationFrame(render)
    }

    rafId = requestAnimationFrame(render)
    return () => cancelAnimationFrame(rafId)
  }, [worldRef])

  const handleClick = (e: React.MouseEvent<HTMLCanvasElement>) => {
    const canvas = canvasRef.current
    const world = worldRef.current
    if (!canvas || !world) return

    const rect = canvas.getBoundingClientRect()
    const px = ((e.clientX - rect.left) / rect.width) * canvas.width
    const py = ((e.clientY - rect.top) / rect.height) * canvas.height

    const worldX = (px / canvas.width) * world.worldWidth
    const worldY = ((canvas.height - py) / canvas.height) * world.worldHeight
    onCanvasClickWorld({ x: worldX, y: worldY })
  }

  return (
    <canvas
      ref={canvasRef}
      width={960}
      height={480}
      onClick={handleClick}
      className="cyber-canvas"
      data-testid="scene-canvas"
    />
  )
}

function drawScene(
  ctx: CanvasRenderingContext2D,
  width: number,
  height: number,
  world: GameWorldState,
) {
  const toScreen = (wx: number, wy: number) => ({
    x: (wx / world.worldWidth) * width,
    y: height - (wy / world.worldHeight) * height,
  })
  const scaleX = width / world.worldWidth
  const scaleY = height / world.worldHeight

  // Background
  ctx.fillStyle = world.isTacticalPause ? '#071316' : '#090B10'
  ctx.fillRect(0, 0, width, height)

  // Unity Scene View Wireframe Grid
  ctx.strokeStyle = world.isTacticalPause ? 'rgba(57, 255, 20, 0.12)' : 'rgba(0, 229, 255, 0.08)'
  ctx.lineWidth = 1
  for (let gx = 0; gx <= world.worldWidth; gx++) {
    const x = gx * scaleX
    ctx.beginPath()
    ctx.moveTo(x, 0)
    ctx.lineTo(x, height)
    ctx.stroke()
  }
  for (let gy = 0; gy <= world.worldHeight; gy++) {
    const y = gy * scaleY
    ctx.beginPath()
    ctx.moveTo(0, y)
    ctx.lineTo(width, y)
    ctx.stroke()
  }

  // Static Geometry
  for (const box of world.staticGeometry) {
    const c = toScreen(box.x, box.y)
    const w = box.width * scaleX
    const h = box.height * scaleY
    ctx.fillStyle = 'rgba(30, 41, 59, 0.7)'
    ctx.strokeStyle = '#334155'
    ctx.lineWidth = 1.5
    ctx.fillRect(c.x - w / 2, c.y - h / 2, w, h)
    ctx.strokeRect(c.x - w / 2, c.y - h / 2, w, h)
  }

  // CurvePlatforms: trajectory rails + kinematic collider box + velocity vector
  for (const plat of world.platforms) {
    const isSelected = world.selectedPlatformId === plat.id
    const color = isSelected ? NEON_GREEN : plat.baseColor

    const s0 = toScreen(plat.startPoint.x, plat.startPoint.y)
    const s1 = toScreen(plat.endPoint.x, plat.endPoint.y)

    // Dashed trajectory rail
    ctx.save()
    ctx.setLineDash([5, 5])
    ctx.strokeStyle = isSelected ? 'rgba(57, 255, 20, 0.65)' : 'rgba(148, 163, 184, 0.35)'
    ctx.lineWidth = 1.5
    ctx.beginPath()
    ctx.moveTo(s0.x, s0.y)
    ctx.lineTo(s1.x, s1.y)
    ctx.stroke()
    ctx.restore()

    // Endpoint markers
    ctx.fillStyle = color
    ctx.fillRect(s0.x - 3, s0.y - 3, 6, 6)
    ctx.fillRect(s1.x - 3, s1.y - 3, 6, 6)

    // Platform box
    const c = toScreen(plat.position.x, plat.position.y)
    const w = plat.width * scaleX
    const h = plat.height * scaleY

    ctx.save()
    ctx.shadowColor = color
    ctx.shadowBlur = isSelected ? 18 : 8
    ctx.fillStyle = isSelected ? 'rgba(57, 255, 20, 0.28)' : 'rgba(15, 23, 42, 0.85)'
    ctx.strokeStyle = color
    ctx.lineWidth = isSelected ? 2.5 : 1.75
    ctx.fillRect(c.x - w / 2, c.y - h / 2, w, h)
    ctx.strokeRect(c.x - w / 2, c.y - h / 2, w, h)
    ctx.restore()

    // Velocity vector arrow
    const vxPx = plat.velocity.x * 10
    const vyPx = -plat.velocity.y * 10
    if (Math.hypot(vxPx, vyPx) > 2) {
      ctx.strokeStyle = color
      ctx.lineWidth = 1.5
      ctx.beginPath()
      ctx.moveTo(c.x, c.y)
      ctx.lineTo(c.x + vxPx, c.y + vyPx)
      ctx.stroke()
    }

    // Platform label
    ctx.fillStyle = color
    ctx.font = '11px ui-monospace, Consolas, monospace'
    ctx.fillText(isSelected ? `[SELECTED] ${plat.name}` : plat.name, c.x - w / 2, c.y - h / 2 - 6)
  }

  // Player Kinetic Trail
  const player = world.player
  if (player.trail.length > 1) {
    ctx.strokeStyle = 'rgba(0, 229, 255, 0.45)'
    ctx.lineWidth = 2
    ctx.beginPath()
    player.trail.forEach((pt, idx) => {
      const sp = toScreen(pt.x, pt.y)
      if (idx === 0) ctx.moveTo(sp.x, sp.y)
      else ctx.lineTo(sp.x, sp.y)
    })
    ctx.stroke()
  }

  // Player Dynamic Rigidbody2D Box
  const pc = toScreen(player.position.x, player.position.y)
  const pw = player.width * scaleX
  const ph = player.height * scaleY

  ctx.save()
  ctx.shadowColor = '#FFFFFF'
  ctx.shadowBlur = 10
  ctx.fillStyle = 'rgba(248, 250, 252, 0.16)'
  ctx.strokeStyle = '#F8FAFC'
  ctx.lineWidth = 2
  ctx.fillRect(pc.x - pw / 2, pc.y - ph / 2, pw, ph)
  ctx.strokeRect(pc.x - pw / 2, pc.y - ph / 2, pw, ph)
  ctx.restore()

  // Tactical Pause HUD Overlay Frame
  if (world.isTacticalPause) {
    ctx.strokeStyle = NEON_GREEN
    ctx.lineWidth = 3
    ctx.strokeRect(2, 2, width - 4, height - 4)

    ctx.fillStyle = 'rgba(57, 255, 20, 0.14)'
    ctx.fillRect(14, 14, 340, 30)
    ctx.fillStyle = NEON_GREEN
    ctx.font = 'bold 12px ui-monospace, Consolas, monospace'
    ctx.fillText('● TACTICAL PAUSE (0.05x) — CLICK PLATFORM TO PICK', 24, 33)
  } else {
    ctx.fillStyle = 'rgba(0, 229, 255, 0.12)'
    ctx.fillRect(14, 14, 245, 28)
    ctx.fillStyle = '#00E5FF'
    ctx.font = '12px ui-monospace, Consolas, monospace'
    ctx.fillText('▶ RUNTIME 1.00x (fixedDt: 0.020s)', 24, 32)
  }
}
