import { useState } from 'react'
import { Avatar } from '../components/Avatar'
import type { Who } from '../lib/types'
import { Faces, Verdict, Waiting, pts } from './shared'
import type { GameUi, HostGameProps, PlayerGameProps } from './types'

interface G { player: Who; guess: string; correct: boolean }

function Host({ view, round }: HostGameProps) {
  if (!round?.prompt) return null
  const connected = view.players.filter((p) => p.connected)
  const writing = view.phase === 'write'
  const unmask = view.phase === 'unmask'
  const guesses: G[] = round.guesses ?? []
  const byId = new Map(view.players.map((p) => [p.id, p]))
  return (
    <div className="stagecol">
      <p className="counter">{writing ? 'Answer in secret on your phone' : <>Secret <strong>{round.index + 1}</strong> of {round.total}</>}</p>
      <div className="tag prompt-tag prompt-tag--compact">{round.prompt}</div>
      {writing && (
        <>
          <p className="counter"><strong>{round.written.length}</strong> of {connected.length} secrets sealed</p>
          <ul className="santa-seals">
            {connected.map((p) => (
              <li key={p.id} className={round.written.includes(p.id) ? 'is-sealed' : ''}>
                <Avatar id={p.avatar} size={56} off={!round.written.includes(p.id)} />
                <span>{round.written.includes(p.id) ? '✉️' : '✍️'}</span>
              </li>
            ))}
          </ul>
        </>
      )}
      {!writing && round.text && (
        <div className={`santa-letter${unmask ? ' santa-letter--open' : ''}`}>
          <span className="santa-letter__seal" aria-hidden="true">🤫</span>
          <p className="santa-letter__text">“{round.text}”</p>
          {unmask && round.author && (
            <p className="santa-letter__by"><Avatar id={round.author.avatar} size={56} /> written by <strong>{round.author.name}</strong></p>
          )}
        </div>
      )}
      {view.phase === 'guess' && <p className="counter">Who wrote it? <strong>{round.guessed.length}</strong> of {round.guessers} guessed</p>}
      {unmask && (
        <div className="santa-guesses">
          <div><h3>Spotted it 🎯</h3><Faces people={guesses.filter((g) => g.correct).map((g) => g.player)} size={44} />{!guesses.some((g) => g.correct) && <p className="muted">Nobody!</p>}</div>
          <div>
            <h3>Fooled 🙈</h3>
            <ul className="santa-wrong">
              {guesses.filter((g) => !g.correct).map((g) => (
                <li key={g.player.id}><Avatar id={g.player.avatar} size={36} /> said {byId.get(g.guess)?.name ?? '?'}</li>
              ))}
            </ul>
            {!guesses.some((g) => !g.correct) && <p className="muted">Nobody!</p>}
          </div>
        </div>
      )}
    </div>
  )
}

function Player(props: PlayerGameProps) {
  return <Inner key={`${props.round?.prompt}`} {...props} />
}

function Inner({ view, round, act }: PlayerGameProps) {
  const [text, setText] = useState('')
  if (!round?.prompt) return null

  if (view.phase === 'write') {
    return (
      <form className="stack" onSubmit={(e) => { e.preventDefault(); if (text.trim()) act('write', { text: text.trim() }) }}>
        <p className="phone-prompt">{round.prompt}</p>
        {round.myAnswer && <Waiting icon="✉️" title="Sealed!"><p className="muted">“{round.myAnswer}”<br />You can change it until time's up.</p></Waiting>}
        <textarea className="input santa-input" maxLength={90} rows={3} placeholder="Keep it short, and maybe a little sneaky…" value={text} onChange={(e) => setText(e.target.value)} aria-label="Your secret answer" />
        <p className="muted small" style={{ textAlign: 'right' }}>{text.length}/90</p>
        <button className="key key--gilt key--block" disabled={!text.trim()}>{round.myAnswer ? 'Reseal my answer' : 'Seal it 🤫'}</button>
      </form>
    )
  }

  if (view.phase === 'unmask') {
    if (round.isMine) {
      return (
        <div className="stack center">
          <Verdict good={round.fooled > 0}>{round.fooled > 0 ? `You fooled ${round.fooled}! 😈` : 'They saw right through you!'}</Verdict>
          {round.fooled > 0 && <p className="phone__score">{pts(round.fooled * 100)}</p>}
        </div>
      )
    }
    return (
      <div className="stack center">
        <Verdict good={round.correct}>{round.correct ? 'You spotted it! 🎯' : round.myGuess ? 'Fooled you!' : 'No guess'}</Verdict>
        {round.correct && <p className="phone__score">{pts(200)}</p>}
        {round.author && <p className="muted">It was <strong>{round.author.name}</strong></p>}
      </div>
    )
  }

  // guess
  if (round.isMine) {
    return <Waiting icon="🤫" title="This one's yours!"><p className="muted">Keep a straight face…</p></Waiting>
  }
  const suspects: Who[] = (round.suspects ?? []).filter((p: Who) => p.id !== view.you.id)
  return (
    <div className="stack">
      <p className="phone-prompt">“{round.text}”</p>
      <p className="muted small">Who wrote it? You can change your mind until time's up.</p>
      <div className="santa-suspects">
        {suspects.map((p) => (
          <button key={p.id} type="button" className={`santa-suspect${round.myGuess === p.id ? ' is-on' : ''}`} onClick={() => act('guess', { playerId: p.id })}>
            <Avatar id={p.avatar} size={44} />
            <span>{p.name}</span>
          </button>
        ))}
      </div>
    </div>
  )
}

export const SecretSanta: GameUi = { Host, Player, music: 0.45 }
