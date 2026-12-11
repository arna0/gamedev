export type PlayerMovementState = 'GROUNDED' | 'AIRBORNE' | 'WALLSLIDING' | 'DASHING'

export interface Vec2 {
  x: number
  y: number
}

export interface SolidBlock {
  id: string
  x: number
  y: number
  width: number
  height: number
}

export interface DashAfterimage {
  x: number
  y: number
  facing: number
  alpha: number
}

export interface Spark {
  x: number
  y: number
  vx: number
  vy: number
  alpha: number
  color: string
}

export interface RainDrop {
  x: number
  y: number
  len: number
  speed: number
  alpha: number
}

export interface KineticShadowWorld {
  worldWidth: number
  worldHeight: number
  blocks: SolidBlock[]
  player: {
    x: number
    y: number
    width: number
    height: number
    vx: number
    vy: number
    mass: number
    gravityScale: number
    facing: number
    state: PlayerMovementState
    isGrounded: boolean
    isTouchingWall: boolean
    wallNormalX: number
    linearDrag: number
    materialFriction: number
    wallJumpLockTimer: number
    jumpBufferTimer: number
  }
  dash: {
    isDashing: boolean
    dashTimer: number
    cooldownTimer: number
    cooldownDuration: number
    dashDuration: number
    dashImpulse: number
    savedGravityScale: number
    onDashCount: number
    lastDashDir: number
  }
  input: {
    moveX: number
  }
  afterimages: DashAfterimage[]
  sparks: Spark[]
  rain: RainDrop[]
  blastRing: { x: number; y: number; radius: number; alpha: number } | null
  eventLog: string[]
}

const GRAVITY = -28
const MAX_MOVE_SPEED = 9.0
const GROUND_ACCEL = 14.0
const GROUND_DECEL = 18.0
const AIR_ACCEL = 8.0
const AIR_DECEL = 3.5
const MAX_CONTROL_FORCE = 85.0
const JUMP_IMPULSE = 13.5
const WALL_JUMP_IMPULSE_X = 12.0
const WALL_JUMP_IMPULSE_Y = 13.0
const BASE_LINEAR_DRAG = 0.35
const WALL_SLIDE_DRAG = 6.5
const AIRBORNE_FRICTION = 0.0
const MOVING_GROUND_FRICTION = 0.15
const STOPPING_GROUND_FRICTION = 2.5

export function createKineticShadowWorld(): KineticShadowWorld {
  const rain: RainDrop[] = []
  for (let i = 0; i < 95; i++) {
    rain.push({
      x: Math.random() * 24,
      y: Math.random() * 12,
      len: 0.35 + Math.random() * 0.55,
      speed: 14 + Math.random() * 10,
      alpha: 0.08 + Math.random() * 0.18,
    })
  }

  return {
    worldWidth: 24,
    worldHeight: 12,
    blocks: [
      // Main ground & chasm
      { id: 'ground_left', x: 5.5, y: 0.6, width: 11.0, height: 1.2 },
      { id: 'ground_right', x: 18.5, y: 0.6, width: 11.0, height: 1.2 },
      // Left boundary wall
      { id: 'wall_outer_left', x: 0.3, y: 6.0, width: 0.6, height: 12.0 },
      // Right boundary wall
      { id: 'wall_outer_right', x: 23.7, y: 6.0, width: 0.6, height: 12.0 },
      // Central tactical wall-jump tower shaft
      { id: 'tower_left', x: 9.8, y: 4.9, width: 1.0, height: 7.4 },
      { id: 'tower_right', x: 14.2, y: 5.8, width: 1.0, height: 7.6 },
      // Elevated platforms
      { id: 'ledge_low_left', x: 4.2, y: 3.4, width: 3.2, height: 0.45 },
      { id: 'ledge_high_right', x: 19.2, y: 5.6, width: 4.8, height: 0.5 },
      { id: 'bridge_top', x: 12.0, y: 9.4, width: 4.0, height: 0.45 },
    ],
    player: {
      x: 3.4,
      y: 2.2,
      width: 0.62,
      height: 1.18,
      vx: 0,
      vy: 0,
      mass: 1.0,
      gravityScale: 1.0,
      facing: 1,
      state: 'AIRBORNE',
      isGrounded: false,
      isTouchingWall: false,
      wallNormalX: 0,
      linearDrag: BASE_LINEAR_DRAG,
      materialFriction: AIRBORNE_FRICTION,
      wallJumpLockTimer: 0,
      jumpBufferTimer: 0,
    },
    dash: {
      isDashing: false,
      dashTimer: 0,
      cooldownTimer: 0,
      cooldownDuration: 0.75,
      dashDuration: 0.16,
      dashImpulse: 26.0,
      savedGravityScale: 1.0,
      onDashCount: 0,
      lastDashDir: 1,
    },
    input: {
      moveX: 0,
    },
    afterimages: [],
    sparks: [],
    rain,
    blastRing: null,
    eventLog: ['SYS::INIT KINETIC_SHADOW // URP_2D_PHYSICS_ONLINE'],
  }
}

