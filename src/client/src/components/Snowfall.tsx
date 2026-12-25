import { useEffect, useRef } from 'react'

/** Gentle canvas snowfall. Off for reduced-motion users; low flake count on phones. */
export function Snowfall({ density = 1 }: { density?: number }) {
  const ref = useRef<HTMLCanvasElement>(null)
  useEffect(() => {
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) return
    const canvas = ref.current!
    const g = canvas.getContext('2d')!
    let w = 0, h = 0, raf = 0
    type Flake = { x: number; y: number; r: number; vy: number; drift: number; phase: number }
    let flakes: Flake[] = []
    const resize = () => {
      const dpr = Math.min(window.devicePixelRatio || 1, 2)
      w = canvas.clientWidth; h = canvas.clientHeight
      canvas.width = w * dpr; canvas.height = h * dpr
      g.setTransform(dpr, 0, 0, dpr, 0, 0)
      const count = Math.round(Math.min(160, (w * h) / 14000) * density)
      flakes = Array.from({ length: count }, () => ({
        x: Math.random() * w, y: Math.random() * h, r: 1 + Math.random() * 2.6,
        vy: 0.3 + Math.random() * 0.9, drift: 0.3 + Math.random() * 0.8, phase: Math.random() * 6.28,
      }))
    }
    const frame = (t: number) => {
      g.clearRect(0, 0, w, h)
      g.fillStyle = 'rgba(234,246,255,0.8)'
      for (const f of flakes) {
        f.y += f.vy
        f.x += Math.sin(t / 1600 + f.phase) * f.drift * 0.4
        if (f.y > h + 4) { f.y = -4; f.x = Math.random() * w }
        g.beginPath(); g.arc(f.x, f.y, f.r, 0, 6.283); g.fill()
      }
      raf = requestAnimationFrame(frame)
    }
    resize()
    window.addEventListener('resize', resize)
    raf = requestAnimationFrame(frame)
    return () => { cancelAnimationFrame(raf); window.removeEventListener('resize', resize) }
  }, [density])
  return <canvas ref={ref} className="snow" aria-hidden="true" style={{ width: '100%', height: '100%' }} />
}
