import { useEffect, useRef } from 'react'
import { getEquippedWeapon, type KineticShadowWorld, type Vec2 } from './physics'

interface SilhouetteCanvasProps {
  worldRef: React.RefObject<KineticShadowWorld>
  onMouseMoveWorld: (worldPoint: Vec2) => void
  onMouseDownFire: (worldPoint: Vec2) => void
}

export function SilhouetteCanvas({
  worldRef,
  onMouseMoveWorld,
  onMouseDownFire,
}: SilhouetteCanvasProps) {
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

  const eventToWorld = (e: React.MouseEvent<HTMLCanvasElement>): Vec2 | null => {
    const canvas = canvasRef.current
    const world = worldRef.current
    if (!canvas || !world) return null
    const rect = canvas.getBoundingClientRect()
    const px = ((e.clientX - rect.left) / rect.width) * canvas.width
    const py = ((e.clientY - rect.top) / rect.height) * canvas.height
    return {
      x: (px / canvas.width) * world.worldWidth,
      y: ((canvas.height - py) / canvas.height) * world.worldHeight,
    }
  }

  return (
    <canvas
      ref={canvasRef}
      width={960}
      height={480}
      className="ks-canvas ks-crosshair"
      data-testid="ks-scene-canvas"
      onMouseMove={(e) => {
        const pt = eventToWorld(e)
        if (pt) onMouseMoveWorld(pt)
      }}
      onMouseDown={(e) => {
        if (e.button !== 0) return
        const pt = eventToWorld(e)
        if (pt) onMouseDownFire(pt)
      }}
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

  // 1. Limbo-inspired monochromatic atmospheric fog gradient
  const bgGrad = ctx.createRadialGradient(w * 0.28, h * 0.14, 15, w * 0.42, h * 0.5, w * 0.88)
  bgGrad.addColorStop(0, '#E2E6EC')
  bgGrad.addColorStop(0.28, '#959DA8')
  bgGrad.addColorStop(0.62, '#343A42')
  bgGrad.addColorStop(1, '#090B0E')
  ctx.fillStyle = bgGrad
  ctx.fillRect(0, 0, w, h)

  // 2. Distant towering cyberpunk megastructures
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
    ctx.fillRect(tx + tw * 0.48, h - th - 26, 2, 26)
  }

  ctx.fillStyle = 'rgba(255, 42, 60, 0.75)'
  ctx.fillRect(0.16 * w + 0.025 * w - 1, h - 0.84 * h - 28, 3, 3)
  ctx.fillRect(0.44 * w + 0.03 * w - 1, h - 0.91 * h - 28, 3, 3)
  ctx.fillRect(0.71 * w + 0.035 * w - 1, h - 0.86 * h - 28, 3, 3)

  // Diagonal volumetric light shaft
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

  // 3. Monochromatic Rain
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

  // 4. Grav-Tether SpringJoint2D Black-Hole Singularities (Sharp Neon Cyan)
  for (const sing of world.singularities) {
    const sc = toScreen(sing.x, sing.y)
    const radPx = sing.radius * sx
    const pulse = 0.85 + Math.sin(performance.now() * 0.015) * 0.15
    const fade = Math.min(1, sing.remaining / 0.5)

    // Outer vortex gravity field ring
    ctx.save()
    ctx.globalAlpha = fade * 0.35
    ctx.strokeStyle = '#00F0FF'
    ctx.setLineDash([6, 6])
    ctx.lineWidth = 1.5
    ctx.beginPath()
    ctx.arc(sc.x, sc.y, radPx, 0, Math.PI * 2)
    ctx.stroke()
    ctx.setLineDash([])

    // SpringJoint2D tether beams to each pulled dynamic body
    ctx.globalAlpha = fade * 0.85
    ctx.strokeStyle = '#00F0FF'
    ctx.shadowColor = '#00F0FF'
    ctx.shadowBlur = 10
    ctx.lineWidth = 2
    for (const tid of sing.tetheredIds) {
      const tgt = world.dynamicTargets.find((t) => t.id === tid)
      if (!tgt) continue
      const tc = toScreen(tgt.x, tgt.y)
      ctx.beginPath()
      ctx.moveTo(sc.x, sc.y)
      ctx.lineTo(tc.x, tc.y)
      ctx.stroke()
    }

    // Black-hole event horizon core
    ctx.globalAlpha = fade
    ctx.fillStyle = '#000000'
    ctx.strokeStyle = '#00F0FF'
    ctx.lineWidth = 2.5
    ctx.beginPath()
    ctx.arc(sc.x, sc.y, 13 * pulse, 0, Math.PI * 2)
    ctx.fill()
    ctx.stroke()
    ctx.restore()
  }

  // 5. Dash Afterimages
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

  // 6. Blast / Singularity Shockwave Ring
  if (world.blastRing) {
    const bc = toScreen(world.blastRing.x, world.blastRing.y)
    ctx.save()
    ctx.globalAlpha = world.blastRing.alpha
    ctx.strokeStyle = world.blastRing.color
    ctx.shadowColor = world.blastRing.color
    ctx.shadowBlur = 14
    ctx.lineWidth = 2.5
    ctx.beginPath()
    ctx.arc(bc.x, bc.y, world.blastRing.radius * sx, 0, Math.PI * 2)
    ctx.stroke()
    ctx.restore()
  }

  // 7. Sparks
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

  // 8. Projectiles & Glowing Neon Bullet Trails (Red Handcannon / Cyan Grav-Rifle)
  for (const proj of world.projectiles) {
    const color = proj.weapon === 'handcannon' ? '#FF2A3C' : '#00F0FF'
    ctx.save()
    ctx.strokeStyle = color
    ctx.shadowColor = color
    ctx.shadowBlur = 16
    ctx.lineWidth = proj.weapon === 'handcannon' ? 4 : 3
    ctx.lineCap = 'round'
    if (proj.trail.length > 1) {
      ctx.beginPath()
      proj.trail.forEach((pt, idx) => {
        const sp = toScreen(pt.x, pt.y)
        if (idx === 0) ctx.moveTo(sp.x, sp.y)
        else ctx.lineTo(sp.x, sp.y)
      })
      ctx.stroke()
    }
    const head = toScreen(proj.x, proj.y)
    ctx.fillStyle = '#FFFFFF'
    ctx.beginPath()
    ctx.arc(head.x, head.y, proj.weapon === 'handcannon' ? 4 : 3.5, 0, Math.PI * 2)
    ctx.fill()
    ctx.restore()
  }

  // 9. PURE SOLID BLACK (#000000) Static Foreground Level Silhouettes
  ctx.fillStyle = '#000000'
  for (const b of world.blocks) {
    const c = toScreen(b.x, b.y)
    const bw = b.width * sx
    const bh = b.height * sy
    ctx.fillRect(c.x - bw / 2, c.y - bh / 2, bw, bh)
  }

  // 10. PURE SOLID BLACK (#000000) Dynamic Targets (Enemy Sentinels & Physics Crates)
  for (const tgt of world.dynamicTargets) {
    const tc = toScreen(tgt.x, tgt.y)
    const tw = tgt.width * sx
    const th = tgt.height * sy
    ctx.save()
    ctx.translate(tc.x, tc.y)
    ctx.rotate(-tgt.angle)
    ctx.fillStyle = '#000000'

    if (tgt.kind === 'crate') {
      ctx.fillRect(-tw / 2, -th / 2, tw, th)
      ctx.strokeStyle = 'rgba(148, 163, 184, 0.25)'
      ctx.lineWidth = 1
      ctx.strokeRect(-tw / 2 + 2, -th / 2 + 2, tw - 4, th - 4)
    } else {
      // Enemy Sentinel pure black silhouette + glowing red cybernetic eye
      ctx.beginPath()
      ctx.arc(0, -th * 0.34, tw * 0.34, 0, Math.PI * 2)
      ctx.fill()
      ctx.fillRect(-tw * 0.36, -th * 0.16, tw * 0.72, th * 0.44)
      ctx.fillRect(-tw * 0.3, th * 0.24, tw * 0.2, th * 0.26)
      ctx.fillRect(tw * 0.1, th * 0.24, tw * 0.2, th * 0.26)

      ctx.fillStyle = '#FF2A3C'
      ctx.shadowColor = '#FF2A3C'
      ctx.shadowBlur = 10
      ctx.fillRect(-tw * 0.2, -th * 0.36, 5, 2.5)
    }
    ctx.restore()
  }

  // 11. Aim Laser Sightline & Crosshair
  const p = world.player
  const pc = toScreen(p.x, p.y)
  const equipped = getEquippedWeapon(world)
  const laserColor = equipped.kind === 'handcannon' ? 'rgba(255, 42, 60, 0.42)' : 'rgba(0, 240, 255, 0.45)'
  const aimEnd = toScreen(
    p.x + world.weapons.aimDir.x * 5.2,
    p.y + world.weapons.aimDir.y * 5.2,
  )

  ctx.save()
  ctx.strokeStyle = laserColor
  ctx.setLineDash([4, 4])
  ctx.lineWidth = 1.2
  ctx.beginPath()
  ctx.moveTo(pc.x, pc.y - 4)
  ctx.lineTo(aimEnd.x, aimEnd.y)
  ctx.stroke()
  ctx.restore()

  // 12. PURE SOLID BLACK (#000000) Operative Silhouette + Cyberware Auras + Weapon Barrel
  const pw = p.width * sx
  const ph = p.height * sy
  ctx.save()

  // Phase 3 Cyberware Visual Accents:
  // - Density Anchor: heavy amber downward gravity cone
  if (world.cyberware.isAnchored) {
    ctx.save()
    ctx.strokeStyle = '#FFB800'
    ctx.shadowColor = '#FFB800'
    ctx.shadowBlur = 18
    ctx.lineWidth = 2.5
    ctx.beginPath()
    ctx.moveTo(pc.x - pw * 0.9, pc.y - ph * 0.65)
    ctx.lineTo(pc.x, pc.y + ph * 0.85)
    ctx.lineTo(pc.x + pw * 0.9, pc.y - ph * 0.65)
    ctx.stroke()
    ctx.restore()
  }

  // - Momentum Capacitor: pulsing violet energy ring proportional to charge
  if (world.cyberware.capacitorStored > 0.1) {
    const pct = world.cyberware.capacitorStored / world.cyberware.capacitorMax
    ctx.save()
    ctx.strokeStyle = '#C084FC'
    ctx.shadowColor = '#C084FC'
    ctx.shadowBlur = 14
    ctx.lineWidth = 2
    ctx.beginPath()
    ctx.arc(pc.x, pc.y, Math.max(pw, ph) * 0.62, -Math.PI / 2, -Math.PI / 2 + Math.PI * 2 * pct)
    ctx.stroke()
    ctx.restore()
  }

  // - Frictionless Chassis: razor-sharp glowing cyan wireframe shell
  if (world.cyberware.frictionlessActive) {
    ctx.save()
    ctx.strokeStyle = '#00F0FF'
    ctx.shadowColor = '#00F0FF'
    ctx.shadowBlur = 16
    ctx.lineWidth = 2
    ctx.strokeRect(pc.x - pw * 0.58, pc.y - ph * 0.56, pw * 1.16, ph * 1.12)
    ctx.restore()
  }

  ctx.fillStyle = '#000000'
  drawOperativeSilhouette(ctx, pc.x, pc.y, pw, ph, p.facing, p.state === 'DASHING')

  // Weapon silhouette rotated along AimDirection
  ctx.save()
  ctx.translate(pc.x, pc.y - 4)
  ctx.rotate(Math.atan2(-world.weapons.aimDir.y, world.weapons.aimDir.x))
  ctx.fillStyle = '#000000'
  ctx.fillRect(2, -3, equipped.kind === 'handcannon' ? 18 : 24, 5)
  ctx.fillStyle = equipped.kind === 'handcannon' ? '#FF2A3C' : '#00F0FF'
  ctx.shadowColor = ctx.fillStyle
  ctx.shadowBlur = 8
  ctx.fillRect(equipped.kind === 'handcannon' ? 16 : 20, -2, 4, 3)
  ctx.restore()

  // Glowing Cyan/Amber/Violet Visor
  const eyeX = pc.x + p.facing * (pw * 0.16)
  const eyeY = pc.y - ph * 0.3
  ctx.fillStyle = world.cyberware.isAnchored
    ? '#FFB800'
    : p.state === 'DASHING'
      ? '#FF2A3C'
      : world.cyberware.capacitorStored > 0.1
        ? '#C084FC'
        : '#00F0FF'
  ctx.shadowColor = ctx.fillStyle
  ctx.shadowBlur = 10
  ctx.fillRect(eyeX - 3, eyeY - 1.5, 6, 2.5)
  ctx.restore()

  // Low-lying atmospheric floor mist
  const mistGrad = ctx.createLinearGradient(0, h * 0.72, 0, h)
  mistGrad.addColorStop(0, 'rgba(180, 190, 204, 0)')
  mistGrad.addColorStop(0.65, 'rgba(140, 150, 165, 0.12)')
  mistGrad.addColorStop(1, 'rgba(0, 0, 0, 0.65)')
  ctx.fillStyle = mistGrad
  ctx.fillRect(0, h * 0.72, w, h * 0.28)

  // Diegetic Top-Left Weapon & State Strip
  ctx.fillStyle = 'rgba(0, 0, 0, 0.75)'
  ctx.fillRect(14, 14, 310, 26)
  ctx.strokeStyle = equipped.kind === 'handcannon' ? '#FF2A3C' : '#00F0FF'
  ctx.lineWidth = 1
  ctx.strokeRect(14, 14, 310, 26)
  ctx.fillStyle = '#F8FAFC'
  ctx.font = '11px ui-monospace, Consolas, monospace'
  ctx.fillText(
    `${equipped.name.toUpperCase()} [${equipped.ammo}/${equipped.maxAmmo}] // ${p.state}`,
    24,
    31,
  )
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
  ctx.beginPath()
  ctx.arc(cx + lean * 0.6, cy - h * 0.32, w * 0.34, 0, Math.PI * 2)
  ctx.fill()

  ctx.beginPath()
  ctx.moveTo(cx - w * 0.34 + lean * 0.3, cy - h * 0.14)
  ctx.lineTo(cx + w * 0.34 + lean * 0.5, cy - h * 0.14)
  ctx.lineTo(cx + w * 0.44 - lean * 0.3, cy + h * 0.24)
  ctx.lineTo(cx - w * 0.44 - lean * 0.5, cy + h * 0.24)
  ctx.closePath()
  ctx.fill()

  ctx.fillRect(cx - w * 0.28 - lean * 0.2, cy + h * 0.2, w * 0.2, h * 0.3)
  ctx.fillRect(cx + w * 0.08 + lean * 0.2, cy + h * 0.2, w * 0.2, h * 0.3)
}
