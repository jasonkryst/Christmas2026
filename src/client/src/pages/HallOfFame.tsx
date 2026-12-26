import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { Avatar } from '../components/Avatar'
import { Snowfall } from '../components/Snowfall'
import { api } from '../lib/api'
import { useTodayEdition, wordsOf } from '../lib/edition'

interface Hof {
  recent: { id: string; roomCode: string; endedAt: string; players: { name: string; avatar: string; score: number; rank: number | null }[] }[]
  best: { name: string; avatar: string; score: number; endedAt: string }[]
  champions: { name: string; wins: number }[]
  legends?: { name: string; avatar: string; parties: number; wins: number; points: number }[]
}

export function HallOfFame() {
  const [data, setData] = useState<Hof | null>(null)
  const [error, setError] = useState<string | null>(null)
  const w = wordsOf(useTodayEdition())
  useEffect(() => { api<Hof>('/api/hall-of-fame').then(setData).catch((e) => setError(e.message)) }, [])
  return (
    <div className="hof">
      <Snowfall density={0.4} />
      <main className="hof__main">
        <Link to="/">Back to the party</Link>
        <h1>Hall of Fame</h1>
        {error && <p className="error">{error}</p>}
        {data && data.recent.length === 0 && <p className="muted">No finished parties yet. Go make some memories!</p>}
        {data && data.recent.length > 0 && (
          <div className="hof__grid">
            <section className="hof__panel">
              <h2>Most wins</h2>
              <ol className="hof__list">
                {data.champions.map((c) => <li key={c.name}><span className="grow">{c.name}</span><strong>{c.wins} {c.wins === 1 ? 'win' : 'wins'}</strong></li>)}
              </ol>
            </section>
            {!!data.legends?.length && (
              <section className="hof__panel">
                <h2>{w('legends')}</h2>
                <p className="muted hof__note">Same phone, every party.</p>
                <ol className="hof__list">
                  {data.legends.map((l) => (
                    <li key={`${l.name}-${l.avatar}`}>
                      <Avatar id={l.avatar} size={32} />
                      <span className="grow">{l.name}<small className="muted"> · {l.parties} {l.parties === 1 ? 'party' : 'parties'}</small></span>
                      <strong>{l.wins} {l.wins === 1 ? 'win' : 'wins'}</strong>
                    </li>
                  ))}
                </ol>
              </section>
            )}
            <section className="hof__panel">
              <h2>Highest scores</h2>
              <ol className="hof__list">
                {data.best.map((b, i) => <li key={i}><Avatar id={b.avatar} size={32} /><span className="grow">{b.name}</span><strong>{b.score.toLocaleString()}</strong></li>)}
              </ol>
            </section>
            <section className="hof__panel">
              <h2>Recent parties</h2>
              {data.recent.map((g) => (
                <div key={g.id} className="hof__game">
                  <span className="muted">{new Date(g.endedAt).toLocaleString([], { dateStyle: 'medium', timeStyle: 'short' })}</span>
                  <span>🏆 <strong>{g.players[0]?.name}</strong> with {g.players[0]?.score.toLocaleString()} points, against {g.players.length - 1} {g.players.length === 2 ? 'other' : 'others'}</span>
                </div>
              ))}
            </section>
          </div>
        )}
      </main>
    </div>
  )
}
