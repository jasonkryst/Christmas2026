import { useState } from 'react'
import { Avatar } from '../components/Avatar'
import type { PlayerView } from '../lib/types'

/** The Head Elf picks the games and pace, then starts the party. */
export function HeadElfLobby({ view, run }: { view: PlayerView; run: (cmd: string, data?: unknown) => Promise<void> }) {
  const catalog = view.catalog ?? []
  const [busy, setBusy] = useState(false)
  const selected = view.playlist
  const toggle = (id: string) => {
    const next = selected.includes(id) ? selected.filter((x) => x !== id) : [...selected, id]
    if (next.length > 0) void run('configure', { playlist: next })
  }
  const move = (id: string, dir: -1 | 1) => {
    const i = selected.indexOf(id)
    const j = i + dir
    if (i < 0 || j < 0 || j >= selected.length) return
    const next = [...selected]
    ;[next[i], next[j]] = [next[j], next[i]]
    void run('configure', { playlist: next })
  }
  const minutes = selected.reduce((sum, id) => sum + (catalog.find((g) => g.id === id)?.approxMinutes ?? 3), 0)

  return (
    <section className="stack">
      <div>
        <h1>You're the Head Elf 🎩</h1>
        <p className="muted">Pick tonight's games, then start when everyone's on the TV.</p>
      </div>

      <ul className="chips" aria-label="Who's here">
        {view.players.map((p) => (
          <li key={p.id}>
            <Avatar id={p.avatar} size={28} off={!p.connected} /> {p.name}
            {p.id !== view.you.id && (
              <button className="chips__x" aria-label={`Remove ${p.name}`} onClick={() => { if (confirm(`Remove ${p.name} from the party?`)) void run('kick', { playerId: p.id }) }}>×</button>
            )}
          </li>
        ))}
      </ul>

      <fieldset className="picker">
        <legend>Games, in order (about {minutes} min)</legend>
        {[...selected.map((id) => catalog.find((g) => g.id === id)!).filter(Boolean), ...catalog.filter((g) => !selected.includes(g.id))].map((g) => {
          const on = selected.includes(g.id)
          const pos = selected.indexOf(g.id)
          const tooFew = view.playerCount < g.minPlayers
          return (
            <div key={g.id} className={`picker__row${on ? ' picker__row--on' : ''}`}>
              <label className="picker__label">
                <input type="checkbox" checked={on} onChange={() => toggle(g.id)} />
                <span className="picker__icon" aria-hidden="true">{g.icon}</span>
                <span>
                  <strong>{g.name}</strong>
                  <small>{tooFew ? `Best with ${g.minPlayers}+ players` : g.tagline}</small>
                </span>
              </label>
              {on && (
                <span className="picker__order">
                  <button aria-label={`Move ${g.name} earlier`} disabled={pos === 0} onClick={() => move(g.id, -1)}>▲</button>
                  <button aria-label={`Move ${g.name} later`} disabled={pos === selected.length - 1} onClick={() => move(g.id, 1)}>▼</button>
                </span>
              )}
            </div>
          )
        })}
      </fieldset>

      <fieldset className="pace">
        <legend>Pace</legend>
        {(['normal', 'relaxed'] as const).map((p) => (
          <label key={p} className={`pace__opt${view.pace === p ? ' pace__opt--on' : ''}`}>
            <input type="radio" name="pace" checked={view.pace === p} onChange={() => void run('configure', { pace: p })} />
            {p === 'normal' ? 'Normal' : 'Relaxed (more time)'}
          </label>
        ))}
      </fieldset>

      <label className={`pace__opt finale-opt${view.doubleFinale ? ' pace__opt--on' : ''}`}>
        <input type="checkbox" checked={view.doubleFinale} onChange={(e) => void run('configure', { doubleFinale: e.target.checked })} />
        🔥 Last game scores double points
      </label>

      <label className={`pace__opt finale-opt${view.surprises?.on ? ' pace__opt--on' : ''}`}>
        <input type="checkbox" checked={view.surprises?.on ?? true} onChange={(e) => void run('configure', { surprises: e.target.checked })} />
        🎲 Surprises: mystery gifts, side bets &amp; secret missions
      </label>

      <button
        className="key key--gilt key--block"
        disabled={busy}
        onClick={async () => { setBusy(true); await run('start'); setBusy(false) }}
      >
        Start the party ({view.playerCount} {view.playerCount === 1 ? 'player' : 'players'})
      </button>
    </section>
  )
}
