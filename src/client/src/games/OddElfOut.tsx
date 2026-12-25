import { useState } from 'react'
import { Avatar } from '../components/Avatar'
import type { Who } from '../lib/types'
import { Verdict, Waiting, pts } from './shared'
import type { GameUi, HostGameProps, PlayerGameProps } from './types'

interface Clue { player: Who; clue: string; votes: number }

function Host({ view, round }: HostGameProps) {
  if (round?.total == null) return null
  const connected = view.players.filter((p) => p.connected)
  const clues: Clue[] = round.clues ?? []
  const revealing = view.phase === 'reveal'
  return (
    <div className="stagecol">
      <p className="counter">Case <strong>{round.index + 1}</strong> of {round.total}</p>
      {view.phase === 'clue' && (
        <>
          <div className="tag prompt-tag prompt-tag--compact">Everyone has a secret word. One elf's word is different…</div>
          <p className="counter"><strong>{round.clued.length}</strong> of {connected.length} clues in</p>
          <ul className="santa-seals">
            {connected.map((p) => (
              <li key={p.id} className={round.clued.includes(p.id) ? 'is-sealed' : ''}>
                <Avatar id={p.avatar} size={56} off={!round.clued.includes(p.id)} />
                <span>{round.clued.includes(p.id) ? '🗝️' : '🤔'}</span>
              </li>
            ))}
          </ul>
        </>
      )}
      {view.phase !== 'clue' && (
        <>
          {revealing
            ? <div className="tag prompt-tag prompt-tag--compact odd-words">Most elves had <strong>{round.commonWord}</strong>. The odd elf had <strong className="odd-words__odd">{round.oddWord}</strong>.</div>
            : <div className="tag prompt-tag prompt-tag--compact">Who's the odd elf? Vote on your phone! <small>({round.voted.length} of {connected.length} voted)</small></div>}
          <ul className="odd-clues">
            {clues.map((c, i) => {
              const isOdd = revealing && round.odd?.id === c.player.id
              return (
                <li key={c.player.id} className={`odd-clue${isOdd ? ' odd-clue--odd' : ''}`} style={{ animationDelay: `${i * 0.12}s` }}>
                  <Avatar id={c.player.avatar} size={52} />
                  <span className="odd-clue__name">{c.player.name}</span>
                  <span className="odd-clue__word">“{c.clue}”</span>
                  {revealing && <span className="odd-clue__votes">{'🗳️'.repeat(Math.min(c.votes, 6))}{c.votes === 0 ? '—' : ''}</span>}
                  {isOdd && <span className="odd-clue__badge">🕵️ ODD ELF</span>}
                </li>
              )
            })}
          </ul>
          {revealing && <p className="odd-verdict">{round.escaped ? `😈 ${round.odd?.name} blended in and escaped!` : `🎯 Caught! ${round.odd?.name} was the odd elf.`}</p>}
        </>
      )}
    </div>
  )
}

function Player(props: PlayerGameProps) {
  return <Inner key={props.round?.index ?? -1} {...props} />
}

function Inner({ view, round, act }: PlayerGameProps) {
  const [text, setText] = useState('')
  const [tried, setTried] = useState(false)
  if (round?.total == null) return null
  const clues: Clue[] = round.clues ?? []

  if (view.phase === 'clue') {
    if (round.myClue) {
      return (
        <Waiting icon="🗝️" title={`Your clue: “${round.myClue}”`}>
          <p className="muted">Your word: <strong>{round.word}</strong>. Waiting for the other elves…</p>
        </Waiting>
      )
    }
    return (
      <form className="stack" onSubmit={(e) => { e.preventDefault(); if (text.trim()) { act('clue', { text: text.trim() }); setTimeout(() => setTried(true), 800) } }}>
        <p className="muted small center">Your secret word is</p>
        <p className="odd-secret">{round.word}</p>
        <p className="muted small">Give a ONE-word clue. Too obvious and the odd elf will copy you; too vague and you look suspicious! (You can't use your word.)</p>
        <input className="input" maxLength={24} autoComplete="off" enterKeyHint="send" placeholder="One word…" value={text} onChange={(e) => { setText(e.target.value.replace(/\s/g, '')); setTried(false) }} aria-label="Your clue" />
        {tried && <p className="muted small">That's too close to your word. Try another!</p>}
        <button className="key key--gilt key--block" disabled={!text.trim()}>Give clue</button>
      </form>
    )
  }

  if (view.phase === 'vote') {
    const others = clues.filter((c) => c.player.id !== view.you.id)
    return (
      <div className="stack">
        <p className="phone-prompt">Who had a different word?</p>
        <p className="muted small">Your word was <strong>{round.word}</strong>. You can change your vote until time's up.</p>
        <div className="santa-suspects">
          {others.map((c) => (
            <button key={c.player.id} type="button" className={`santa-suspect${round.myVote === c.player.id ? ' is-on' : ''}`} onClick={() => act('vote', { playerId: c.player.id })}>
              <Avatar id={c.player.avatar} size={40} />
              <span>{c.player.name}</span>
              <em className="odd-suspect__clue">“{c.clue}”</em>
            </button>
          ))}
        </div>
      </div>
    )
  }

  // reveal
  return (
    <div className="stack center">
      {round.wasOdd
        ? <Verdict good={round.escaped}>{round.escaped ? 'You were the odd elf, and you got away! 😈' : 'You were the odd elf! Caught! 🕵️'}</Verdict>
        : <Verdict good={round.spotted}>{round.spotted ? 'You found the odd elf! 🎯' : 'The odd elf fooled you!'}</Verdict>}
      {view.you.roundPoints > 0 && <p className="phone__score">{pts(view.you.roundPoints)} this game</p>}
      <p className="muted">Everyone else had <strong>{round.commonWord}</strong>. {round.odd?.name} had <strong>{round.oddWord}</strong>.</p>
    </div>
  )
}

export const OddElfOut: GameUi = { Host, Player, music: 0.4 }
