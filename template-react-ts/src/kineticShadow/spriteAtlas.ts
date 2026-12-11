export interface SpriteRect {
  x: number
  y: number
  w: number
  h: number
}

/**
 * Exact measured pixel rectangles on REFF45B007.png (1024x576, transparent alpha).
 */
export const REFF_SPRITES = {
  // Row 1: Hooded Runner Parkour Core
  idle: [{ x: 22, y: 60, w: 36, h: 57 }],
  run: [
    { x: 82, y: 65, w: 45, h: 52 },
    { x: 130, y: 62, w: 41, h: 55 },
    { x: 172, y: 62, w: 41, h: 55 },
    { x: 218, y: 60, w: 41, h: 57 },
    { x: 260, y: 60, w: 41, h: 57 },
    { x: 302, y: 60, w: 41, h: 57 },
  ],
  jump: [
    { x: 364, y: 65, w: 38, h: 52 },
    { x: 409, y: 57, w: 34, h: 57 },
    { x: 451, y: 51, w: 32, h: 52 },
  ],
  vault: [
    { x: 504, y: 64, w: 37, h: 53 },
    { x: 548, y: 54, w: 42, h: 63 },
    { x: 591, y: 54, w: 42, h: 63 },
    { x: 642, y: 68, w: 33, h: 49 },
  ],
  slide: [
    { x: 691, y: 81, w: 70, h: 36 },
    { x: 768, y: 84, w: 62, h: 33 },
  ],
  roll: [
    { x: 845, y: 79, w: 45, h: 38 },
    { x: 891, y: 77, w: 35, h: 40 },
    { x: 926, y: 77, w: 34, h: 40 },
    { x: 964, y: 61, w: 41, h: 56 },
  ],

  // Row 2: Hooded Runner Combat & Kinetics
  ledgeClimb: [
    { x: 19, y: 184, w: 37, h: 56 },
    { x: 70, y: 181, w: 52, h: 59 },
    { x: 130, y: 174, w: 50, h: 66 },
  ],
  runShoot: [
    { x: 201, y: 184, w: 45, h: 56 },
    { x: 252, y: 183, w: 60, h: 57 },
    { x: 314, y: 183, w: 62, h: 57 },
  ],
  recoilFire: [
    { x: 395, y: 183, w: 41, h: 57 },
    { x: 448, y: 183, w: 40, h: 57 },
    { x: 500, y: 183, w: 45, h: 57 },
  ],
  grappleSwing: [
    { x: 568, y: 174, w: 58, h: 66 },
    { x: 628, y: 174, w: 58, h: 66 },
    { x: 688, y: 174, w: 61, h: 66 },
  ],
  densityDrop: [
    { x: 771, y: 180, w: 27, h: 43 },
    { x: 805, y: 174, w: 34, h: 66 },
    { x: 846, y: 189, w: 38, h: 51 },
  ],
  wallKick: [
    { x: 908, y: 184, w: 42, h: 56 },
    { x: 955, y: 176, w: 50, h: 64 },
  ],

  // Row 3: Tactical Enforcer Chaser Enemy
  enforcerPatrol: [{ x: 24, y: 300, w: 42, h: 64 }],
  enforcerChase: [
    { x: 99, y: 305, w: 45, h: 58 },
    { x: 151, y: 304, w: 46, h: 59 },
    { x: 200, y: 306, w: 53, h: 58 },
    { x: 261, y: 304, w: 46, h: 59 },
    { x: 309, y: 306, w: 53, h: 58 },
  ],
  enforcerShoot: [
    { x: 391, y: 316, w: 49, h: 48 },
    { x: 447, y: 301, w: 47, h: 63 },
    { x: 501, y: 301, w: 64, h: 63 },
  ],
  enforcerBaton: [
    { x: 586, y: 299, w: 44, h: 65 },
    { x: 641, y: 299, w: 42, h: 65 },
    { x: 685, y: 303, w: 50, h: 61 },
    { x: 743, y: 299, w: 39, h: 65 },
  ],
  enforcerKnockback: [
    { x: 811, y: 305, w: 48, h: 59 },
    { x: 860, y: 304, w: 56, h: 60 },
  ],

  // Row 4: Weapons
  weaponCarbine: { x: 37, y: 408, w: 67, h: 28 },
  weaponHandcannon: { x: 175, y: 408, w: 51, h: 28 },
  weaponHarpoon: { x: 293, y: 409, w: 90, h: 27 },
  weaponShockBaton: { x: 425, y: 417, w: 79, h: 9 },
  weaponCharge: { x: 565, y: 411, w: 42, h: 21 },

  // Row 5: Kinetic Objects
  liftIdle: { x: 19, y: 519, w: 59, h: 42 },
  liftMid: { x: 90, y: 512, w: 59, h: 49 },
  liftUp: { x: 161, y: 494, w: 59, h: 67 },
  catapultReset: { x: 255, y: 531, w: 70, h: 30 },
  catapultMid: { x: 326, y: 520, w: 59, h: 41 },
  catapultLaunch: { x: 393, y: 504, w: 76, h: 57 },
  wallIntact: { x: 499, y: 498, w: 66, h: 63 },
  wallShatter: { x: 572, y: 498, w: 126, h: 63 },
  rail: { x: 728, y: 498, w: 148, h: 63 },
} as const
