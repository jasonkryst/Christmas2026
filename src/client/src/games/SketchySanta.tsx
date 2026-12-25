import { useCallback, useEffect, useRef, useState } from 'react'
import { on } from '../lib/bus'
import type { Who } from '../lib/types'
import { Faces, Verdict, Waiting, pts } from './shared'
import type { GameUi, HostGameProps, PlayerGameProps } from './types'

// Drawings live in a 1000×1000 space so every screen scales them the same.
const SPACE = 1000
interface Stroke { id: number; c: string; w: number; p: number[] }

function drawStroke(g: CanvasRenderingContext2D, s: Stroke, scale: number, from = 0) {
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

function useSquareCanvas(ref: React.RefObject<HTMLCanvasElement | null>, redraw: () => void) {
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

/** The TV canvas: replays strokes as they stream in, resyncs if it missed any. */
function TvCanvas({ strokeCount, turn, query }: { strokeCount: number; turn: number; query: HostGameProps['query'] }) {
  const ref = useRef<HTMLCanvasElement>(null)
  const strokes = useRef<Stroke[]>([])
  const scale = () => (ref.current ? ref.current.width / SPACE : 1)

  const redraw = useCallback(() => {
    const c = ref.current
    if (!c) return
    const g = c.getContext('2d')!
    g.fillStyle = '#fffdf7'
    g.fillRect(0, 0, c.width, c.height)
    for (const s of strokes.current) drawStroke(g, s, c.width / SPACE)
  }, [])
  useSquareCanvas(ref, redraw)

  useEffect(() => {
    const offSeg = on('draw', (payload) => {
      const e = payload as { t: string; id?: number; c?: string; w?: number; p?: number[] }
      if (e.t === 'clear') { strokes.current = []; redraw(); return }
      if (e.t === 'undo') { strokes.current.pop(); redraw(); return }
      if (e.t === 'seg' && e.id != null && e.p) {
        let s = strokes.current.find((x) => x.id === e.id)
        const from = s ? s.p.length : 0
        if (!s) { s = { id: e.id, c: e.c!, w: e.w!, p: [] }; strokes.current.push(s) }
        s.p.push(...e.p)
        const g = ref.current?.getContext('2d')
        if (g) drawStroke(g, s, scale(), from)
      }
    })
    const offReplace = on('draw:replace', (payload) => { strokes.current = (payload as Stroke[]) ?? []; redraw() })
    return () => { offSeg(); offReplace() }
  }, [redraw])

  // New turn: start fresh from the server's copy.
  useEffect(() => {
    void query<Stroke[]>('strokes').then((s) => { strokes.current = s ?? []; redraw() })
  }, [turn, query, redraw])

  // Missed events (TV tab was asleep)? Counts disagree → pull the full drawing.
  useEffect(() => {
    if (strokeCount === strokes.current.length) return
    const t = setTimeout(() => {
      if (strokeCount !== strokes.current.length) void query<Stroke[]>('strokes').then((s) => { strokes.current = s ?? []; redraw() })
    }, 800)
    return () => clearTimeout(t)
  }, [strokeCount, query, redraw])

  return <canvas ref={ref} className="easel" aria-label="The drawing" />
}

function Host({ view, round, query }: HostGameProps) {
  if (!round) return null
  const solved: { player: Who; points: number }[] = round.solved ?? []
  const feed: { player: Who; text: string; correct: boolean }[] = round.feed ?? []
  return (
    <div className="sketch">
      <div className="sketch__side">
        <p className="counter">Artist <strong>{round.turn + 1}</strong> of {round.turns}</p>
        {round.artist && <p className="sketch__artist"><Faces people={[round.artist]} size={56} /> {round.artist.name} is drawing</p>}
        {view.phase === 'choose' && <p className="note">{round.artist?.name} is picking what to draw…</p>}
        {view.phase === 'draw' && round.hint && <p className="sketch__hint" aria-label={`${round.wordLength} letters`}>{round.hint}</p>}
        {view.phase === 'reveal' && <p className="sketch__word">It was <strong>{round.word}</strong>!</p>}
        {solved.length > 0 && <div><p className="muted">Got it:</p><Faces people={solved.map((s) => s.player)} size={44} /></div>}
      </div>
      <TvCanvas strokeCount={round.strokeCount} turn={round.turn} query={query} />
      <ul className="sketch__feed" aria-label="Guesses">
        {feed.map((f, i) => (
          <li key={i} className={f.correct ? 'is-correct' : ''}>
            <Faces people={[f.player]} size={28} /> {f.correct ? 'got it!' : f.text}
          </li>
        ))}
      </ul>
    </div>
  )
}

/** The artist's phone: draw with a finger; strokes are batched to the server every 50 ms. */
function ArtistPad({ palette, act }: { palette: string[]; act: PlayerGameProps['act'] }) {
  const ref = useRef<HTMLCanvasElement>(null)
  const strokes = useRef<Stroke[]>([])
  const current = useRef<{ s: Stroke; sent: number } | null>(null)
  const [color, setColor] = useState(palette[0])
  const [width, setWidth] = useState(12)
  const nextId = useRef(Date.now() % 1_000_000)

  const redraw = useCallback(() => {
    const c = ref.current
    if (!c) return
    const g = c.getContext('2d')!
    g.fillStyle = '#fffdf7'
    g.fillRect(0, 0, c.width, c.height)
    for (const s of strokes.current) drawStroke(g, s, c.width / SPACE)
  }, [])
  useSquareCanvas(ref, redraw)

  const flush = useCallback(() => {
    const cur = current.current
    if (!cur || cur.s.p.length <= cur.sent) return
    act('stroke', { id: cur.s.id, c: cur.s.c, w: cur.s.w, p: cur.s.p.slice(cur.sent) })
    cur.sent = cur.s.p.length
  }, [act])

  useEffect(() => { const id = setInterval(flush, 50); return () => clearInterval(id) }, [flush])

  const point = (e: React.PointerEvent) => {
    const r = ref.current!.getBoundingClientRect()
    return [Math.round(((e.clientX - r.left) / r.width) * SPACE), Math.round(((e.clientY - r.top) / r.height) * SPACE)]
  }

  return (
    <div className="stack">
      <canvas
        ref={ref}
        className="easel easel--pad"
        aria-label="Drawing pad"
        onPointerDown={(e) => {
          e.currentTarget.setPointerCapture(e.pointerId)
          const s: Stroke = { id: nextId.current++, c: color, w: width, p: point(e) }
          strokes.current.push(s)
          current.current = { s, sent: 0 }
          redraw()
        }}
        onPointerMove={(e) => {
          const cur = current.current
          if (!cur) return
          const [x, y] = point(e)
          const n = cur.s.p.length
          if (Math.abs(x - cur.s.p[n - 2]) + Math.abs(y - cur.s.p[n - 1]) < 4) return
          cur.s.p.push(x, y)
          const g = ref.current!.getContext('2d')!
          drawStroke(g, cur.s, ref.current!.width / SPACE, n)
        }}
        onPointerUp={() => { flush(); current.current = null }}
        onPointerCancel={() => { flush(); current.current = null }}
      />
      <div className="palette" role="radiogroup" aria-label="Colour">
        {palette.map((c) => (
          <button key={c} role="radio" aria-checked={color === c} aria-label={c} className={`swatch${color === c ? ' swatch--on' : ''}`} style={{ background: c }} onClick={() => setColor(c)} />
        ))}
      </div>
      <div className="row">
        {[6, 12, 28].map((w) => (
          <button key={w} className={`key key--small ${width === w ? 'key--gilt' : 'key--ghost'}`} onClick={() => setWidth(w)} aria-label={`Brush ${w}`}>
            <span style={{ display: 'inline-block', width: w / 1.5 + 4, height: w / 1.5 + 4, borderRadius: '50%', background: 'currentColor' }} />
          </button>
        ))}
        <span className="grow" />
        <button className="key key--small key--kraft" onClick={() => { strokes.current.pop(); redraw(); act('undo') }}>Undo</button>
        <button className="key key--small" onClick={() => { strokes.current = []; redraw(); act('clear') }}>Clear</button>
      </div>
    </div>
  )
}

function Player({ view, round, act }: PlayerGameProps) {
  const [guess, setGuess] = useState('')
  if (!round) return null
  const artist = round.role === 'artist'

  if (view.phase === 'reveal') {
    return (
      <div className="stack center">
        <p className="muted">It was</p>
        <p className="verdict verdict--yes">{round.word}</p>
        {artist ? <p className="phone__score">{round.solvedCount} {round.solvedCount === 1 ? 'elf' : 'elves'} guessed your drawing! {round.solvedCount > 0 && pts(round.solvedCount * 100)}</p>
          : round.solved ? <p className="phone__score">You got it! {pts(round.points)}</p> : <p className="muted">Better luck next drawing!</p>}
      </div>
    )
  }

  if (artist) {
    if (view.phase === 'choose') {
      return (
        <div className="stack">
          <h2 className="center">You're the artist! 🎨</h2>
          <p className="muted center">Pick what to draw. Don't let anyone see your phone!</p>
          <div className="list-buttons">
            {(round.choices as string[]).map((c, i) => <button key={c} className={`key answer-${i}`} onClick={() => act('choose', { index: i })}>{c}</button>)}
          </div>
        </div>
      )
    }
    return (
      <div className="stack">
        <p className="phone-prompt center">Draw: <strong>{round.word}</strong> <span className="muted">(no letters!)</span></p>
        <ArtistPad palette={round.palette} act={act} />
      </div>
    )
  }

  if (view.phase === 'choose') return <Waiting icon="🎨" title={`${round.artist?.name} is choosing…`}><p className="muted">Get ready to guess — watch the TV!</p></Waiting>
  if (round.solved) return <div className="stack center"><Verdict good>You got it!</Verdict><p className="phone__score">{pts(round.points)}</p><p className="muted">Shh — don't tell the others!</p></div>

  return (
    <form className="stack" onSubmit={(e) => { e.preventDefault(); if (guess.trim()) { act('guess', { text: guess.trim() }); setGuess('') } }}>
      <p className="phone-prompt center">What is {round.artist?.name} drawing?</p>
      {round.hint && <p className="sketch__hint center">{round.hint}</p>}
      {round.feedback === 'close' && <p className="error" style={{ background: 'var(--gilt-deep)' }}>So close! Keep trying.</p>}
      {round.feedback === 'wrong' && <p className="muted center">Nope — guess again!</p>}
      <input className="input" aria-label="Your guess" maxLength={40} autoComplete="off" autoCorrect="off" enterKeyHint="send" value={guess} onChange={(e) => setGuess(e.target.value)} />
      <button className="key key--gilt key--block" disabled={!guess.trim()}>Guess</button>
    </form>
  )
}

export const SketchySanta: GameUi = { Host, Player, music: 0.25 }
