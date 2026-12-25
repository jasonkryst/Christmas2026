import { useEffect, useState } from 'react'
import { api } from '../lib/api'

interface Interview { quote: string; who: string; from?: string | null }
type Item = { kind: 'fact'; text: string } | { kind: 'interview'; iv: Interview }

// Loaded once per phone and shared by every waiting screen.
let cache: Promise<Item[]> | null = null
function loadItems(): Promise<Item[]> {
  cache ??= Promise.all([
    api<string[]>('/api/ticker-facts').catch(() => [] as string[]),
    api<Interview[]>('/api/ticker-interviews').catch(() => [] as Interview[]),
  ]).then(([facts, ivs]) => {
    const items: Item[] = []
    const n = Math.max(facts.length, ivs.length)
    for (let i = 0; i < n; i++) {
      if (i < ivs.length) items.push({ kind: 'interview', iv: ivs[i] })
      if (i < facts.length) items.push({ kind: 'fact', text: facts[i] })
    }
    return items
  })
  return cache
}

/** A rotating North Pole News bulletin (fun facts and 🎤 interviews) for the phone's waiting moments. */
export function Bulletin({ every = 9000 }: { every?: number }) {
  const [items, setItems] = useState<Item[]>([])
  const [i, setI] = useState(() => Math.floor(Math.random() * 1000))
  useEffect(() => { let live = true; void loadItems().then((x) => { if (live) setItems(x) }); return () => { live = false } }, [])
  useEffect(() => {
    const id = setInterval(() => setI((n) => n + 1), every)
    return () => clearInterval(id)
  }, [every])
  if (!items.length) return null
  const item = items[i % items.length]
  return (
    <aside className="bulletin" aria-live="off">
      <span className={`bulletin__tab${item.kind === 'interview' ? ' bulletin__tab--live' : ''}`}>{item.kind === 'interview' ? '🎤 LIVE' : '📰 North Pole News'}</span>
      <p key={i} className="bulletin__text">
        {item.kind === 'interview'
          ? <><strong>{item.iv.who}:</strong> “{item.iv.quote}”{item.iv.from && <span className="bulletin__from"> · {item.iv.from}</span>}</>
          : item.text}
      </p>
    </aside>
  )
}
