import { NewsTicker, tickerVisible } from '../components/NewsTicker'
import { track } from '../lib/analytics'
import { useEffect, useMemo, useRef, useState } from 'react'
import { Avatar } from '../components/Avatar'
import { Confetti } from '../components/Confetti'
import { FitBox } from '../components/FitBox'
import { Garland } from '../components/Garland'
import { QrCode } from '../components/QrCode'
import { Timer } from '../components/Timer'
import { GAMES } from '../games'
import { useCountdown } from '../lib/clock'
import { musicEnabled, playCue, setMusicLevel, startMusic, stopMusic } from '../lib/sound'
import type { HostPlayer, HostView } from '../lib/types'
import { useWords } from '../lib/edition'

interface Props {
  view: HostView
  query: <T>(what: string) => Promise<T | undefined>
  onNext: () => void
  onLeave: () => void
}

/** The TV's text size at a 1920×1080 window, which every fixed pixel size on the TV was designed for. */
const DESIGN_FONT_PX = 24.9

/**
 * TVs run anywhere from 1280×720 (a 4K set at 300% Windows scaling) to 3840×2160 (100%).
 * Text scales with the window; this sets --px so pixel-sized things (avatars, timers) keep pace.
 */
function useTvScale() {
  const ref = useRef<HTMLDivElement>(null)
  useEffect(() => {
    const el = ref.current
    if (!el) return
    const update = () => {
      const font = parseFloat(getComputedStyle(el).fontSize) || DESIGN_FONT_PX
      el.style.setProperty('--px', Math.min(3.5, Math.max(0.6, font / DESIGN_FONT_PX)).toFixed(3))
    }
    update()
    window.addEventListener('resize', update)
    return () => window.removeEventListener('resize', update)
  }, [])
  return ref
}

/** Everything the TV shows. A pure function of the latest host snapshot. */
export function HostStage({ view, query, onNext, onLeave }: Props) {
  const ui = view.game ? GAMES[view.game.id] : undefined

  useEffect(() => {
    setMusicLevel(view.stage === 'playing' ? ui?.music ?? 0.5 : 1)
  }, [view.stage, ui])

  // Analytics (only the TV reports, so each event counts once per party). No names or codes.
  const players = view.players.length
  useEffect(() => {
    if (view.stage === 'roundintro' && view.game) track('game_started', { game_id: view.game.id, round: view.roundIndex + 1, players })
    if (view.stage === 'finished') track('party_finished', { games: view.roundIndex + 1, players })
    // eslint-disable-next-line react-hooks/exhaustive-deps -- once per stage change, not per player count
  }, [view.stage, view.roundIndex])

  // Keyboard / TV-remote: Enter or → advances.
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.target instanceof HTMLInputElement) return
      if (e.key === 'Enter' || e.key === 'ArrowRight' || e.key === 'MediaPlayPause') onNext()
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onNext])

  const answered: string[] = useMemo(() => answeredIds(view), [view])
  const root = useTvScale()

  return (
    <div ref={root} className={`tv tv--${view.stage}`}>
      <Garland players={view.players} active={answered} showScores={view.stage !== 'lobby'} />
      <main className="tv__main">
        {/* Every screen shrinks to fit: a browser window with toolbars, or 10 players, never slides under the ticker. */}
        {view.stage === 'lobby' && <FitBox min={0.5}><Lobby view={view} /></FitBox>}
        {view.stage === 'roundintro' && <FitBox min={0.5}><Intro view={view} /></FitBox>}
        {view.stage === 'playing' && ui && (
          <section className="tv__round" aria-live="polite">
            <header className="tv__roundhead">
              <span className="tv__gamename">{view.game!.icon} {view.game!.name}{view.finale && <span className="finale-chip">×2</span>}</span>
              {view.phaseEndsAt > 0 && <Timer endsAt={view.phaseEndsAt} size={110} ticks />}
            </header>
            <FitBox min={0.5}><ui.Host view={view} round={view.round} query={query} /></FitBox>
          </section>
        )}
        {view.stage === 'roundresults' && <FitBox min={0.5}><Results view={view} /></FitBox>}
        {view.stage === 'finished' && <FitBox min={0.5}><Podium view={view} /></FitBox>}
      </main>
      <NewsTicker view={view} hidden={!tickerVisible(view)} />
      <TvFooter view={view} onLeave={onLeave} />
    </div>
  )
}

