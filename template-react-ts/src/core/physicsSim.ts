import {
  CURVE_PRESETS,
  ensureThreeKeyframes,
  evaluateCurve,
  mutateMiddleKeyframe,
  pingPong,
  type AnimationCurveData,
} from './animationCurve'

export interface Vec2 {
  x: number
  y: number
}

export interface StaticBox {
  id: string
  x: number
  y: number
  width: number
  height: number
}

export interface CurvePlatformState {
  id: string
  name: string
  width: number
  height: number
  startPoint: Vec2
  endPoint: Vec2
  duration: number
  movementCurve: AnimationCurveData
  currentTime: number
  isPlaying: boolean
  position: Vec2
  previousPosition: Vec2
  velocity: Vec2
  acceleration: Vec2
  normalizedTime: number
  evaluatedValue: number
  baseColor: string
}

export interface TrailSample {
  x: number
  y: number
  speed: number
}

export interface CameraShakeState {
  active: boolean
  elapsed: number
  duration: number
  amplitude: number
  offsetX: number
  offsetY: number
  lastImpactForce: number
  lastImpactPlatform: string
  lastAmplitude: number
  lastDuration: number
  impactCount: number
}

export interface ImpactRing {
  x: number
  y: number
  radius: number
  alpha: number
}

export interface PlayerState {
  position: Vec2
  width: number
  height: number
  velocity: Vec2
  isGrounded: boolean
  autoMoveForce: number
  maxAutoMoveSpeed: number
  jumpImpulse: number
  trail: TrailSample[]
  activePlatformContacts: string[]
}

export interface GameWorldState {
  // Unity Time Control (Phase 2)
  timeScale: number
  fixedDeltaTime: number
  isTacticalPause: boolean
  selectedPlatformId: string | null
  lastRaycastHit: string
  stepCount: number
  worldWidth: number
  worldHeight: number
  player: PlayerState
  platforms: CurvePlatformState[]
  staticGeometry: StaticBox[]
  // Phase 4 Visuals & Kinetic Feedback
  cameraShake: CameraShakeState
  impactRing: ImpactRing | null
}

const DEFAULT_FIXED_DT = 0.02
const TACTICAL_TIME_SCALE = 0.05
const GRAVITY = -22
const IMPACT_VELOCITY_THRESHOLD = 4.2
const MAX_IMPACT_VELOCITY = 18.0
const MIN_SHAKE_AMPLITUDE_PX = 4
const MAX_SHAKE_AMPLITUDE_PX = 20
const MIN_SHAKE_DURATION = 0.12
const MAX_SHAKE_DURATION = 0.36

function lerpUnclamped(a: number, b: number, t: number): number {
  return a + (b - a) * t
}

