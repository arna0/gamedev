import { useEffect, useRef } from 'react'
import {
  computeDualTrajectoryPreview,
  getEquippedWeapon,
  type KineticShadowWorld,
  type Vec2,
} from './physics'
import { REFF_SPRITES, type SpriteRect } from './spriteAtlas'

interface SilhouetteCanvasProps {
  worldRef: React.RefObject<KineticShadowWorld>
  rainEnabled: boolean
  inMenu: boolean
  onMouseMoveWorld: (worldPoint: Vec2) => void
  onMouseDownFire: (worldPoint: Vec2) => void
}

const LOGICAL_WIDTH = 1920
const LOGICAL_HEIGHT = 1080

export function SilhouetteCanvas({
  worldRef,
  rainEnabled,
  inMenu,
  onMouseMoveWorld,
  onMouseDownFire,
}: SilhouetteCanvasProps) {
  const canvasRef = useRef<HTMLCanvasElement | null>(null)
  const spriteImgRef = useRef<HTMLImageElement | null>(null)
  const menuBgImgRef = useRef<HTMLImageElement | null>(null)
  const rainEnabledRef = useRef(rainEnabled)
  const inMenuRef = useRef(inMenu)

  rainEnabledRef.current = rainEnabled
  inMenuRef.current = inMenu

  useEffect(() => {
    const sheet = new Image()
    sheet.src = '/assets/REFF45B007.png'
    sheet.onload = () => {
      spriteImgRef.current = sheet
    }

    const menuBg = new Image()
    menuBg.src = '/assets/main-menu-bg.jpg'
    menuBg.onload = () => {
      menuBgImgRef.current = menuBg
    }

    let rafId = 0
    const render = () => {
      const canvas = canvasRef.current
      const world = worldRef.current
      if (canvas && world) {
        const ctx = canvas.getContext('2d')
        if (ctx) {
          draw1080pFrame(
            ctx,
            LOGICAL_WIDTH,
            LOGICAL_HEIGHT,
            world,
            spriteImgRef.current,
            menuBgImgRef.current,
            rainEnabledRef.current,
            inMenuRef.current,
          )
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
      width={LOGICAL_WIDTH}
      height={LOGICAL_HEIGHT}
      className="ks-1080p-canvas"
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

function drawSpriteFrame(
  ctx: CanvasRenderingContext2D,
  img: HTMLImageElement,
  rect: SpriteRect,
  cx: number,
  bottomY: number,
  targetHeight: number,
  flipX: boolean,
  rotationRad = 0,
) {
  const aspect = rect.w / rect.h
  const drawW = targetHeight * aspect
  const drawH = targetHeight

  ctx.save()
  ctx.translate(cx, bottomY - drawH * 0.5)
  if (rotationRad !== 0) ctx.rotate(rotationRad)
  if (flipX) ctx.scale(-1, 1)
  ctx.imageSmoothingEnabled = false
  ctx.drawImage(img, rect.x, rect.y, rect.w, rect.h, -drawW * 0.5, -drawH * 0.5, drawW, drawH)
  ctx.restore()
}

function draw1080pFrame(
  ctx: CanvasRenderingContext2D,
  w: number,
  h: number,
  world: KineticShadowWorld,
  sheet: HTMLImageElement | null,
  menuBg: HTMLImageElement | null,
  rainEnabled: boolean,
  inMenu: boolean,
) {
  const { biome } = world
  const toScreen = (wx: number, wy: number) => ({
    x: (wx / world.worldWidth) * w,
    y: h - (wy / world.worldHeight) * h,
  })
  const sx = w / world.worldWidth
  const sy = h / world.worldHeight

  // In Main Menu: render the user's atmospheric rooftop key art + live falling rain!
  if (inMenu && menuBg) {
    ctx.drawImage(menuBg, 0, 0, w, h)
    // Solidify left menu margin & top-right header strip cleanly so zero ghost text shows behind interactive labels
    const leftFade = ctx.createLinearGradient(0, 0, w * 0.34, 0)
    leftFade.addColorStop(0, 'rgba(6, 8, 11, 1)')
    leftFade.addColorStop(0.68, 'rgba(6, 8, 11, 0.98)')
    leftFade.addColorStop(1, 'rgba(6, 8, 11, 0)')
    ctx.fillStyle = leftFade
    ctx.fillRect(0, 0, w * 0.35, h)

    const topRightMask = ctx.createLinearGradient(w * 0.65, 0, w * 0.78, 0)
    topRightMask.addColorStop(0, 'rgba(18, 22, 27, 0)')
    topRightMask.addColorStop(1, 'rgba(18, 22, 27, 0.94)')
    ctx.fillStyle = topRightMask
    ctx.fillRect(w * 0.65, 0, w * 0.35, h * 0.09)

    const botFade = ctx.createLinearGradient(0, h * 0.80, 0, h)
    botFade.addColorStop(0, 'rgba(5, 7, 10, 0)')
    botFade.addColorStop(0.32, 'rgba(5, 7, 10, 0.96)')
    botFade.addColorStop(1, 'rgba(5, 7, 10, 1)')
    ctx.fillStyle = botFade
    ctx.fillRect(0, h * 0.80, w, h * 0.20)

    if (rainEnabled) {
      drawRain(ctx, w, h, world, toScreen)
    }
    return
  }

  // 1. Biome Monochromatic Atmospheric Sky
  const lightX = biome.id === 'spires' ? w * 0.52 : biome.id === 'nexus' ? w * 0.34 : w * 0.25
  const lightY = biome.id === 'nexus' ? h * 0.08 : h * 0.14
  const bgGrad = ctx.createRadialGradient(lightX, lightY, 30, w * 0.45, h * 0.52, w * 0.92)
  bgGrad.addColorStop(0, biome.bgTop)
  bgGrad.addColorStop(0.32, biome.bgMid)
  bgGrad.addColorStop(0.68, biome.bgLow)
  bgGrad.addColorStop(1, biome.bgBottom)
  ctx.fillStyle = bgGrad
  ctx.fillRect(0, 0, w, h)

  drawBiomeArchitecture(ctx, w, h, biome.id)

  // Volumetric light shaft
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

  if (rainEnabled) {
    drawRain(ctx, w, h, world, toScreen)
  }

  // 2. Magnetic Rail (Real Grab Rail sprite tiled + glowing cyan field)
  const nowSec = performance.now() * 0.001
  for (const rail of world.magneticRails) {
    const rLeft = toScreen(rail.xMin, rail.y)
    const rRight = toScreen(rail.xMax, rail.y)
    const railWidth = rRight.x - rLeft.x
    const isActiveRider = world.player.onRailId === rail.id

    ctx.fillStyle = '#000000'
    ctx.fillRect(rLeft.x, rLeft.y, railWidth, 12)
    ctx.fillRect(rLeft.x + 14, rLeft.y + 12, 8, 42)
    ctx.fillRect(rRight.x - 22, rRight.y + 12, 8, 42)

    if (sheet) {
      const segCount = 3
      const segW = railWidth / segCount
      for (let i = 0; i < segCount; i++) {
        ctx.drawImage(
          sheet,
          REFF_SPRITES.rail.x,
          REFF_SPRITES.rail.y,
          REFF_SPRITES.rail.w,
          REFF_SPRITES.rail.h,
          rLeft.x + i * segW,
          rLeft.y - 18,
          segW,
          72,
        )
      }
    }

    ctx.save()
    ctx.strokeStyle = '#00F0FF'
    ctx.shadowColor = '#00F0FF'
    ctx.shadowBlur = isActiveRider ? 24 : 10
    ctx.lineWidth = isActiveRider ? 4 : 2.2
    ctx.beginPath()
    ctx.moveTo(rLeft.x, rLeft.y - 4)
    ctx.lineTo(rRight.x, rRight.y - 4)
    ctx.stroke()

    for (let i = 0; i < 4; i++) {
      const u = (nowSec * 0.85 + i / 4) % 1
      const px = rLeft.x + u * railWidth
      ctx.globalAlpha = Math.sin(u * Math.PI) * 0.85
      ctx.fillStyle = '#00F0FF'
      ctx.fillRect(px - 14, rLeft.y - 7, 28, 5)
    }
    ctx.restore()
  }

  // 3. Kinetic Lift & Kinetic Catapult (Real Row 5 Sprites!)
  for (const pad of world.kineticPads) {
    const pc = toScreen(pad.x, pad.y - pad.height * 0.5)
    if (sheet) {
      let rect: SpriteRect
      if (pad.kind === 'lift') {
        rect =
          pad.activeTimer > 0.5
            ? REFF_SPRITES.liftUp
            : pad.activeTimer > 0.1
              ? REFF_SPRITES.liftMid
              : REFF_SPRITES.liftIdle
      } else {
        rect =
          pad.activeTimer > 0.5
            ? REFF_SPRITES.catapultLaunch
            : pad.activeTimer > 0.1
              ? REFF_SPRITES.catapultMid
              : REFF_SPRITES.catapultReset
      }
      drawSpriteFrame(ctx, sheet, rect, pc.x, pc.y + 8, pad.activeTimer > 0.5 ? 112 : 76, false)
    } else {
      ctx.fillStyle = '#000000'
      ctx.fillRect(pc.x - 40, pc.y - 20, 80, 20)
    }
  }

  // 4. Breakable Glass Walls (Intact sprite + translucent glint)
  for (const gw of world.glassWalls) {
    if (gw.shattered) continue
    const gc = toScreen(gw.x, gw.y)
    const gW = gw.width * sx
    const gH = gw.height * sy

    ctx.save()
    ctx.fillStyle = 'rgba(200, 238, 255, 0.24)'
    ctx.strokeStyle = 'rgba(224, 247, 255, 0.82)'
    ctx.lineWidth = 2.5
    ctx.fillRect(gc.x - gW / 2, gc.y - gH / 2, gW, gH)
    ctx.strokeRect(gc.x - gW / 2, gc.y - gH / 2, gW, gH)
    ctx.restore()
  }

  // 5. Glass Shards
  for (const sh of world.glassShards) {
    const sc = toScreen(sh.x, sh.y)
    const sw = sh.w * sx
    const shH = sh.h * sy
    ctx.save()
    ctx.globalAlpha = Math.max(0, Math.min(1, sh.life / sh.maxLife))
    ctx.translate(sc.x, sc.y)
    ctx.rotate(-sh.angle)
    ctx.fillStyle = 'rgba(215, 245, 255, 0.8)'
    ctx.strokeStyle = '#FFFFFF'
    ctx.lineWidth = 1.5
    ctx.beginPath()
    ctx.moveTo(-sw * 0.5, -shH * 0.4)
    ctx.lineTo(sw * 0.5, -shH * 0.1)
    ctx.lineTo(0, shH * 0.5)
    ctx.closePath()
    ctx.fill()
    ctx.stroke()
    ctx.restore()
  }

  // 6. Footstep Dust Silhouette Puffs (Run frames 2 & 5)
  for (const d of world.dustPuffs) {
    const dp = toScreen(d.x, d.y)
    ctx.save()
    ctx.globalAlpha = d.alpha * 0.65
    ctx.fillStyle = '#0B0D10'
    ctx.beginPath()
    ctx.arc(dp.x, dp.y, d.radius * sx, 0, Math.PI * 2)
    ctx.fill()
    ctx.restore()
  }

  // 7. Grav-Tether Singularities
  for (const sing of world.singularities) {
    const sc = toScreen(sing.x, sing.y)
    const radPx = sing.radius * sx
    const pulse = 0.85 + Math.sin(nowSec * 15) * 0.15
    const fade = Math.min(1, sing.remaining / 0.5)

    ctx.save()
    ctx.globalAlpha = fade * 0.35
    ctx.strokeStyle = '#00F0FF'
    ctx.setLineDash([10, 10])
    ctx.lineWidth = 2.2
    ctx.beginPath()
    ctx.arc(sc.x, sc.y, radPx, 0, Math.PI * 2)
    ctx.stroke()
    ctx.setLineDash([])

    ctx.globalAlpha = fade * 0.88
    ctx.strokeStyle = '#00F0FF'
    ctx.shadowColor = '#00F0FF'
    ctx.shadowBlur = 18
    ctx.lineWidth = 3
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
    ctx.lineWidth = 3.5
    ctx.beginPath()
    ctx.arc(sc.x, sc.y, 22 * pulse, 0, Math.PI * 2)
    ctx.fill()
    ctx.stroke()
    ctx.restore()
  }

  // 8. Dash Afterimages (Cyan tinted runner sprite)
  for (const img of world.afterimages) {
    const pos = toScreen(img.x, img.y - world.player.height * 0.5)
    ctx.save()
    ctx.globalAlpha = img.alpha * 0.55
    ctx.shadowColor = '#00F0FF'
    ctx.shadowBlur = 20
    if (sheet) {
      drawSpriteFrame(ctx, sheet, REFF_SPRITES.run[3], pos.x, pos.y + 4, world.player.height * sy * 1.15, img.facing < 0)
    }
    ctx.restore()
  }

  // 9. Blast / Slam / Derail Ring & Sparks
  if (world.blastRing) {
    const bc = toScreen(world.blastRing.x, world.blastRing.y)
    ctx.save()
    ctx.globalAlpha = world.blastRing.alpha
    ctx.strokeStyle = world.blastRing.color
    ctx.shadowColor = world.blastRing.color
    ctx.shadowBlur = 22
    ctx.lineWidth = 4
    ctx.beginPath()
    ctx.arc(bc.x, bc.y, world.blastRing.radius * sx, 0, Math.PI * 2)
    ctx.stroke()
    ctx.restore()
  }

  for (const sp of world.sparks) {
    const p = toScreen(sp.x, sp.y)
    ctx.save()
    ctx.globalAlpha = sp.alpha
    ctx.fillStyle = sp.color
    ctx.shadowColor = sp.color
    ctx.shadowBlur = 12
    ctx.fillRect(p.x - 2.5, p.y - 2.5, 5, 5)
    ctx.restore()
  }

  // 10. Projectiles & Neon Bullet Trails
  for (const proj of world.projectiles) {
    const color = proj.weapon === 'handcannon' ? '#FF2A3C' : '#00F0FF'
    ctx.save()
    ctx.strokeStyle = color
    ctx.shadowColor = color
    ctx.shadowBlur = 24
    ctx.lineWidth = proj.weapon === 'handcannon' ? 6 : 4.5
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
    ctx.arc(head.x, head.y, proj.weapon === 'handcannon' ? 6 : 5, 0, Math.PI * 2)
    ctx.fill()
    ctx.restore()
  }

  // 11. Solid Black Foreground Geometry
  ctx.fillStyle = '#000000'
  for (const b of world.blocks) {
    const c = toScreen(b.x, b.y)
    const bw = b.width * sx
    const bh = b.height * sy
    ctx.fillRect(c.x - bw / 2, c.y - bh / 2, bw, bh)
  }

  // 12. Dynamic Targets: Real Row 3 Enforcer Sprites + Solid Black Crates
  for (const tgt of world.dynamicTargets) {
    const tc = toScreen(tgt.x, tgt.y)
    const tw = tgt.width * sx
    const th = tgt.height * sy

    if (tgt.kind === 'crate') {
      ctx.save()
      ctx.translate(tc.x, tc.y)
      ctx.rotate(-tgt.angle)
      ctx.fillStyle = '#000000'
      ctx.fillRect(-tw / 2, -th / 2, tw, th)
      ctx.strokeStyle = 'rgba(203, 213, 225, 0.16)'
      ctx.lineWidth = 1.5
      ctx.strokeRect(-tw / 2 + 3, -th / 2 + 3, tw - 6, th - 6)
      ctx.restore()
    } else if (sheet) {
      const clock = tgt.animClock ?? 0
      let frames: readonly SpriteRect[] = REFF_SPRITES.enforcerPatrol
      if (tgt.aiState === 'knockback') frames = REFF_SPRITES.enforcerKnockback
      else if (tgt.aiState === 'baton') frames = REFF_SPRITES.enforcerBaton
      else if (tgt.aiState === 'shoot') frames = REFF_SPRITES.enforcerShoot
      else if (tgt.aiState === 'chase') frames = REFF_SPRITES.enforcerChase

      const fIdx = Math.floor(clock * 8) % frames.length
      const footY = toScreen(tgt.x, tgt.y - tgt.height * 0.5).y
      drawSpriteFrame(ctx, sheet, frames[fIdx], tc.x, footY + 4, th * 1.12, (tgt.facing ?? -1) < 0, -tgt.angle)
    }
  }

  // 13. Tactical Pause Dual Ballistic Trajectories (Bullet = Red, Player Recoil = Cyan) OR Aim Sightline
  const p = world.player
  const pc = toScreen(p.x, p.y)
  const equipped = getEquippedWeapon(world)
  const isTactical = world.time.tacticalHeld || world.time.timeScale < 0.85

  if (isTactical) {
    const preview = computeDualTrajectoryPreview(world)
    drawBallisticLine(ctx, preview.bulletPoints, toScreen, '#FF2A3C', 3.2)
    drawBallisticLine(ctx, preview.recoilPoints, toScreen, '#00F0FF', 3.6)
  } else {
    const laserColor =
      equipped.kind === 'handcannon' ? 'rgba(255, 42, 60, 0.35)' : 'rgba(0, 240, 255, 0.38)'
    const aimEnd = toScreen(p.x + world.weapons.aimDir.x * 5.4, p.y + world.weapons.aimDir.y * 5.4)
    ctx.save()
    ctx.strokeStyle = laserColor
    ctx.setLineDash([6, 8])
    ctx.lineWidth = 1.8
    ctx.beginPath()
    ctx.moveTo(pc.x, pc.y - 8)
    ctx.lineTo(aimEnd.x, aimEnd.y)
    ctx.stroke()
    ctx.restore()
  }

  // 14. Hooded Runner — REAL Animated Sprites from REFF45B007.png!
  const pFootY = toScreen(p.x, p.y - p.height * 0.5).y
  const targetH = p.height * sy * 1.18
  const flipX = world.weapons.aimDir.x < 0

  // Implant Auras
  if (world.cyberware.isAnchored) {
    ctx.save()
    ctx.strokeStyle = '#FFB800'
    ctx.shadowColor = '#FFB800'
    ctx.shadowBlur = 24
    ctx.lineWidth = 3.5
    ctx.beginPath()
    ctx.moveTo(pc.x - 45, pc.y - 55)
    ctx.lineTo(pc.x, pc.y + 72)
    ctx.lineTo(pc.x + 45, pc.y - 55)
    ctx.stroke()
    ctx.restore()
  }

  if (world.cyberware.capacitorStored > 0.1) {
    const pct = world.cyberware.capacitorStored / world.cyberware.capacitorMax
    ctx.save()
    ctx.strokeStyle = '#C084FC'
    ctx.shadowColor = '#C084FC'
    ctx.shadowBlur = 18
    ctx.lineWidth = 3
    ctx.beginPath()
    ctx.arc(pc.x, pc.y, 58, -Math.PI / 2, -Math.PI / 2 + Math.PI * 2 * pct)
    ctx.stroke()
    ctx.restore()
  }

  if (world.cyberware.frictionlessActive) {
    ctx.save()
    ctx.strokeStyle = '#00F0FF'
    ctx.shadowColor = '#00F0FF'
    ctx.shadowBlur = 20
    ctx.lineWidth = 2.5
    ctx.strokeRect(pc.x - 36, pFootY - targetH, 72, targetH)
    ctx.restore()
  }

  if (sheet) {
    const spriteFrame = selectPlayerSpriteFrame(world)
    const drawHeight = p.slideTimer > 0 ? targetH * 0.68 : targetH
    drawSpriteFrame(ctx, sheet, spriteFrame, pc.x, pFootY + 5, drawHeight, flipX)
  }

  // 15. Biome Fog Vignette + Tactical Pause Time-Dilation Edge Glow
  const fogAlpha = Math.min(0.68, biome.fogDensity * 6.2)
  const mistGrad = ctx.createLinearGradient(0, h * 0.62, 0, h)
  mistGrad.addColorStop(0, 'rgba(0, 0, 0, 0)')
  mistGrad.addColorStop(0.7, `rgba(18, 22, 28, ${(fogAlpha * 0.45).toFixed(2)})`)
  mistGrad.addColorStop(1, `rgba(0, 0, 0, ${fogAlpha.toFixed(2)})`)
  ctx.fillStyle = mistGrad
  ctx.fillRect(0, h * 0.62, w, h * 0.38)

  if (isTactical) {
    const dilation = Math.min(1, (1 - world.time.timeScale) / 0.95)
    ctx.save()
    ctx.strokeStyle = `rgba(0, 240, 255, ${(0.45 * dilation).toFixed(2)})`
    ctx.lineWidth = 8
    ctx.strokeRect(4, 4, w - 8, h - 8)
    ctx.restore()
  }
}

function drawBallisticLine(
  ctx: CanvasRenderingContext2D,
  points: Vec2[],
  toScreen: (wx: number, wy: number) => { x: number; y: number },
  color: string,
  lineWidth: number,
) {
  if (points.length < 2) return
  ctx.save()
  ctx.strokeStyle = color
  ctx.shadowColor = color
  ctx.shadowBlur = 14
  ctx.lineWidth = lineWidth
  ctx.setLineDash([12, 8])
  ctx.beginPath()
  points.forEach((pt, idx) => {
    const sp = toScreen(pt.x, pt.y)
    if (idx === 0) ctx.moveTo(sp.x, sp.y)
    else ctx.lineTo(sp.x, sp.y)
  })
  ctx.stroke()
  ctx.setLineDash([])

  const end = toScreen(points[points.length - 1].x, points[points.length - 1].y)
  ctx.fillStyle = color
  ctx.beginPath()
  ctx.arc(end.x, end.y, 7, 0, Math.PI * 2)
  ctx.fill()
  ctx.restore()
}

function selectPlayerSpriteFrame(world: KineticShadowWorld): SpriteRect {
  const p = world.player
  const speed = p.smoothedSpeed
  const velY = p.smoothedVelY

  if (world.cyberware.isAnchored) {
    const idx = Math.floor(p.animClock * 10) % REFF_SPRITES.densityDrop.length
    return REFF_SPRITES.densityDrop[idx]
  }
  if (p.wallKickTimer > 0 || p.state === 'WALLSLIDING') {
    return p.wallKickTimer > 0 ? REFF_SPRITES.wallKick[1] : REFF_SPRITES.wallKick[0]
  }
  if (p.rollTimer > 0) {
    const idx = Math.floor((1 - p.rollTimer / 0.42) * REFF_SPRITES.roll.length)
    return REFF_SPRITES.roll[Math.min(REFF_SPRITES.roll.length - 1, Math.max(0, idx))]
  }
  if (p.slideTimer > 0) {
    return p.slideTimer > 0.2 ? REFF_SPRITES.slide[0] : REFF_SPRITES.slide[1]
  }
  if (p.fireAnimTimer > 0) {
    const track = speed > 2.0 ? REFF_SPRITES.runShoot : REFF_SPRITES.recoilFire
    const idx = Math.floor((1 - p.fireAnimTimer / 0.28) * track.length)
    return track[Math.min(track.length - 1, Math.max(0, idx))]
  }
  if (!p.isGrounded && p.state !== 'RAIL') {
    if (velY > 4) return REFF_SPRITES.jump[0]
    if (velY > -2) return REFF_SPRITES.jump[1]
    return REFF_SPRITES.jump[2]
  }
  if (speed > 0.8 || p.state === 'RAIL') {
    const idx = Math.floor(p.animClock * 11 * Math.max(0.7, speed / 7)) % REFF_SPRITES.run.length
    return REFF_SPRITES.run[idx]
  }
  return REFF_SPRITES.idle[0]
}

function drawRain(
  ctx: CanvasRenderingContext2D,
  w: number,
  h: number,
  world: KineticShadowWorld,
  toScreen: (wx: number, wy: number) => { x: number; y: number },
) {
  ctx.strokeStyle = 'rgba(226, 232, 240, 0.24)'
  ctx.lineWidth = 1.5
  const count = Math.floor(world.rain.length * Math.min(1, world.biome.rainIntensity))
  for (let i = 0; i < count; i++) {
    const drop = world.rain[i]
    const p = toScreen(drop.x, drop.y)
    ctx.globalAlpha = drop.alpha
    ctx.beginPath()
    ctx.moveTo(p.x, p.y)
    ctx.lineTo(p.x - drop.len * 18, p.y + drop.len * 64)
    ctx.stroke()
  }
  ctx.globalAlpha = 1
  void w
  void h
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
      ctx.fillRect(b.x * w + b.w * w * 0.25, h - b.h * h - 26, 24, 22)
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
      const sX = s.x * w
      const sW = s.w * w
      const sH = s.h * h
      ctx.fillRect(sX, h - sH, sW, sH)
      ctx.fillRect(sX + sW * 0.47, h - sH - 54, 3, 54)
      ctx.fillStyle = 'rgba(255, 42, 60, 0.85)'
      ctx.fillRect(sX + sW * 0.47 - 2, h - sH - 58, 6, 6)
      ctx.fillStyle = 'rgba(15, 21, 30, 0.34)'
    }
  } else {
    ctx.fillStyle = 'rgba(6, 8, 11, 0.52)'
    for (let i = 0; i < 6; i++) {
      const px = (0.07 + i * 0.17) * w
      ctx.fillRect(px, 0, w * 0.045, h)
    }
    ctx.fillRect(0, 0, w, h * 0.09)
    ctx.fillStyle = 'rgba(0, 240, 255, 0.28)'
    for (let i = 0; i < 6; i++) {
      const px = (0.07 + i * 0.17) * w + w * 0.02
      ctx.fillRect(px, h * 0.18, 3, h * 0.35)
    }
  }
}