function logEvent(world: KineticShadowWorld, line: string): void {
  world.eventLog.unshift(line)
  if (world.eventLog.length > 6) {
    world.eventLog.pop()
  }
}

export function requestJump(world: KineticShadowWorld): void {
  world.player.jumpBufferTimer = 0.12
}

export function triggerDash(world: KineticShadowWorld, dirOverride?: number): boolean {
  const { dash, player } = world
  if (dash.isDashing || dash.cooldownTimer > 0) return false

  const dirX =
    dirOverride && dirOverride !== 0
      ? Math.sign(dirOverride)
      : player.state === 'WALLSLIDING' && player.wallNormalX !== 0
        ? player.wallNormalX
        : player.facing || 1

  dash.isDashing = true
  dash.dashTimer = dash.dashDuration
  dash.cooldownTimer = dash.cooldownDuration
  dash.savedGravityScale = player.gravityScale
  dash.onDashCount += 1
  dash.lastDashDir = dirX

  player.facing = dirX
  player.gravityScale = 0
  player.state = 'DASHING'

  // CRITICAL: Zero current velocity, then apply massive horizontal impulse
  player.vx = 0
  player.vy = 0
  player.vx += (dirX * dash.dashImpulse) / player.mass

  // OnDash visual hook: spawn initial silhouette afterimage & cyan streak sparks
  world.afterimages.push({ x: player.x, y: player.y, facing: dirX, alpha: 0.85 })
  for (let i = 0; i < 10; i++) {
    world.sparks.push({
      x: player.x,
      y: player.y + (Math.random() - 0.5) * 0.8,
      vx: -dirX * (4 + Math.random() * 7),
      vy: (Math.random() - 0.5) * 3,
      alpha: 0.95,
      color: '#00F0FF',
    })
  }

  logEvent(world, `EVENT::OnDash(dir=${dirX > 0 ? '+1' : '-1'}, impulse=${dash.dashImpulse.toFixed(0)})`)
  return true
}

export function triggerWallSlideTest(world: KineticShadowWorld): void {
  const p = world.player
  // Place operative high alongside the left face of tower_left (x=9.8, halfW=0.5 => left edge 9.3)
  p.x = 9.3 - p.width * 0.5 - 0.01
  p.y = 7.4
  p.vx = 2.0
  p.vy = -2.2
  p.facing = 1
  p.isGrounded = false
  world.dash.isDashing = false
  p.gravityScale = 1.0
  logEvent(world, 'TEST::POSITIONED_FOR_WALLSLIDE (tower_left)')
}

export function triggerBlastPushbackTest(world: KineticShadowWorld): void {
  const p = world.player
  const blastOrigin = { x: p.x - 1.2 * p.facing, y: p.y - 0.3 }
  const dx = p.x - blastOrigin.x
  const dy = p.y - blastOrigin.y + 0.65
  const dist = Math.max(0.4, Math.hypot(dx, dy))
  const impulse = 17.5

  p.vx += ((dx / dist) * impulse) / p.mass
  p.vy += ((dy / dist) * impulse) / p.mass
  p.isGrounded = false

  world.blastRing = { x: blastOrigin.x, y: blastOrigin.y, radius: 0.2, alpha: 1.0 }
  for (let i = 0; i < 14; i++) {
    const a = Math.random() * Math.PI * 2
    const spd = 4 + Math.random() * 8
    world.sparks.push({
      x: blastOrigin.x,
      y: blastOrigin.y,
      vx: Math.cos(a) * spd,
      vy: Math.sin(a) * spd,
      alpha: 1,
      color: '#FF2A3C',
    })
  }
  logEvent(world, `PHYSICS::BLAST_IMPULSE(+${impulse.toFixed(1)} N·s)`)
}

export function respawnOperative(world: KineticShadowWorld): void {
  const p = world.player
  p.x = 3.4
  p.y = 2.2
  p.vx = 0
  p.vy = 0
  p.facing = 1
  p.gravityScale = 1.0
  p.state = 'AIRBORNE'
  world.dash.isDashing = false
  world.dash.cooldownTimer = 0
  logEvent(world, 'SYS::OPERATIVE_RESPAWNED')
}