export function createInitialWorld(): GameWorldState {
  const platforms: CurvePlatformState[] = [
    {
      id: 'plat_elevator',
      name: 'CurvePlatform_Lift_01',
      width: 2.6,
      height: 0.42,
      startPoint: { x: 5.5, y: 1.8 },
      endPoint: { x: 5.5, y: 5.6 },
      duration: 1.9,
      movementCurve: CURVE_PRESETS.kineticWhip,
      currentTime: 0,
      isPlaying: true,
      position: { x: 5.5, y: 1.8 },
      previousPosition: { x: 5.5, y: 1.8 },
      velocity: { x: 0, y: 0 },
      acceleration: { x: 0, y: 0 },
      normalizedTime: 0,
      evaluatedValue: 0,
      baseColor: '#00E5FF',
    },
    {
      id: 'plat_shuttle',
      name: 'CurvePlatform_Shuttle_02',
      width: 2.8,
      height: 0.42,
      startPoint: { x: 9.2, y: 4.5 },
      endPoint: { x: 14.2, y: 4.5 },
      duration: 2.2,
      movementCurve: CURVE_PRESETS.easeInOut,
      currentTime: 0.6,
      isPlaying: true,
      position: { x: 9.2, y: 4.5 },
      previousPosition: { x: 9.2, y: 4.5 },
      velocity: { x: 0, y: 0 },
      acceleration: { x: 0, y: 0 },
      normalizedTime: 0,
      evaluatedValue: 0,
      baseColor: '#FF2A85',
    },
    {
      id: 'plat_launcher',
      name: 'CurvePlatform_Catapult_03',
      width: 2.4,
      height: 0.42,
      startPoint: { x: 15.8, y: 2.2 },
      endPoint: { x: 18.2, y: 6.4 },
      duration: 1.6,
      movementCurve: CURVE_PRESETS.kineticWhip,
      currentTime: 0.2,
      isPlaying: true,
      position: { x: 15.8, y: 2.2 },
      previousPosition: { x: 15.8, y: 2.2 },
      velocity: { x: 0, y: 0 },
      acceleration: { x: 0, y: 0 },
      normalizedTime: 0,
      evaluatedValue: 0,
      baseColor: '#FFB800',
    },
  ]

  // Initialize exact curve positions at t = currentTime
  for (const p of platforms) {
    const pp = pingPong(p.currentTime, p.duration)
    p.normalizedTime = pp / p.duration
    p.evaluatedValue = evaluateCurve(p.movementCurve, p.normalizedTime)
    p.position = {
      x: lerpUnclamped(p.startPoint.x, p.endPoint.x, p.evaluatedValue),
      y: lerpUnclamped(p.startPoint.y, p.endPoint.y, p.evaluatedValue),
    }
    p.previousPosition = { ...p.position }
  }

  return {
    timeScale: 1.0,
    fixedDeltaTime: DEFAULT_FIXED_DT,
    isTacticalPause: false,
    selectedPlatformId: null,
    lastRaycastHit: 'NONE',
    stepCount: 0,
    worldWidth: 20,
    worldHeight: 10,
    player: {
      position: { x: 2.2, y: 2.6 },
      width: 0.72,
      height: 0.72,
      velocity: { x: 0, y: 0 },
      isGrounded: false,
      autoMoveForce: 8.0,
      maxAutoMoveSpeed: 4.4,
      jumpImpulse: 10.2,
      trail: [],
      activePlatformContacts: [],
    },
    platforms,
    staticGeometry: [
      { id: 'floor_left', x: 2.2, y: 0.6, width: 4.4, height: 0.8 },
      { id: 'floor_mid', x: 10.0, y: 0.6, width: 5.0, height: 0.8 },
      { id: 'floor_right', x: 17.8, y: 0.6, width: 4.4, height: 0.8 },
    ],
    cameraShake: {
      active: false,
      elapsed: 0,
      duration: 0,
      amplitude: 0,
      offsetX: 0,
      offsetY: 0,
      lastImpactForce: 0,
      lastImpactPlatform: 'NONE',
      lastAmplitude: 0,
      lastDuration: 0,
      impactCount: 0,
    },
    impactRing: null,
  }
}

export function setTacticalPause(world: GameWorldState, active: boolean): void {
  world.isTacticalPause = active
  world.timeScale = active ? TACTICAL_TIME_SCALE : 1.0
  world.fixedDeltaTime = active ? DEFAULT_FIXED_DT * TACTICAL_TIME_SCALE : DEFAULT_FIXED_DT
}

export function triggerPlayerJump(world: GameWorldState): boolean {
  const player = world.player
  if (!player.isGrounded) return false
  if (player.velocity.y < 0) {
    player.velocity.y = 0
  }
  player.velocity.y += player.jumpImpulse
  player.isGrounded = false
  return true
}

export function respawnPlayer(world: GameWorldState): void {
  world.player.position = { x: 2.2, y: 2.6 }
  world.player.velocity = { x: 0, y: 0 }
  world.player.isGrounded = false
  world.player.trail = []
  world.player.activePlatformContacts = []
}

