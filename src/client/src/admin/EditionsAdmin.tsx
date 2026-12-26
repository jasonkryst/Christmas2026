import { useCallback, useEffect, useState } from 'react'
import { api } from '../lib/api'

type HostChoice = 'any' | 'inSeason' | 'off'
interface Calendar { anchor: string; start: string; end: string }
interface Settings {
  enabled: Record<string, boolean>
  calendars: Record<string, Calendar>
  games: Record<string, string[]>
  fallback: string | null
  forced: string | null
  forcedUntil: string | null
  hostChoice: HostChoice
}
interface Dates { start: string; anchor: string; end: string }
interface EditionRow {
  id: string; name: string; label: string; emoji: string; enabled: boolean
  calendar: Calendar | null; defaultCalendar: Calendar | null
  thisYear: Dates | null; nextYear: Dates | null
  games: string[]; defaultGames: string[]; gameNames: Record<string, string>
}
interface Decision { edition: string; label: string; emoji: string; source: string; reason: string }
interface EditionsView {
  settings: Settings
  envPin: string | null
  today: string
  now: Decision
  next: { date: string; label: string; emoji: string } | null
  games: { id: string; name: string; icon: string }[]
  editions: EditionRow[]
}

const SOURCE: Record<string, string> = { env: 'pinned by SEASON', forced: 'forced by an admin', calendar: 'calendar', fallback: 'fallback' }
const day = (iso: string) => new Date(`${iso}T12:00:00`).toLocaleDateString(undefined, { month: 'short', day: 'numeric', year: 'numeric' })
const span = (d: Dates | null) => d ? `${day(d.start)} – ${day(d.end)} (holiday ${day(d.anchor)})` : '—'
const toLocalInput = (iso: string | null) => {
  if (!iso) return ''
  const d = new Date(iso)
  return new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 16)
}

