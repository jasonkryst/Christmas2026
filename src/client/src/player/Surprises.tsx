import { Avatar } from '../components/Avatar'
import type { PlayerView } from '../lib/types'
import { useWords } from '../lib/edition'

type Run = (cmd: string, data?: unknown) => Promise<void>

/** Side bet on the scores screen: tap who you think wins the next game. */
export function BetPicker({ view, run }: { view: PlayerView; run: Run }) {
  const bet = view.surprises?.bet
  if (!bet) return null
  return (
    <section className="betcard">
      <h2>🎯 Side bet: who wins {bet.nextIcon} {bet.nextGame}?</h2>
      <p className="muted small">Right pick = +150. You can change it until the game starts.</p>
      <div className="betcard__grid">
        {view.players.filter((p) => p.connected).map((p) => (
          <button key={p.id} className={`betcard__pick${bet.pick === p.id ? ' betcard__pick--on' : ''}`} aria-pressed={bet.pick === p.id} onClick={() => void run('bet', { playerId: p.id })}>
            <Avatar id={p.avatar} size={36} />
            <span>{p.id === view.you.id ? 'Me!' : p.name}</span>
          </button>
        ))}
      </div>
    </section>
  )
}

/** The secret mission card, only on the agent's phone. */
export function MissionCard({ view }: { view: PlayerView }) {
  const w = useWords()
  const text = view.surprises?.mission
  if (!text) return null
  return (
    <section className="missioncard" aria-label="Your secret mission">
      <span className="missioncard__icon" aria-hidden="true">🕵️</span>
      <div>
        <strong>Secret mission (+300)</strong>
        <p>{text}</p>
        <p className="small">You have this game and the next. Done it? Tell the {w('host')} quietly. Don't let anyone see this!</p>
      </div>
    </section>
  )
}

/** The Head Elf judges the current mission. */
export function JudgeCard({ view, run }: { view: PlayerView; run: Run }) {
  const j = view.surprises?.judge
  if (!j) return null
  return (
    <section className="missioncard missioncard--judge" aria-label="Judge a secret mission">
      <Avatar id={j.avatar} size={32} />
      <div className="missioncard__body">
        <p><strong>🕵️ {j.name}'s mission:</strong> {j.text}</p>
        <div className="missioncard__judge">
          <button className="key key--small key--gilt" onClick={() => void run('mission', { done: true })}>✓ Done +300</button>
          <button className="key key--small key--ghost" onClick={() => { if (confirm(`Mark ${j.name}'s mission as not done?`)) void run('mission', { done: false }) }}>✗ Not done</button>
        </div>
      </div>
    </section>
  )
}