/**
 * Triggers a proportional camera shake (mirrors ImpactCameraShake.TriggerShakeFromImpact).
 */
export function triggerImpactCameraShake(
  world: GameWorldState,
  impactVelocity: number,
  platformName: string,
  contactPoint: Vec2,
): void {
  if (impactVelocity < IMPACT_VELOCITY_THRESHOLD) return

  const denom = Math.max(0.01, MAX_IMPACT_VELOCITY - IMPACT_VELOCITY_THRESHOLD)
  const normalizedForce = Math.max(0, Math.min(1, (impactVelocity - IMPACT_VELOCITY_THRESHOLD) / denom))

  const amplitude = MIN_SHAKE_AMPLITUDE_PX + (MAX_SHAKE_AMPLITUDE_PX - MIN_SHAKE_AMPLITUDE_PX) * normalizedForce
  const duration = MIN_SHAKE_DURATION + (MAX_SHAKE_DURATION - MIN_SHAKE_DURATION) * normalizedForce

  world.cameraShake = {
    active: true,
    elapsed: 0,
    duration,
    amplitude,
    offsetX: 0,
    offsetY: 0,
    lastImpactForce: impactVelocity,
    lastImpactPlatform: platformName,
    lastAmplitude: amplitude,
    lastDuration: duration,
    impactCount: world.cameraShake.impactCount + 1,
  }

  world.impactRing = {
    x: contactPoint.x,
    y: contactPoint.y,
    radius: 0.25,
    alpha: 1,
  }
}

/**
 * Advances active camera shake & impact ring using unscaled deltaTime.
 */
export function updateVisualFeedback(world: GameWorldState, unscaledDt: number): void {
  const shake = world.cameraShake
  if (shake.active) {
    shake.elapsed += unscaledDt
    if (shake.elapsed >= shake.duration) {
      shake.active = false
      shake.offsetX = 0
      shake.offsetY = 0
    } else {
      const progress = shake.elapsed / shake.duration
      const damper = 1 - progress
      const currentAmp = shake.amplitude * damper * damper
      const angle = Math.random() * Math.PI * 2
      shake.offsetX = Math.cos(angle) * currentAmp
      shake.offsetY = Math.sin(angle) * currentAmp
    }
  }

  if (world.impactRing) {
    world.impactRing.radius += unscaledDt * 5.2
    world.impactRing.alpha -= unscaledDt * 2.4
    if (world.impactRing.alpha <= 0) {
      world.impactRing = null
    }
  }
}

/**
 * Positions the player for an immediate high-velocity CurvePlatform catapult collision
 * to test TrailController (neon red/orange) and ImpactCameraShake live.
 */
export function triggerCatapultTest(world: GameWorldState): void {
  setTacticalPause(world, false)
  const plat = world.platforms[0]
  if (!plat) return

  // Set platform into its rapid upward whip phase and launch the player from contact
  plat.currentTime = plat.duration * 0.72
  const pp = pingPong(plat.currentTime, plat.duration)
  plat.normalizedTime = pp / plat.duration
  plat.evaluatedValue = evaluateCurve(plat.movementCurve, plat.normalizedTime)
  plat.position = {
    x: lerpUnclamped(plat.startPoint.x, plat.endPoint.x, plat.evaluatedValue),
    y: lerpUnclamped(plat.startPoint.y, plat.endPoint.y, plat.evaluatedValue),
  }

  world.player.position = {
    x: plat.position.x,
    y: plat.position.y + plat.height * 0.5 + world.player.height * 0.5 + 0.05,
  }
  world.player.velocity = { x: 8.8, y: 12.6 }
  world.player.isGrounded = false
  world.player.activePlatformContacts = []

  const impactForce = Math.hypot(world.player.velocity.x - plat.velocity.x, world.player.velocity.y - plat.velocity.y)
  triggerImpactCameraShake(world, Math.max(impactForce, 14.2), plat.name, {
    x: plat.position.x,
    y: plat.position.y + plat.height * 0.5,
  })
}

