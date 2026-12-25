import { useEffect, useState } from 'react'
import { Avatar } from '../components/Avatar'
import { api } from '../lib/api'

interface GameRow {
  id: string; roomCode: string; status: string; startedAt: string; endedAt: string | null; playlist: string[]; pace: string
  players: { playerId: string; name: string; avatar: string; score: number; rank: number | null }[]
}
interface Page { total: number; page: number; pageSize: number; games: GameRow[] }
interface Detail {
  game: GameRow & { rounds: { roundIndex: number; gameType: string; startedAt: string; endedAt: string | null }[] }
  events: { playerId: string; roundIndex: number; gameType: string; points: number; reason: string; at: string }[]
}

const when = (s: string | null) => (s ? new Date(s).toLocaleString([], { dateStyle: 'medium', timeStyle: 'short' }) : '—')

export function GamesAdmin() {
  const [page, setPage] = useState(1)
  const [data, setData] = useState<Page | null>(null)
  const [open, setOpen] = useState<Detail | null>(null)
  const load = () => api<Page>(`/api/admin/games?page=${page}`).then(setData)
  useEffect(() => { void load() }, [page]) // eslint-disable-line react-hooks/exhaustive-deps

  return (
    <section className="admin__panel">
      <h1>Game history</h1>
      <p className="muted">Every party that started, with its players and scores. {data && `${data.total} in total.`}</p>
      <table className="admin__table">
        <thead><tr><th>Started</th><th>Room</th><th>Status</th><th>Players (by score)</th><th><span className="visually-hidden">Actions</span></th></tr></thead>
        <tbody>
          {data?.games.map((g) => (
            <tr key={g.id}>
              <td>{when(g.startedAt)}</td>
              <td><code>{g.roomCode}</code></td>
              <td>{g.status}</td>
              <td>{g.players.map((p) => <span key={p.playerId} className="admin__player"><Avatar id={p.avatar} size={22} /> {p.name} <strong>{p.score}</strong></span>)}</td>
              <td className="admin__actions">
                <button className="key key--ghost key--small" onClick={async () => setOpen(await api<Detail>(`/api/admin/games/${g.id}`))}>Details</button>
                <button className="key key--ghost key--small" onClick={async () => { if (confirm('Delete this game from history?')) { await api(`/api/admin/games/${g.id}`, { method: 'DELETE' }); await load() } }}>Delete</button>
              </td>
            </tr>
          ))}
          {data?.games.length === 0 && <tr><td colSpan={5} className="muted">No games yet.</td></tr>}
        </tbody>
      </table>
      {data && data.total > data.pageSize && (
        <div className="row">
          <button className="key key--ghost key--small" disabled={page <= 1} onClick={() => setPage(page - 1)}>Newer</button>
          <span>Page {page} of {Math.ceil(data.total / data.pageSize)}</span>
          <button className="key key--ghost key--small" disabled={page * data.pageSize >= data.total} onClick={() => setPage(page + 1)}>Older</button>
        </div>
      )}
      {open && (
        <div className="admin__form">
          <div className="row"><h2 className="grow">Room {open.game.roomCode}, {when(open.game.startedAt)}</h2><button className="key key--ghost key--small" onClick={() => setOpen(null)}>Close</button></div>
          <p>Game id <code>{open.game.id}</code> · pace {open.game.pace} · ended {when(open.game.endedAt)}</p>
          <h3>Rounds</h3>
          <ol>{open.game.rounds.sort((a, b) => a.roundIndex - b.roundIndex).map((r) => <li key={r.roundIndex}>{r.gameType} ({when(r.startedAt)})</li>)}</ol>
          <h3>Points by round</h3>
          <table className="admin__table">
            <thead><tr><th>Player</th>{open.game.rounds.sort((a, b) => a.roundIndex - b.roundIndex).map((r) => <th key={r.roundIndex}>{r.gameType}</th>)}<th>Total</th></tr></thead>
            <tbody>
              {open.game.players.sort((a, b) => b.score - a.score).map((p) => (
                <tr key={p.playerId}>
                  <td>{p.name}</td>
                  {open.game.rounds.map((r) => <td key={r.roundIndex}>{open.events.filter((e) => e.playerId === p.playerId && e.roundIndex === r.roundIndex).reduce((s, e) => s + e.points, 0)}</td>)}
                  <td><strong>{p.score}</strong></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}
