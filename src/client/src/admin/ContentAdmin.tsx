import { useCallback, useEffect, useMemo, useState } from 'react'
import { api } from '../lib/api'
import type { GameInfo } from '../lib/types'
import { CONTENT_FIELDS } from './contentFields'
import { TvPreviewFrame } from './TvPreviewFrame'

interface Entry {
  id: string
  gameType: string
  prompt: string
  answer: string | null
  alternates: string[]
  note: string | null
  tags: string[]
  /** Empty = every edition. */
  editions: string[]
  enabled: boolean
  source: string
  updatedAt: string
}
interface Summary { game: GameInfo; total: number; enabled: number; byEdition: Record<string, number> }
interface EditionRef { id: string; label: string; emoji: string }

const empty = (gameType: string, editions: string[] = []) => ({ gameType, prompt: '', answer: '', alternates: '', note: '', tags: '', editions, enabled: true })
type Draft = ReturnType<typeof empty> & { id?: string }

const toDraft = (e: Entry): Draft => ({
  id: e.id, gameType: e.gameType, prompt: e.prompt, answer: e.answer ?? '',
  alternates: e.alternates.join('\n'), note: e.note ?? '', tags: e.tags.join(', '), editions: e.editions ?? [], enabled: e.enabled,
})
const fromDraft = (d: Draft) => ({
  gameType: d.gameType, prompt: d.prompt, answer: d.answer || null,
  alternates: d.alternates.split('\n').map((s) => s.trim()).filter(Boolean),
  note: d.note || null,
  tags: d.tags.split(',').map((s) => s.trim()).filter(Boolean),
  editions: d.editions,
  enabled: d.enabled,
})