/**
 * Mirrors Unity's Physics2D.GetRayIntersection(Camera.main.ScreenPointToRay(mousePos))
 * Active ONLY during Tactical Pause (Phase 2 rule).
 */
export function raycastPickPlatform(world: GameWorldState, worldPoint: Vec2): string | null {
  if (!world.isTacticalPause) {
    return world.selectedPlatformId
  }

  for (const plat of world.platforms) {
    const halfW = plat.width * 0.5
    const halfH = plat.height * 0.5
    if (
      worldPoint.x >= plat.position.x - halfW &&
      worldPoint.x <= plat.position.x + halfW &&
      worldPoint.y >= plat.position.y - halfH &&
      worldPoint.y <= plat.position.y + halfH
    ) {
      world.selectedPlatformId = plat.id
      plat.movementCurve = ensureThreeKeyframes(plat.movementCurve)
      world.lastRaycastHit = plat.name
      return plat.id
    }
  }

  world.selectedPlatformId = null
  world.lastRaycastHit = 'EMPTY_SPACE (Deselected)'
  return null
}

export function selectPlatformById(world: GameWorldState, id: string | null): void {
  const found = world.platforms.find((p) => p.id === id)
  if (!found) {
    world.selectedPlatformId = null
    world.lastRaycastHit = 'EMPTY_SPACE (Deselected)'
    return
  }
  found.movementCurve = ensureThreeKeyframes(found.movementCurve)
  world.selectedPlatformId = found.id
  world.lastRaycastHit = `${found.name} (Hierarchy)`
}

export function updateSelectedPlatformMiddleKeyframe(
  world: GameWorldState,
  time: number,
  value: number,
): void {
  const plat = world.platforms.find((p) => p.id === world.selectedPlatformId)
  if (!plat) return
  plat.movementCurve = mutateMiddleKeyframe(plat.movementCurve, time, value)
}

/**
 * Advances one FixedUpdate physics step (fixedDeltaTime in scaled game time).
 */