function answeredIds(view: HostView): string[] {
  const r = view.round
  if (!r || view.stage !== 'playing') return []
  // Which list means "this player has acted" depends on the phase.
  const ids = (xs: { player: { id: string } }[] | undefined) => xs?.map((x) => x.player.id)
  const byPhase: Record<string, string[] | undefined> = {
    vote: r.voted, write: r.written, clue: r.clued, guess: r.guessed ?? ids(r.solved), sort: r.locked,
    bid: r.bid, drop: ids(r.drops), pick: r.picked, draw: ids(r.solved), answer: r.answered, question: r.answered,
  }
  return byPhase[view.phase ?? ''] ?? r.answered ?? r.voted ?? r.written ?? r.picked ?? r.guessed ?? ids(r.solved) ?? []
}

function joinUrl(code: string) {
  return `${window.location.origin}/join/${code}`
}

function Lobby({ view }: { view: HostView }) {
  const w = useWords()
  const head = view.players.find((p) => p.isHeadElf)
  const url = joinUrl(view.roomCode)
  return (
    <section className="lobby">
      <div className="lobby__join">
        <h1 className="lobby__title">{w('titleTop')}<br />{w('titleBottom')}</h1>
        <p className="lobby__how">Grab your phone and scan, or visit <strong>{window.location.host}</strong></p>
        <div className="lobby__codewrap">
          <QrCode text={url} size={240} />
          <div className="tag lobby__code" aria-label={`Room code ${view.roomCode.split('').join(' ')}`}>
            <span className="lobby__codelabel">Room code</span>
            <span className="lobby__codevalue">{view.roomCode}</span>
          </div>
        </div>
      </div>
      <div className="lobby__status">
        {view.players.length === 0 && <p className="lobby__waiting">{w('lobbyWaiting')}</p>}
        {view.players.length > 0 && (
          <>
            <p className="lobby__count">{view.players.length} of {view.maxPlayers} {w('players')} are here</p>
            <p className="lobby__waiting">{head ? <><strong>{head.name}</strong> is the {w('host')} and starts the party from their phone.</> : `Waiting for the ${w('host')} to reconnect…`}</p>
          </>
        )}
        <ol className="lobby__playlist" aria-label="Tonight's games">
          {view.playlist.map((g, i) => (
            <li key={`${g.id}-${i}`}><span aria-hidden="true">{g.icon}</span> {g.name}</li>
          ))}
        </ol>
        {view.pace === 'relaxed' && <p className="muted">Relaxed pace: extra time on every timer.</p>}
      </div>
    </section>
  )
}

function Intro({ view }: { view: HostView }) {
  const g = view.game!
  const left = useCountdown(view.stageEndsAt)
  return (
    <section className="intro">
      <p className="intro__round">Game {view.roundIndex + 1} of {view.playlist.length}</p>
      {view.finale && <p className="finale-banner">🔥 Final game: DOUBLE POINTS! 🔥</p>}
      <div className="intro__icon" aria-hidden="true">{g.icon}</div>
      <h1 className="intro__name">{g.name}</h1>
      <p className="intro__tagline">{g.tagline}</p>
      <ol className="intro__steps">
        {g.howTo.map((s) => <li key={s}>{s}</li>)}
      </ol>
      <div className="intro__bar" aria-hidden="true"><span style={{ width: `${Math.min(100, (left / 10) * 100)}%` }} /></div>
    </section>
  )
}

function Results({ view }: { view: HostView }) {
  const ranked = view.ranking.map((id) => view.players.find((p) => p.id === id)!).filter(Boolean)
  const next = view.playlist[view.roundIndex + 1]
  return (
    <section className="results">
      <h1 className="results__title">After {view.game?.name}</h1>
      <Scoreboard players={ranked} />
      <p className="results__next">{next ? <>Up next: <strong>{next.icon} {next.name}</strong></> : 'Next: crowning the champion! 👑'}</p>
      {view.surprises?.betsOpen && (
        <p className="results__bets">🎯 Side bets are open on your phones: who wins {next?.name}? <strong>{view.surprises.betCount}</strong> {view.surprises.betCount === 1 ? 'bet' : 'bets'} in</p>
      )}
    </section>
  )
}

