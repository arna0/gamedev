import { useEffect, useRef } from 'react'
import type { KineticShadowWorld } from './physics'

interface SilhouetteCanvasProps {
  worldRef: React.RefObject<KineticShadowWorld>
}

export function SilhouetteCanvas({ worldRef }: SilhouetteCanvasProps) {
  const canvasRef = useRef<HTMLCanvasElement | null>(null)

  useEffect(() => {
    let rafId = 0
    const render = () => {
      const canvas = canvasRef.current
      const world = worldRef.current
      if (canvas && world) {
        const ctx = canvas.getContext('2d')
        if (ctx) {
          drawLimboCyberScene(ctx, canvas.width, canvas.height, world)
        }
      }
      rafId = requestAnimationFrame(render)
    }
    rafId = requestAnimationFrame(render)
    return () => cancelAnimationFrame(rafId)
  }, [worldRef])

  return (
    <canvas
      ref={canvasRef}
      width={960}
      height={480}
      className="ks-canvas"
      data-testid="ks-scene-canvas"
    />
  )
}

function drawLimboCyberScene(
  ctx: CanvasRenderingContext2D,
  w: number,
  h: number,
  world: KineticShadowWorld,
) {
  const toScreen = (wx: number, wy: number) => ({
    x: (wx / world.worldWidth) * w,
    y: h - (wy / world.worldHeight) * h,
  })
  const sx = w / world.worldWidth
  const sy = h / world.worldHeight

  // 1. Limbo-inspired monochromatic volumetric light gradient
  const bgGrad = ctx.createRadialGradient(w * 0.28, h * 0.14, 15, w * 0.42, h * 0.5, w * 0.88)
  bgGrad.addColorStop(0, '#E2E6EC')
  bgGrad.addColorStop(0.28, '#959DA8')
  bgGrad.addColorStop(0.62, '#343A42')
  bgGrad.addColorStop(1, '#090B0E')
  ctx.fillStyle = bgGrad
  ctx.fillRect(0, 0, w, h)

  // 2. Towering distant cyberpunk megastructures faded into mist
  const towers = [
    { x: 0.06, w: 0.07, h: 0.72 },
    { x: 0.16, w: 0.05, h: 0.84 },
    { x: 0.29, w: 0.09, h: 0.68 },
    { x: 0.44, w: 0.06, h: 0.91 },
    { x: 0.55, w: 0.11, h: 0.77 },
    { x: 0.71, w: 0.07, h: 0.86 },
    { x: 0.84, w: 0.1, h: 0.74 },
  ]
  ctx.fillStyle = 'rgba(18, 22, 28, 0.32)'
  for (const t of towers) {
    const tx = t.x * w
    const tw = t.w * w
    const th = t.h * h
    ctx.fillRect(tx, h - th, tw, th)
    // Antenna spire
    ctx.fillRect(tx + tw * 0.48, h - th - 26, 2, 26)
  }

  // Subtle distant neon red beacon dots on megastructures
  ctx.fillStyle = 'rgba(255, 42, 60, 0.7)'
  ctx.fillRect(0.16 * w + 0.025 * w - 1, h - 0.84 * h - 28, 3, 3)
  ctx.fillRect(0.44 * w + 0.03 * w - 1, h - 0.91 * h - 28, 3, 3)
  ctx.fillRect(0.71 * w + 0.035 * w - 1, h - 0.86 * h - 28, 3, 3)

  // Diagonal volumetric light shafts (Limbo cave-beam homage)
  ctx.save()
  const beamGrad = ctx.createLinearGradient(w * 0.2, 0, w * 0.55, h)
  beamGrad.addColorStop(0, 'rgba(255, 255, 255, 0.22)')
  beamGrad.addColorStop(1, 'rgba(255, 255, 255, 0.0)')
  ctx.fillStyle = beamGrad
  ctx.beginPath()
  ctx.moveTo(w * 0.14, 0)
  ctx.lineTo(w * 0.36, 0)
  ctx.lineTo(w * 0.68, h)
  ctx.lineTo(w * 0.35, h)
  ctx.closePath()
  ctx.fill()
  ctx.restore()

  // 3. Monochromatic Cyberpunk Rain
  ctx.strokeStyle = 'rgba(226, 232, 240, 0.22)'
  ctx.lineWidth = 1
  for (const drop of world.rain) {
    const p = toScreen(drop.x, drop.y)
    ctx.globalAlpha = drop.alpha
    ctx.beginPath()
    ctx.moveTo(p.x, p.y)
    ctx.lineTo(p.x - drop.len * 10, p.y + drop.len * 36)
    ctx.stroke()
  }
  ctx.globalAlpha = 1

  // 4. Dash Afterimages (Sharp Cyan Cybernetic Accent)
  for (const img of world.afterimages) {
    const pos = toScreen(img.x, img.y)
    const pw = world.player.width * sx
    const ph = world.player.height * sy
    ctx.save()
    ctx.globalAlpha = img.alpha * 0.65
    ctx.fillStyle = '#00F0FF'
    ctx.shadowColor = '#00F0FF'
    ctx.shadowBlur = 12
    drawOperativeSilhouette(ctx, pos.x, pos.y, pw, ph, img.facing, true)
    ctx.restore()
  }

  // 5. Blast Shockwave Ring (Sharp Neon Red Accent)
  if (world.blastRing) {
    const bc = toScreen(world.blastRing.x, world.blastRing.y)
    ctx.save()
    ctx.strokeStyle = `rgba(255, 42, 60, ${world.blastRing.alpha.toFixed(2)})`
    ctx.shadowColor = '#FF2A3C'
    ctx.shadowBlur = 14
    ctx.lineWidth = 2.5
    ctx.beginPath()
    ctx.arc(bc.x, bc.y, world.blastRing.radius * sx, 0, Math.PI * 2)
    ctx.stroke()
    ctx.restore()
  }

  // 6. Sparks (Cyan wall-slide / Dash & Red Blast)
  for (const sp of world.sparks) {
    const p = toScreen(sp.x, sp.y)
    ctx.save()
    ctx.globalAlpha = sp.alpha
    ctx.fillStyle = sp.color
    ctx.shadowColor = sp.color
    ctx.shadowBlur = 8
    ctx.fillRect(p.x - 1.5, p.y - 1.5, 3, 3)
    ctx.restore()
  }

  // 7. PURE SOLID BLACK (#000000) Foreground Level Silhouettes
  ctx.fillStyle = '#000000'
  for (const b of world.blocks) {
    const c = toScreen(b.x, b.y)
    const bw = b.width * sx
    const bh = b.height * sy
    ctx.fillRect(c.x - bw / 2, c.y - bh / 2, bw, bh)
  }

  // 8. PURE SOLID BLACK (#000000) Cybernetic Operative Silhouette + Glowing Cyan Eyes
  const p = world.player
  const pc = toScreen(p.x, p.y)
  const pw = p.width * sx
  const ph = p.height * sy

  ctx.save()
  ctx.fillStyle = '#000000'
  drawOperativeSilhouette(ctx, pc.x, pc.y, pw, ph, p.facing, p.state === 'DASHING')

  // Glowing Cyan Cybernetic Visor/Eyes (Limbo white eyes reimagined as Cyberpunk cyan)
  const eyeX = pc.x + p.facing * (pw * 0.16)
  const eyeY = pc.y - ph * 0.3
  ctx.fillStyle = p.state === 'DASHING' ? '#FF2A3C' : '#00F0FF'
  ctx.shadowColor = p.state === 'DASHING' ? '#FF2A3C' : '#00F0FF'
  ctx.shadowBlur = 10
  ctx.fillRect(eyeX - 3, eyeY - 1.5, 6, 2.5)
  ctx.restore()

  // Low-lying atmospheric mist band across the floor
  const mistGrad = ctx.createLinearGradient(0, h * 0.72, 0, h)
  mistGrad.addColorStop(0, 'rgba(180, 190, 204, 0)')
  mistGrad.addColorStop(0.65, 'rgba(140, 150, 165, 0.12)')
  mistGrad.addColorStop(1, 'rgba(0, 0, 0, 0.65)')
  ctx.fillStyle = mistGrad
  ctx.fillRect(0, h * 0.72, w, h * 0.28)

  // Minimalist Diegetic Top-Left State Tag
  ctx.fillStyle = 'rgba(0, 0, 0, 0.72)'
  ctx.fillRect(14, 14, 210, 26)
  ctx.strokeStyle = p.state === 'DASHING' ? '#00F0FF' : p.state === 'WALLSLIDING' ? '#FF2A3C' : '#475569'
  ctx.lineWidth = 1
  ctx.strokeRect(14, 14, 210, 26)
  ctx.fillStyle = p.state === 'DASHING' ? '#00F0FF' : '#F8FAFC'
  ctx.font = '11px ui-monospace, Consolas, monospace'
  ctx.fillText(`STATE // ${p.state}`, 24, 31)
}

function drawOperativeSilhouette(
  ctx: CanvasRenderingContext2D,
  cx: number,
  cy: number,
  w: number,
  h: number,
  facing: number,
  isDashing: boolean,
) {
  const lean = isDashing ? facing * 7 : 0
  // Head
  ctx.beginPath()
  ctx.arc(cx + lean * 0.6, cy - h * 0.32, w * 0.34, 0, Math.PI * 2)
  ctx.fill()

  // Torso (trenchcoat silhouette)
  ctx.beginPath()
  ctx.moveTo(cx - w * 0.34 + lean * 0.3, cy - h * 0.14)
  ctx.lineTo(cx + w * 0.34 + lean * 0.5, cy - h * 0.14)
  ctx.lineTo(cx + w * 0.44 - lean * 0.3, cy + h * 0.24)
  ctx.lineTo(cx - w * 0.44 - lean * 0.5, cy + h * 0.24)
  ctx.closePath()
  ctx.fill()

  // Legs
  ctx.fillRect(cx - w * 0.28 - lean * 0.2, cy + h * 0.2, w * 0.2, h * 0.3)
  ctx.fillRect(cx + w * 0.08 + lean * 0.2, cy + h * 0.2, w * 0.2, h * 0.3)
}