export function ContentAdmin() {
  const [summary, setSummary] = useState<Summary[]>([])
  const [game, setGame] = useState<string>('')
  const [items, setItems] = useState<Entry[]>([])
  const [q, setQ] = useState('')
  const [draft, setDraft] = useState<Draft | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [flash, setFlash] = useState<string | null>(null)
  const [editions, setEditions] = useState<EditionRef[]>([])
  const [edition, setEdition] = useState('')
  useEffect(() => { api<{ editions: EditionRef[] }>('/api/admin/editions').then((r) => setEditions(r.editions)).catch(() => {}) }, [])
  const editionName = (id: string) => { const e = editions.find((x) => x.id === id); return e ? `${e.emoji} ${e.label}` : id }

  const loadSummary = useCallback(() => api<Summary[]>('/api/admin/content/summary').then((s) => { setSummary(s); setGame((g) => g || s[0]?.game.id || '') }), [])
  const loadItems = useCallback(() => {
    if (!game) return
    const params = new URLSearchParams({ gameType: game })
    if (q.trim()) params.set('q', q.trim())
    if (edition) params.set('edition', edition)
    return api<Entry[]>(`/api/admin/content?${params}`).then(setItems)
  }, [game, q, edition])

  useEffect(() => { void loadSummary() }, [loadSummary])
  useEffect(() => { const t = setTimeout(() => void loadItems(), 200); return () => clearTimeout(t) }, [loadItems])

  const spec = CONTENT_FIELDS[game] ?? CONTENT_FIELDS['merry-minds']
  const info = useMemo(() => summary.find((s) => s.game.id === game), [summary, game])

  const refresh = async (msg: string) => { setFlash(msg); setTimeout(() => setFlash(null), 2500); await Promise.all([loadItems(), loadSummary()]) }

  const save = async () => {
    if (!draft) return
    setError(null)
    try {
      if (draft.id) await api(`/api/admin/content/${draft.id}`, { method: 'PUT', json: fromDraft(draft) })
      else await api('/api/admin/content', { method: 'POST', json: fromDraft(draft) })
      setDraft(null)
      await refresh('Saved.')
    } catch (e) { setError(e instanceof Error ? e.message : 'Save failed.') }
  }

  const toggle = async (e: Entry) => {
    await api(`/api/admin/content/${e.id}`, { method: 'PUT', json: { ...fromDraft(toDraft(e)), enabled: !e.enabled } })
    await refresh(e.enabled ? 'Turned off.' : 'Turned on.')
  }

  const remove = async (e: Entry) => {
    if (!confirm(`Delete "${e.prompt}"? This can't be undone (you can turn it off instead).`)) return
    await api(`/api/admin/content/${e.id}`, { method: 'DELETE' })
    await refresh('Deleted.')
  }

  const exportJson = async () => {
    const data = await api<unknown[]>(`/api/admin/content/export?gameType=${encodeURIComponent(game)}`)
    const blob = new Blob([JSON.stringify(data, null, 2)], { type: 'application/json' })
    const a = document.createElement('a')
    a.href = URL.createObjectURL(blob)
    a.download = `${game}.json`
    a.click()
    URL.revokeObjectURL(a.href)
  }

  const importJson = async (file: File) => {
    setError(null)
    try {
      const items = JSON.parse(await file.text())
      if (!Array.isArray(items)) throw new Error('The file should contain a JSON array of items.')
      const replace = confirm(`Import ${items.length} items into ${info?.game.name}.\n\nOK = replace ALL existing ${info?.game.name} content\nCancel = add to existing content`)
      const r = await api<{ imported: number }>('/api/admin/content/import', { method: 'POST', json: { gameType: game, items, replaceExisting: replace } })
      await refresh(`Imported ${r.imported} items.`)
    } catch (e) { setError(e instanceof Error ? e.message : 'Import failed.') }
  }

  return (
    <div className="admin__split">
      <aside className="admin__games" aria-label="Games">
        {summary.map((s) => (
          <button key={s.game.id} className={`admin__game${s.game.id === game ? ' is-on' : ''}`} onClick={() => { setGame(s.game.id); setDraft(null) }}>
            <span aria-hidden="true">{s.game.icon}</span>
            <span className="grow">{s.game.name}</span>
            <small title={edition ? `Enabled items ${editionName(edition)} can use` : 'Enabled / total'}>{edition ? s.byEdition?.[edition] ?? 0 : `${s.enabled}/${s.total}`}</small>
          </button>
        ))}
      </aside>

      <section className="admin__panel">
        <div className="row">
          <h1 className="grow">{info?.game.icon} {info?.game.name}</h1>
          {game !== 'snowball-showdown' && <button className="key key--gilt key--small" onClick={() => setDraft(empty(game, edition ? [edition] : []))}>Add item</button>}
        </div>
        {game === 'snowball-showdown' && <p className="muted">Snowball Showdown doesn't use any questions — nothing to edit here.</p>}
        {flash && <p className="admin__flash" role="status">{flash}</p>}
        {error && <p className="error" role="alert">{error}</p>}

        {draft && (
          <form className="admin__form" onSubmit={(e) => { e.preventDefault(); void save() }}>
            <h2>{draft.id ? 'Edit item' : 'New item'}</h2>
            <Field spec={spec.prompt} value={draft.prompt} onChange={(v) => setDraft({ ...draft, prompt: v })} multiline />
            {spec.answer && <Field spec={spec.answer} value={draft.answer} onChange={(v) => setDraft({ ...draft, answer: v })} />}
            {spec.alternates && <Field spec={spec.alternates} value={draft.alternates} onChange={(v) => setDraft({ ...draft, alternates: v })} multiline />}
            {spec.note && <Field spec={spec.note} value={draft.note} onChange={(v) => setDraft({ ...draft, note: v })} multiline />}
            {spec.tags && <Field spec={spec.tags} value={draft.tags} onChange={(v) => setDraft({ ...draft, tags: v })} />}
            {editions.length > 1 && (
              <fieldset className="admin__editions">
                <legend>Which editions use it?</legend>
                <label><input type="checkbox" checked={draft.editions.length === 0} onChange={(e) => setDraft({ ...draft, editions: e.target.checked ? [] : [editions[0].id] })} /> Every edition</label>
                {editions.map((ed) => (
                  <label key={ed.id}>
                    <input
                      type="checkbox" disabled={draft.editions.length === 0} checked={draft.editions.length === 0 || draft.editions.includes(ed.id)}
                      onChange={(e) => {
                        const next = e.target.checked ? [...draft.editions, ed.id] : draft.editions.filter((x) => x !== ed.id)
                        if (next.length > 0) setDraft({ ...draft, editions: next })
                      }}
                    /> {ed.emoji} {ed.label}
                  </label>
                ))}
                <small className="muted">Keep holiday-specific items to their edition; neutral ones can go everywhere.</small>
              </fieldset>
            )}
            {info && <TvPreviewFrame game={info.game} draft={draft} />}
            <label className="row"><input type="checkbox" checked={draft.enabled} onChange={(e) => setDraft({ ...draft, enabled: e.target.checked })} /> Use this in games</label>
            <div className="row">
              <button className="key key--gilt key--small">Save</button>
              <button type="button" className="key key--ghost key--small" onClick={() => setDraft(null)}>Cancel</button>
            </div>
          </form>
        )}

        {game !== 'snowball-showdown' && (
          <>
            <div className="row admin__tools">
              <input className="input admin__search" type="search" placeholder="Search…" aria-label="Search questions" value={q} onChange={(e) => setQ(e.target.value)} />
              {editions.length > 1 && (
                <select className="input admin__select" aria-label="Edition" value={edition} onChange={(e) => setEdition(e.target.value)}>
                  <option value="">All editions</option>
                  {editions.map((ed) => <option key={ed.id} value={ed.id}>{ed.emoji} {ed.label}</option>)}
                </select>
              )}
              <button className="key key--ghost key--small" onClick={exportJson}>Export JSON</button>
              <label className="key key--ghost key--small">
                Import JSON
                <input type="file" accept="application/json,.json" hidden onChange={(e) => { const f = e.target.files?.[0]; if (f) void importJson(f); e.target.value = '' }} />
              </label>
              <button className="key key--ghost key--small" onClick={async () => { const r = await api<{ added: number }>(`/api/admin/content/restore/${game}`, { method: 'POST' }); await refresh(`Restored ${r.added} starter items.`) }}>Restore starter items</button>
            </div>
            <table className="admin__table">
              <thead><tr><th>{spec.prompt.label}</th>{spec.answer && <th>{spec.answer.label}</th>}<th>Status</th><th><span className="visually-hidden">Actions</span></th></tr></thead>
              <tbody>
                {items.map((e) => (
                  <tr key={e.id} className={e.enabled ? '' : 'is-off'}>
                    <td>
                      {e.prompt}
                      {e.tags.length > 0 && <small className="admin__tags">{e.tags.join(', ')}</small>}
                      {editions.length > 1 && <small className="admin__edtags">{(e.editions ?? []).length === 0 ? 'Every edition' : e.editions.map(editionName).join(' · ')}</small>}
                    </td>
                    {spec.answer && <td>{e.answer}</td>}
                    <td>{e.enabled ? 'On' : 'Off'}</td>
                    <td className="admin__actions">
                      <button className="key key--ghost key--small" onClick={() => { setDraft(toDraft(e)); window.scrollTo({ top: 0, behavior: 'smooth' }) }}>Edit</button>
                      <button className="key key--ghost key--small" onClick={() => toggle(e)}>{e.enabled ? 'Turn off' : 'Turn on'}</button>
                      <button className="key key--ghost key--small" onClick={() => remove(e)}>Delete</button>
                    </td>
                  </tr>
                ))}
                {items.length === 0 && <tr><td colSpan={4} className="muted">No items yet. Games fall back to the built-in starter set until you add some.</td></tr>}
              </tbody>
            </table>
          </>
        )}
      </section>
    </div>
  )
}

function Field({ spec, value, onChange, multiline }: { spec: { label: string; help?: string }; value: string; onChange: (v: string) => void; multiline?: boolean }) {
  const id = `f-${spec.label.replace(/\W+/g, '-')}`
  return (
    <div className="field">
      <label htmlFor={id}>{spec.label}</label>
      {multiline
        ? <textarea id={id} className="input" rows={3} value={value} onChange={(e) => onChange(e.target.value)} />
        : <input id={id} className="input" value={value} onChange={(e) => onChange(e.target.value)} />}
      {spec.help && <small className="muted">{spec.help}</small>}
    </div>
  )
}
