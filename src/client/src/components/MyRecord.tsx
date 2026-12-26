import { useEffect, useState } from 'react'
import { api } from '../lib/api'
import { profileId } from '../lib/storage'
import { useWords } from '../lib/edition'

interface Stats {
  parties: number; wins?: number; podiums?: number; points?: number; bestScore?: number
  bestGame?: { id: string; name: string; icon: string; average: number } | null
}

/** "Your North Pole record": this phone's results across every finished party. */
export function MyRecord({ delayMs = 0 }: { delayMs?: number }) {
  const [stats, setStats] = useState<Stats | null>(null)
  const w = useWords()
  useEffect(() => {
    // After a party ends, give the server a moment to write the final scores.
    const t = setTimeout(() => { api<Stats>(`/api/stats/profile/${profileId()}`).then(setStats).catch(() => {}) }, delayMs)
    return () => clearTimeout(t)
  }, [delayMs])
  if (!stats || stats.parties === 0) return null
  return (
    <aside className="record" aria-label={w('recordTitle')}>
      <h2 className="record__title">{w('recordTitle')}</h2>
      <dl className="record__stats">
        <div><dt>Parties</dt><dd>{stats.parties}</dd></div>
        <div><dt>Wins</dt><dd>{stats.wins ?? 0}</dd></div>
        <div><dt>Podiums</dt><dd>{stats.podiums ?? 0}</dd></div>
        <div><dt>Best score</dt><dd>{(stats.bestScore ?? 0).toLocaleString()}</dd></div>
      </dl>
      {stats.bestGame && <p className="record__best">Your best game: {stats.bestGame.icon} <strong>{stats.bestGame.name}</strong> ({stats.bestGame.average.toLocaleString()} pts a game)</p>}
    </aside>
  )
}
