import { useEffect, useRef } from 'react'
import { useEdition } from '../lib/edition'

const CONFETTI = ['#ff6b6b', '#ffd166', '#06d6a0', '#4cc9f0', '#c77dff']

/**
 * The gentle animated backdrop: snowfall for Christmas, drifting confetti and a few rising
 * balloons for Party Night. Off for reduced-motion users; fewer pieces on phones.
 */
export function Snowfall({ density = 1 }: { density?: number }) {
  const ref = useRef<HTMLCanvasElement>(null)
  const party = (useEdition()?.id ?? 'christmas') !== 'christmas'
  useEffect(() => {
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) return
    const canvas = ref.current!
    const g = canvas.getContext('2d')!
    let w = 0, h = 0, raf = 0
    type Bit = { x: number; y: number; r: number; vy: number; drift: number; phase: number; color: string; balloon: boolean }
    let bits: Bit[] = []
    const make = (y: number): Bit => {
      const balloon = party && Math.random() < 0.12
      return {
        x: Math.random() * w, y, r: balloon ? 14 + Math.random() * 10 : 1 + Math.random() * 2.6,
        vy: balloon ? -(0.25 + Math.random() * 0.35) : 0.3 + Math.random() * (party ? 0.6 : 0.9),
        drift: 0.3 + Math.random() * 0.8, phase: Math.random() * 6.28,
        color: party ? CONFETTI[Math.floor(Math.random() * CONFETTI.length)] : 'rgba(234,246,255,0.8)', balloon,
      }
    }
    const resize = () => {
      const dpr = Math.min(window.devicePixelRatio || 1, 2)
      w = canvas.clientWidth; h = canvas.clientHeight
      canvas.width = w * dpr; canvas.height = h * dpr
      g.setTransform(dpr, 0, 0, dpr, 0, 0)
      const count = Math.round(Math.min(160, (w * h) / 14000) * density * (party ? 0.55 : 1))
      bits = Array.from({ length: count }, () => make(Math.random() * h))
    }
    const frame = (t: number) => {
      g.clearRect(0, 0, w, h)
      for (const b of bits) {
        b.y += b.vy
        b.x += Math.sin(t / 1600 + b.phase) * b.drift * 0.4
        if (b.y > h + 30 || b.y < -60) { Object.assign(b, make(b.vy > 0 ? -10 : h + 40)) }
        g.fillStyle = b.color
        if (b.balloon) {
          g.globalAlpha = 0.45
          g.beginPath(); g.ellipse(b.x, b.y, b.r * 0.8, b.r, 0, 0, 6.283); g.fill()
          g.strokeStyle = 'rgba(255,255,255,0.35)'; g.lineWidth = 1
          g.beginPath(); g.moveTo(b.x, b.y + b.r); g.quadraticCurveTo(b.x + 6, b.y + b.r * 1.8, b.x, b.y + b.r * 2.6); g.stroke()
          g.globalAlpha = 1
        } else if (party) {
          // A little spinning paper rectangle.
          const a = t / 500 + b.phase
          g.save(); g.translate(b.x, b.y); g.rotate(a)
          g.fillRect(-b.r * 1.4, -b.r * 0.6 * Math.abs(Math.cos(a)), b.r * 2.8, b.r * 1.2 * Math.abs(Math.cos(a)) + 0.6)
          g.restore()
        } else {
          g.beginPath(); g.arc(b.x, b.y, b.r, 0, 6.283); g.fill()
        }
      }
      raf = requestAnimationFrame(frame)
    }
    resize()
    window.addEventListener('resize', resize)
    raf = requestAnimationFrame(frame)
    return () => { cancelAnimationFrame(raf); window.removeEventListener('resize', resize) }
  }, [density, party])
  return <canvas ref={ref} className="snow" aria-hidden="true" style={{ width: '100%', height: '100%' }} />
}
