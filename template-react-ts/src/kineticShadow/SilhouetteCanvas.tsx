import { useEffect, useRef } from 'react'
import { getEquippedWeapon, type KineticShadowWorld, type Vec2 } from './physics'

interface SilhouetteCanvasProps {
  worldRef: React.RefObject<KineticShadowWorld>
  rainEnabled: boolean
  onMouseMoveWorld: (worldPoint: Vec2) => void
  onMouseDownFire: (worldPoint: Vec2) => void
}

export function SilhouetteCanvas({
  worldRef,
  rainEnabled,
  onMouseMoveWorld,
  onMouseDownFire,
}: SilhouetteCanvasProps) {
  const canvasRef = useRef<HTMLCanvasElement | null>(null)
  const rainEnabledRef = useRef(rainEnabled)
  rainEnabledRef.current = rainEnabled

  useEffect(() => {
    const canvas = canvasRef.current
    if (!canvas) return

    const resize = () => {
      const dpr = Math.min(window.devicePixelRatio || 1, 2)
      canvas.width = Math.max(1, Math.floor(window.innerWidth * dpr))
      canvas.height = Math.max(1, Math.floor(window.innerHeight * dpr))
    }

    resize()
    window.addEventListener('resize', resize)

    let rafId = 0
    const render = () => {
      const world = worldRef.current
      if (world) {
        const ctx = canvas.getContext('2d')
        if (ctx) {
          drawFullscreenGame(ctx, canvas.width, canvas.height, world, rainEnabledRef.current)
        }
      }
      rafId = requestAnimationFrame(render)
    }

    rafId = requestAnimationFrame(render)
    return () => {
      cancelAnimationFrame(rafId)
      window.removeEventListener('resize', resize)
    }
  }, [worldRef])

  const eventToWorld = (e: React.MouseEvent<HTMLCanvasElement>): Vec2 | null => {
    const canvas = canvasRef.current
    const world = worldRef.current
    if (!canvas || !world) return null
    const rect = canvas.getBoundingClientRect()
    const nx = (e.clientX - rect.left) / rect.width
    const ny = (e.clientY - rect.top) / rect.height
    return {
      x: nx * world.worldWidth,
      y: (1 - ny) * world.worldHeight,
    }
  }

  return (
    <canvas
      ref={canvasRef}
      className="ks-fullscreen-canvas"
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

function drawFullscreenGame(
  ctx: CanvasRenderingContext2D,
  w: number,
  h: number,
  world: KineticShadowWorld,
  rainEnabled: boolean,
) {
  const { biome } = world
  const toScreen = (wx: number, wy: number) => ({
    x: (wx / world.worldWidth) * w,
    y: h - (wy / world.worldHeight) * h,
  })
  const sx = w / world.worldWidth
  const sy = h / world.worldHeight

  // 1. Biome Monochromatic Atmospheric Sky & Volumetric Light
  const lightX = biome.id === 'spires' ? w * 0.52 : biome.id === 'nexus' ? w * 0.34 : w * 0.25
  const lightY = biome.id === 'nexus' ? h * 0.08 : h * 0.14
  const bgGrad = ctx.createRadialGradient(lightX, lightY, 20, w * 0.45, h * 0.52, w * 0.92)
  bgGrad.addColorStop(0, biome.bgTop)
  bgGrad.addColorStop(0.32, biome.bgMid)
  bgGrad.addColorStop(0.68, biome.bgLow)
  bgGrad.addColorStop(1, biome.bgBottom)
  ctx.fillStyle = bgGrad
  ctx.fillRect(0, 0, w, h)

  // 2. Biome-Specific Silhouette Backdrop Architecture
  drawBiomeArchitecture(ctx, w, h, biome.id)

  // Volumetric diagonal light beam (Limbo atmospheric signature)
  ctx.save()
  const beamGrad = ctx.createLinearGradient(lightX, 0, lightX + w * 0.3, h)
  beamGrad.addColorStop(0, biome.id === 'nexus' ? 'rgba(210, 225, 240, 0.16)' : 'rgba(255, 255, 255, 0.20)')
  beamGrad.addColorStop(1, 'rgba(255, 255, 255, 0.0)')
  ctx.fillStyle = beamGrad
  ctx.beginPath()
  ctx.moveTo(lightX - w * 0.1, 0)
  ctx.lineTo(lightX + w * 0.12, 0)
  ctx.lineTo(lightX + w * 0.42, h)
  ctx.lineTo(lightX + w * 0.06, h)
  ctx.closePath()
  ctx.fill()
  ctx.restore()

  // 3. Monochromatic Rain
  if (rainEnabled) {
    ctx.strokeStyle = 'rgba(226, 232, 240, 0.22)'
    ctx.lineWidth = Math.max(1, w / 1280)
    const count = Math.floor(world.rain.length * Math.min(1, biome.rainIntensity))
    for (let i = 0; i < count; i++) {
      const drop = world.rain[i]
      const p = toScreen(drop.x, drop.y)
      ctx.globalAlpha = drop.alpha
      ctx.beginPath()
      ctx.moveTo(p.x, p.y)
      ctx.lineTo(p.x - drop.len * 11, p.y + drop.len * 40)
      ctx.stroke()
    }
    ctx.globalAlpha = 1
  }

  // 4. Phase 5: Magnetic Rail (Electromagnetic Track + Traveling Cyan Field Pulse)
  const nowSec = performance.now() * 0.001
  for (const rail of world.magneticRails) {
    const rLeft = toScreen(rail.xMin, rail.y)
    const rRight = toScreen(rail.xMax, rail.y)
    const railWidth = rRight.x - rLeft.x
    const isActiveRider = world.player.onRailId === rail.id

    // Rail support struts
    ctx.fillStyle = '#000000'
    ctx.fillRect(rLeft.x, rLeft.y, railWidth, 7)
    ctx.fillRect(rLeft.x + 8, rLeft.y + 7, 5, 26)
    ctx.fillRect(rRight.x - 13, rRight.y + 7, 5, 26)

    // Glowing cyan magnetic field line floating slightly above the rail
    ctx.save()
    ctx.strokeStyle = '#00F0FF'
    ctx.shadowColor = '#00F0FF'
    ctx.shadowBlur = isActiveRider ? 18 : 8
    ctx.lineWidth = isActiveRider ? 2.5 : 1.5
    ctx.beginPath()
    ctx.moveTo(rLeft.x, rLeft.y - 3)
    ctx.lineTo(rRight.x, rRight.y - 3)
    ctx.stroke()

    // Traveling pulse chevrons indicating direction
    const pulseCount = 4
    for (let i = 0; i < pulseCount; i++) {
      const u = ((nowSec * 0.85 + i / pulseCount) % 1)
      const px = rLeft.x + u * railWidth
      ctx.globalAlpha = Math.sin(u * Math.PI) * 0.85
      ctx.fillStyle = '#00F0FF'
      ctx.fillRect(px - 8, rLeft.y - 4.5, 16, 3)
    }
    ctx.restore()
  }

  // 5. Phase 5: Breakable Glass Walls (Translucent Pane + Crisp Specular Cracks)
  for (const gw of world.glassWalls) {
    if (gw.shattered) continue
    const gc = toScreen(gw.x, gw.y)
    const gW = gw.width * sx
    const gH = gw.height * sy

    ctx.save()
    ctx.fillStyle = 'rgba(200, 238, 255, 0.22)'
    ctx.strokeStyle = 'rgba(224, 247, 255, 0.78)'
    ctx.lineWidth = 1.5
    ctx.fillRect(gc.x - gW / 2, gc.y - gH / 2, gW, gH)
    ctx.strokeRect(gc.x - gW / 2, gc.y - gH / 2, gW, gH)

    // Subtle glass specular diagonal glint
    ctx.strokeStyle = 'rgba(255, 255, 255, 0.45)'
    ctx.lineWidth = 1
    ctx.beginPath()
    ctx.moveTo(gc.x - gW * 0.3, gc.y - gH * 0.35)
    ctx.lineTo(gc.x + gW * 0.3, gc.y - gH * 0.15)
    ctx.moveTo(gc.x - gW * 0.25, gc.y + gH * 0.1)
    ctx.lineTo(gc.x + gW * 0.25, gc.y + gH * 0.32)
    ctx.stroke()
    ctx.restore()
  }

  // 6. Phase 5: Dynamic Physical Glass Shards
  for (const sh of world.glassShards) {
    const sc = toScreen(sh.x, sh.y)
    const sw = sh.w * sx
    const shH = sh.h * sy
    ctx.save()
    ctx.globalAlpha = Math.max(0, Math.min(1, sh.life / sh.maxLife))
    ctx.translate(sc.x, sc.y)
    ctx.rotate(-sh.angle)
    ctx.fillStyle = 'rgba(215, 245, 255, 0.75)'
    ctx.strokeStyle = '#FFFFFF'
    ctx.lineWidth = 1
    ctx.beginPath()
    ctx.moveTo(-sw * 0.5, -shH * 0.4)
    ctx.lineTo(sw * 0.5, -shH * 0.1)
    ctx.lineTo(0, shH * 0.5)
    ctx.closePath()
    ctx.fill()
    ctx.stroke()
    ctx.restore()
  }

  // 7. Grav-Tether Singularities (Neon Cyan Vortex & Spring Tethers)
  for (const sing of world.singularities) {
    const sc = toScreen(sing.x, sing.y)
    const radPx = sing.radius * sx
    const pulse = 0.85 + Math.sin(nowSec * 15) * 0.15
    const fade = Math.min(1, sing.remaining / 0.5)

    ctx.save()
    ctx.globalAlpha = fade * 0.32
    ctx.strokeStyle = '#00F0FF'
    ctx.setLineDash([6, 6])
    ctx.lineWidth = 1.5
    ctx.beginPath()
    ctx.arc(sc.x, sc.y, radPx, 0, Math.PI * 2)
    ctx.stroke()
    ctx.setLineDash([])

    ctx.globalAlpha = fade * 0.85
    ctx.strokeStyle = '#00F0FF'
    ctx.shadowColor = '#00F0FF'
    ctx.shadowBlur = 12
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

    ctx.globalAlpha = fade
    ctx.fillStyle = '#000000'
    ctx.strokeStyle = '#00F0FF'
    ctx.lineWidth = 2.5
    ctx.beginPath()
    ctx.arc(sc.x, sc.y, 14 * pulse, 0, Math.PI * 2)
    ctx.fill()
    ctx.stroke()
    ctx.restore()
  }

  // 8. Dash Afterimages
  for (const img of world.afterimages) {
    const pos = toScreen(img.x, img.y)
    const pw = world.player.width * sx
    const ph = world.player.height * sy
    ctx.save()
    ctx.globalAlpha = img.alpha * 0.62
    ctx.fillStyle = '#00F0FF'
    ctx.shadowColor = '#00F0FF'
    ctx.shadowBlur = 14
    drawOperativeSilhouette(ctx, pos.x, pos.y, pw, ph, img.facing, true)
    ctx.restore()
  }

  // 9. Blast / Slam / Derail Ring
  if (world.blastRing) {
    const bc = toScreen(world.blastRing.x, world.blastRing.y)
    ctx.save()
    ctx.globalAlpha = world.blastRing.alpha
    ctx.strokeStyle = world.blastRing.color
    ctx.shadowColor = world.blastRing.color
    ctx.shadowBlur = 16
    ctx.lineWidth = 2.5
    ctx.beginPath()
    ctx.arc(bc.x, bc.y, world.blastRing.radius * sx, 0, Math.PI * 2)
    ctx.stroke()
    ctx.restore()
  }

  // 10. Sparks
  for (const sp of world.sparks) {
    const p = toScreen(sp.x, sp.y)
    ctx.save()
    ctx.globalAlpha = sp.alpha
    ctx.fillStyle = sp.color
    ctx.shadowColor = sp.color
    ctx.shadowBlur = 8
    ctx.fillRect(p.x - 1.8, p.y - 1.8, 3.6, 3.6)
    ctx.restore()
  }

  // 11. Projectiles & Glowing Neon Trails
  for (const proj of world.projectiles) {
    const color = proj.weapon === 'handcannon' ? '#FF2A3C' : '#00F0FF'
    ctx.save()
    ctx.strokeStyle = color
    ctx.shadowColor = color
    ctx.shadowBlur = 18
    ctx.lineWidth = proj.weapon === 'handcannon' ? 4.5 : 3.2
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
    ctx.arc(head.x, head.y, proj.weapon === 'handcannon' ? 4.2 : 3.5, 0, Math.PI * 2)
    ctx.fill()
    ctx.restore()
  }

  // 12. PURE SOLID BLACK (#000000) Foreground Level Silhouettes
  ctx.fillStyle = '#000000'
  for (const b of world.blocks) {
    const c = toScreen(b.x, b.y)
    const bw = b.width * sx
    const bh = b.height * sy
    ctx.fillRect(c.x - bw / 2, c.y - bh / 2, bw, bh)
  }

  // 13. PURE SOLID BLACK (#000000) Dynamic Silhouettes (Sentinels & Crates)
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
      ctx.strokeStyle = 'rgba(203, 213, 225, 0.16)'
      ctx.lineWidth = 1
      ctx.strokeRect(-tw / 2 + 2, -th / 2 + 2, tw - 4, th - 4)
    } else {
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

  // 14. Subtle Aim Laser Sightline
  const p = world.player
  const pc = toScreen(p.x, p.y)
  const equipped = getEquippedWeapon(world)
  const laserColor = equipped.kind === 'handcannon' ? 'rgba(255, 42, 60, 0.35)' : 'rgba(0, 240, 255, 0.38)'
  const aimEnd = toScreen(p.x + world.weapons.aimDir.x * 5.0, p.y + world.weapons.aimDir.y * 5.0)
  ctx.save()
  ctx.strokeStyle = laserColor
  ctx.setLineDash([4, 5])
  ctx.lineWidth = 1.2
  ctx.beginPath()
  ctx.moveTo(pc.x, pc.y - 4)
  ctx.lineTo(aimEnd.x, aimEnd.y)
  ctx.stroke()
  ctx.restore()

  // 15. PURE SOLID BLACK (#000000) Operative Silhouette + Subtle Kinetic Auras
  const pw = p.width * sx
  const ph = p.height * sy
  ctx.save()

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
  drawOperativeSilhouette(ctx, pc.x, pc.y, pw, ph, p.facing, p.state === 'DASHING' || p.state === 'RAIL')

  // Weapon silhouette
  ctx.save()
  ctx.translate(pc.x, pc.y - 4)
  ctx.rotate(Math.atan2(-world.weapons.aimDir.y, world.weapons.aimDir.x))
  ctx.fillStyle = '#000000'
  ctx.fillRect(2, -3, equipped.kind === 'handcannon' ? 20 : 26, 5)
  ctx.fillStyle = equipped.kind === 'handcannon' ? '#FF2A3C' : '#00F0FF'
  ctx.shadowColor = ctx.fillStyle
  ctx.shadowBlur = 9
  ctx.fillRect(equipped.kind === 'handcannon' ? 18 : 22, -2, 4, 3)
  ctx.restore()

  // Glowing Visor Eye
  const eyeX = pc.x + p.facing * (pw * 0.16)
  const eyeY = pc.y - ph * 0.3
  ctx.fillStyle = world.cyberware.isAnchored
    ? '#FFB800'
    : p.state === 'DASHING'
      ? '#FF2A3C'
      : '#00F0FF'
  ctx.shadowColor = ctx.fillStyle
  ctx.shadowBlur = 10
  ctx.fillRect(eyeX - 3, eyeY - 1.5, 6, 2.5)
  ctx.restore()

  // 16. Biome Fog Vignette Layer (Scaled by biome.fogDensity)
  const fogAlpha = Math.min(0.68, biome.fogDensity * 6.2)
  const mistGrad = ctx.createLinearGradient(0, h * 0.62, 0, h)
  mistGrad.addColorStop(0, 'rgba(0, 0, 0, 0)')
  mistGrad.addColorStop(0.7, `rgba(18, 22, 28, ${(fogAlpha * 0.45).toFixed(2)})`)
  mistGrad.addColorStop(1, `rgba(0, 0, 0, ${fogAlpha.toFixed(2)})`)
  ctx.fillStyle = mistGrad
  ctx.fillRect(0, h * 0.62, w, h * 0.38)
}

function drawBiomeArchitecture(
  ctx: CanvasRenderingContext2D,
  w: number,
  h: number,
  biomeId: 'slums' | 'spires' | 'nexus',
) {
  if (biomeId === 'slums') {
    const blocks = [
      { x: 0.03, w: 0.11, h: 0.56 },
      { x: 0.16, w: 0.08, h: 0.64 },
      { x: 0.28, w: 0.13, h: 0.52 },
      { x: 0.46, w: 0.09, h: 0.68 },
      { x: 0.6, w: 0.14, h: 0.58 },
      { x: 0.78, w: 0.12, h: 0.62 },
    ]
    ctx.fillStyle = 'rgba(14, 16, 20, 0.36)'
    for (const b of blocks) {
      ctx.fillRect(b.x * w, h - b.h * h, b.w * w, b.h * h)
      // Slum rooftop water tank / antenna
      ctx.fillRect(b.x * w + b.w * w * 0.25, h - b.h * h - 18, 16, 14)
    }
  } else if (biomeId === 'spires') {
    const spires = [
      { x: 0.05, w: 0.06, h: 0.86 },
      { x: 0.17, w: 0.05, h: 0.94 },
      { x: 0.31, w: 0.08, h: 0.82 },
      { x: 0.48, w: 0.06, h: 0.96 },
      { x: 0.64, w: 0.09, h: 0.88 },
      { x: 0.81, w: 0.07, h: 0.92 },
    ]
    ctx.fillStyle = 'rgba(15, 21, 30, 0.34)'
    for (const s of spires) {
      const sx = s.x * w
      const sw = s.w * w
      const sh = s.h * h
      ctx.fillRect(sx, h - sh, sw, sh)
      ctx.fillRect(sx + sw * 0.47, h - sh - 38, 2, 38)
      // Red warning beacon
      ctx.fillStyle = 'rgba(255, 42, 60, 0.85)'
      ctx.fillRect(sx + sw * 0.47 - 1, h - sh - 40, 4, 4)
      ctx.fillStyle = 'rgba(15, 21, 30, 0.34)'
    }
  } else {
    // Underground Nexus: massive subterranean pillars & overhead conduit beams
    ctx.fillStyle = 'rgba(6, 8, 11, 0.52)'
    for (let i = 0; i < 6; i++) {
      const px = (0.07 + i * 0.17) * w
      ctx.fillRect(px, 0, w * 0.045, h)
    }
    ctx.fillRect(0, 0, w, h * 0.09)
    ctx.fillStyle = 'rgba(0, 240, 255, 0.28)'
    for (let i = 0; i < 6; i++) {
      const px = (0.07 + i * 0.17) * w + w * 0.02
      ctx.fillRect(px, h * 0.18, 2, h * 0.35)
    }
  }
}

function drawOperativeSilhouette(
  ctx: CanvasRenderingContext2D,
  cx: number,
  cy: number,
  w: number,
  h: number,
  facing: number,
  highSpeedLean: boolean,
) {
  const lean = highSpeedLean ? facing * 7 : 0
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
