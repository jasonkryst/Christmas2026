import { Counter, Faces, SHAPES, Verdict, Waiting, pts } from './shared'
import type { GameUi, HostGameProps, PlayerGameProps } from './types'
import type { Who } from '../lib/types'

function Host({ view, round }: HostGameProps) {
  if (!round?.choices) return null
  const revealing = view.phase === 'reveal'
  const results: { player: Who; choice: number | null; points: number }[] = round.results ?? []
  return (
    <div className="stagecol">
      <Counter index={round.index} total={round.total} />
      {round.isEmoji && <p className="counter">Name that carol or movie!</p>}
      <div className={`tag prompt-tag${round.isEmoji ? ' prompt-tag--emoji' : ''}`}>{round.isEmoji ? <span className="emoji-puzzle">{round.prompt}</span> : round.prompt}</div>
      <ol className="choices">
        {round.choices.map((c: string, i: number) => {
          const state = !revealing ? '' : i === round.correct ? ' choice--right' : ' choice--wrong'
          return (
            <li key={i} className={`choice answer-${i}${state}`}>
              <span className="choice__shape" aria-hidden="true">{SHAPES[i]}</span>
              <span className="choice__text">{c}</span>
              {revealing && <Faces people={results.filter((r) => r.choice === i).map((r) => r.player)} size={36} />}
            </li>
          )
        })}
      </ol>
      {revealing && round.note && <p className="note">{round.note}</p>}
    </div>
  )
}

function Player({ view, round, act }: PlayerGameProps) {
  if (!round?.choices) return null
  if (view.phase === 'reveal') {
    const right = round.myChoice === round.correct
    return (
      <div className="stack center">
        <Verdict good={right}>{round.myChoice == null ? 'Too slow!' : right ? 'Correct!' : 'Not quite'}</Verdict>
        {right && <p className="phone__score">{pts(round.points)}</p>}
        <p className="muted">The answer was <strong>{round.choices[round.correct]}</strong></p>
      </div>
    )
  }
  if (round.myChoice != null) {
    return <Waiting icon={SHAPES[round.myChoice]} title="Locked in!"><p className="muted">{round.choices[round.myChoice]}</p></Waiting>
  }
  return (
    <div className="stack">
      <p className="muted center">Question {round.index + 1} of {round.total} — pick fast!</p>
      <div className="answer-grid">
        {round.choices.map((c: string, i: number) => (
          <button key={i} className={`key answer-${i}`} onClick={() => act('answer', { choice: i })}>
            <span className="shape" aria-hidden="true">{SHAPES[i]}</span>
            <span>{c}</span>
          </button>
        ))}
      </div>
    </div>
  )
}

export const ReindeerQuiz: GameUi = { Host, Player, music: 0.35 }
