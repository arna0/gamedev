export type PlayerMovementState = 'GROUNDED' | 'AIRBORNE' | 'WALLSLIDING' | 'DASHING' | 'RAIL'
export type WeaponKind = 'handcannon' | 'gravrifle'
export type BiomeId = 'slums' | 'spires' | 'nexus'

export interface BiomeConfig {
  id: BiomeId
  name: string
  gravityModifier: number
  fogDensity: number
  bgTop: string
  bgMid: string
  bgLow: string
  bgBottom: string
  accent: string
  rainIntensity: number
}

export const BIOMES: Record<BiomeId, BiomeConfig> = {
  slums: {
    id: 'slums',
    name: 'SECTOR 01: SLUMS',
    gravityModifier: 1.0,
    fogDensity: 0.055,
    bgTop: '#D6D9DD',
    bgMid: '#7D838A',
    bgLow: '#2A2E34',
    bgBottom: '#08090B',
    accent: '#00F0FF',
    rainIntensity: 1.0,
  },
  spires: {
    id: 'spires',
    name: 'SECTOR 02: CORPORATE SPIRES',
    gravityModifier: 0.82,
    fogDensity: 0.032,
    bgTop: '#EDF2F7',
    bgMid: '#94A3B8',
    bgLow: '#334155',
    bgBottom: '#090D14',
    accent: '#FF2A3C',
    rainIntensity: 1.35,
  },
  nexus: {
    id: 'nexus',
    name: 'SECTOR 03: UNDERGROUND NEXUS',
    gravityModifier: 1.22,
    fogDensity: 0.085,
    bgTop: '#8C949E',
    bgMid: '#3C434C',
    bgLow: '#15191F',
    bgBottom: '#040507',
    accent: '#00F0FF',
    rainIntensity: 0.45,
  },
}

export interface BreakableGlassWall {
  id: string
  x: number
  y: number
  width: number
  height: number
  shatterThreshold: number
  shattered: boolean
}

export interface GlassShard {
  x: number
  y: number
  w: number
  h: number
  vx: number
  vy: number
  angle: number
  angularVel: number
  life: number
  maxLife: number
}

export interface MagneticRailTrack {
  id: string
  xMin: number
  xMax: number
  y: number
  direction: 1 | -1
}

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

export interface KineticPad {
  id: string
  kind: 'lift' | 'catapult'
  x: number
  y: number
  width: number
  height: number
  activeTimer: number
  cooldown: number
}

export interface DustPuff {
  x: number
  y: number
  vx: number
  vy: number
  radius: number
  alpha: number
}

export interface DynamicTarget {
  id: string
  label: string
  kind: 'sentinel' | 'crate'
  x: number
  y: number
  width: number
  height: number
  vx: number
  vy: number
  angle: number
  angularVel: number
  mass: number
  aiState?: 'patrol' | 'chase' | 'shoot' | 'baton' | 'knockback'
  facing?: number
  animClock?: number
  attackTimer?: number
  knockbackTimer?: number
}

export interface ProjectileEntity {
  id: number
  weapon: WeaponKind
  x: number
  y: number
  vx: number
  vy: number
  mass: number
  gravityScale: number
  knockbackMultiplier: number
  life: number
  trail: Vec2[]
}

