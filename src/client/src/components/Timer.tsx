import { useEffect, useRef, useState } from 'react'
import { serverTime, useCountdown } from '../lib/clock'
import { playCue } from '../lib/sound'

/** Ring countdown to a server timestamp. With `ticks`, the TV clicks for the last 5 seconds. */
export function Timer({ endsAt, total, size = 96, ticks = false }: { endsAt: number; total?: number; size?: number; ticks?: boolean }) {
  const left = useCountdown(endsAt)
  // Remember the full span the first time we see each deadline, so the ring drains from full.
  const [span, setSpan] = useState({ endsAt, total: total ?? Math.max(left, 1) })
  if (span.endsAt !== endsAt) setSpan({ endsAt, total: total ?? Math.max((endsAt - serverTime()) / 1000, 1) })
  const secs = Math.ceil(left)
  const lastTick = useRef(-1)

  useEffect(() => {
    if (ticks && secs <= 5 && secs > 0 && secs !== lastTick.current) { lastTick.current = secs; playCue('tick') }
  }, [secs, ticks])

  if (!endsAt) return null
  const r = size / 2 - 8
  const c = 2 * Math.PI * r
  const frac = Math.max(0, Math.min(1, left / span.total))
  const urgent = left <= 5
  return (
    <div className={`timer${urgent ? ' timer--urgent' : ''}`} role="timer" aria-label={`${secs} seconds left`}>
      <svg viewBox={`0 0 ${size} ${size}`} style={{ width: `calc(${size}px * var(--px, 1))`, height: `calc(${size}px * var(--px, 1))` }}>
        <circle cx={size / 2} cy={size / 2} r={r} fill="none" stroke="rgb(0 0 0 / 0.25)" strokeWidth="10" />
        <circle
          cx={size / 2} cy={size / 2} r={r} fill="none"
          stroke={urgent ? 'var(--cranberry)' : 'var(--gilt)'} strokeWidth="10" strokeLinecap="round"
          strokeDasharray={c} strokeDashoffset={c * (1 - frac)}
          style={{ transition: 'stroke-dashoffset 0.1s linear' }}
        />
      </svg>
      <span className="timer__num" style={{ fontSize: `calc(${size * 0.38}px * var(--px, 1))` }}>{secs}</span>
    </div>
  )
}
