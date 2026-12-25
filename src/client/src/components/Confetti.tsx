import { useEffect, useRef } from 'react'

/** One celebratory burst of paper confetti + tinsel, used on the podium. */
export function Confetti({ run }: { run: boolean }) {
  const ref = useRef<HTMLCanvasElement>(null)
  useEffect(() => {
    if (!run || window.matchMedia('(prefers-reduced-motion: reduce)').matches) return
    const canvas = ref.current!
    const g = canvas.getContext('2d')!
    const w = (canvas.width = canvas.clientWidth)
    const h = (canvas.height = canvas.clientHeight)
    const colors = ['#c42b3a', '#f2b53a', '#3fa34d', '#8fd3f4', '#eaf6ff', '#f3e2c3']
    const bits = Array.from({ length: 260 }, () => ({
      x: w / 2 + (Math.random() - 0.5) * w * 0.3, y: h * 0.75,
      vx: (Math.random() - 0.5) * 18, vy: -10 - Math.random() * 16,
      r: 5 + Math.random() * 8, rot: Math.random() * 6, vr: (Math.random() - 0.5) * 0.4,
      c: colors[(Math.random() * colors.length) | 0],
    }))
    let raf = 0
    const start = performance.now()
    const frame = (t: number) => {
      g.clearRect(0, 0, w, h)
      for (const b of bits) {
        b.vy += 0.32; b.vx *= 0.99; b.x += b.vx; b.y += b.vy; b.rot += b.vr
        g.save(); g.translate(b.x, b.y); g.rotate(b.rot)
        g.fillStyle = b.c; g.fillRect(-b.r / 2, -b.r / 4, b.r, b.r / 2)
        g.restore()
      }
      if (t - start < 7000) raf = requestAnimationFrame(frame)
      else g.clearRect(0, 0, w, h)
    }
    raf = requestAnimationFrame(frame)
    return () => cancelAnimationFrame(raf)
  }, [run])
  return <canvas ref={ref} aria-hidden="true" style={{ position: 'fixed', inset: 0, width: '100%', height: '100%', pointerEvents: 'none', zIndex: 40 }} />
}
