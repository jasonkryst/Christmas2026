import { useState } from 'react'
import { Avatar } from '../components/Avatar'
import type { Who } from '../lib/types'
import { Counter, Verdict, Waiting, pts } from './shared'
import type { GameUi, HostGameProps, PlayerGameProps } from './types'
import { useWords } from '../lib/edition'

interface Card { id: number; text: string }
interface Sol { text: string; label: string | null }
interface Res { player: Who; correct: number; perfect: boolean; points: number }

function Host({ view, round }: HostGameProps) {
  const w = useWords()
  if (!round?.prompt) return null
  const revealing = view.phase === 'reveal'
  const cards: Card[] = round.cards
  const solution: Sol[] = round.solution ?? []
  const results: Res[] = round.results ?? []
  return (
    <div className="stagecol">
      <Counter index={round.index} total={round.total} label={w('sortUnit')} />
      <div className="tag prompt-tag prompt-tag--compact">{round.prompt}</div>
      {!revealing && (
        <>
          <ul className="sort-pile">
            {cards.map((c, i) => <li key={c.id} className={`sort-card sort-card--${i % 4}`} style={{ ['--tilt' as string]: `${((c.id * 37) % 7) - 3}deg` }}>{c.text}</li>)}
          </ul>
          <p className="counter"><strong>{round.locked.length}</strong> of {view.players.filter((p) => p.connected).length} {w('sortUnits')} loaded</p>
        </>
      )}
      {revealing && (
        <>
          <ol className="sort-train">
            {solution.map((s, i) => (
              <li key={s.text} className="sort-car" style={{ animationDelay: `${i * 0.35}s` }}>
                <span className="sort-car__n">{i + 1}</span>
                <span className="sort-car__text">{s.text}</span>
                {s.label && <span className="sort-car__label">{s.label}</span>}
              </li>
            ))}
          </ol>
          {round.note && <p className="note">{round.note}</p>}
          <ul className="sort-results">
            {results.map((r) => (
              <li key={r.player.id} className={r.perfect ? 'sort-results--perfect' : ''}>
                <Avatar id={r.player.avatar} size={36} />
                <span>{r.player.name}</span>
                <span className="sort-results__score">{r.perfect ? '🌟 Perfect!' : `${r.correct}/${solution.length}`}</span>
                <span className="estimates__pts">{r.points > 0 ? pts(r.points) : ''}</span>
              </li>
            ))}
          </ul>
        </>
      )}
    </div>
  )
}

/** Keyed by puzzle so local picks reset for each new sleigh. */
function Player(props: PlayerGameProps) {
  return <Sorter key={props.round?.index ?? -1} {...props} />
}

function Sorter({ view, round, act }: PlayerGameProps) {
  const w = useWords()
  const [picked, setPicked] = useState<number[]>([])
  if (!round?.prompt) return null

  const cards: Card[] = round.cards
  const byId = new Map(cards.map((c) => [c.id, c]))

  if (view.phase === 'reveal') {
    const solution: Sol[] = round.solution ?? []
    return (
      <div className="stack center">
        <Verdict good={round.points > 0}>{round.perfect ? w('sortPerfect') : round.correct == null ? w('sortNone') : `${round.correct} of ${solution.length} right`}</Verdict>
        {round.points > 0 && <p className="phone__score">{pts(round.points)}</p>}
        <ol className="sort-mini">{solution.map((s) => <li key={s.text}>{s.text}{s.label && <em> · {s.label}</em>}</li>)}</ol>
      </div>
    )
  }

  if (round.myOrder) {
    return (
      <Waiting icon={w('sortIcon')} title={w('sortDone')}>
        <ol className="sort-mini">{(round.myOrder as number[]).map((id) => <li key={id}>{byId.get(id)?.text}</li>)}</ol>
        <p className="muted">Waiting for the others…</p>
      </Waiting>
    )
  }

  const remaining = cards.filter((c) => !picked.includes(c.id))
  const full = picked.length === cards.length
  return (
    <div className="stack">
      <p className="phone-prompt">{round.prompt}</p>
      <p className="muted small">Tap them in order. Tap a numbered one to take it back out.</p>
      <ol className="sort-slots">
        {cards.map((_, slot) => {
          const id = picked[slot]
          return (
            <li key={slot}>
              <span className="sort-slots__n">{slot + 1}</span>
              {id != null
                ? <button type="button" className="sort-slots__card" onClick={() => setPicked(picked.slice(0, slot).concat(picked.slice(slot + 1)))}>{byId.get(id)?.text}</button>
                : <span className="sort-slots__empty">{slot === picked.length ? 'next…' : ''}</span>}
            </li>
          )
        })}
      </ol>
      {!full && (
        <div className="sort-choices">
          {remaining.map((c) => (
            <button key={c.id} type="button" className={`key answer-${c.id % 4} key--block`} onClick={() => setPicked([...picked, c.id])}>{c.text}</button>
          ))}
        </div>
      )}
      {full && (
        <div className="stack">
          <button className="key key--gilt key--block" onClick={() => act('lock', { order: picked })}>{w('sortIcon')} {w('sortLock')}</button>
          <button className="key key--ghost key--small" onClick={() => setPicked([])}>Start over</button>
        </div>
      )}
    </div>
  )
}

export const SleighSort: GameUi = { Host, Player, music: 0.5 }
