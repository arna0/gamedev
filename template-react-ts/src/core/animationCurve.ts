export interface Keyframe {
  time: number
  value: number
  inTangent: number
  outTangent: number
}

export interface AnimationCurveData {
  name: string
  keys: Keyframe[]
}

/**
 * Evaluates a Unity-compatible cubic Hermite AnimationCurve at normalized time t in [0, 1].
 */
export function evaluateCurve(curve: AnimationCurveData, t: number): number {
  const keys = curve.keys
  if (keys.length === 0) return 0
  if (keys.length === 1) return keys[0].value

  const clampedT = Math.max(keys[0].time, Math.min(keys[keys.length - 1].time, t))

  for (let i = 0; i < keys.length - 1; i++) {
    const k0 = keys[i]
    const k1 = keys[i + 1]
    if (clampedT >= k0.time && clampedT <= k1.time) {
      const dt = k1.time - k0.time
      if (dt <= 1e-6) return k0.value

      const u = (clampedT - k0.time) / dt
      const u2 = u * u
      const u3 = u2 * u

      const h00 = 2 * u3 - 3 * u2 + 1
      const h10 = u3 - 2 * u2 + u
      const h01 = -2 * u3 + 3 * u2
      const h11 = u3 - u2

      return h00 * k0.value + h10 * dt * k0.outTangent + h01 * k1.value + h11 * dt * k1.inTangent
    }
  }

  return keys[keys.length - 1].value
}

export function pingPong(t: number, length: number): number {
  if (length <= 0) return 0
  const mod = ((t % (length * 2)) + length * 2) % (length * 2)
  return length - Math.abs(mod - length)
}

export const MIN_MIDDLE_TIME = 0.1
export const MAX_MIDDLE_TIME = 0.9
export const MIN_MIDDLE_VALUE = -0.5
export const MAX_MIDDLE_VALUE = 1.5

export function ensureThreeKeyframes(curve: AnimationCurveData): AnimationCurveData {
  if (curve.keys.length === 3) {
    const k1Time = Math.max(MIN_MIDDLE_TIME, Math.min(MAX_MIDDLE_TIME, curve.keys[1].time))
    const k1Val = Math.max(MIN_MIDDLE_VALUE, Math.min(MAX_MIDDLE_VALUE, curve.keys[1].value))
    return {
      name: curve.name,
      keys: [
        { ...curve.keys[0], time: 0, value: 0 },
        { ...curve.keys[1], time: k1Time, value: k1Val },
        { ...curve.keys[2], time: 1, value: 1 },
      ],
    }
  }

  const midTime = 0.5
  const sampled = curve.keys.length > 0 ? evaluateCurve(curve, midTime) : 0.5
  const midVal = Math.max(MIN_MIDDLE_VALUE, Math.min(MAX_MIDDLE_VALUE, sampled))

  return {
    name: `${curve.name} (3-Key)`,
    keys: [
      { time: 0, value: 0, inTangent: 0, outTangent: 0 },
      { time: midTime, value: midVal, inTangent: 0, outTangent: 0 },
      { time: 1, value: 1, inTangent: 0, outTangent: 0 },
    ],
  }
}

export function mutateMiddleKeyframe(
  curve: AnimationCurveData,
  time: number,
  value: number,
): AnimationCurveData {
  const normalized = ensureThreeKeyframes(curve)
  const clampedTime = Math.max(MIN_MIDDLE_TIME, Math.min(MAX_MIDDLE_TIME, time))
  const clampedValue = Math.max(MIN_MIDDLE_VALUE, Math.min(MAX_MIDDLE_VALUE, value))

  const nextKeys = normalized.keys.map((k) => ({ ...k }))
  nextKeys[1].time = clampedTime
  nextKeys[1].value = clampedValue

  return {
    name: 'RuntimeMutated',
    keys: nextKeys,
  }
}

export const CURVE_PRESETS: Record<string, AnimationCurveData> = {
  easeInOut: {
    name: 'EaseInOut',
    keys: [
      { time: 0, value: 0, inTangent: 0, outTangent: 0 },
      { time: 1, value: 1, inTangent: 0, outTangent: 0 },
    ],
  },
  kineticWhip: {
    name: 'KineticWhip',
    keys: [
      { time: 0, value: 0, inTangent: 0, outTangent: 0.1 },
      { time: 0.65, value: 0.12, inTangent: 0.4, outTangent: 4.2 },
      { time: 1, value: 1, inTangent: 3.6, outTangent: 0 },
    ],
  },
  linear: {
    name: 'Linear',
    keys: [
      { time: 0, value: 0, inTangent: 1, outTangent: 1 },
      { time: 1, value: 1, inTangent: 1, outTangent: 1 },
    ],
  },
}
