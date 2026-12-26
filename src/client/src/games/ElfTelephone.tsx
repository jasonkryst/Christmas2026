import { useCallback, useEffect, useRef, useState } from 'react'
import { Avatar } from '../components/Avatar'
import { playCue } from '../lib/sound'
import type { Who } from '../lib/types'
import { SPACE, StaticDrawing, drawStroke, paint, useSquareCanvas, type Stroke } from './canvas'
import { Waiting } from './shared'
import type { GameUi, HostGameProps, PlayerGameProps } from './types'
import { useWords } from '../lib/edition'

interface Entry { kind: 'prompt' | 'drawing' | 'guess'; by: Who | null; text: string | null; strokes: Stroke[] | null }

const MAX_NUMBERS_PER_STROKE = 800

/** Thin a long stroke so it stays under the per-stroke budget (keeps first and last points). */
function thin(p: number[]): number[] {
  if (p.length <= MAX_NUMBERS_PER_STROKE) return p
  const pairs = p.length / 2
  const keep = MAX_NUMBERS_PER_STROKE / 2
  const out: number[] = []
  for (let i = 0; i < keep; i++) {
    const j = Math.round((i * (pairs - 1)) / (keep - 1))
    out.push(p[j * 2], p[j * 2 + 1])
  }
  return out
}

// ---------------------------------------------------------------- TV

function Host({ view, round }: HostGameProps) {
  if (round?.entries) return <Reveal key={round.chain} round={round} />
  if (round?.steps == null) return null
  const drawing = view.phase === 'draw'
  const connected = view.players.filter((p) => p.connected)
  const done: string[] = round.done ?? []
  return (
    <div className="stagecol">
      <p className="counter">Pass <strong>{round.step + 1}</strong> of {round.steps}</p>
      <div className="phone-line" aria-hidden="true">
        {connected.map((p, i) => (
          <span key={p.id} className="phone-line__elf" style={{ animationDelay: `${i * 0.15}s` }}>
            <Avatar id={p.avatar} size={64} off={!done.includes(p.id)} />
            <span className="phone-line__state">{done.includes(p.id) ? '📨' : drawing ? '✏️' : '🤔'}</span>
          </span>
        ))}
      </div>
      <div className="tag prompt-tag prompt-tag--compact">
        {drawing
          ? round.step === 0 ? 'Everyone is drawing their secret word…' : 'Everyone is drawing the guess they were handed…'
          : 'Everyone is guessing the drawing they were handed…'}
      </div>
      <p className="counter"><strong>{done.length}</strong> of {connected.length} passed on</p>
    </div>
  )
}

function Reveal({ round }: { round: { chain: number; chains: number; owner: Who; perfect: boolean; lead: number; beat: number; entries: Entry[] } }) {
  const { entries, lead, beat } = round
  const first = entries[0]?.text ?? ''
  const last = entries[entries.length - 1]?.text ?? ''
  useEffect(() => {
    const timers = entries.map((_, i) => setTimeout(() => playCue('pop'), (lead + i * beat) * 1000))
    timers.push(setTimeout(() => playCue(round.perfect ? 'fanfare' : 'wrong'), (lead + entries.length * beat) * 1000))
    return () => timers.forEach(clearTimeout)
  }, [entries, lead, beat, round.perfect])
  return (
    <div className="stagecol">
      <p className="counter">Chain <strong>{round.chain + 1}</strong> of {round.chains}: <strong>{round.owner.name}</strong>'s word</p>
      <ol className="chain">
        {entries.map((e, i) => (
          <li key={i} className={`chain__card chain__card--${e.kind}`} style={{ animationDelay: `${lead + i * beat}s` }}>
            {e.kind === 'prompt' && <><span className="chain__label">The secret word</span><span className="chain__word">{e.text}</span></>}
            {e.kind === 'drawing' && (
              <>
                {e.strokes?.length ? <StaticDrawing strokes={e.strokes} className="easel chain__easel" label={`Drawing by ${e.by?.name}`} /> : <div className="easel chain__easel chain__blank">(blank page!)</div>}
                <span className="chain__by"><Avatar id={e.by?.avatar ?? 'elf'} size={30} /> {e.by?.name} drew</span>
              </>
            )}
            {e.kind === 'guess' && (
              <>
                <span className="chain__bubble">“{e.text}”</span>
                <span className="chain__by"><Avatar id={e.by?.avatar ?? 'elf'} size={30} /> {e.by?.name} guessed</span>
              </>
            )}
          </li>
        ))}
      </ol>
      <p className="chain__verdict" style={{ animationDelay: `${lead + entries.length * beat}s` }}>
        {round.perfect ? '📞 Crystal-clear line! Everyone in this chain scores.' : `📞 From “${first}” to “${last}”!`}
      </p>
    </div>
  )
}

// ---------------------------------------------------------------- phone

function Player(props: PlayerGameProps) {
  return <Inner key={`${props.view.phase}-${props.round?.step ?? ''}`} {...props} />
}

