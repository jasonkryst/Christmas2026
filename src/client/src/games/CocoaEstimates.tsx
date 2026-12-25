import { useState } from 'react'
import { Avatar } from '../components/Avatar'
import type { Who } from '../lib/types'
import { Counter, Verdict, Waiting, pts } from './shared'
import type { GameUi, HostGameProps, PlayerGameProps } from './types'

const fmt = (n: number) => n.toLocaleString(undefined, { maximumFractionDigits: 2 })

function Host({ view, round }: HostGameProps) {
  if (!round?.prompt) return null
  const results: { player: Who; guess: number; rank: number; points: number }[] = round.results ?? []
  return (
    <div className="stagecol">
      <Counter index={round.index} total={round.total} />
      <div className={`tag prompt-tag${view.phase === 'reveal' ? ' prompt-tag--compact' : ''}`}>{round.prompt}</div>
      {view.phase === 'guess' && <p className="counter">Best guess wins. <strong>{round.guessed.length}</strong> of {view.players.filter((p) => p.connected).length} guesses in</p>}
      {view.phase === 'reveal' && (
        <>
          <p className="cocoa__answer"><span>The answer</span> {fmt(round.answer)}</p>
          {round.note && <p className="note">{round.note}</p>}
          <ol className="estimates">
            {results.map((r) => (
              <li key={r.player.id} className={r.rank === 1 ? 'estimates--win' : ''}>
                <span className="estimates__rank">{r.rank}</span>
                <Avatar id={r.player.avatar} size={40} />
                <span className="grow">{r.player.name}</span>
                <span className="estimates__guess">{fmt(r.guess)}</span>
                <span className="estimates__pts">{r.points > 0 ? pts(r.points) : ''}</span>
              </li>
            ))}
          </ol>
        </>
      )}
    </div>
  )
}

function Player({ view, round, act }: PlayerGameProps) {
  const [value, setValue] = useState('')
  if (!round?.prompt) return null
  if (view.phase === 'reveal') {
    return (
      <div className="stack center">
        <Verdict good={round.points > 0}>{round.rank === 1 ? 'Closest!' : round.points > 0 ? 'Nice guess!' : round.myGuess == null ? 'No guess' : 'Way off!'}</Verdict>
        {round.points > 0 && <p className="phone__score">{pts(round.points)}</p>}
        <p className="muted">Answer: <strong>{fmt(round.answer)}</strong>{round.myGuess != null && <> · you said {fmt(round.myGuess)}</>}</p>
      </div>
    )
  }
  const num = Number(value.replace(/,/g, ''))
  const valid = value.trim() !== '' && Number.isFinite(num)
  return (
    <form className="stack" onSubmit={(e) => { e.preventDefault(); if (valid) act('guess', { value: num }) }}>
      <p className="phone-prompt">{round.prompt}</p>
      {round.myGuess != null && <Waiting icon="☕" title={`Your guess: ${fmt(round.myGuess)}`}><p className="muted">You can change it until time's up.</p></Waiting>}
      <input className="input input--code" style={{ letterSpacing: '0.05em' }} aria-label="Your guess" inputMode="decimal" autoComplete="off" enterKeyHint="send" placeholder="0" value={value} onChange={(e) => setValue(e.target.value.replace(/[^0-9.,-]/g, ''))} />
      <button className="key key--gilt key--block" disabled={!valid}>{round.myGuess != null ? 'Change guess' : 'Lock in guess'}</button>
    </form>
  )
}

export const CocoaEstimates: GameUi = { Host, Player, music: 0.5 }