/** Admin → Editions: which theme new parties get, and when. */
export function EditionsAdmin() {
  const [view, setView] = useState<EditionsView | null>(null)
  const [draft, setDraft] = useState<Settings | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [flash, setFlash] = useState<string | null>(null)
  const [previewDate, setPreviewDate] = useState('')
  const [preview, setPreview] = useState<Decision | null>(null)

  const load = useCallback(() => api<EditionsView>('/api/admin/editions').then((v) => { setView(v); setDraft(v.settings) }).catch((e) => setError(e.message)), [])
  useEffect(() => { void load() }, [load])

  useEffect(() => {
    if (!previewDate) { setPreview(null); return }
    api<Decision>(`/api/admin/editions/preview?date=${previewDate}`).then(setPreview).catch((e) => setError(e.message))
  }, [previewDate])

  if (!view || !draft) return <p className="muted">{error ?? 'Loading…'}</p>
  const locked = !!view.envPin
  const dirty = JSON.stringify(draft) !== JSON.stringify(view.settings)
  const set = (patch: Partial<Settings>) => setDraft({ ...draft, ...patch })

  const save = async () => {
    setError(null)
    try {
      const v = await api<EditionsView>('/api/admin/editions', { method: 'PUT', json: draft })
      setView(v); setDraft(v.settings)
      setFlash('Saved. New parties use these settings.'); setTimeout(() => setFlash(null), 3000)
      if (previewDate) setPreviewDate((d) => d) // keep the preview
    } catch (e) { setError(e instanceof Error ? e.message : 'Save failed.') }
  }

  return (
    <div className="admin__panel editions-admin">
      <div className="row">
        <h1 className="grow">🎨 Editions</h1>
        {!locked && <button className="key key--gilt key--small" disabled={!dirty} onClick={() => void save()}>Save changes</button>}
      </div>

      <section className="ed-status">
        <p className="ed-status__now"><span aria-hidden="true">{view.now.emoji}</span> Right now new parties get <strong>{view.now.label}</strong> <small>({SOURCE[view.now.source] ?? view.now.source})</small></p>
        <p className="muted">{view.now.reason}</p>
        {view.next && <p className="muted">Next by the calendar: {view.next.emoji} {view.next.label} from {day(view.next.date)}.</p>}
        {locked && <p className="ed-status__lock">🔒 Pinned to <strong>{view.envPin}</strong> by the <code>SEASON</code> environment variable. Clear it in your deployment to manage editions here.</p>}
      </section>

      {flash && <p className="admin__flash" role="status">{flash}</p>}
      {error && <p className="error" role="alert">{error}</p>}

      <section className="ed-card">
        <h2>Preview a date</h2>
        <p className="muted small">Which edition would a party started on this date get? This only previews; nothing changes.</p>
        <div className="row">
          <input className="input admin__select" type="date" aria-label="Preview date" value={previewDate} onChange={(e) => setPreviewDate(e.target.value)} />
          {previewDate && <button className="key key--ghost key--small" onClick={() => setPreviewDate('')}>Clear</button>}
        </div>
        {preview && <p><strong>{preview.emoji} {preview.label}</strong> <small className="muted">({SOURCE[preview.source] ?? preview.source})</small><br /><span className="muted small">{preview.reason}</span></p>}
      </section>

      <fieldset className="ed-card" disabled={locked}>
        <legend className="visually-hidden">Rules</legend>
        <h2>Rules</h2>
        <div className="ed-grid">
          <div className="field">
            <label htmlFor="ed-host">Hosts can switch theme in the lobby</label>
            <select id="ed-host" className="input" value={draft.hostChoice} onChange={(e) => set({ hostChoice: e.target.value as HostChoice })}>
              <option value="any">To any enabled edition</option>
              <option value="inSeason">Only between editions in season (handover days)</option>
              <option value="off">No, the calendar decides</option>
            </select>
          </div>
          <div className="field">
            <label htmlFor="ed-fallback">Outside every holiday window, use</label>
            <select id="ed-fallback" className="input" value={draft.fallback ?? 'party-night'} onChange={(e) => set({ fallback: e.target.value })}>
              {view.editions.map((e) => <option key={e.id} value={e.id}>{e.emoji} {e.label}</option>)}
            </select>
          </div>
          <div className="field">
            <label htmlFor="ed-force">Force every new party to</label>
            <select id="ed-force" className="input" value={draft.forced ?? ''} onChange={(e) => set({ forced: e.target.value || null, forcedUntil: e.target.value ? draft.forcedUntil : null })}>
              <option value="">Don't force (use the calendar)</option>
              {view.editions.map((e) => <option key={e.id} value={e.id}>{e.emoji} {e.label}</option>)}
            </select>
          </div>
          {draft.forced && (
            <div className="field">
              <label htmlFor="ed-until">Until (optional)</label>
              <input id="ed-until" className="input" type="datetime-local" value={toLocalInput(draft.forcedUntil)} onChange={(e) => set({ forcedUntil: e.target.value ? new Date(e.target.value).toISOString() : null })} />
              <small className="muted">Handy for testing or a themed weekend. Leave empty to force until you change it.</small>
            </div>
          )}
        </div>
      </fieldset>

      {view.editions.map((e) => {
        const enabled = draft.enabled[e.id] ?? true
        const cal = draft.calendars[e.id] ?? e.defaultCalendar
        const games = draft.games[e.id] ?? e.defaultGames
        const setCal = (patch: Partial<Calendar>) => cal && set({ calendars: { ...draft.calendars, [e.id]: { ...cal, ...patch } } })
        const resetCal = () => { const next = { ...draft.calendars }; delete next[e.id]; set({ calendars: next }) }
        const setGames = (list: string[]) => {
          const next = { ...draft.games }
          if (JSON.stringify(list) === JSON.stringify(e.defaultGames)) delete next[e.id]; else next[e.id] = list
          set({ games: next })
        }
        return (
          <fieldset key={e.id} className={`ed-card${enabled ? '' : ' is-off'}`} disabled={locked}>
            <legend className="visually-hidden">{e.label}</legend>
            <div className="row">
              <h2 className="grow"><span aria-hidden="true">{e.emoji}</span> {e.label}{e.name !== e.label && <small className="muted"> · {e.name}</small>}</h2>
              <label className="row ed-toggle">
                <input type="checkbox" checked={enabled} onChange={(ev) => set({ enabled: { ...draft.enabled, [e.id]: ev.target.checked } })} /> Enabled
              </label>
            </div>

            {cal ? (
              <>
                <div className="ed-grid ed-grid--3">
                  {(['anchor', 'start', 'end'] as const).map((k) => (
                    <div key={k} className="field">
                      <label htmlFor={`${e.id}-${k}`}>{k === 'anchor' ? 'Holiday' : k === 'start' ? 'Season starts' : 'Season ends'}</label>
                      <input id={`${e.id}-${k}`} className="input" value={cal[k]} onChange={(ev) => setCal({ [k]: ev.target.value })} spellCheck={false} />
                    </div>
                  ))}
                </div>
                <p className="muted small">
                  Rules: <code>12-25</code> (a date), <code>easter-21d</code>, <code>nov-thu-4</code> (4th Thursday), <code>nov-thu-4+1d</code>. When seasons overlap, the nearest holiday wins.
                  {draft.calendars[e.id] && <> <button type="button" className="linkish" onClick={resetCal}>Reset to default</button></>}
                </p>
                <p className="small">This year: {span(e.thisYear)}<br />Next year: {span(e.nextYear)}</p>
                {dirty && draft.calendars[e.id] && <p className="muted small">Dates update after you save.</p>}
              </>
            ) : (
              <p className="muted small">Year-round: never picked by date, but it can be the fallback, forced, or chosen by hosts.</p>
            )}

            <details className="ed-games">
              <summary>Default games ({games.length}){draft.games[e.id] ? ' · customised' : ''}</summary>
              <p className="muted small">What a new {e.label} party starts with. Hosts can still add or remove any game.</p>
              <div className="ed-games__list">
                {view.games.map((g) => (
                  <label key={g.id} className="ed-games__item">
                    <input type="checkbox" checked={games.includes(g.id)} onChange={(ev) => setGames(ev.target.checked ? [...games, g.id] : games.filter((x) => x !== g.id))} />
                    {e.gameNames[g.id] ?? g.name}
                  </label>
                ))}
              </div>
              {draft.games[e.id] && <button type="button" className="linkish" onClick={() => setGames(e.defaultGames)}>Reset to default</button>}
            </details>
          </fieldset>
        )
      })}
    </div>
  )
}