export function stepKineticShadow(world: KineticShadowWorld, dt: number): void {
  const { player, dash } = world

  if (dash.cooldownTimer > 0) {
    dash.cooldownTimer = Math.max(0, dash.cooldownTimer - dt)
  }
  if (player.jumpBufferTimer > 0) {
    player.jumpBufferTimer = Math.max(0, player.jumpBufferTimer - dt)
  }
  if (player.wallJumpLockTimer > 0) {
    player.wallJumpLockTimer = Math.max(0, player.wallJumpLockTimer - dt)
  }

  // Dash timer & afterimage trail
  if (dash.isDashing) {
    dash.dashTimer -= dt
    if (Math.random() < 0.75) {
      world.afterimages.push({ x: player.x, y: player.y, facing: player.facing, alpha: 0.65 })
    }
    if (dash.dashTimer <= 0) {
      dash.isDashing = false
      player.gravityScale = dash.savedGravityScale
    }
  }

  // 1. BoxCast ground check & Raycast wall check
  player.isGrounded = checkBoxCastGround(world)
  const wallHit = checkRaycastWalls(world)
  player.isTouchingWall = wallHit !== 0
  player.wallNormalX = wallHit

  // 2. State Machine
  const prevState = player.state
  if (dash.isDashing) {
    player.state = 'DASHING'
  } else if (player.isGrounded) {
    player.state = 'GROUNDED'
  } else if (player.isTouchingWall && player.vy < -0.05) {
    player.state = 'WALLSLIDING'
  } else {
    player.state = 'AIRBORNE'
  }

  if (prevState !== player.state) {
    logEvent(world, `STATE::${prevState} -> ${player.state}`)
  }

  // 3. State-driven PhysicsMaterial2D friction & linear drag
  player.linearDrag = player.state === 'WALLSLIDING' ? WALL_SLIDE_DRAG : BASE_LINEAR_DRAG
  if (player.state === 'GROUNDED') {
    player.materialFriction =
      Math.abs(world.input.moveX) > 0.01 ? MOVING_GROUND_FRICTION : STOPPING_GROUND_FRICTION
  } else {
    player.materialFriction = AIRBORNE_FRICTION
  }

  // 4. Horizontal force-based control (never overwrites velocity directly!)
  if (!dash.isDashing && player.wallJumpLockTimer <= 0) {
    const moveX = world.input.moveX
    if (Math.abs(moveX) > 0.01) {
      player.facing = moveX > 0 ? 1 : -1
    }

    const targetSpeed = moveX * MAX_MOVE_SPEED
    const preserveExcess =
      !player.isGrounded &&
      Math.abs(moveX) > 0.01 &&
      Math.sign(player.vx) === Math.sign(targetSpeed) &&
      Math.abs(player.vx) > Math.abs(targetSpeed)

    if (!preserveExcess) {
      const speedDiff = targetSpeed - player.vx
      const accelerating = Math.abs(targetSpeed) > 0.01
      const rate = player.isGrounded
        ? accelerating
          ? GROUND_ACCEL
          : GROUND_DECEL
        : accelerating
          ? AIR_ACCEL
          : AIR_DECEL
      const force = Math.max(-MAX_CONTROL_FORCE, Math.min(MAX_CONTROL_FORCE, speedDiff * rate * player.mass))
      player.vx += (force / player.mass) * dt
    }
  }

  // 5. Buffered Jump / Wall-Jump (Impulse)
  if (!dash.isDashing && player.jumpBufferTimer > 0) {
    if (player.isGrounded) {
      if (player.vy < 0) player.vy = 0
      player.vy += JUMP_IMPULSE / player.mass
      player.isGrounded = false
      player.jumpBufferTimer = 0
      logEvent(world, `JUMP::GROUND_IMPULSE(+${JUMP_IMPULSE.toFixed(1)})`)
    } else if (player.state === 'WALLSLIDING' || player.isTouchingWall) {
      const dirX = player.wallNormalX !== 0 ? player.wallNormalX : -player.facing
      player.facing = dirX
      player.vx = (dirX * WALL_JUMP_IMPULSE_X) / player.mass
      player.vy = WALL_JUMP_IMPULSE_Y / player.mass
      player.wallJumpLockTimer = 0.14
      player.jumpBufferTimer = 0
      player.state = 'AIRBORNE'
      for (let i = 0; i < 8; i++) {
        world.sparks.push({
          x: player.x - dirX * (player.width * 0.5),
          y: player.y,
          vx: dirX * (2 + Math.random() * 5),
          vy: 1 + Math.random() * 4,
          alpha: 0.9,
          color: '#E2E8F0',
        })
      }
      logEvent(world, `JUMP::WALL_IMPULSE(normalX=${dirX > 0 ? '+1' : '-1'})`)
    }
  }

  // 6. Gravity & Linear Drag integration
  player.vy += GRAVITY * player.gravityScale * dt
  const dragFactor = Math.max(0, 1 - player.linearDrag * dt)
  player.vx *= dragFactor
  player.vy *= dragFactor

  // Extra stopping friction damping when grounded and stopping
  if (player.state === 'GROUNDED' && Math.abs(world.input.moveX) <= 0.01) {
    player.vx *= Math.max(0, 1 - player.materialFriction * 3.5 * dt)
  }

  // Wall-slide sparks
  if (player.state === 'WALLSLIDING' && Math.random() < 0.35) {
    world.sparks.push({
      x: player.x - player.wallNormalX * (player.width * 0.5),
      y: player.y + (Math.random() - 0.5) * 0.5,
      vx: player.wallNormalX * (0.8 + Math.random() * 1.5),
      vy: 0.8 + Math.random() * 1.8,
      alpha: 0.75,
      color: '#00F0FF',
    })
  }

  // 7. Integrate position & resolve AABB collisions
  player.x += player.vx * dt
  player.y += player.vy * dt

  const hw = player.width * 0.5
  const hh = player.height * 0.5
  for (const b of world.blocks) {
    const bhw = b.width * 0.5
    const bhh = b.height * 0.5
    const dx = player.x - b.x
    const dy = player.y - b.y
    const ox = hw + bhw - Math.abs(dx)
    const oy = hh + bhh - Math.abs(dy)
    if (ox > 0 && oy > 0) {
      if (oy <= ox) {
        if (dy >= 0) {
          player.y = b.y + bhh + hh
          if (player.vy < 0) player.vy = 0
        } else {
          player.y = b.y - bhh - hh
          if (player.vy > 0) player.vy = 0
        }
      } else {
        if (dx >= 0) {
          player.x = b.x + bhw + hw
          if (player.vx < 0) player.vx = 0
        } else {
          player.x = b.x - bhw - hw
          if (player.vx > 0) player.vx = 0
        }
      }
    }
  }

  if (player.y < -2) {
    respawnOperative(world)
  }

  // Update rain, afterimages, sparks, blast ring
  for (const drop of world.rain) {
    drop.x -= drop.speed * 0.22 * dt
    drop.y -= drop.speed * dt
    if (drop.y < -1) {
      drop.y = world.worldHeight + Math.random() * 2
      drop.x = Math.random() * (world.worldWidth + 4)
    }
  }

  world.afterimages = world.afterimages
    .map((a) => ({ ...a, alpha: a.alpha - dt * 3.8 }))
    .filter((a) => a.alpha > 0.02)

  world.sparks = world.sparks
    .map((s) => ({
      ...s,
      x: s.x + s.vx * dt,
      y: s.y + s.vy * dt,
      vy: s.vy - 9 * dt,
      alpha: s.alpha - dt * 2.8,
    }))
    .filter((s) => s.alpha > 0.02)

  if (world.blastRing) {
    world.blastRing.radius += dt * 8.5
    world.blastRing.alpha -= dt * 3.2
    if (world.blastRing.alpha <= 0) {
      world.blastRing = null
    }
  }
}

