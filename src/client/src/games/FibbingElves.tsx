import { useState } from 'react'
import type { Who } from '../lib/types'
import { Blanked, Counter, Faces, Verdict, Waiting, pts } from './shared'
import type { GameUi, HostGameProps, PlayerGameProps } from './types'
import { useWords } from '../lib/edition'

interface Opt { id: number; text: string; isTruth?: boolean; isHouse?: boolean; authors?: Who[]; pickers?: Who[] }

function Host({ view, round }: HostGameProps) {
  const w = useWords()
  if (!round?.prompt) return null
  const connected = view.players.filter((p) => p.connected).length
  return (
    <div className="stagecol">
      <Counter index={round.index} total={round.total} label="Fact" />
      <div className={`tag prompt-tag${view.phase === 'write' ? '' : ' prompt-tag--compact'}`}><Blanked text={round.prompt} /></div>
      {view.phase === 'write' && <p className="counter">Write a fake answer on your phone. <strong>{round.written.length}</strong> of {connected} fibs in</p>}
      {view.phase === 'pick' && <p className="counter">Which one is TRUE? <strong>{round.picked.length}</strong> of {connected} picked</p>}
      {round.options && (
        <ul className="fibs">
          {(round.options as Opt[]).map((o) => (
            <li key={o.id} className={`fib fib--c${o.id % 4}${o.isTruth ? ' fib--truth' : ''}${view.phase === 'reveal' && !o.isTruth ? ' fib--lie' : ''}`}>
              <span className="fib__text">{o.text}</span>
              {view.phase === 'reveal' && (
                <span className="fib__meta">
                  {o.isTruth ? <strong>The truth!</strong> : o.isHouse ? <span>{w('houseFib')}</span> : <span>Fib by <Faces people={o.authors} size={30} /> {o.authors?.map((a) => a.name).join(' & ')}</span>}
                  {!!o.pickers?.length && <span className="fib__pickers">Fooled: <Faces people={o.pickers} size={30} /></span>}
                </span>
              )}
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

  if (view.phase === 'write') {
    return (
      <form className="stack" onSubmit={(e) => { e.preventDefault(); if (text.trim()) act('fib', { text: text.trim() }) }}>
        <p className="phone-prompt"><Blanked text={round.prompt} /></p>
        {round.error && <p className="error" role="alert">{round.error}</p>}
        {round.myFib && !round.error && <p className="muted">Your fib: <strong>{round.myFib}</strong> — change it if you like.</p>}
        <div className="field">
          <label htmlFor="fib">Your sneaky fake answer</label>
          <input id="fib" className="input" maxLength={40} autoComplete="off" enterKeyHint="send" value={text} onChange={(e) => setText(e.target.value)} />
        </div>
        <button className="key key--gilt key--block" disabled={!text.trim()}>{round.myFib ? 'Update fib' : 'Submit fib'}</button>
      </form>
    )
  }

  if (view.phase === 'pick') {
    if (round.myPick != null) return <Waiting icon="🔍" title="Locked in!"><p className="muted">Let's see who's telling the truth…</p></Waiting>
    return (
      <div className="stack">
        <p className="phone-prompt">Which one is the truth?</p>
        <div className="list-buttons">
          {(round.options as Opt[]).map((o) => (
            <button key={o.id} className={`key answer-${o.id % 4}`} onClick={() => act('pick', { option: o.id })}>{o.text}</button>
          ))}
        </div>
      </div>
    )
  }

  return (
    <div className="stack center">
      <Verdict good={round.foundTruth}>{round.foundTruth ? 'You found it!' : 'Fooled!'}</Verdict>
      {round.foundTruth && <p className="phone-prompt">{pts(500)}</p>}
      {round.fooled > 0 && <p className="phone__score">Your fib fooled {round.fooled} {w(round.fooled === 1 ? 'player' : 'players')}! {pts(round.fooled * 250)}</p>}
      <p className="muted">The truth: <strong>{round.truth}</strong></p>
    </div>
  )
}

export const FibbingElves: GameUi = { Host, Player, music: 0.4 }
