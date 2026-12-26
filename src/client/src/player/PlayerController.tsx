import { useEffect, useRef, useState } from 'react'
import { Avatar } from '../components/Avatar'
import { GAMES } from '../games'
import { buzz } from '../lib/sound'
import type { GameInfo, PlayerView } from '../lib/types'
import { useWords } from '../lib/edition'
import { HeadElfLobby } from './HeadElfLobby'
import { ReactionStrip } from '../components/Reactions'
import { HolidayNotes } from '../components/HolidayNotes'
import { MyRecord } from '../components/MyRecord'
import { RotateHint } from '../components/RotateHint'
import { Bulletin } from '../components/Bulletin'
import { BetPicker, JudgeCard, MissionCard } from './Surprises'

interface Props {
  view: PlayerView
  act: (action: string, data?: unknown) => void
  command: (command: string, data?: unknown) => Promise<string | null | undefined>
  onLeave: () => void
  react: (emoji: string) => void
  sendNote: (to: string | null, text: string, anonymous: boolean) => Promise<string | null | undefined>
}

/** Everything a phone shows. Pure function of the player's snapshot. */
export function PlayerController({ view, act, command, onLeave, react, sendNote }: Props) {
  const w = useWords()
  const ui = view.game ? GAMES[view.game.id] : undefined
  const [error, setError] = useState<string | null>(null)
  const run = async (cmd: string, data?: unknown) => {
    setError(null)
    const err = await command(cmd, data ?? {})
    if (err) setError(err)
  }

  // A little buzz whenever the screen meaningfully changes.
  const phaseKey = `${view.stage}:${view.roundIndex}:${view.phase}`
  const prev = useRef(phaseKey)
  useEffect(() => { if (prev.current !== phaseKey) { prev.current = phaseKey; buzz(20) } }, [phaseKey])

  return (
    <div className={`phone phone--${view.stage}${view.you.isHeadElf && view.stage !== 'lobby' ? ' phone--elf' : ''}`}>
      <RotateHint want={view.stage === 'playing' ? ui?.orientation ?? 'portrait' : 'portrait'} id={view.game?.id ?? view.stage} />
      <header className="phone__top">
        <Avatar id={view.you.avatar} size={40} />
        <span className="phone__me">
          <strong>{view.you.name}</strong>
          <span>{view.you.score.toLocaleString()} pts{view.stage !== 'lobby' && view.you.rank ? ` · #${view.you.rank}` : ''}</span>
        </span>
        <span className="phone__code" aria-label={`Room ${view.roomCode}`}>{view.roomCode}</span>
      </header>

      <main className="phone__main">
        {error && <p className="error" role="alert">{error}</p>}
        {view.stage !== 'lobby' && view.stage !== 'playing' && <MissionCard view={view} />}
        {view.stage !== 'lobby' && view.stage !== 'playing' && <JudgeCard view={view} run={run} />}
        {view.stage === 'lobby' && (view.you.isHeadElf
          ? <HeadElfLobby view={view} run={run} />
          : <WaitingLobby view={view} onLeave={onLeave} />)}
        {view.stage === 'roundintro' && view.game && <IntroCard game={view.game} view={view} />}
        {view.stage === 'playing' && (view.spectating
          ? <Spectating />
          : ui && <ui.Player view={view} round={view.round} act={act} />)}
        {view.stage === 'roundresults' && <RoundDone view={view} run={run} />}
        {view.stage === 'finished' && <Finished view={view} />}
      </main>

      {/* One docked bar instead of floating buttons, so nothing ever covers the page. */}
      <footer className="phone__dock">
      {view.you.isHeadElf && view.stage !== 'lobby' && (
        <div className="phone__elf">
          <span className="phone__elfbadge">{w('hostEmoji')} {w('host')}</span>
          {view.stage === 'finished'
            ? <button className="key key--gilt key--small" onClick={() => run('playAgain')}>Play again</button>
            : <>
                <button className="key key--ghost key--small" onClick={() => { if (confirm('End the party now and show the podium?')) void run('end') }}>End party</button>
                <button className="key key--gilt key--small" onClick={() => run('advance')}>{view.stage === 'playing' ? 'Skip ahead' : 'Next'}</button>
              </>}
        </div>
      )}
        <div className="phone__dockrow">
          <ReactionStrip onReact={react} />
          <HolidayNotes view={view} send={sendNote} />
        </div>
      </footer>
    </div>
  )
}

function WaitingLobby({ view, onLeave }: { view: PlayerView; onLeave: () => void }) {
  const w = useWords()
  return (
    <section className="stack center phone__lobby">
      <Avatar id={view.you.avatar} size={120} />
      <h1>You're in, {view.you.name}!</h1>
      <p className="muted">Look at the TV. <strong>{view.headElfName ?? `The ${w('host')}`}</strong> will start the party soon.</p>
      <ul className="chips" aria-label="Who's here">
        {view.players.map((p) => <li key={p.id}><Avatar id={p.avatar} size={28} off={!p.connected} /> {p.name}</li>)}
      </ul>
      <MyRecord />
      <Bulletin />
      <button className="key key--ghost key--small" onClick={onLeave}>Leave party</button>
    </section>
  )
}

function IntroCard({ game, view }: { game: GameInfo; view: PlayerView }) {
  return (
    <section className="stack center">
      <p className="muted">Game {view.roundIndex + 1} of {view.roundCount}</p>
      {view.finale && <p className="finale-banner">🔥 Final game: DOUBLE POINTS!</p>}
      <div className="phone__bigicon" aria-hidden="true">{game.icon}</div>
      <h1>{game.name}</h1>
      <ol className="steps">{game.howTo.map((s) => <li key={s}>{s}</li>)}</ol>
      <Bulletin />
    </section>
  )
}

function Spectating() {
  return (
    <section className="stack center">
      <div className="phone__bigicon" aria-hidden="true">🍿</div>
      <h1>Grab some cocoa</h1>
      <p className="muted">You joined mid-game. Watch the TV — you're in from the next game!</p>
      <Bulletin />
    </section>
  )
}

function RoundDone({ view, run }: { view: PlayerView; run: (cmd: string, data?: unknown) => Promise<void> }) {
  return (
    <section className="stack center">
      <p className="muted">After {view.game?.name}</p>
      <div className={`bignum${view.surprises?.bet ? ' bignum--small' : ''}`}>#{view.you.rank}</div>
      <p className="phone__score">{view.you.score.toLocaleString()} points{view.you.roundPoints > 0 ? ` (+${view.you.roundPoints.toLocaleString()} this game)` : ''}</p>
      {view.surprises?.bet ? <BetPicker view={view} run={run} /> : <><p className="muted">Check the TV for the scoreboard!</p><Bulletin /></>}
    </section>
  )
}

function Finished({ view }: { view: PlayerView }) {
  const w = useWords()
  const r = view.you.rank
  const line = r === 1 ? w('place1') : r === 2 ? w('place2') : r === 3 ? w('place3') : 'What a party! 🎉'
  return (
    <section className="stack center">
      <div className="bignum">#{r}</div>
      <h1>{line}</h1>
      <p className="phone__score">{view.you.score.toLocaleString()} points</p>
      {view.awards?.filter((a) => a.player.id === view.you.id).map((a) => (
        <div key={a.title} className="award award--phone">
          <span className="award__icon" aria-hidden="true">{a.icon}</span>
          <span className="award__title">{a.title}</span>
          <span className="award__why">{a.why}</span>
        </div>
      ))}
      <MyRecord delayMs={2500} />
    </section>
  )
}
