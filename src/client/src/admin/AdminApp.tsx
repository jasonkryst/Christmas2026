import { useEffect, useState } from 'react'
import { Link, NavLink, Navigate, Route, Routes } from 'react-router-dom'
import { api, ApiError } from '../lib/api'
import { ContentAdmin } from './ContentAdmin'
import { EditionsAdmin } from './EditionsAdmin'
import { GameRulesAdmin } from './GameRulesAdmin'
import { GamesAdmin } from './GamesAdmin'
import { RoomsAdmin, SettingsAdmin, UsersAdmin } from './OtherAdmin'

export default function AdminApp() {
  const [me, setMe] = useState<string | null | undefined>(undefined)
  useEffect(() => {
    api<{ username: string }>('/api/admin/me').then((r) => setMe(r.username)).catch(() => setMe(null))
  }, [])

  if (me === undefined) return <div className="admin"><p className="admin__loading">Loading…</p></div>
  if (me === null) return <Login onIn={setMe} />

  return (
    <div className="admin">
      <header className="admin__bar">
        <Link to="/" className="admin__brand">Holiday Party Night</Link>
        <nav className="admin__nav">
          <NavLink to="/admin/content">Questions</NavLink>
          <NavLink to="/admin/editions">Editions</NavLink>
          <NavLink to="/admin/rules">Game rules</NavLink>
          <NavLink to="/admin/games">Game history</NavLink>
          <NavLink to="/admin/rooms">Live parties</NavLink>
          <NavLink to="/admin/users">Admins</NavLink>
          <NavLink to="/admin/settings">Settings</NavLink>
        </nav>
        <span className="admin__me">
          {me}
          <button className="key key--ghost key--small" onClick={async () => { await api('/api/admin/logout', { method: 'POST' }); setMe(null) }}>Log out</button>
        </span>
      </header>
      <main className="admin__main">
        <Routes>
          <Route path="content" element={<ContentAdmin />} />
          <Route path="editions" element={<EditionsAdmin />} />
          <Route path="rules" element={<GameRulesAdmin />} />
          <Route path="games" element={<GamesAdmin />} />
          <Route path="rooms" element={<RoomsAdmin />} />
          <Route path="users" element={<UsersAdmin me={me} />} />
          <Route path="settings" element={<SettingsAdmin />} />
          <Route path="*" element={<Navigate to="/admin/content" replace />} />
        </Routes>
      </main>
    </div>
  )
}

function Login({ onIn }: { onIn: (u: string) => void }) {
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  return (
    <div className="admin admin--login">
      <form className="admin__login" onSubmit={async (e) => {
        e.preventDefault()
        setError(null)
        try {
          const r = await api<{ username: string }>('/api/admin/login', { method: 'POST', json: { username, password } })
          onIn(r.username)
        } catch (err) {
          setError(err instanceof ApiError ? err.message : 'Could not log in.')
        }
      }}>
        <h1>Admin login</h1>
        <div className="field"><label htmlFor="u">Username</label><input id="u" className="input" autoComplete="username" value={username} onChange={(e) => setUsername(e.target.value)} autoFocus /></div>
        <div className="field"><label htmlFor="p">Password</label><input id="p" className="input" type="password" autoComplete="current-password" value={password} onChange={(e) => setPassword(e.target.value)} /></div>
        {error && <p className="error" role="alert">{error}</p>}
        <button className="key key--gilt key--block">Log in</button>
        <Link to="/">Back to the party</Link>
      </form>
    </div>
  )
}