export interface GravSingularity {
  id: number
  x: number
  y: number
  radius: number
  remaining: number
  duration: number
  tetheredIds: string[]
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

export interface WeaponSlotState {
  kind: WeaponKind
  name: string
  ammo: number
  maxAmmo: number
  fireCooldown: number
  cooldownTimer: number
  reloadDuration: number
  reloadTimer: number
  isReloading: boolean
  shotsFired: number
}

export interface KineticShadowWorld {
  worldWidth: number
  worldHeight: number
  biome: BiomeConfig
  time: {
    tacticalHeld: boolean
    timeScale: number
    fixedDeltaTime: number
  }
  blocks: SolidBlock[]
  glassWalls: BreakableGlassWall[]
  glassShards: GlassShard[]
  magneticRails: MagneticRailTrack[]
  kineticPads: KineticPad[]
  dustPuffs: DustPuff[]
  dynamicTargets: DynamicTarget[]
  projectiles: ProjectileEntity[]
  singularities: GravSingularity[]
  nextEntityId: number
  player: {
    x: number
    y: number
    width: number
    height: number
    vx: number
    vy: number
    mass: number
    gravityScale: number
    restitution: number
    facing: number
    state: PlayerMovementState
    isGrounded: boolean
    isTouchingWall: boolean
    wallNormalX: number
    linearDrag: number
    materialFriction: number
    wallJumpLockTimer: number
    jumpBufferTimer: number
    onRailId: string | null
    railRemountCooldown: number
    // Animation state timers & procedural smoothing (PlayerFluidAnimator)
    animClock: number
    lastRunFrame: number
    smoothedSpeed: number
    smoothedVelY: number
    fireAnimTimer: number
    slideTimer: number
    rollTimer: number
    wallKickTimer: number
    massOverrideTimer: number
  }
  railStats: {
    mounts: number
    explosiveDerails: number
    glassShatters: number
  }
  cyberware: {
    // Implant 1: Density Anchor
    anchorHeld: boolean
    isAnchored: boolean
    anchorSlamCount: number
    lastSlamTargetsHit: number
    // Implant 2: Momentum Capacitor
    capacitorStored: number
    capacitorMax: number
    capacitorDischarges: number
    lastDischargedBonus: number
    // Implant 3: Frictionless Chassis
    frictionlessActive: boolean
    bounceCount: number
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
  weapons: {
    equippedIndex: number
    slots: [WeaponSlotState, WeaponSlotState]
    aimWorld: Vec2
    aimDir: Vec2
    recoilLaunches: number
    knockbackHits: number
    singularitiesCreated: number
    activeSpringJoints: number
  }
  input: {
    moveX: number
  }
  afterimages: DashAfterimage[]
  sparks: Spark[]
  rain: RainDrop[]
  blastRing: { x: number; y: number; radius: number; alpha: number; color: string } | null
  eventLog: string[]
}

const GRAVITY = -28
const MAX_MOVE_SPEED = 9.0
const JUMP_IMPULSE = 13.5
const WALL_JUMP_IMPULSE_X = 12.0
const WALL_JUMP_IMPULSE_Y = 13.0
const BASE_LINEAR_DRAG = 0.35
const WALL_SLIDE_DRAG = 6.5
const AIRBORNE_FRICTION = 0.0
const MOVING_GROUND_FRICTION = 0.15
const STOPPING_GROUND_FRICTION = 2.5

const HANDCANNON_SPEED = 30.0
const HANDCANNON_MASS = 0.65
const HANDCANNON_RECOIL = HANDCANNON_MASS * HANDCANNON_SPEED // Exact Conservation of Momentum: p = m * v = 19.5 N·s

const GRAVRIFLE_SPEED = 24.0
const GRAVRIFLE_MASS = 0.6
const GRAVRIFLE_RECOIL = 4.5
const VORTEX_RADIUS = 6.5
const VORTEX_DURATION = 2.4

function createDefaultTargets(): DynamicTarget[] {
  return [
    {
      id: 'sentinel_01',
      label: 'Sentinel_01',
      kind: 'sentinel',
      x: 16.4,
      y: 2.0,
      width: 0.72,
      height: 1.32,
      vx: 0,
      vy: 0,
      angle: 0,
      angularVel: 0,
      mass: 1.4,
    },
    {
      id: 'sentinel_02',
      label: 'Sentinel_02',
      kind: 'sentinel',
      x: 19.8,
      y: 6.6,
      width: 0.72,
      height: 1.32,
      vx: 0,
      vy: 0,
      angle: 0,
      angularVel: 0,
      mass: 1.4,
    },
    {
      id: 'crate_01',
      label: 'Crate_A',
      kind: 'crate',
      x: 15.2,
      y: 1.8,
      width: 0.85,
      height: 0.85,
      vx: 0,
      vy: 0,
      angle: 0,
      angularVel: 0,
      mass: 1.1,
    },
    {
      id: 'crate_02',
      label: 'Crate_B',
      kind: 'crate',
      x: 17.8,
      y: 1.8,
      width: 0.9,
      height: 0.9,
      vx: 0,
      vy: 0,
      angle: 0,
      angularVel: 0,
      mass: 1.2,
    },
    {
      id: 'crate_03',
      label: 'Crate_C',
      kind: 'crate',
      x: 18.2,
      y: 6.5,
      width: 0.78,
      height: 0.78,
      vx: 0,
      vy: 0,
      angle: 0,
      angularVel: 0,
      mass: 0.9,
    },
    {
      id: 'crate_04',
      label: 'Crate_D',
      kind: 'crate',
      x: 7.4,
      y: 1.8,
      width: 0.85,
      height: 0.85,
      vx: 0,
      vy: 0,
      angle: 0,
      angularVel: 0,
      mass: 1.0,
    },
  ]
}

function createDefaultGlassWalls(): BreakableGlassWall[] {
  return [
    {
      id: 'glass_rail_exit',
      x: 14.3,
      y: 5.5,
      width: 0.28,
      height: 3.1,
      shatterThreshold: 140,
      shattered: false,
    },
    {
      id: 'glass_corridor',
      x: 8.6,
      y: 2.55,
      width: 0.28,
      height: 2.7,
      shatterThreshold: 140,
      shattered: false,
    },
  ]
}

export function createKineticShadowWorld(biomeId: BiomeId = 'slums'): KineticShadowWorld {
  const rain: RainDrop[] = []
  for (let i = 0; i < 110; i++) {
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
    biome: BIOMES[biomeId],
    time: {
      tacticalHeld: false,
      timeScale: 1.0,
      fixedDeltaTime: 0.02,
    },
    blocks: [
      { id: 'ground_left', x: 5.8, y: 0.6, width: 11.6, height: 1.2 },
      { id: 'ground_right', x: 18.4, y: 0.6, width: 11.2, height: 1.2 },
      { id: 'wall_outer_left', x: 0.25, y: 6.0, width: 0.5, height: 12.0 },
      { id: 'wall_outer_right', x: 23.75, y: 6.0, width: 0.5, height: 12.0 },
      // Left step platform leading onto the Magnetic Rail
      { id: 'ledge_low_left', x: 3.5, y: 3.3, width: 3.6, height: 0.42 },
      // Wall-jump pillar on right
      { id: 'pillar_right', x: 16.0, y: 8.2, width: 0.8, height: 4.2 },
      // Elevated landing ledge past the Breakable Glass
      { id: 'ledge_high_right', x: 18.8, y: 4.1, width: 6.4, height: 0.45 },
      // Upper vantage ledge
      { id: 'bridge_top', x: 10.6, y: 9.0, width: 4.8, height: 0.42 },
    ],
    glassWalls: createDefaultGlassWalls(),
    glassShards: [],
    magneticRails: [
      { id: 'rail_central', xMin: 5.6, xMax: 13.4, y: 4.4, direction: 1 },
    ],
    kineticPads: [
      { id: 'kinetic_lift_01', kind: 'lift', x: 1.5, y: 1.45, width: 1.3, height: 0.55, activeTimer: 0, cooldown: 0 },
      { id: 'kinetic_catapult_01', kind: 'catapult', x: 4.6, y: 1.4, width: 1.4, height: 0.45, activeTimer: 0, cooldown: 0 },
    ],
    dustPuffs: [],
    dynamicTargets: createDefaultTargets(),
    projectiles: [],
    singularities: [],
    nextEntityId: 1,
    player: {
      x: 2.6,
      y: 2.1,
      width: 0.62,
      height: 1.18,
      vx: 0,
      vy: 0,
      mass: 1.0,
      gravityScale: 1.0,
      restitution: 0.0,
      facing: 1,
      state: 'AIRBORNE',
      isGrounded: false,
      isTouchingWall: false,
      wallNormalX: 0,
      linearDrag: BASE_LINEAR_DRAG,
      materialFriction: AIRBORNE_FRICTION,
      wallJumpLockTimer: 0,
      jumpBufferTimer: 0,
      onRailId: null,
      railRemountCooldown: 0,
      animClock: 0,
      lastRunFrame: -1,
      smoothedSpeed: 0,
      smoothedVelY: 0,
      fireAnimTimer: 0,
      slideTimer: 0,
      rollTimer: 0,
      wallKickTimer: 0,
      massOverrideTimer: 0,
    },
    railStats: {
      mounts: 0,
      explosiveDerails: 0,
      glassShatters: 0,
    },
    cyberware: {
      anchorHeld: false,
      isAnchored: false,
      anchorSlamCount: 0,
      lastSlamTargetsHit: 0,
      capacitorStored: 0,
      capacitorMax: 18.0,
      capacitorDischarges: 0,
      lastDischargedBonus: 0,
      frictionlessActive: false,
      bounceCount: 0,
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
    weapons: {
      equippedIndex: 0,
      slots: [
        {
          kind: 'handcannon',
          name: 'Kinetic Handcannon',
          ammo: 6,
          maxAmmo: 6,
          fireCooldown: 0.35,
          cooldownTimer: 0,
          reloadDuration: 1.1,
          reloadTimer: 0,
          isReloading: false,
          shotsFired: 0,
        },
        {
          kind: 'gravrifle',
          name: 'Grav-Tether Rifle',
          ammo: 4,
          maxAmmo: 4,
          fireCooldown: 0.55,
          cooldownTimer: 0,
          reloadDuration: 1.4,
          reloadTimer: 0,
          isReloading: false,
          shotsFired: 0,
        },
      ],
      aimWorld: { x: 12, y: 3.5 },
      aimDir: { x: 1, y: 0 },
      recoilLaunches: 0,
      knockbackHits: 0,
      singularitiesCreated: 0,
      activeSpringJoints: 0,
    },
    input: {
      moveX: 0,
    },
    afterimages: [],
    sparks: [],
    rain,
    blastRing: null,
    eventLog: ['SYS::KINETIC_SHADOW PHASE_3 CYBERWARE_ONLINE'],
  }
}

function logEvent(world: KineticShadowWorld, line: string): void {
  world.eventLog.unshift(line)
  if (world.eventLog.length > 7) {
    world.eventLog.pop()
  }
}

export function getEquippedWeapon(world: KineticShadowWorld): WeaponSlotState {
  return world.weapons.slots[world.weapons.equippedIndex]
}

export function equipWeapon(world: KineticShadowWorld, index: number): void {
  if (index < 0 || index >= world.weapons.slots.length) return
  if (world.weapons.equippedIndex === index) return
  world.weapons.equippedIndex = index
  logEvent(world, `EQUIP::${world.weapons.slots[index].name.toUpperCase()}`)
}

export function updateAimWorld(world: KineticShadowWorld, target: Vec2): void {
  world.weapons.aimWorld = target
  const dx = target.x - world.player.x
  const dy = target.y - world.player.y
  const len = Math.hypot(dx, dy)
  if (len > 0.001) {
    world.weapons.aimDir = { x: dx / len, y: dy / len }
    if (Math.abs(dx) > 0.05) {
      world.player.facing = dx >= 0 ? 1 : -1
    }
  }
}

export function reloadCurrentWeapon(world: KineticShadowWorld): void {
  const w = getEquippedWeapon(world)
  if (w.isReloading || w.ammo >= w.maxAmmo) return
  w.isReloading = true
  w.reloadTimer = w.reloadDuration
  logEvent(world, `RELOAD::${w.name} (${w.reloadDuration.toFixed(1)}s)`)
}

export function fireCurrentWeapon(world: KineticShadowWorld, dirOverride?: Vec2): boolean {
  const w = getEquippedWeapon(world)
  if (w.isReloading || w.cooldownTimer > 0) return false
  if (w.ammo <= 0) {
    reloadCurrentWeapon(world)
    return false
  }

  const rawDir = dirOverride ?? world.weapons.aimDir
  const mag = Math.hypot(rawDir.x, rawDir.y)
  const dir = mag > 0.001 ? { x: rawDir.x / mag, y: rawDir.y / mag } : { x: world.player.facing, y: 0 }
  world.weapons.aimDir = dir

  const p = world.player
  const spawnX = p.x + dir.x * 0.72
  const spawnY = p.y + dir.y * 0.72

  if (w.kind === 'handcannon') {
    world.projectiles.push({
      id: world.nextEntityId++,
      weapon: 'handcannon',
      x: spawnX,
      y: spawnY,
      vx: dir.x * HANDCANNON_SPEED,
      vy: dir.y * HANDCANNON_SPEED,
      mass: HANDCANNON_MASS,
      gravityScale: 0.35,
      knockbackMultiplier: 0.65,
      life: 3.5,
      trail: [{ x: spawnX, y: spawnY }],
    })

    // Massive opposite recoil impulse on the player's Dynamic Rigidbody2D
    const recoilDir = { x: -dir.x, y: -dir.y }
    if (recoilDir.y > 0.35 && p.vy < 0) {
      p.vy = 0
    }
    p.vx += (recoilDir.x * HANDCANNON_RECOIL) / p.mass
    p.vy += (recoilDir.y * HANDCANNON_RECOIL) / p.mass
    if (recoilDir.y > 0.3) {
      p.isGrounded = false
      world.weapons.recoilLaunches += 1
    }

    // Muzzle flash red sparks
    for (let i = 0; i < 10; i++) {
      world.sparks.push({
        x: spawnX,
        y: spawnY,
        vx: dir.x * (5 + Math.random() * 8) + (Math.random() - 0.5) * 4,
        vy: dir.y * (5 + Math.random() * 8) + (Math.random() - 0.5) * 4,
        alpha: 1,
        color: '#FF2A3C',
      })
    }

    logEvent(world, `FIRE::Handcannon RECOIL=(${(recoilDir.x * HANDCANNON_RECOIL).toFixed(1)}, ${(recoilDir.y * HANDCANNON_RECOIL).toFixed(1)})`)
  } else {
    // Grav-Tether Rifle: zero-gravity bolt
    world.projectiles.push({
      id: world.nextEntityId++,
      weapon: 'gravrifle',
      x: spawnX,
      y: spawnY,
      vx: dir.x * GRAVRIFLE_SPEED,
      vy: dir.y * GRAVRIFLE_SPEED,
      mass: GRAVRIFLE_MASS,
      gravityScale: 0, // Ignores gravity completely
      knockbackMultiplier: 0.35,
      life: 4.0,
      trail: [{ x: spawnX, y: spawnY }],
    })

    p.vx += (-dir.x * GRAVRIFLE_RECOIL) / p.mass
    p.vy += (-dir.y * GRAVRIFLE_RECOIL) / p.mass

    for (let i = 0; i < 8; i++) {
      world.sparks.push({
        x: spawnX,
        y: spawnY,
        vx: dir.x * (4 + Math.random() * 6) + (Math.random() - 0.5) * 3,
        vy: dir.y * (4 + Math.random() * 6) + (Math.random() - 0.5) * 3,
        alpha: 1,
        color: '#00F0FF',
      })
    }

    logEvent(world, 'FIRE::Grav-Tether Rifle (gravityScale=0.0)')
  }

  w.ammo -= 1
  w.shotsFired += 1
  w.cooldownTimer = w.fireCooldown
  world.player.fireAnimTimer = 0.28
  if (w.ammo <= 0) {
    reloadCurrentWeapon(world)
  }
  return true
}

export function triggerSlide(world: KineticShadowWorld): void {
  const p = world.player
  if (!p.isGrounded || Math.abs(p.vx) < 2.2 || p.slideTimer > 0) return
  p.slideTimer = 0.42
  p.vx += p.facing * 5.2
  spawnDustBurst(world, p.x, p.y - p.height * 0.5, 5)
}

function spawnDustBurst(world: KineticShadowWorld, x: number, y: number, count: number): void {
  for (let i = 0; i < count; i++) {
    world.dustPuffs.push({
      x: x + (Math.random() - 0.5) * 0.25,
      y: y + 0.05,
      vx: (Math.random() - 0.5) * 2.2,
      vy: 0.5 + Math.random() * 1.4,
      radius: 0.1 + Math.random() * 0.12,
      alpha: 0.65,
    })
  }
}

export function triggerRecoilJumpTest(world: KineticShadowWorld): void {
  equipWeapon(world, 0)
  const w = getEquippedWeapon(world)
  w.cooldownTimer = 0
  w.isReloading = false
  if (w.ammo <= 0) w.ammo = w.maxAmmo

  // Aim diagonally downward so recoil launches the operative up & right!
  const aimDown: Vec2 = { x: -0.22, y: -0.975 }
  world.weapons.aimWorld = { x: world.player.x + aimDown.x * 3, y: world.player.y + aimDown.y * 3 }
  fireCurrentWeapon(world, aimDown)
}

export function triggerGravBlackHoleTest(world: KineticShadowWorld): void {
  equipWeapon(world, 1)
  const w = getEquippedWeapon(world)
  w.cooldownTimer = 0
  w.isReloading = false
  if (w.ammo <= 0) w.ammo = w.maxAmmo

  // Aim directly toward the dynamic crate & sentinel cluster at (16.4, 2.2)
  const targetPoint = { x: 16.4, y: 2.2 }
  // Place operative with clear line of sight below the tower gap
  world.player.x = 11.4
  world.player.y = 2.0
  world.player.vx = 0
  world.player.vy = 0
  updateAimWorld(world, targetPoint)
  fireCurrentWeapon(world)
}

export function requestJump(world: KineticShadowWorld): void {
  world.player.jumpBufferTimer = 0.12
}

export function setBiomeLocation(world: KineticShadowWorld, biomeId: BiomeId): void {
  world.biome = BIOMES[biomeId]
}

export function setTacticalPauseHeld(world: KineticShadowWorld, held: boolean): void {
  world.time.tacticalHeld = held
}

export function updateTimeController(world: KineticShadowWorld, unscaledDt: number): void {
  const target = world.time.tacticalHeld ? 0.05 : 1.0
  const rate = world.time.tacticalHeld ? 14.0 : 12.0
  let next = world.time.timeScale + (target - world.time.timeScale) * Math.min(1, unscaledDt * rate)
  if (Math.abs(next - target) <= 0.001) next = target
  world.time.timeScale = Math.max(0.01, Math.min(1.0, next))
  world.time.fixedDeltaTime = 0.02 * world.time.timeScale

  // Procedural Animator Smoothing (unscaled so transitions stay silky even at 5% timeScale)
  const p = world.player
  p.smoothedSpeed += (Math.abs(p.vx) - p.smoothedSpeed) * Math.min(1, unscaledDt * 12.0)
  p.smoothedVelY += (p.vy - p.smoothedVelY) * Math.min(1, unscaledDt * 16.0)
}

export function overridePlayerMass(world: KineticShadowWorld, newMass: number, duration: number): void {
  world.player.mass = Math.max(0.05, newMass)
  world.player.massOverrideTimer = duration
}

export interface DualTrajectoryPreview {
  bulletPoints: Vec2[]
  recoilPoints: Vec2[]
}

export function computeDualTrajectoryPreview(world: KineticShadowWorld): DualTrajectoryPreview {
  const p = world.player
  const dir = world.weapons.aimDir
  const equipped = getEquippedWeapon(world)

  const muzzle: Vec2 = { x: p.x + dir.x * 0.72, y: p.y + dir.y * 0.72 }
  const bSpeed = equipped.kind === 'handcannon' ? HANDCANNON_SPEED : GRAVRIFLE_SPEED
  const bMass = equipped.kind === 'handcannon' ? HANDCANNON_MASS : GRAVRIFLE_MASS
  const bGravScale = equipped.kind === 'handcannon' ? 0.35 : 0.0
  const gWorld = GRAVITY * world.biome.gravityModifier

  // 1. Bullet trajectory
  const bulletPoints = traceBallisticArc(
    world,
    muzzle,
    { x: dir.x * bSpeed, y: dir.y * bSpeed },
    gWorld * bGravScale,
    26,
    0.04,
  )

  // 2. Player Conservation-of-Momentum recoil trajectory
  const recoilMag = equipped.kind === 'handcannon' ? bMass * bSpeed : GRAVRIFLE_RECOIL
  let v0y = p.vy
  if (-dir.y > 0.35 && v0y < 0) v0y = 0
  const postVx = p.vx + (-dir.x * recoilMag) / p.mass
  const postVy = v0y + (-dir.y * recoilMag) / p.mass

  const recoilPoints = traceBallisticArc(
    world,
    { x: p.x, y: p.y },
    { x: postVx, y: postVy },
    gWorld * p.gravityScale,
    26,
    0.045,
  )

  return { bulletPoints, recoilPoints }
}

function traceBallisticArc(
  world: KineticShadowWorld,
  start: Vec2,
  vel: Vec2,
  gravityY: number,
  steps: number,
  stepDt: number,
): Vec2[] {
  const pts: Vec2[] = [{ ...start }]
  for (let i = 1; i < steps; i++) {
    const t = i * stepDt
    const x = start.x + vel.x * t
    const y = start.y + vel.y * t + 0.5 * gravityY * t * t
    pts.push({ x, y })

    // Stop cleanly on hitting a static wall/floor
    let hit = false
    for (const b of world.blocks) {
      if (Math.abs(x - b.x) <= b.width * 0.5 && Math.abs(y - b.y) <= b.height * 0.5) {
        hit = true
        break
      }
    }
    if (hit || x < 0 || x > world.worldWidth || y < 0 || y > world.worldHeight) break
  }
  return pts
}

export function setDensityAnchorHeld(world: KineticShadowWorld, held: boolean): void {
  world.cyberware.anchorHeld = held
  if (held && world.player.onRailId) {
    explosiveRailDerail(world)
    return
  }
  if (!held && world.cyberware.isAnchored) {
    deactivateDensityAnchor(world)
  }
}

function activateDensityAnchor(world: KineticShadowWorld): void {
  if (world.cyberware.isAnchored) return
  world.cyberware.isAnchored = true
  world.player.mass = 10.0
  world.player.gravityScale = 5.0
  logEvent(world, 'IMPLANT::DensityAnchor ACTIVE (mass=10x, grav=5x)')
}

function deactivateDensityAnchor(world: KineticShadowWorld): void {
  if (!world.cyberware.isAnchored) return
  world.cyberware.isAnchored = false
  world.player.mass = 1.0
  world.player.gravityScale = 1.0
}

export function triggerDensityAnchorSlamTest(world: KineticShadowWorld): void {
  const p = world.player
  // Drop operative high above the dynamic crate & sentinel cluster at x=16.2
  p.x = 16.2
  p.y = 8.4
  p.vx = 0
  p.vy = -4.0
  p.isGrounded = false
  world.dash.isDashing = false
  world.cyberware.anchorHeld = true
  activateDensityAnchor(world)
}

export function absorbCapacitorEnergy(world: KineticShadowWorld, incomingSpeed: number, source: string): void {
  if (incomingSpeed <= 0) return
  const added = incomingSpeed * 0.75
  world.cyberware.capacitorStored = Math.min(
    world.cyberware.capacitorMax,
    world.cyberware.capacitorStored + added,
  )
  for (let i = 0; i < 8; i++) {
    const a = Math.random() * Math.PI * 2
    world.sparks.push({
      x: world.player.x,
      y: world.player.y,
      vx: Math.cos(a) * 3.5,
      vy: Math.sin(a) * 3.5,
      alpha: 0.95,
      color: '#C084FC',
    })
  }
  logEvent(
    world,
    `CAPACITOR::STORED +${added.toFixed(1)} (${source}) -> ${world.cyberware.capacitorStored.toFixed(1)}`,
  )
}

function dischargeCapacitor(world: KineticShadowWorld, dir: Vec2, multiplier: number): void {
  if (world.cyberware.capacitorStored <= 0.05) return
  const bonus = world.cyberware.capacitorStored * multiplier
  world.cyberware.capacitorStored = 0
  world.cyberware.capacitorDischarges += 1
  world.cyberware.lastDischargedBonus = bonus

  world.player.vx += (dir.x * bonus) / world.player.mass
  world.player.vy += (dir.y * bonus) / world.player.mass

  world.blastRing = {
    x: world.player.x,
    y: world.player.y,
    radius: 0.25,
    alpha: 1,
    color: '#C084FC',
  }
  logEvent(world, `CAPACITOR::DISCHARGED +${bonus.toFixed(1)} N·s (RESET=0)`)
}

export function toggleFrictionlessChassis(world: KineticShadowWorld): void {
  const next = !world.cyberware.frictionlessActive
  world.cyberware.frictionlessActive = next
  world.player.restitution = next ? 0.95 : 0.0
  if (next) {
    world.player.materialFriction = 0.0
    world.player.linearDrag = 0.03
    // Give a crisp ricochet impulse if standing still so the player immediately feels the bouncing projectile mode
    if (Math.hypot(world.player.vx, world.player.vy) < 4.5) {
      world.player.vx = world.player.facing * 12.5
      world.player.vy = 9.5
      world.player.isGrounded = false
    }
    logEvent(world, 'IMPLANT::FrictionlessChassis ON (friction=0.00, bounce=0.95)')
  } else {
    logEvent(world, 'IMPLANT::FrictionlessChassis OFF (constants restored)')
  }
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

  player.vx = 0
  player.vy = 0
  player.vx += (dirX * dash.dashImpulse) / player.mass

  // Momentum Capacitor passive discharge on Dash
  dischargeCapacitor(world, { x: dirX, y: 0 }, 1.0)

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
  p.x = 9.8 - 0.475 - p.width * 0.5 - 0.01
  p.y = 7.2
  p.vx = 2.0
  p.vy = -2.2
  p.facing = 1
  p.isGrounded = false
  world.dash.isDashing = false
  p.gravityScale = 1.0
  logEvent(world, 'TEST::POSITIONED_FOR_WALLSLIDE (tower_left)')
}

export function respawnOperative(world: KineticShadowWorld): void {
  const p = world.player
  p.x = 2.6
  p.y = 2.1
  p.vx = 0
  p.vy = 0
  p.facing = 1
  p.gravityScale = 1.0
  p.mass = 1.0
  p.restitution = 0.0
  p.state = 'AIRBORNE'
  p.onRailId = null
  p.railRemountCooldown = 0
  world.dash.isDashing = false
  world.dash.cooldownTimer = 0
  world.cyberware.anchorHeld = false
  world.cyberware.isAnchored = false
  world.cyberware.capacitorStored = 0
  world.cyberware.frictionlessActive = false
  world.glassWalls = createDefaultGlassWalls()
  world.glassShards = []
  world.dynamicTargets = createDefaultTargets()
  world.projectiles = []
  world.singularities = []
  world.weapons.activeSpringJoints = 0
  for (const s of world.weapons.slots) {
    s.ammo = s.maxAmmo
    s.isReloading = false
    s.cooldownTimer = 0
  }
  logEvent(world, 'SYS::SANDBOX_RESET')
}

export function stepKineticShadow(world: KineticShadowWorld, dt: number): void {
  const { player, dash } = world

  // Update weapon cooldowns & reload timers
  for (const slot of world.weapons.slots) {
    if (slot.cooldownTimer > 0) {
      slot.cooldownTimer = Math.max(0, slot.cooldownTimer - dt)
    }
    if (slot.isReloading) {
      slot.reloadTimer -= dt
      if (slot.reloadTimer <= 0) {
        slot.isReloading = false
        slot.ammo = slot.maxAmmo
        logEvent(world, `RELOADED::${slot.name} (${slot.ammo}/${slot.maxAmmo})`)
      }
    }
  }

  if (dash.cooldownTimer > 0) dash.cooldownTimer = Math.max(0, dash.cooldownTimer - dt)
  if (player.jumpBufferTimer > 0) player.jumpBufferTimer = Math.max(0, player.jumpBufferTimer - dt)
  if (player.wallJumpLockTimer > 0) player.wallJumpLockTimer = Math.max(0, player.wallJumpLockTimer - dt)
  if (player.railRemountCooldown > 0) player.railRemountCooldown = Math.max(0, player.railRemountCooldown - dt)

  // Phase 5: Magnetic Rail Mount & Riding Check
  if (!player.onRailId && player.railRemountCooldown <= 0 && !dash.isDashing) {
    for (const rail of world.magneticRails) {
      const feetY = player.y - player.height * 0.5
      if (
        player.x >= rail.xMin &&
        player.x <= rail.xMax &&
        feetY >= rail.y - 0.35 &&
        feetY <= rail.y + 0.25 &&
        player.vy <= 2.5
      ) {
        player.onRailId = rail.id
        player.y = rail.y + player.height * 0.5 + 0.04
        player.vy = 0
        player.facing = rail.direction
        world.railStats.mounts += 1
        break
      }
    }
  }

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

  // 1. BoxCast ground & Raycast wall detection
  player.isGrounded = checkBoxCastGround(world)
  const wallHit = checkRaycastWalls(world)
  player.isTouchingWall = wallHit !== 0
  player.wallNormalX = wallHit

  // 2. State Machine
  const prevState = player.state
  if (player.onRailId) player.state = 'RAIL'
  else if (dash.isDashing) player.state = 'DASHING'
  else if (player.isGrounded) player.state = 'GROUNDED'
  else if (player.isTouchingWall && player.vy < -0.05) player.state = 'WALLSLIDING'
  else player.state = 'AIRBORNE'

  if (prevState !== player.state) {
    logEvent(world, `STATE::${prevState} -> ${player.state}`)
  }

  // 2.5 Density Anchor airborne check
  if (world.cyberware.anchorHeld && !player.isGrounded && !dash.isDashing && !world.cyberware.isAnchored) {
    activateDensityAnchor(world)
  }

  // 3. State-driven PhysicsMaterial2D friction & linear drag (respecting Frictionless Chassis!)
  if (world.cyberware.frictionlessActive) {
    player.linearDrag = 0.03
    player.materialFriction = 0.0
    player.restitution = 0.95
  } else {
    player.linearDrag = player.state === 'WALLSLIDING' ? WALL_SLIDE_DRAG : BASE_LINEAR_DRAG
    player.materialFriction =
      player.state === 'GROUNDED'
        ? Math.abs(world.input.moveX) > 0.01
          ? MOVING_GROUND_FRICTION
          : STOPPING_GROUND_FRICTION
        : AIRBORNE_FRICTION
    player.restitution = 0.0
  }

  // 4.5 Magnetic Rail Riding Propulsion (zero gravity, locked Y velocity, extreme horizontal force)
  if (player.onRailId) {
    const rail = world.magneticRails.find((r) => r.id === player.onRailId)
    if (!rail || player.x < rail.xMin - 0.15 || player.x > rail.xMax + 0.15) {
      player.onRailId = null
      player.railRemountCooldown = 0.25
    } else if (world.cyberware.anchorHeld) {
      explosiveRailDerail(world)
    } else if (player.jumpBufferTimer > 0) {
      player.onRailId = null
      player.railRemountCooldown = 0.3
      player.vy = JUMP_IMPULSE / player.mass
      player.jumpBufferTimer = 0
      dischargeCapacitor(world, { x: 0, y: 1 }, 0.85)
    } else {
      player.vy = 0
      player.y = rail.y + player.height * 0.5 + 0.04
      if (Math.abs(player.vx) < 24.5) {
        player.vx += (rail.direction * 95.0 * dt) / player.mass
      }
      if (Math.random() < 0.65) {
        world.sparks.push({
          x: player.x - rail.direction * 0.25,
          y: rail.y + 0.04,
          vx: -rail.direction * (5 + Math.random() * 6),
          vy: 1 + Math.random() * 3,
          alpha: 0.95,
          color: '#00F0FF',
        })
      }
    }
  }

  if (player.massOverrideTimer > 0) {
    player.massOverrideTimer -= dt
    if (player.massOverrideTimer <= 0 && !world.cyberware.isAnchored) {
      player.mass = 1.0
    }
  }

  // 4. Horizontal force-based control + counter-drag maxSpeed cap (PlayerKineticBody)
  if (!dash.isDashing && !player.onRailId && player.wallJumpLockTimer <= 0) {
    const moveX = world.input.moveX
    if (Math.abs(moveX) > 0.01) player.facing = moveX > 0 ? 1 : -1

    if (player.slideTimer <= 0 && Math.abs(moveX) > 0.01) {
      const pushPastCap = Math.abs(player.vx) >= MAX_MOVE_SPEED && Math.sign(moveX) === Math.sign(player.vx)
      if (!pushPastCap) {
        const forceMag = player.isGrounded ? 68.0 : 28.0
        player.vx += moveX * forceMag * dt
      }
    }

    // Counter-drag smoothly caps velocities above maxSpeed without clamping inertia
    if (Math.abs(player.vx) > MAX_MOVE_SPEED) {
      const excess = Math.abs(player.vx) - MAX_MOVE_SPEED
      const dragCoeff = player.isGrounded && player.slideTimer <= 0 ? 8.5 : 1.4
      player.vx -= Math.sign(player.vx) * excess * dragCoeff * dt
    }

    if (player.isGrounded && player.slideTimer <= 0 && Math.abs(moveX) < 0.05) {
      player.vx -= player.vx * 10.0 * dt
    }
  }

  // 5. Buffered Jump / Wall-Jump
  if (!dash.isDashing && player.jumpBufferTimer > 0) {
    if (player.isGrounded) {
      if (player.vy < 0) player.vy = 0
      player.vy += JUMP_IMPULSE / player.mass
      player.isGrounded = false
      player.jumpBufferTimer = 0
      logEvent(world, `JUMP::GROUND_IMPULSE(+${JUMP_IMPULSE.toFixed(1)})`)
      dischargeCapacitor(world, { x: 0, y: 1 }, 0.85)
    } else if (player.state === 'WALLSLIDING' || player.isTouchingWall) {
      const dirX = player.wallNormalX !== 0 ? player.wallNormalX : -player.facing
      player.facing = dirX
      player.vx = (dirX * WALL_JUMP_IMPULSE_X) / player.mass
      player.vy = WALL_JUMP_IMPULSE_Y / player.mass
      player.wallJumpLockTimer = 0.14
      player.jumpBufferTimer = 0
      player.state = 'AIRBORNE'
      player.wallKickTimer = 0.22
      spawnDustBurst(world, player.x - dirX * 0.3, player.y, 5)
      logEvent(world, `JUMP::WALL_IMPULSE(normalX=${dirX > 0 ? '+1' : '-1'})`)
      const len = Math.hypot(dirX * 0.65, 1)
      dischargeCapacitor(world, { x: (dirX * 0.65) / len, y: 1 / len }, 0.85)
    }
  }

  // 6. Player gravity (scaled by Biome gravityModifier), drag & collisions
  const effectiveGravity = GRAVITY * world.biome.gravityModifier
  if (!player.onRailId) {
    player.vy += effectiveGravity * player.gravityScale * dt
    const dragFactor = Math.max(0, 1 - player.linearDrag * dt)
    player.vx *= dragFactor
    player.vy *= dragFactor
  }

  if (player.state === 'GROUNDED' && !world.cyberware.frictionlessActive && Math.abs(world.input.moveX) <= 0.01) {
    player.vx *= Math.max(0, 1 - player.materialFriction * 3.5 * dt)
  }

  const preFallSpeed = -player.vy
  const preImpactVx = player.vx
  const preImpactVy = player.vy
  player.x += player.vx * dt
  player.y += player.vy * dt

  // Phase 5: BreakableGlass collision check (kinetic energy = mass * v^2, preserves momentum!)
  resolveBodyAgainstGlass(world, player, preImpactVx, preImpactVy, true)

  const playerHit = resolveBodyAgainstBlocks(player, world.blocks, false, player.restitution)

  if (playerHit.bounced && world.cyberware.frictionlessActive) {
    world.cyberware.bounceCount += 1
    for (let i = 0; i < 6; i++) {
      world.sparks.push({
        x: player.x,
        y: player.y,
        vx: (Math.random() - 0.5) * 6,
        vy: (Math.random() - 0.5) * 6,
        alpha: 0.9,
        color: '#00F0FF',
      })
    }
  }

  // Density Anchor ground slam OverlapCircle shockwave!
  if (playerHit.landedGround && world.cyberware.isAnchored) {
    world.cyberware.anchorHeld = false
    deactivateDensityAnchor(world)
    executeDensityAnchorSlam(world, { x: player.x, y: player.y - player.height * 0.5 })
  }

  // Momentum Capacitor passive fall-damage charge + Impact Roll on high fall
  if (playerHit.landedGround && preFallSpeed >= 10.0) {
    absorbCapacitorEnergy(world, preFallSpeed, 'FALL_IMPACT')
    player.rollTimer = 0.42
    spawnDustBurst(world, player.x, player.y - player.height * 0.5, 7)
  }

  // Player animation clock & Run Footstep Dust on frames 2 & 5
  player.animClock += dt
  if (player.fireAnimTimer > 0) player.fireAnimTimer = Math.max(0, player.fireAnimTimer - dt)
  if (player.slideTimer > 0) player.slideTimer = Math.max(0, player.slideTimer - dt)
  if (player.rollTimer > 0) player.rollTimer = Math.max(0, player.rollTimer - dt)
  if (player.wallKickTimer > 0) player.wallKickTimer = Math.max(0, player.wallKickTimer - dt)

  if (player.isGrounded && player.slideTimer <= 0 && Math.abs(player.vx) > 1.4) {
    const runFrame = (Math.floor(player.animClock * 11 * Math.max(0.7, Math.abs(player.vx) / 7)) % 6) + 1
    if (runFrame !== player.lastRunFrame) {
      player.lastRunFrame = runFrame
      if (runFrame === 2 || runFrame === 5) {
        spawnDustBurst(world, player.x, player.y - player.height * 0.5, 4)
      }
    }
  } else {
    player.lastRunFrame = -1
  }

  // Phase 5 / KineticObjectAnimator: Lift & Catapult contact launch + auto-reset
  for (const pad of world.kineticPads) {
    if (pad.activeTimer > 0) pad.activeTimer = Math.max(0, pad.activeTimer - dt)
    if (pad.cooldown > 0) pad.cooldown = Math.max(0, pad.cooldown - dt)
    if (
      pad.cooldown <= 0 &&
      Math.abs(player.x - pad.x) < (pad.width + player.width) * 0.5 &&
      Math.abs(player.y - player.height * 0.5 - (pad.y + pad.height * 0.5)) < 0.35
    ) {
      pad.activeTimer = 0.9
      pad.cooldown = 1.2
      if (pad.kind === 'lift') {
        player.vy = 16.8
        player.isGrounded = false
      } else {
        player.vx = 14.5
        player.vy = 15.8
        player.isGrounded = false
      }
      spawnDustBurst(world, pad.x, pad.y + 0.2, 6)
    }
  }

  // Update footstep dust puffs
  world.dustPuffs = world.dustPuffs
    .map((d) => ({
      ...d,
      x: d.x + d.vx * dt,
      y: d.y + d.vy * dt,
      radius: d.radius + dt * 0.25,
      alpha: d.alpha - dt * 1.6,
    }))
    .filter((d) => d.alpha > 0.02)

  // Frictionless Chassis lethal bouncing projectile ram against dynamic targets
  if (world.cyberware.frictionlessActive) {
    const pSpeed = Math.hypot(player.vx, player.vy)
    if (pSpeed >= 6.5) {
      for (const tgt of world.dynamicTargets) {
        if (
          Math.abs(player.x - tgt.x) < (player.width + tgt.width) * 0.55 &&
          Math.abs(player.y - tgt.y) < (player.height + tgt.height) * 0.55
        ) {
          const dx = tgt.x - player.x || player.facing
          const dy = tgt.y - player.y + 0.5
          const len = Math.max(0.2, Math.hypot(dx, dy))
          const imp = pSpeed * 1.25
          tgt.vx += ((dx / len) * imp) / tgt.mass
          tgt.vy += ((dy / len) * imp) / tgt.mass
          tgt.angularVel += (dx >= 0 ? -1 : 1) * 8
          player.vx *= -0.85
          world.cyberware.bounceCount += 1
          logEvent(world, `RAM::FrictionlessChassis -> ${tgt.label} (${imp.toFixed(1)} N·s)`)
        }
      }
    }
  }

  if (player.y < -2) {
    respawnOperative(world)
  }

  // 7. Step Projectiles & Collisions (AddForceAtPosition knockback + Grav-Tether Singularity)
  stepProjectiles(world, dt)

  // 8. Step SpringJoint2D Singularities (aggressive pull toward impact anchor)
  stepSingularities(world, dt)

  // 9. Step Dynamic Silhouette Targets & Glass Shards
  stepDynamicTargets(world, dt)
  stepGlassShards(world, dt)

  // 10. Rain & visual effects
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
    if (world.blastRing.alpha <= 0) world.blastRing = null
  }
}

function stepProjectiles(world: KineticShadowWorld, dt: number): void {
  const survivors: ProjectileEntity[] = []

  for (const proj of world.projectiles) {
    proj.life -= dt
    if (proj.life <= 0) continue

    const preVx = proj.vx
    const preVy = proj.vy
    proj.vy += GRAVITY * proj.gravityScale * dt

    // Substep slightly to emulate Continuous collision detection
    const substeps = 3
    let impacted = false
    let impactPoint: Vec2 = { x: proj.x, y: proj.y }
    let hitTarget: DynamicTarget | null = null

    for (let s = 0; s < substeps; s++) {
      proj.x += (proj.vx * dt) / substeps
      proj.y += (proj.vy * dt) / substeps

      // Check dynamic targets first
      for (const tgt of world.dynamicTargets) {
        if (
          Math.abs(proj.x - tgt.x) <= tgt.width * 0.5 + 0.16 &&
          Math.abs(proj.y - tgt.y) <= tgt.height * 0.5 + 0.16
        ) {
          impacted = true
          impactPoint = { x: proj.x, y: proj.y }
          hitTarget = tgt
          break
        }
      }
      if (impacted) break

      // Check Breakable Glass Walls for Projectile shatter
      for (const gw of world.glassWalls) {
        if (gw.shattered) continue
        if (
          Math.abs(proj.x - gw.x) <= gw.width * 0.5 + 0.14 &&
          Math.abs(proj.y - gw.y) <= gw.height * 0.5 + 0.14
        ) {
          const ke = proj.mass * (preVx * preVx + preVy * preVy)
          if (ke >= gw.shatterThreshold) {
            shatterGlassWall(world, gw, preVx, preVy)
            // Projectile bursts right through without losing momentum!
          } else {
            impacted = true
            impactPoint = { x: proj.x, y: proj.y }
          }
          break
        }
      }
      if (impacted) break

      // Check static blocks
      for (const b of world.blocks) {
        if (
          Math.abs(proj.x - b.x) <= b.width * 0.5 + 0.12 &&
          Math.abs(proj.y - b.y) <= b.height * 0.5 + 0.12
        ) {
          impacted = true
          impactPoint = { x: proj.x, y: proj.y }
          break
        }
      }
      if (impacted) break
    }

    proj.trail.push({ x: proj.x, y: proj.y })
    if (proj.trail.length > 16) proj.trail.shift()

    if (impacted) {
      if (hitTarget) {
        // Projectile.cs: AddForceAtPosition momentum knockback (mass * preVelocity)
        const jx = preVx * proj.mass * proj.knockbackMultiplier
        const jy = preVy * proj.mass * proj.knockbackMultiplier
        hitTarget.vx += jx / hitTarget.mass
        hitTarget.vy += (jy + Math.abs(jx) * 0.25) / hitTarget.mass

        // Torque from off-center contact point
        const rx = impactPoint.x - hitTarget.x
        const ry = impactPoint.y - hitTarget.y
        hitTarget.angularVel += (rx * jy - ry * jx) * 0.28
        if (hitTarget.kind === 'sentinel') {
          hitTarget.knockbackTimer = 0.5
          hitTarget.aiState = 'knockback'
        }

        world.weapons.knockbackHits += 1
        logEvent(
          world,
          `HIT::${hitTarget.label} AddForceAtPosition(${Math.hypot(jx, jy).toFixed(1)} N·s)`,
        )
      }

      // Impact sparks
      const sparkColor = proj.weapon === 'handcannon' ? '#FF2A3C' : '#00F0FF'
      for (let i = 0; i < 12; i++) {
        const a = Math.random() * Math.PI * 2
        const spd = 3 + Math.random() * 8
        world.sparks.push({
          x: impactPoint.x,
          y: impactPoint.y,
          vx: Math.cos(a) * spd,
          vy: Math.sin(a) * spd,
          alpha: 1,
          color: sparkColor,
        })
      }

      if (proj.weapon === 'gravrifle') {
        spawnGravSingularity(world, impactPoint)
      }
    } else {
      survivors.push(proj)
    }
  }

  world.projectiles = survivors
}

function spawnGravSingularity(world: KineticShadowWorld, center: Vec2): void {
  const tetheredIds: string[] = []
  for (const tgt of world.dynamicTargets) {
    const dist = Math.hypot(tgt.x - center.x, tgt.y - center.y)
    if (dist <= VORTEX_RADIUS) {
      tetheredIds.push(tgt.id)
    }
  }

  world.singularities.push({
    id: world.nextEntityId++,
    x: center.x,
    y: center.y,
    radius: VORTEX_RADIUS,
    remaining: VORTEX_DURATION,
    duration: VORTEX_DURATION,
    tetheredIds,
  })
  world.weapons.singularitiesCreated += 1
  world.blastRing = { x: center.x, y: center.y, radius: 0.3, alpha: 1, color: '#00F0FF' }
  logEvent(
    world,
    `SINGULARITY::SpringJoint2D x${tetheredIds.length} @ (${center.x.toFixed(1)}, ${center.y.toFixed(1)})`,
  )
}

function stepSingularities(world: KineticShadowWorld, dt: number): void {
  let totalJoints = 0
  const active: GravSingularity[] = []

  // SpringJoint2D parameters: omega = 2 * pi * f, f = 3.5 Hz, dampingRatio = 0.25
  const stiffness = 24.0
  const damping = 2.6

  for (const sing of world.singularities) {
    sing.remaining -= dt
    if (sing.remaining <= 0) continue

    for (const id of sing.tetheredIds) {
      const tgt = world.dynamicTargets.find((t) => t.id === id)
      if (!tgt) continue

      const dx = sing.x - tgt.x
      const dy = sing.y - tgt.y
      const dist = Math.hypot(dx, dy)
      if (dist > 0.15) {
        const pullX = dx * stiffness - tgt.vx * damping
        const pullY = dy * stiffness - tgt.vy * damping
        tgt.vx += (pullX / tgt.mass) * dt
        tgt.vy += (pullY / tgt.mass) * dt
        tgt.angularVel += (dx > 0 ? 1 : -1) * 3.5 * dt
      }
      totalJoints++
    }

    active.push(sing)
  }

  world.singularities = active
  world.weapons.activeSpringJoints = totalJoints
}

function stepDynamicTargets(world: KineticShadowWorld, dt: number): void {
  const player = world.player
  for (const tgt of world.dynamicTargets) {
    // Enforcer Chaser AI state machine (Patrol -> ChaseSprint -> Shoot -> BatonStrike -> Knockback)
    if (tgt.kind === 'sentinel') {
      tgt.animClock = (tgt.animClock ?? 0) + dt
      tgt.attackTimer = Math.max(0, (tgt.attackTimer ?? 0) - dt)
      tgt.knockbackTimer = Math.max(0, (tgt.knockbackTimer ?? 0) - dt)

      if (tgt.knockbackTimer > 0) {
        tgt.aiState = 'knockback'
      } else {
        const dx = player.x - tgt.x
        const dy = player.y - tgt.y
        const dist = Math.hypot(dx, dy)
        tgt.facing = dx >= 0 ? 1 : -1
        if (dist > 11.5) {
          tgt.aiState = 'patrol'
        } else if (dist <= 2.2) {
          tgt.aiState = 'baton'
        } else if (dist <= 6.2 && Math.abs(dy) < 2.2) {
          tgt.aiState = 'shoot'
        } else if (Math.abs(dy) < 2.8) {
          tgt.aiState = 'chase'
          const targetVx = tgt.facing * 4.2
          tgt.vx += (targetVx - tgt.vx) * 5.0 * dt
        } else {
          tgt.aiState = 'patrol'
        }
        // Keep standing upright when not knocked back
        tgt.angle *= Math.max(0, 1 - 8 * dt)
      }
    }

    tgt.vy += GRAVITY * world.biome.gravityModifier * 0.85 * dt
    tgt.vx *= Math.max(0, 1 - 0.55 * dt)
    tgt.vy *= Math.max(0, 1 - 0.35 * dt)
    tgt.angularVel *= Math.max(0, 1 - 2.4 * dt)

    tgt.x += tgt.vx * dt
    tgt.y += tgt.vy * dt
    tgt.angle += tgt.angularVel * dt

    resolveBodyAgainstBlocks(tgt, world.blocks, true)

    // Keep targets inside arena bounds if blasted off edges
    if (tgt.y < -2) {
      tgt.y = 8.5
      tgt.x = 16.5
      tgt.vx = 0
      tgt.vy = 0
    }
  }

  // Dynamic-vs-dynamic simple impulse collisions (clumping in black hole!)
  for (let i = 0; i < world.dynamicTargets.length; i++) {
    for (let j = i + 1; j < world.dynamicTargets.length; j++) {
      const a = world.dynamicTargets[i]
      const b = world.dynamicTargets[j]
      const dx = b.x - a.x
      const dy = b.y - a.y
      const ox = (a.width + b.width) * 0.5 - Math.abs(dx)
      const oy = (a.height + b.height) * 0.5 - Math.abs(dy)
      if (ox > 0 && oy > 0) {
        if (ox < oy) {
          const sign = dx >= 0 ? 1 : -1
          a.x -= sign * ox * 0.5
          b.x += sign * ox * 0.5
          const avgVx = (a.vx + b.vx) * 0.5
          a.vx = avgVx - sign * 0.8
          b.vx = avgVx + sign * 0.8
        } else {
          const sign = dy >= 0 ? 1 : -1
          a.y -= sign * oy * 0.5
          b.y += sign * oy * 0.5
          const avgVy = (a.vy + b.vy) * 0.5
          a.vy = avgVy - sign * 0.5
          b.vy = avgVy + sign * 0.5
        }
      }
    }
  }
}

function explosiveRailDerail(world: KineticShadowWorld): void {
  const p = world.player
  const rail = world.magneticRails.find((r) => r.id === p.onRailId)
  const dir = rail ? rail.direction : p.facing
  p.onRailId = null
  p.railRemountCooldown = 0.45
  world.cyberware.anchorHeld = false
  deactivateDensityAnchor(world)

  p.vx += dir * 8.5
  p.vy = -22.0
  world.railStats.explosiveDerails += 1
  world.blastRing = { x: p.x, y: p.y, radius: 0.4, alpha: 1, color: '#FFB800' }

  const radius = 6.5
  for (const tgt of world.dynamicTargets) {
    const dx = tgt.x - p.x
    const dy = tgt.y - p.y
    const dist = Math.hypot(dx, dy)
    if (dist <= radius) {
      const falloff = 1 - Math.min(1, dist / radius) * 0.5
      const len = Math.max(0.2, dist)
      tgt.vx += ((dx / len) * 20 * falloff) / tgt.mass
      tgt.vy += ((dy / len + 0.6) * 20 * falloff) / tgt.mass
      tgt.angularVel += (dx >= 0 ? -1 : 1) * 10
    }
  }

  for (let i = 0; i < 22; i++) {
    const a = Math.random() * Math.PI * 2
    const spd = 5 + Math.random() * 11
    world.sparks.push({
      x: p.x,
      y: p.y,
      vx: Math.cos(a) * spd,
      vy: Math.sin(a) * spd,
      alpha: 1,
      color: i % 2 === 0 ? '#FFB800' : '#00F0FF',
    })
  }
}

function shatterGlassWall(
  world: KineticShadowWorld,
  wall: BreakableGlassWall,
  inVx: number,
  inVy: number,
): void {
  if (wall.shattered) return
  wall.shattered = true
  world.railStats.glassShatters += 1

  const speed = Math.hypot(inVx, inVy)
  const dirX = speed > 0.1 ? inVx / speed : 1
  const dirY = speed > 0.1 ? inVy / speed : 0

  for (let i = 0; i < 16; i++) {
    const sy = wall.y - wall.height * 0.5 + (wall.height * (i + 0.5)) / 16
    const burst = 6 + speed * 0.45 + Math.random() * 6
    world.glassShards.push({
      x: wall.x + (Math.random() - 0.5) * 0.2,
      y: sy,
      w: 0.14 + Math.random() * 0.22,
      h: 0.18 + Math.random() * 0.3,
      vx: dirX * burst + (Math.random() - 0.5) * 4,
      vy: dirY * burst + (Math.random() - 0.2) * 6,
      angle: Math.random() * Math.PI * 2,
      angularVel: (Math.random() - 0.5) * 18,
      life: 2.8,
      maxLife: 2.8,
    })
  }

  for (let i = 0; i < 14; i++) {
    world.sparks.push({
      x: wall.x,
      y: wall.y + (Math.random() - 0.5) * wall.height,
      vx: dirX * (5 + Math.random() * 9),
      vy: (Math.random() - 0.5) * 7,
      alpha: 0.95,
      color: '#E0F7FF',
    })
  }
}

function resolveBodyAgainstGlass(
  world: KineticShadowWorld,
  body: { x: number; y: number; width: number; height: number; vx: number; vy: number; mass: number },
  preVx: number,
  preVy: number,
  canShatter: boolean,
): void {
  const hw = body.width * 0.5
  const hh = body.height * 0.5
  for (const gw of world.glassWalls) {
    if (gw.shattered) continue
    const bhw = gw.width * 0.5
    const bhh = gw.height * 0.5
    const dx = body.x - gw.x
    const dy = body.y - gw.y
    const ox = hw + bhw - Math.abs(dx)
    const oy = hh + bhh - Math.abs(dy)
    if (ox > 0 && oy > 0) {
      const ke = body.mass * (preVx * preVx + preVy * preVy)
      if (canShatter && ke >= gw.shatterThreshold) {
        shatterGlassWall(world, gw, preVx, preVy)
        // Preserve 100% of player momentum!
        body.vx = preVx
        body.vy = preVy
        continue
      }
      // Below shatter threshold: solid barrier
      if (ox < oy) {
        body.x = dx >= 0 ? gw.x + bhw + hw : gw.x - bhw - hw
        body.vx = 0
      } else {
        body.y = dy >= 0 ? gw.y + bhh + hh : gw.y - bhh - hh
        body.vy = 0
      }
    }
  }
}

function stepGlassShards(world: KineticShadowWorld, dt: number): void {
  const g = GRAVITY * world.biome.gravityModifier * 1.1
  const alive: GlassShard[] = []
  for (const s of world.glassShards) {
    s.life -= dt
    if (s.life <= 0) continue
    s.vy += g * dt
    s.x += s.vx * dt
    s.y += s.vy * dt
    s.angle += s.angularVel * dt
    // Simple floor bounce for shards
    if (s.y < 1.3 && (s.x < 11.6 || s.x > 12.8)) {
      s.y = 1.3
      s.vy = -s.vy * 0.35
      s.vx *= 0.72
      s.angularVel *= 0.7
    }
    alive.push(s)
  }
  world.glassShards = alive
}

function executeDensityAnchorSlam(world: KineticShadowWorld, origin: Vec2): void {
  const slamRadius = 5.5
  let affected = 0

  for (const tgt of world.dynamicTargets) {
    const dx = tgt.x - origin.x
    const dy = tgt.y - origin.y
    const dist = Math.hypot(dx, dy)
    if (dist <= slamRadius) {
      const falloff = 1 - Math.min(1, dist / slamRadius) * 0.5
      const dirX = Math.abs(dx) > 0.05 ? Math.sign(dx) : 0
      tgt.vx += (dirX * 10.0 * falloff) / tgt.mass
      tgt.vy += (22.0 * falloff) / tgt.mass
      tgt.angularVel += (dirX || 1) * 9.0
      affected++
    }
  }

  world.cyberware.anchorSlamCount += 1
  world.cyberware.lastSlamTargetsHit = affected
  world.blastRing = { x: origin.x, y: origin.y, radius: 0.4, alpha: 1, color: '#FFB800' }

  for (let i = 0; i < 20; i++) {
    const a = (Math.PI * i) / 19
    const spd = 5 + Math.random() * 10
    world.sparks.push({
      x: origin.x,
      y: origin.y + 0.1,
      vx: Math.cos(a) * spd,
      vy: Math.sin(a) * spd,
      alpha: 1,
      color: '#FFB800',
    })
  }

  logEvent(world, `SLAM::OverlapCircle(r=${slamRadius}) LAUNCHED x${affected} TARGETS`)
}

function resolveBodyAgainstBlocks(
  body: { x: number; y: number; width: number; height: number; vx: number; vy: number },
  blocks: SolidBlock[],
  groundFriction = false,
  restitution = 0,
): { landedGround: boolean; bounced: boolean } {
  const hw = body.width * 0.5
  const hh = body.height * 0.5
  let landedGround = false
  let bounced = false

  for (const b of blocks) {
    const bhw = b.width * 0.5
    const bhh = b.height * 0.5
    const dx = body.x - b.x
    const dy = body.y - b.y
    const ox = hw + bhw - Math.abs(dx)
    const oy = hh + bhh - Math.abs(dy)
    if (ox > 0 && oy > 0) {
      if (oy <= ox) {
        if (dy >= 0) {
          body.y = b.y + bhh + hh
          if (body.vy < -0.5) landedGround = true
          if (body.vy < 0) {
            if (restitution > 0.1 && Math.abs(body.vy) > 2.0) {
              body.vy = -body.vy * restitution
              bounced = true
            } else {
              body.vy = 0
            }
          }
          if (groundFriction) body.vx *= 0.86
        } else {
          body.y = b.y - bhh - hh
          if (body.vy > 0) {
            if (restitution > 0.1 && Math.abs(body.vy) > 2.0) {
              body.vy = -body.vy * restitution
              bounced = true
            } else {
              body.vy = 0
            }
          }
        }
      } else {
        if (dx >= 0) {
          body.x = b.x + bhw + hw
          if (body.vx < 0) {
            if (restitution > 0.1 && Math.abs(body.vx) > 2.0) {
              body.vx = -body.vx * restitution
              bounced = true
            } else {
              body.vx = 0
            }
          }
        } else {
          body.x = b.x - bhw - hw
          if (body.vx > 0) {
            if (restitution > 0.1 && Math.abs(body.vx) > 2.0) {
              body.vx = -body.vx * restitution
              bounced = true
            } else {
              body.vx = 0
            }
          }
        }
      }
    }
  }

  return { landedGround, bounced }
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

    if (bLeft >= rightEdge - 0.04 && bLeft <= rightEdge + rayDist) hitRight = true
    if (bRight <= leftEdge + 0.04 && bRight >= leftEdge - rayDist) hitLeft = true
  }

  if (hitRight && !hitLeft) return -1
  if (hitLeft && !hitRight) return 1
  return 0
}