function Inner({ view, round, act }: PlayerGameProps) {
  const w = useWords()
  if (round?.reveal) return <Waiting icon={round.mine ? '👀' : '📺'} title={round.mine ? "It's your chain on the TV!" : 'Watch the TV!'}><p className="muted">See how the message got scrambled.</p></Waiting>
  if (round?.spectating) return <Waiting icon="📺" title="Watch the TV!"><p className="muted">This game started before you joined. You'll be in the next one.</p></Waiting>
  if (round?.steps == null) return null
  if (round.done) return <Waiting icon="📨" title="Passed on!"><p className="muted">Waiting for the other {w('players')}…</p></Waiting>
  if (view.phase === 'draw') return <DrawStep round={round} act={act} />
  return <GuessStep round={round} act={act} />
}

function DrawStep({ round, act }: { round: { text: string; step: number; palette: string[]; sourceBy: Who | null; myStrokes: Stroke[] | null }; act: PlayerGameProps['act'] }) {
  const w = useWords()
  const ref = useRef<HTMLCanvasElement>(null)
  const strokes = useRef<Stroke[]>(round.myStrokes ?? [])
  const current = useRef<Stroke | null>(null)
  const [color, setColor] = useState(round.palette[0])
  const [width, setWidth] = useState(12)
  const [count, setCount] = useState(round.myStrokes?.length ?? 0)
  const redraw = useCallback(() => paint(ref.current, strokes.current), [])
  useSquareCanvas(ref, redraw)

  const point = (e: React.PointerEvent) => {
    const r = ref.current!.getBoundingClientRect()
    return [Math.round(((e.clientX - r.left) / r.width) * SPACE), Math.round(((e.clientY - r.top) / r.height) * SPACE)]
  }
  const end = () => {
    const s = current.current
    current.current = null
    if (!s) return
    s.p = thin(s.p)
    act('stroke', { c: s.c, w: s.w, p: s.p })
    setCount(strokes.current.length)
  }

  return (
    <div className="stack">
      <p className="muted small center">{round.step === 0 ? 'Your secret word. Draw it!' : `${round.sourceBy?.name ?? `A ${w('player')}`} guessed this. Draw it!`}</p>
      <p className="tele-word">{round.text}</p>
      <canvas
        ref={ref}
        className="easel easel--pad"
        aria-label="Drawing pad"
        onPointerDown={(e) => {
          e.currentTarget.setPointerCapture(e.pointerId)
          const s: Stroke = { c: color, w: width, p: point(e) }
          strokes.current.push(s)
          current.current = s
          redraw()
        }}
        onPointerMove={(e) => {
          const s = current.current
          if (!s) return
          const [x, y] = point(e)
          const n = s.p.length
          if (Math.abs(x - s.p[n - 2]) + Math.abs(y - s.p[n - 1]) < 5) return
          s.p.push(x, y)
          drawStroke(ref.current!.getContext('2d')!, s, ref.current!.width / SPACE, n)
        }}
        onPointerUp={end}
        onPointerCancel={end}
      />
      <div className="palette" role="radiogroup" aria-label="Colour">
        {round.palette.map((c) => (
          <button key={c} role="radio" aria-checked={color === c} aria-label={c} className={`swatch${color === c ? ' swatch--on' : ''}`} style={{ background: c }} onClick={() => setColor(c)} />
        ))}
      </div>
      <div className="row pad-tools">
        {[6, 12, 28].map((w) => (
          <button key={w} className={`key key--small ${width === w ? 'key--gilt' : 'key--ghost'}`} onClick={() => setWidth(w)} aria-label={`Brush ${w}`}>
            <span style={{ display: 'inline-block', width: w / 1.5 + 4, height: w / 1.5 + 4, borderRadius: '50%', background: 'currentColor' }} />
          </button>
        ))}
        <span className="grow" />
        <button className="key key--small key--kraft" disabled={count === 0} onClick={() => { strokes.current.pop(); setCount(strokes.current.length); redraw(); act('undo') }}>Undo</button>
        <button className="key key--small" disabled={count === 0} onClick={() => { strokes.current = []; setCount(0); redraw(); act('clear') }}>Clear</button>
      </div>
      <button className="key key--gilt key--block" disabled={count === 0} onClick={() => act('done')}>Pass it on 📨</button>
    </div>
  )
}

function GuessStep({ round, act }: { round: { strokes: Stroke[] | null; sourceBy: Who | null }; act: PlayerGameProps['act'] }) {
  const w = useWords()
  const [text, setText] = useState('')
  return (
    <form className="stack" onSubmit={(e) => { e.preventDefault(); if (text.trim()) act('guess', { text: text.trim() }) }}>
      <p className="phone-prompt">What did {round.sourceBy?.name ?? `this ${w('player')}`} draw?</p>
      {round.strokes?.length ? <StaticDrawing strokes={round.strokes} className="easel easel--pad" label="The drawing to guess" /> : <div className="easel easel--pad chain__blank">They left it blank! Make something up 😄</div>}
      <input className="input" maxLength={40} autoComplete="off" enterKeyHint="send" placeholder="It's a…" value={text} onChange={(e) => setText(e.target.value)} aria-label="Your guess" />
      <button className="key key--gilt key--block" disabled={!text.trim()}>Pass it on 📨</button>
    </form>
  )
}

export const ElfTelephone: GameUi = { Host, Player, music: 0.25 }
