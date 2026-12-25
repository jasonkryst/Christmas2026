import { useCallback, useEffect, useRef } from 'react'

// Drawings live in a 1000×1000 space so every screen scales them the same.
export const SPACE = 1000
export interface Stroke { id?: number; c: string; w: number; p: number[] }

export function drawStroke(g: CanvasRenderingContext2D, s: Stroke, scale: number, from = 0) {
  if (s.p.length < 2) return
  g.strokeStyle = s.c
  g.lineWidth = s.w * scale
  g.lineCap = 'round'
  g.lineJoin = 'round'
  g.beginPath()
  const start = Math.max(0, from - 2)
  g.moveTo(s.p[start] * scale, s.p[start + 1] * scale)
  if (s.p.length === 2) g.lineTo(s.p[0] * scale + 0.1, s.p[1] * scale)
  for (let i = start + 2; i < s.p.length; i += 2) g.lineTo(s.p[i] * scale, s.p[i + 1] * scale)
  g.stroke()
}

export function paint(c: HTMLCanvasElement | null, strokes: Stroke[]) {
  if (!c) return
  const g = c.getContext('2d')!
  g.fillStyle = '#fffdf7'
  g.fillRect(0, 0, c.width, c.height)
  for (const s of strokes) drawStroke(g, s, c.width / SPACE)
}

export function useSquareCanvas(ref: React.RefObject<HTMLCanvasElement | null>, redraw: () => void) {
  useEffect(() => {
    const c = ref.current!
    const resize = () => {
      const dpr = Math.min(window.devicePixelRatio || 1, 2)
      const size = c.clientWidth
      c.width = size * dpr
      c.height = size * dpr
      redraw()
    }
    resize()
    const ro = new ResizeObserver(resize)
    ro.observe(c)
    return () => ro.disconnect()
  }, [ref, redraw])
}

/** A finished drawing, rendered once (and again on resize). */
export function StaticDrawing({ strokes, className = 'easel', label = 'A drawing' }: { strokes: Stroke[]; className?: string; label?: string }) {
  const ref = useRef<HTMLCanvasElement>(null)
  const redraw = useCallback(() => paint(ref.current, strokes), [strokes])
  useSquareCanvas(ref, redraw)
  useEffect(() => { redraw() }, [redraw])
  return <canvas ref={ref} className={className} aria-label={label} />
}
