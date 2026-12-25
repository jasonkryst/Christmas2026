import { useEffect, useRef, useState } from 'react'
import type { GameInfo } from '../lib/types'
import { HAS_REVEAL, previewView, type PreviewDraft } from './preview'

// What the TV's browser window reports. A 4K TV in Windows shows 3840×2160 at 100% scaling,
// 1920×1080 at 200%, and 1280×720 at 300%.
const SCREENS = [
  { label: '1080p', w: 1920, h: 1080 },
  { label: '1440p', w: 2560, h: 1440 },
  { label: '4K', w: 3840, h: 2160 },
  { label: '4K @300%', w: 1280, h: 720 },
]

/** A scaled-down live copy of the TV, showing the question being edited. */
export function TvPreviewFrame({ game, draft }: { game: GameInfo; draft: PreviewDraft }) {
  const frame = useRef<HTMLIFrameElement>(null)
  const box = useRef<HTMLDivElement>(null)
  const [ready, setReady] = useState(false)
  const [phase, setPhase] = useState<'ask' | 'reveal'>('ask')
  const [screen, setScreen] = useState(SCREENS[0])
  const [width, setWidth] = useState(640)

  useEffect(() => {
    const onMessage = (e: MessageEvent) => {
      if (e.origin === window.location.origin && e.data?.type === 'np-preview-ready' && e.source === frame.current?.contentWindow) setReady(true)
    }
    window.addEventListener('message', onMessage)
    return () => window.removeEventListener('message', onMessage)
  }, [])

  useEffect(() => {
    const el = box.current
    if (!el) return
    const ro = new ResizeObserver(() => setWidth(el.clientWidth))
    ro.observe(el)
    return () => ro.disconnect()
  }, [])

  useEffect(() => {
    if (!ready) return
    const t = setTimeout(() => frame.current?.contentWindow?.postMessage({ type: 'np-preview', request: { game, phase, draft } }, window.location.origin), 150)
    return () => clearTimeout(t)
  }, [ready, game, phase, draft])

  if (!previewView({ game, phase, draft })) return null
  const scale = width / screen.w
  return (
    <div className="tvprev">
      <div className="row tvprev__bar">
        <strong className="grow">TV preview</strong>
        {HAS_REVEAL.has(game.id) && (
          <span className="seg" role="group" aria-label="Moment to preview">
            <button type="button" className={phase === 'ask' ? 'is-on' : ''} onClick={() => setPhase('ask')}>Question</button>
            <button type="button" className={phase === 'reveal' ? 'is-on' : ''} onClick={() => setPhase('reveal')}>Answer</button>
          </span>
        )}
        <span className="seg" role="group" aria-label="TV screen size">
          {SCREENS.map((s) => <button type="button" key={s.label} className={s === screen ? 'is-on' : ''} onClick={() => setScreen(s)}>{s.label}</button>)}
        </span>
      </div>
      <div ref={box} className="tvprev__box" style={{ height: screen.h * scale }}>
        <iframe ref={frame} title="TV preview" src="/tv-preview" tabIndex={-1}
          style={{ width: screen.w, height: screen.h, transform: `scale(${scale})` }} />
      </div>
      <small className="muted">Sample players and answers; your text is real. Check that nothing gets cut off.</small>
    </div>
  )
}
