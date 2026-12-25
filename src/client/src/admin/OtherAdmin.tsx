import { useEffect, useState } from 'react'
import { api } from '../lib/api'

export function RoomsAdmin() {
  const [rooms, setRooms] = useState<{ code: string; stage: string; createdAt: string; hostConnected: boolean; players: { name: string; score: number; connected: boolean }[] }[]>([])
  useEffect(() => {
    const load = () => api<typeof rooms>('/api/admin/rooms').then(setRooms).catch(() => {})
    void load()
    const id = setInterval(load, 3000)
    return () => clearInterval(id)
  }, [])
  return (
    <section className="admin__panel">
      <h1>Live parties</h1>
      <p className="muted">Rooms open right now on this server. Idle rooms close after 8 hours.</p>
      <table className="admin__table">
        <thead><tr><th>Code</th><th>Stage</th><th>TV</th><th>Players</th></tr></thead>
        <tbody>
          {rooms.map((r) => (
            <tr key={r.code}>
              <td><code>{r.code}</code></td>
              <td>{r.stage}</td>
              <td>{r.hostConnected ? 'Connected' : 'Away'}</td>
              <td>{r.players.map((p) => `${p.name} (${p.score})${p.connected ? '' : ' – away'}`).join(', ') || '—'}</td>
            </tr>
          ))}
          {rooms.length === 0 && <tr><td colSpan={4} className="muted">No parties right now.</td></tr>}
        </tbody>
      </table>
    </section>
  )
}

export function UsersAdmin({ me }: { me: string }) {
  const [users, setUsers] = useState<{ id: string; username: string; createdAt: string; lastLoginAt: string | null }[]>([])
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [current, setCurrent] = useState('')
  const [next, setNext] = useState('')
  const [msg, setMsg] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const load = () => api<typeof users>('/api/admin/users').then(setUsers)
  useEffect(() => { void load() }, [])
  const attempt = async (fn: () => Promise<unknown>, ok: string) => {
    setError(null); setMsg(null)
    try { await fn(); setMsg(ok); await load() } catch (e) { setError(e instanceof Error ? e.message : 'Failed.') }
  }
  return (
    <section className="admin__panel">
      <h1>Admins</h1>
      {msg && <p className="admin__flash" role="status">{msg}</p>}
      {error && <p className="error" role="alert">{error}</p>}
      <table className="admin__table">
        <thead><tr><th>Username</th><th>Last login</th><th><span className="visually-hidden">Actions</span></th></tr></thead>
        <tbody>
          {users.map((u) => (
            <tr key={u.id}>
              <td>{u.username}{u.username === me && ' (you)'}</td>
              <td>{u.lastLoginAt ? new Date(u.lastLoginAt).toLocaleString() : 'Never'}</td>
              <td className="admin__actions">{u.username !== me && <button className="key key--ghost key--small" onClick={() => { if (confirm(`Remove admin ${u.username}?`)) void attempt(() => api(`/api/admin/users/${u.id}`, { method: 'DELETE' }), 'Removed.') }}>Remove</button>}</td>
            </tr>
          ))}
        </tbody>
      </table>
      <form className="admin__form" onSubmit={(e) => { e.preventDefault(); void attempt(() => api('/api/admin/users', { method: 'POST', json: { username, password } }), `Added ${username}.`).then(() => { setUsername(''); setPassword('') }) }}>
        <h2>Add an admin</h2>
        <div className="field"><label htmlFor="nu">Username</label><input id="nu" className="input" autoComplete="off" value={username} onChange={(e) => setUsername(e.target.value)} /></div>
        <div className="field"><label htmlFor="np">Password (8+ characters)</label><input id="np" className="input" type="password" autoComplete="new-password" value={password} onChange={(e) => setPassword(e.target.value)} /></div>
        <button className="key key--gilt key--small">Add admin</button>
      </form>
      <form className="admin__form" onSubmit={(e) => { e.preventDefault(); void attempt(() => api('/api/admin/users/me/password', { method: 'POST', json: { currentPassword: current, newPassword: next } }), 'Password changed.').then(() => { setCurrent(''); setNext('') }) }}>
        <h2>Change your password</h2>
        <div className="field"><label htmlFor="cp">Current password</label><input id="cp" className="input" type="password" autoComplete="current-password" value={current} onChange={(e) => setCurrent(e.target.value)} /></div>
        <div className="field"><label htmlFor="xp">New password</label><input id="xp" className="input" type="password" autoComplete="new-password" value={next} onChange={(e) => setNext(e.target.value)} /></div>
        <button className="key key--gilt key--small">Change password</button>
      </form>
    </section>
  )
}

export function SettingsAdmin() {
  const [required, setRequired] = useState<boolean | null>(null)
  const [pin, setPin] = useState('')
  const [msg, setMsg] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  useEffect(() => { api<{ hostPinRequired: boolean }>('/api/admin/settings').then((s) => setRequired(s.hostPinRequired)) }, [])
  const save = async (value: string) => {
    setError(null); setMsg(null)
    try {
      const r = await api<{ hostPinRequired: boolean }>('/api/admin/settings/host-pin', { method: 'PUT', json: { pin: value } })
      setRequired(r.hostPinRequired); setPin('')
      setMsg(r.hostPinRequired ? 'Host PIN saved.' : 'Host PIN removed: anyone can host.')
    } catch (e) { setError(e instanceof Error ? e.message : 'Failed.') }
  }
  return (
    <section className="admin__panel">
      <h1>Settings</h1>
      {msg && <p className="admin__flash" role="status">{msg}</p>}
      {error && <p className="error" role="alert">{error}</p>}
      <form className="admin__form" onSubmit={(e) => { e.preventDefault(); void save(pin) }}>
        <h2>Host PIN</h2>
        <p>Starting a party on a TV {required ? <strong>needs a PIN</strong> : <strong>doesn't need a PIN</strong>} right now. A PIN stops strangers who find your site from starting parties. Players never need it.</p>
        <div className="field"><label htmlFor="pin">New PIN (3–32 characters)</label><input id="pin" className="input" autoComplete="off" value={pin} onChange={(e) => setPin(e.target.value)} /></div>
        <div className="row">
          <button className="key key--gilt key--small" disabled={pin.trim().length < 3}>Save PIN</button>
          {required && <button type="button" className="key key--ghost key--small" onClick={() => { if (confirm('Let anyone start a party?')) void save('') }}>Remove PIN</button>}
        </div>
      </form>
    </section>
  )
}