function checkBoxCastGround(world: KineticShadowWorld): boolean {
  const p = world.player
  const castHalfW = p.width * 0.45
  const castBottom = p.y - p.height * 0.5 - 0.09
  const castTop = p.y - p.height * 0.5 + 0.03

  for (const b of world.blocks) {
    const bLeft = b.x - b.width * 0.5
    const bRight = b.x + b.width * 0.5
    const bTop = b.y + b.height * 0.5
    const overlapX = p.x + castHalfW > bLeft && p.x - castHalfW < bRight
    if (overlapX && bTop >= castBottom && bTop <= castTop) {
      return true
    }
  }
  return false
}

function checkRaycastWalls(world: KineticShadowWorld): number {
  const p = world.player
  const rayDist = 0.14
  const rightEdge = p.x + p.width * 0.5
  const leftEdge = p.x - p.width * 0.5
  const topY = p.y + p.height * 0.28
  const botY = p.y - p.height * 0.28

  let hitRight = false
  let hitLeft = false

  for (const b of world.blocks) {
    const bLeft = b.x - b.width * 0.5
    const bRight = b.x + b.width * 0.5
    const bBottom = b.y - b.height * 0.5
    const bTop = b.y + b.height * 0.5

    const yOverlap = (topY >= bBottom && topY <= bTop) || (botY >= bBottom && botY <= bTop)
    if (!yOverlap) continue

    if (bLeft >= rightEdge - 0.04 && bLeft <= rightEdge + rayDist) {
      hitRight = true
    }
    if (bRight <= leftEdge + 0.04 && bRight >= leftEdge - rayDist) {
      hitLeft = true
    }
  }

  if (hitRight && !hitLeft) return -1
  if (hitLeft && !hitRight) return 1
  return 0
}
