import { Avatar } from '../components/Avatar'
import type { Who } from '../lib/types'
import { Counter, Faces, Verdict, Waiting, pts } from './shared'
import type { GameUi, HostGameProps, PlayerGameProps } from './types'
import { useWords } from '../lib/edition'

function Host({ view, round }: HostGameProps) {
  const w = useWords()
  if (!round?.prompt) return null
  const revealing = view.phase === 'reveal'
  const tally: { player: Who; votes: number; voters: string[] }[] = round.tally ?? []
  const max = Math.max(1, ...tally.map((t) => t.votes))
  const voterOf = (id: string) => view.players.find((p) => p.id === id)
  return (
    <div className="stagecol">
      <Counter index={round.index} total={round.total} label="Entry" />
      <div className={`scroll scroll--${round.theme}${revealing ? ' scroll--compact' : ''}`}>
        <p className="scroll__title">{round.theme === 'naughty' ? w('naughtyList') : w('niceList')}</p>
        <p className="scroll__prompt">{round.prompt}</p>
      </div>
      {!revealing && <p className="counter"><strong>{round.voted.length}</strong> of {view.players.filter((p) => p.connected).length} votes in</p>}
      {revealing && (
        <ol className="tally">
          {tally.filter((t) => t.votes > 0).map((t) => (
            <li key={t.player.id} className={`tally__row${round.winners.includes(t.player.id) ? ' tally__row--top' : ''}`}>
              <Avatar id={t.player.avatar} size={56} />
              <span className="tally__name">{t.player.name}</span>
              <span className="tally__bar"><span style={{ width: `${(t.votes / max) * 100}%` }} /></span>
              <Faces people={t.voters.map(voterOf).filter(Boolean) as Who[]} size={30} />
            </li>
          ))}
        </ol>
      )}
    </div>
  )
}

function Player({ view, round, act }: PlayerGameProps) {
  if (!round?.prompt) return null
  if (view.phase === 'reveal') {
    return (
      <div className="stack center">
        {round.iAmTop && <p className="verdict verdict--yes">You made the list! 📜</p>}
        <Verdict good={round.withCrowd}>{round.myVote == null ? 'No vote' : round.withCrowd ? 'With the crowd!' : 'Bold choice!'}</Verdict>
        {round.withCrowd && <p className="phone__score">{pts(300)}</p>}
        <p className="muted">Check the TV to see who got the votes.</p>
      </div>
    )
  }
  const candidates: Who[] = round.candidates
  return (
    <div className="stack">
      <p className="phone-prompt">{round.prompt}…</p>
      {round.myVote && <Waiting icon="🗳️" title="Vote cast!"><p className="muted">You can change it until time's up.</p></Waiting>}
      <div className="list-buttons">
        {candidates.map((c) => (
          <button key={c.id} className={`key key--kraft${round.myVote === c.id ? ' is-picked' : ''}`} onClick={() => act('vote', { playerId: c.id })}>
            <Avatar id={c.avatar} size={36} /> {c.name}
          </button>
        ))}
      </div>
    </div>
  )
}

export const NaughtyOrNice: GameUi = { Host, Player, music: 0.6 }
