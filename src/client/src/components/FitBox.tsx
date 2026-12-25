import { useLayoutEffect, useRef, type ReactNode } from 'react'

/**
 * Shrinks its content (never enlarges) so it fits the available height: a reveal with ten
 * players or a long question then fits the TV instead of sliding under the ticker.
 * The inner box keeps the full height, so games that size themselves at 100% still can.
 */
export function FitBox({ children, min = 0.6 }: { children: ReactNode; min?: number }) {
  const outer = useRef<HTMLDivElement>(null)
  const inner = useRef<HTMLDivElement>(null)
  useLayoutEffect(() => {
    const o = outer.current, i = inner.current
    if (!o || !i) return
    const fit = () => {
      // scrollHeight ignores transforms, so this is always the natural content height.
      const need = i.scrollHeight, have = o.clientHeight
      const s = need > have + 1 && have > 0 ? Math.max(min, have / need) : 1
      i.style.transform = s < 1 ? `scale(${s.toFixed(3)})` : ''
    }
    const ro = new ResizeObserver(fit)
    const watch = () => { ro.disconnect(); ro.observe(o); for (const c of Array.from(i.children)) ro.observe(c); fit() }
    const mo = new MutationObserver(watch)
    mo.observe(i, { childList: true })
    watch()
    return () => { ro.disconnect(); mo.disconnect() }
  }, [min])
  return (
    <div ref={outer} className="fitbox">
      <div ref={inner} className="fitbox__inner">{children}</div>
    </div>
  )
}