export function stepFixedPhysics(world: GameWorldState): void {
  const dt = world.fixedDeltaTime
  const player = world.player

  // 1. Update Kinematic CurvePlatforms (MovePosition equivalent)
  for (const plat of world.platforms) {
    if (!plat.isPlaying || plat.duration <= 0) {
      plat.velocity = { x: 0, y: 0 }
      plat.acceleration = { x: 0, y: 0 }
      continue
    }

    const fullCycle = plat.duration * 2
    plat.currentTime = (plat.currentTime + dt) % fullCycle
    const pp = pingPong(plat.currentTime, plat.duration)
    plat.normalizedTime = pp / plat.duration
    plat.evaluatedValue = evaluateCurve(plat.movementCurve, plat.normalizedTime)

    const targetX = lerpUnclamped(plat.startPoint.x, plat.endPoint.x, plat.evaluatedValue)
    const targetY = lerpUnclamped(plat.startPoint.y, plat.endPoint.y, plat.evaluatedValue)

    const prevVx = plat.velocity.x
    const prevVy = plat.velocity.y
    const vx = (targetX - plat.position.x) / dt
    const vy = (targetY - plat.position.y) / dt

    plat.previousPosition = { ...plat.position }
    plat.position = { x: targetX, y: targetY }
    plat.velocity = { x: vx, y: vy }
    plat.acceleration = { x: (vx - prevVx) / dt, y: (vy - prevVy) / dt }
  }

  // 2. Dynamic PlayerController FixedUpdate: constant subtle rightward force + gravity
  if (player.velocity.x < player.maxAutoMoveSpeed) {
    player.velocity.x += player.autoMoveForce * dt
  }
  player.velocity.y += GRAVITY * dt

  // Subtle air drag only above high speed
  player.velocity.x *= 1 - 0.08 * dt

  player.position.x += player.velocity.x * dt
  player.position.y += player.velocity.y * dt
  player.isGrounded = false

  const pHalfW = player.width * 0.5
  const pHalfH = player.height * 0.5

  // 3. Resolve AABB collisions against static floors
  for (const box of world.staticGeometry) {
    resolveBoxCollision(player, pHalfW, pHalfH, box.x, box.y, box.width * 0.5, box.height * 0.5, 0, 0)
  }

  // 4. Resolve AABB collisions against Kinematic CurvePlatforms with kinetic energy transfer
  const currentContacts: string[] = []
  for (const plat of world.platforms) {
    const preRelSpeed = Math.hypot(
      player.velocity.x - plat.velocity.x,
      player.velocity.y - plat.velocity.y,
    )
    const hit = resolveBoxCollision(
      player,
      pHalfW,
      pHalfH,
      plat.position.x,
      plat.position.y,
      plat.width * 0.5,
      plat.height * 0.5,
      plat.velocity.x,
      plat.velocity.y,
    )
    if (hit !== 'none') {
      currentContacts.push(plat.id)
      const wasInContact = player.activePlatformContacts.includes(plat.id)
      if (!wasInContact) {
        triggerImpactCameraShake(world, preRelSpeed, plat.name, {
          x: player.position.x,
          y: player.position.y - pHalfH,
        })
      }
    }
    if (hit === 'top') {
      // Transfer horizontal & upward kinetic momentum from Kinematic MovePosition velocity
      player.velocity.x = Math.max(player.velocity.x, plat.velocity.x * 0.92 + player.autoMoveForce * dt)
      if (plat.velocity.y > player.velocity.y) {
        player.velocity.y = plat.velocity.y * 1.15
      }
    } else if (hit === 'side') {
      // Horizontal catapult impact from side of moving curve platform
      if (Math.abs(plat.velocity.x) > Math.abs(player.velocity.x)) {
        player.velocity.x = plat.velocity.x * 1.2
      }
    }
  }
  player.activePlatformContacts = currentContacts

  // Wrap around arena horizontally or respawn if fallen into pit
  if (player.position.x > world.worldWidth + 0.6 || player.position.y < -1.5) {
    respawnPlayer(world)
  }

  // Record kinetic trail sample with speed for TrailController (Phase 4)
  world.stepCount++
  const speed = Math.hypot(player.velocity.x, player.velocity.y)
  player.trail.push({ x: player.position.x, y: player.position.y, speed })
  if (player.trail.length > 42) {
    player.trail.shift()
  }
}

function resolveBoxCollision(
  player: PlayerState,
  pHalfW: number,
  pHalfH: number,
  bx: number,
  by: number,
  bHalfW: number,
  bHalfH: number,
  bvx: number,
  bvy: number,
): 'none' | 'top' | 'bottom' | 'side' {
  const dx = player.position.x - bx
  const dy = player.position.y - by
  const overlapX = pHalfW + bHalfW - Math.abs(dx)
  const overlapY = pHalfH + bHalfH - Math.abs(dy)

  if (overlapX <= 0 || overlapY <= 0) {
    return 'none'
  }

  if (overlapY <= overlapX) {
    if (dy >= 0) {
      player.position.y = by + bHalfH + pHalfH
      if (player.velocity.y <= bvy) {
        player.velocity.y = Math.max(0, bvy)
      }
      player.isGrounded = true
      return 'top'
    } else {
      player.position.y = by - bHalfH - pHalfH
      if (player.velocity.y > bvy) {
        player.velocity.y = bvy
      }
      return 'bottom'
    }
  } else {
    if (dx >= 0) {
      player.position.x = bx + bHalfW + pHalfW
      if (player.velocity.x < bvx) player.velocity.x = bvx
    } else {
      player.position.x = bx - bHalfW - pHalfW
      if (player.velocity.x > bvx) player.velocity.x = bvx
    }
    return 'side'
  }
}
