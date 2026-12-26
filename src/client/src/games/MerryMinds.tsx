import { useState } from 'react'
import type { Who } from '../lib/types'
import { Counter, Faces, Verdict, Waiting, pts } from './shared'
import type { GameUi, HostGameProps, PlayerGameProps } from './types'
import { useWords } from '../lib/edition'

function Host({ view, round }: HostGameProps) {
  const w = useWords()
  if (!round?.prompt) return null
  const groups: { label: string; members: Who[]; isHerd: boolean }[] = round.groups ?? []
  return (
    <div className="stagecol">
      <Counter index={round.index} total={round.total} label="Category" />
      <div className={`tag prompt-tag${view.phase === 'reveal' ? ' prompt-tag--compact' : ''}`}>{round.prompt}</div>
      {view.phase === 'answer' && <p className="counter">Think like everyone else! <strong>{round.answered.length}</strong> of {view.players.filter((p) => p.connected).length} answered</p>}
      {view.phase === 'reveal' && (
        <ul className="herds">
          {groups.map((g) => (
            <li key={g.label} className={`herd${g.isHerd ? ' herd--top' : ''}${g.members.length === 1 ? ' herd--lonely' : ''}`}>
              <span className="herd__label">{g.label}</span>
              <Faces people={g.members} size={44} />
              <span className="herd__count">{g.members.length === 1 ? w('lonely') : `${g.members.length} ${w('players')}`}</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}

function Player({ view, round, act }: PlayerGameProps) {
  const w = useWords()
  const [text, setText] = useState('')
  if (!round?.prompt) return null
  if (view.phase === 'reveal') {
    return (
      <div className="stack center">
        <Verdict good={round.matched > 0}>{round.inHerd ? 'Herd hero!' : round.matched > 0 ? 'Good company!' : w('lonely')}</Verdict>
        {round.matched > 0 && <p className="phone__score">Matched {round.matched} {w(round.matched === 1 ? 'player' : 'players')} {pts(round.inHerd ? 400 : 150)}</p>}
        {round.myAnswer && <p className="muted">You said <strong>{round.myAnswer}</strong></p>}
      </div>
    )
  }
  return (
    <form className="stack" onSubmit={(e) => { e.preventDefault(); if (text.trim()) act('answer', { text: text.trim() }) }}>
      <p className="phone-prompt">{round.prompt}</p>
      <p className="muted">Say what you think <em>most people</em> will say.</p>
      {round.myAnswer && <Waiting icon="🧠" title={`“${round.myAnswer}”`}><p className="muted">You can change it until time's up.</p></Waiting>}
      <input className="input" aria-label="Your answer" maxLength={30} autoComplete="off" enterKeyHint="send" value={text} onChange={(e) => setText(e.target.value)} />
      <button className="key key--gilt key--block" disabled={!text.trim()}>{round.myAnswer ? 'Change answer' : 'Lock it in'}</button>
    </form>
  )
}

export const MerryMinds: GameUi = { Host, Player, music: 0.5 }
