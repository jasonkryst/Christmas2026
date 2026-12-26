import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { Snowfall } from '../components/Snowfall'
import { useTodayEdition, wordsOf } from '../lib/edition'

export function Home() {
  const nav = useNavigate()
  const [code, setCode] = useState('')
  const [version, setVersion] = useState<string | null>(null)
  const w = wordsOf(useTodayEdition())
  useEffect(() => {
    fetch('/api/health').then((r) => r.json()).then((h: { version?: string }) => setVersion(h.version ?? null)).catch(() => {})
  }, [])
  return (
    <div className="home">
      <Snowfall density={0.6} />
      <main className="home__main">
        <h1 className="home__title">{w('titleTop')}<br />{w('titleBottom')}</h1>
        <p className="home__lede">{w('lede')}</p>

        <form className="home__join tag" onSubmit={(e) => { e.preventDefault(); if (code.trim().length === 4) nav(`/join/${code.trim().toUpperCase()}`) }}>
          <label htmlFor="code" className="home__joinlabel">Got a code from the TV?</label>
          <div className="row">
            <input
              id="code" className="input input--code grow" inputMode="text" autoCapitalize="characters" autoComplete="off"
              maxLength={4} placeholder="ABCD" value={code}
              onChange={(e) => setCode(e.target.value.replace(/[^a-z]/gi, '').toUpperCase())}
            />
          </div>
          <button className="key key--block" disabled={code.length !== 4}>Join the party</button>
        </form>

        <div className="home__host">
          <p>On the big screen?</p>
          <Link to="/host" className="key key--gilt">Host on this screen</Link>
        </div>

        <nav className="home__links">
          <Link to="/hall-of-fame">Hall of Fame</Link>
          <Link to="/admin">Admin</Link>
        </nav>
        {version && <p className="home__version muted small">v{version}</p>}
      </main>
    </div>
  )
}
