import { useEffect, useState } from 'react'
import { Avatar } from '../components/Avatar'
import { api } from '../lib/api'
import { useWords } from '../lib/edition'
import type { LobbyGame, PlayerView } from '../lib/types'

type Run = (cmd: string, data?: unknown) => Promise<void>

/** How often each game has been played here (for "most played"); fetched once per phone. */
let popularity: Promise<Record<string, number>> | null = null
function usePopularity() {
  const [p, setP] = useState<Record<string, number>>({})
  useEffect(() => {
    popularity ??= api<Record<string, number>>('/api/game-popularity').catch(() => ({}))
    void popularity.then(setP)
  }, [])
  return p
}

const QUICK_MINUTES = 20

/** The host picks the theme, games and pace, then starts the party. */
export function HeadElfLobby({ view, run }: { view: PlayerView; run: Run }) {
  const w = useWords()
  const catalog = view.catalog ?? []
  const [busy, setBusy] = useState(false)
  const [showAll, setShowAll] = useState(false)
  const plays = usePopularity()
  const selected = view.playlist
  const find = (id: string) => catalog.find((g) => g.id === id)
  const set = (next: string[]) => { if (next.length > 0) void run('configure', { playlist: next }) }
  const toggle = (id: string) => set(selected.includes(id) ? selected.filter((x) => x !== id) : [...selected, id])
  const move = (id: string, dir: -1 | 1) => {
    const i = selected.indexOf(id)
    const j = i + dir
    if (i < 0 || j < 0 || j >= selected.length) return
    const next = [...selected]
    ;[next[i], next[j]] = [next[j], next[i]]
    set(next)
  }
  const minutes = selected.reduce((sum, id) => sum + (find(id)?.approxMinutes ?? 3), 0)
  const playable = (g: LobbyGame) => view.playerCount >= g.minPlayers || view.playerCount < 2

  // Ready-made line-ups and one-tap ordering, so nobody has to tick through every game.
  const recommended = catalog.filter((g) => g.recommended).map((g) => g.id)
  const quick = () => {
    const out: string[] = []
    let total = 0
    for (const g of catalog.filter((x) => x.recommended && playable(x)).sort((a, b) => a.approxMinutes - b.approxMinutes)) {
      if (total + g.approxMinutes > QUICK_MINUTES && out.length >= 3) break
      out.push(g.id)
      total += g.approxMinutes
    }
    return shuffle(out)
  }
  const surprise = () => shuffle(catalog.filter((g) => g.recommended && playable(g)).map((g) => g.id)).slice(0, 6)
  const byName = (ids: string[]) => [...ids].sort((a, b) => (find(a)?.name ?? a).localeCompare(find(b)?.name ?? b))
  const byPlays = (ids: string[]) => [...ids].sort((a, b) => (plays[b] ?? 0) - (plays[a] ?? 0) || (find(a)?.name ?? a).localeCompare(find(b)?.name ?? b))

  const others = catalog.filter((g) => !selected.includes(g.id))
  const visibleOthers = showAll ? others : others.filter((g) => !g.themedFor)
  const hiddenCount = others.length - visibleOthers.length
  const choice = view.editionChoice

  return (
    <section className="stack">
      <div>
        <h1>You're the {w('host')} {w('hostEmoji')}</h1>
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

      {choice && choice.options.length > 1 && (
        <fieldset className="theme-pick">
          <legend>Theme</legend>
          <div className="theme-pick__opts" role="radiogroup" aria-label="Theme">
            {choice.options.map((o) => (
              <button
                key={o.id} type="button" role="radio" aria-checked={choice.current === o.id}
                className={`theme-pick__opt${choice.current === o.id ? ' is-on' : ''}${choice.suggested === o.id ? ' is-suggested' : ''}`}
                onClick={() => { if (choice.current !== o.id) void run('edition', { id: o.id }) }}
              >
                <span aria-hidden="true">{o.emoji}</span> {o.label}
                {choice.suggested === o.id && <small>Also in season</small>}
              </button>
            ))}
          </div>
          <p className="muted small theme-pick__why">{choice.reason} Switching resets the games to that theme's line-up.</p>
        </fieldset>
      )}

      <fieldset className="picker">
        <legend>Games, in order ({selected.length} · about {minutes} min)</legend>

        <div className="picker__tools">
          <span className="picker__toolslabel">Quick picks</span>
          <button type="button" className="chip" onClick={() => set(recommended)}>⭐ Recommended</button>
          <button type="button" className="chip" onClick={() => set(quick())}>⚡ Quick ({QUICK_MINUTES} min)</button>
          <button type="button" className="chip" onClick={() => set(surprise())}>🎲 Surprise me</button>
          <button type="button" className="chip" onClick={() => set(catalog.filter((g) => playable(g) && !g.themedFor).map((g) => g.id))}>📚 Everything</button>
        </div>
        <div className="picker__tools">
          <span className="picker__toolslabel">Order</span>
          <button type="button" className="chip" onClick={() => set(byName(selected))}>🔤 A–Z</button>
          <button type="button" className="chip" onClick={() => set(shuffle(selected))}>🔀 Shuffle</button>
          <button type="button" className="chip" onClick={() => set(byPlays(selected))}>🔥 Most played</button>
        </div>

        {[...selected.map(find).filter((g): g is LobbyGame => !!g), ...visibleOthers].map((g) => {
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
                  {g.themedFor && <span className="picker__badge">{g.themedFor}</span>}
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
        {hiddenCount > 0 && (
          <button type="button" className="linkish picker__more" onClick={() => setShowAll(true)}>
            + {hiddenCount} more from other themes
          </button>
        )}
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

function shuffle<T>(xs: T[]): T[] {
  const a = [...xs]
  for (let i = a.length - 1; i > 0; i--) {
    const j = Math.floor(Math.random() * (i + 1))
    ;[a[i], a[j]] = [a[j], a[i]]
  }
  return a
}