export function Scoreboard({ players }: { players: HostPlayer[] }) {
  const max = Math.max(1, ...players.map((p) => p.score))
  return (
    // More than 6 players: two columns (1–5 left, 6–10 right) so everyone fits on the TV.
    <ol className={`board${players.length > 6 ? ' board--two' : ''}`} style={players.length > 6 ? { gridTemplateRows: `repeat(${Math.ceil(players.length / 2)}, auto)` } : undefined}>
      {players.map((p, i) => (
        <li key={p.id} className="board__row" style={{ animationDelay: `${i * 70}ms` }}>
          <span className="board__place">{i + 1}</span>
          <Avatar id={p.avatar} size={56} off={!p.connected} />
          <span className="board__name">{p.name}</span>
          <span className="board__bar"><span style={{ width: `${(p.score / max) * 100}%` }} /></span>
          {p.roundPoints > 0 && <span className="board__delta">+{p.roundPoints.toLocaleString()}</span>}
          <span className="board__score">{p.score.toLocaleString()}</span>
        </li>
      ))}
    </ol>
  )
}

/** Alternates between the podium and the awards ceremony. */
function Podium({ view }: { view: HostView }) {
  const awards = view.awards ?? []
  const [showAwards, setShowAwards] = useState(false)
  useEffect(() => {
    if (!awards.length) return
    const id = setTimeout(() => setShowAwards((s) => !s), showAwards ? 7000 + awards.length * 1600 : 9000)
    return () => clearTimeout(id)
  }, [showAwards, awards.length])
  return showAwards && awards.length ? <Awards view={view} /> : <PodiumSteps view={view} />
}

function Awards({ view }: { view: HostView }) {
  useEffect(() => { playCue('fanfare') }, [])
  return (
    <section className="awards">
      <h1 className="podium__title">🏅 Awards night</h1>
      <ul className="awards__grid">
        {(view.awards ?? []).map((a, i) => (
          <li key={a.title} className="award" style={{ animationDelay: `${0.3 + i * 0.9}s` }}>
            <span className="award__icon" aria-hidden="true">{a.icon}</span>
            <span className="award__title">{a.title}</span>
            <span className="award__who"><Avatar id={a.player.avatar} size={44} /> {a.player.name}</span>
            <span className="award__why">{a.why}</span>
          </li>
        ))}
      </ul>
    </section>
  )
}

function PodiumSteps({ view }: { view: HostView }) {
  const w = useWords()
  const ranked = view.ranking.map((id) => view.players.find((p) => p.id === id)!).filter(Boolean)
  const [a, b, c] = ranked
  const rest = ranked.slice(3)
  return (
    <section className="podium">
      <Confetti run />
      <h1 className="podium__title">{a ? w('winTv', { name: a.name }) : 'What a party!'}</h1>
      <div className="podium__steps">
        {[b, a, c].map((p, i) => p && (
          <div key={p.id} className={`podium__step podium__step--${['second', 'first', 'third'][i]}`}>
            <Avatar id={p.avatar} size={i === 1 ? 150 : 110} />
            <span className="podium__name">{p.name}</span>
            <span className="podium__score">{p.score.toLocaleString()}</span>
            <span className="podium__block">{['2', '1', '3'][i]}</span>
          </div>
        ))}
      </div>
      {rest.length > 0 && (
        <ol className="podium__rest" start={4}>
          {rest.map((p) => <li key={p.id}><Avatar id={p.avatar} size={40} /> {p.name} <span>{p.score.toLocaleString()}</span></li>)}
        </ol>
      )}
      <p className="muted">The {w('host')} can start another party from their phone.</p>
    </section>
  )
}

function TvFooter({ view, onLeave }: { view: HostView; onLeave: () => void }) {
  const [music, setMusic] = useState(musicEnabled())
  const [full, setFull] = useState(!!document.fullscreenElement)
  useEffect(() => {
    const f = () => setFull(!!document.fullscreenElement)
    document.addEventListener('fullscreenchange', f)
    return () => document.removeEventListener('fullscreenchange', f)
  }, [])
  return (
    <footer className="tv__footer">
      <span className="tv__joinhint">Join at <strong>{window.location.host}</strong> with code <strong className="tv__code">{view.roomCode}</strong></span>
      <span className="row">
        <button className="key key--ghost key--small" onClick={() => { if (music) stopMusic(); else startMusic(); setMusic(!music) }}>
          {music ? 'Music on' : 'Music off'}
        </button>
        <button className="key key--ghost key--small" onClick={() => full ? document.exitFullscreen() : document.documentElement.requestFullscreen().catch(() => {})}>
          {full ? 'Exit full screen' : 'Full screen'}
        </button>
        <button className="key key--ghost key--small" onClick={() => { if (confirm('End this party on the TV? Everyone will need a new code.')) onLeave() }}>
          New party
        </button>
      </span>
    </footer>
  )
}
