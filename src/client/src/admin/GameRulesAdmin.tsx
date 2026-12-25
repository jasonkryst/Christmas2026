import { useEffect, useState } from 'react'
import { api } from '../lib/api'

interface Setting { key: string; label: string; unit: string; min: number; max: number; default: number; value: number }
interface GameSettings { id: string; name: string; icon: string; settings: Setting[] }

/** Per-game rounds and timers. The room's Relaxed pace still stretches timers on top of these. */
export function GameRulesAdmin() {
  const [games, setGames] = useState<GameSettings[] | null>(null)
  useEffect(() => { api<GameSettings[]>('/api/admin/game-settings').then(setGames) }, [])
  return (
    <section className="admin__panel">
      <h1>Game rules</h1>
      <p className="muted">Change how many rounds each game plays and how long players get. Changes apply from the next game that starts. "Relaxed" pace still adds 50% to timers.</p>
      {games?.filter((g) => g.settings.length > 0).map((g) => (
        <GameForm key={g.id} game={g} onSaved={(next) => setGames((all) => all?.map((x) => (x.id === next.id ? next : x)) ?? null)} />
      ))}
      {games?.filter((g) => g.settings.length === 0).length ? (
        <p className="muted">No settings yet for: {games.filter((g) => g.settings.length === 0).map((g) => `${g.icon} ${g.name}`).join(', ')}.</p>
      ) : null}
    </section>
  )
}

function GameForm({ game, onSaved }: { game: GameSettings; onSaved: (g: GameSettings) => void }) {
  const initial = () => Object.fromEntries(game.settings.map((s) => [s.key, String(s.value)]))
  const [values, setValues] = useState<Record<string, string>>(initial)
  const [msg, setMsg] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const changed = game.settings.some((s) => values[s.key] !== String(s.value))
  const custom = game.settings.some((s) => s.value !== s.default)

  const save = async (next: Record<string, string>) => {
    setMsg(null); setError(null)
    try {
      const saved = await api<GameSettings>(`/api/admin/game-settings/${game.id}`, {
        method: 'PUT',
        json: { values: Object.fromEntries(game.settings.map((s) => [s.key, next[s.key] === '' ? null : Number(next[s.key])])) },
      })
      onSaved(saved)
      setValues(Object.fromEntries(saved.settings.map((s) => [s.key, String(s.value)])))
      setMsg('Saved.')
    } catch (e) { setError(e instanceof Error ? e.message : 'Failed.') }
  }

  return (
    <form className="admin__form" onSubmit={(e) => { e.preventDefault(); void save(values) }}>
      <h2>{game.icon} {game.name}</h2>
      <div className="rules__grid">
        {game.settings.map((s) => (
          <div className="field" key={s.key}>
            <label htmlFor={`${game.id}-${s.key}`}>{s.label}</label>
            <div className="rules__input">
              <input id={`${game.id}-${s.key}`} className="input" type="number" inputMode="numeric" min={s.min} max={s.max} step={1}
                value={values[s.key]} onChange={(e) => setValues({ ...values, [s.key]: e.target.value })} />
              {s.unit === 's' && <span aria-hidden>sec</span>}
            </div>
            <small className="muted">Default {s.default}{s.unit === 's' ? 's' : ''} · {s.min}–{s.max}</small>
          </div>
        ))}
      </div>
      {msg && <p className="admin__flash" role="status">{msg}</p>}
      {error && <p className="error" role="alert">{error}</p>}
      <div className="row">
        <button className="key key--gilt key--small" disabled={!changed}>Save {game.name}</button>
        {custom && <button type="button" className="key key--ghost key--small" onClick={() => void save(Object.fromEntries(game.settings.map((s) => [s.key, String(s.default)])))}>Reset to defaults</button>}
      </div>
    </form>
  )
}
