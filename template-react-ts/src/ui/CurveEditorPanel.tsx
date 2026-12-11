import {
  ensureThreeKeyframes,
  evaluateCurve,
  MAX_MIDDLE_TIME,
  MAX_MIDDLE_VALUE,
  MIN_MIDDLE_TIME,
  MIN_MIDDLE_VALUE,
} from '../core/animationCurve'
import type { CurvePlatformState } from '../core/physicsSim'

interface CurveEditorPanelProps {
  selectedPlatform: CurvePlatformState | undefined
  onMiddleKeyframeChange: (time: number, value: number) => void
}

/**
 * Mirrors Unity's CurveEditorUI.cs (Phase 3):
 * - Visible ONLY when a CurvePlatform is selected (`uiPanel`).
 * - Mutates keyframe index 1 via `timeSlider` [0.1..0.9] and `valueSlider` [-0.5..1.5].
 */
export function CurveEditorPanel({
  selectedPlatform,
  onMiddleKeyframeChange,
}: CurveEditorPanelProps) {
  if (!selectedPlatform) {
    return null
  }

  const curve = ensureThreeKeyframes(selectedPlatform.movementCurve)
  const k0 = curve.keys[0]
  const k1 = curve.keys[1]
  const k2 = curve.keys[2]

  const w = 280
  const h = 116
  const padX = 14
  const padY = 10

  const mapX = (t: number) => padX + t * (w - padX * 2)
  const mapY = (v: number) => {
    const norm = (v - MIN_MIDDLE_VALUE) / (MAX_MIDDLE_VALUE - MIN_MIDDLE_VALUE)
    return h - padY - norm * (h - padY * 2)
  }

  const samples = 56
  const polyPoints: string[] = []
  for (let i = 0; i <= samples; i++) {
    const t = i / samples
    const val = evaluateCurve(curve, t)
    polyPoints.push(`${mapX(t).toFixed(1)},${mapY(val).toFixed(1)}`)
  }

  const yZero = mapY(0)
  const yOne = mapY(1)
  const playX = mapX(selectedPlatform.normalizedTime)
  const playY = mapY(selectedPlatform.evaluatedValue)

  return (
    <section className="inspector-section curve-editor-panel" data-testid="curve-editor-panel">
      <h3>CurveEditorUI.cs (Phase 3)</h3>

      <svg className="curve-svg-large" viewBox={`0 0 ${w} ${h}`} data-testid="curve-editor-svg">
        <rect x="0" y="0" width={w} height={h} fill="#05080D" stroke="#39FF14" strokeOpacity="0.4" />

        {/* Overshoot reference lines: y=1.0 and y=0.0 */}
        <line
          x1={padX}
          y1={yOne}
          x2={w - padX}
          y2={yOne}
          stroke="#334155"
          strokeDasharray="3 3"
        />
        <line
          x1={padX}
          y1={yZero}
          x2={w - padX}
          y2={yZero}
          stroke="#334155"
          strokeDasharray="3 3"
        />
        <text x={4} y={yOne + 3} fill="#64748B" fontSize="8">
          1.0
        </text>
        <text x={4} y={yZero + 3} fill="#64748B" fontSize="8">
          0.0
        </text>

        {/* Live AnimationCurve polyline */}
        <polyline fill="none" stroke="#39FF14" strokeWidth="2.2" points={polyPoints.join(' ')} />

        {/* Live playhead */}
        <line x1={playX} y1={padY} x2={playX} y2={h - padY} stroke="rgba(0, 229, 255, 0.45)" />
        <circle cx={playX} cy={playY} r="3.5" fill="#00E5FF" />

        {/* Keyframe markers: Start(0,0), Middle(index 1), End(1,1) */}
        <rect x={mapX(k0.time) - 3} y={mapY(k0.value) - 3} width="6" height="6" fill="#94A3B8" />
        <rect x={mapX(k2.time) - 3} y={mapY(k2.value) - 3} width="6" height="6" fill="#94A3B8" />
        <circle
          cx={mapX(k1.time)}
          cy={mapY(k1.value)}
          r="5"
          fill="#39FF14"
          stroke="#05080D"
          strokeWidth="1.5"
        />
      </svg>

      <div className="slider-group">
        <label htmlFor="timeSlider">
          <span>timeSlider (keyframes[1].time)</span>
          <strong className="neon-green" data-testid="time-slider-value">
            {k1.time.toFixed(2)}
          </strong>
        </label>
        <input
          id="timeSlider"
          data-testid="time-slider"
          type="range"
          min={MIN_MIDDLE_TIME}
          max={MAX_MIDDLE_TIME}
          step={0.01}
          value={k1.time}
          onChange={(e) => onMiddleKeyframeChange(Number(e.target.value), k1.value)}
        />
      </div>

      <div className="slider-group">
        <label htmlFor="valueSlider">
          <span>valueSlider (keyframes[1].value)</span>
          <strong className="neon-green" data-testid="value-slider-value">
            {k1.value.toFixed(2)}
          </strong>
        </label>
        <input
          id="valueSlider"
          data-testid="value-slider"
          type="range"
          min={MIN_MIDDLE_VALUE}
          max={MAX_MIDDLE_VALUE}
          step={0.01}
          value={k1.value}
          onChange={(e) => onMiddleKeyframeChange(k1.time, Number(e.target.value))}
        />
      </div>

      <div className="keyframe-readout" data-testid="keyframes-summary">
        <span>K0: ({k0.time.toFixed(1)}, {k0.value.toFixed(1)})</span>
        <span className="neon-green">
          K1: ({k1.time.toFixed(2)}, {k1.value.toFixed(2)})
        </span>
        <span>K2: ({k2.time.toFixed(1)}, {k2.value.toFixed(1)})</span>
      </div>
    </section>
  )
}
