import { Counter, Faces, Verdict, Waiting, pts } from './shared'
import type { GameUi, HostGameProps, PlayerGameProps } from './types'
import type { Who } from '../lib/types'
import { useWords } from '../lib/edition'

/** Two shelf boards; items split evenly across them. */
function ShelfBoard({ items, size, missing, dark }: { items: (string | null)[] | null; size: number; missing?: string | null; dark?: boolean }) {
  const w = useWords()
  const cols = Math.ceil(size / 2)
  const slots = items ?? Array.from({ length: size }, () => null)
  return (
    <div className={`shelf${dark ? ' shelf--dark' : ''}`} style={{ ['--cols' as string]: cols }}>
      {[0, 1].map((row) => (
        <div key={row} className="shelf__board">
          {slots.slice(row * cols, row * cols + cols).map((e, i) => (
            <span key={i} className={`shelf__slot${e == null && !dark ? ' shelf__slot--gap' : ''}`} style={{ animationDelay: `${(row * cols + i) * 40}ms` }}>
              {e ?? (dark ? '' : missing ? <span className="shelf__found">{missing}</span> : '?')}
            </span>
          ))}
        </div>
      ))}
      {dark && <div className="shelf__night" aria-live="polite"><span className="shelf__eyes" aria-hidden="true">👀</span> {w('shelfNight')}</div>}
    </div>
  )
}

function Host({ view, round }: HostGameProps) {
  if (round?.size == null) return null
  const phase = view.phase
  const results: { player: Who; choice: number | null; points: number }[] = round.results ?? []
  const lead = phase === 'look' ? 'Memorise the shelf!'
    : phase === 'dark' ? 'Shh…'
    : phase === 'guess' ? (round.shuffled ? 'What’s missing? And they rearranged everything!' : 'What’s missing?')
    : `It was the ${round.missing}!`
  return (
    <div className="stagecol shelfgame">
      <Counter index={round.index} total={round.total} label="Shelf" />
      <p className={`shelfgame__lead${phase === 'reveal' ? ' shelfgame__lead--reveal' : ''}`}>{lead}</p>
      <ShelfBoard items={round.items} size={round.size} missing={round.missing} dark={phase === 'dark'} />
      {phase === 'reveal' && round.choices && (
        <ol className="shelfgame__choices">
          {round.choices.map((c: string, i: number) => (
            <li key={i} className={i === round.correct ? 'is-right' : 'is-wrong'}>
              <span className="shelfgame__emoji">{c}</span>
              <Faces people={results.filter((r) => r.choice === i).map((r) => r.player)} size={34} />
            </li>
          ))}
        </ol>
      )}
    </div>
  )
}

function Player({ view, round, act }: PlayerGameProps) {
  const w = useWords()
  if (round?.size == null) return null
  const phase = view.phase
  if (phase === 'look') return <Waiting icon="👀" title="Watch the TV!" bulletin={false}><p className="muted">Remember everything on the shelf ({round.size} things{round.shuffled ? `, and the ${w('players')} will rearrange it` : ''}).</p></Waiting>
  if (phase === 'dark') return <Waiting icon="🌙" title="Lights out…" bulletin={false}><p className="muted">Something is disappearing!</p></Waiting>
  if (!round.choices) return null
  if (phase === 'reveal') {
    const right = round.myChoice === round.correct
    return (
      <div className="stack center">
        <Verdict good={right}>{round.myChoice == null ? 'Too slow!' : right ? 'Sharp eyes!' : 'Not quite'}</Verdict>
        {right && <p className="phone__score">{pts(round.points)}</p>}
        <p className="muted">The missing thing was <span className="shelf-phone__answer">{round.choices[round.correct]}</span></p>
      </div>
    )
  }
  if (round.myChoice != null) return <Waiting icon={round.choices[round.myChoice]} title="Locked in!" />
  return (
    <div className="stack">
      <p className="muted center">What disappeared from the shelf?</p>
      <div className="answer-grid shelf-phone">
        {round.choices.map((c: string, i: number) => (
          <button key={i} className={`key answer-${i}`} aria-label={`Pick ${c}`} onClick={() => act('answer', { choice: i })}>
            <span className="shelf-phone__emoji">{c}</span>
          </button>
        ))}
      </div>
    </div>
  )
}

export const ShelfShuffle: GameUi = { Host, Player, music: 0.25 }
