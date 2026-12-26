import { useEffect, useState } from 'react'
import { api } from '../lib/api'
import { useEdition, useWords } from '../lib/edition'

interface Interview { quote: string; who: string; from?: string | null }
type Item = { kind: 'fact'; text: string } | { kind: 'interview'; iv: Interview }

// Loaded once per phone (per edition) and shared by every waiting screen.
const cache = new Map<string, Promise<Item[]>>()
function loadItems(edition: string): Promise<Item[]> {
  const q = `?edition=${encodeURIComponent(edition)}`
  if (!cache.has(edition)) cache.set(edition, Promise.all([
    api<string[]>(`/api/ticker-facts${q}`).catch(() => [] as string[]),
    api<Interview[]>(`/api/ticker-interviews${q}`).catch(() => [] as Interview[]),
  ]).then(([facts, ivs]) => {
    const items: Item[] = []
    const n = Math.max(facts.length, ivs.length)
    for (let i = 0; i < n; i++) {
      if (i < ivs.length) items.push({ kind: 'interview', iv: ivs[i] })
      if (i < facts.length) items.push({ kind: 'fact', text: facts[i] })
    }
    return items
  }))
  return cache.get(edition)!
}

/** A rotating news bulletin (fun facts and 🎤 interviews) for the phone's waiting moments. */
export function Bulletin({ every = 9000 }: { every?: number }) {
  const [items, setItems] = useState<Item[]>([])
  const [i, setI] = useState(() => Math.floor(Math.random() * 1000))
  const edition = useEdition()?.id ?? 'christmas'
  const w = useWords()
  useEffect(() => { let live = true; void loadItems(edition).then((x) => { if (live) setItems(x) }); return () => { live = false } }, [edition])
  useEffect(() => {
    const id = setInterval(() => setI((n) => n + 1), every)
    return () => clearInterval(id)
  }, [every])
  if (!items.length) return null
  const item = items[i % items.length]
  return (
    <aside className="bulletin" aria-live="off">
      <span className={`bulletin__tab${item.kind === 'interview' ? ' bulletin__tab--live' : ''}`}>{item.kind === 'interview' ? '🎤 LIVE' : `${w('newsIcon')} ${w('newsName')}`}</span>
      <p key={i} className="bulletin__text">
        {item.kind === 'interview'
          ? <><strong>{item.iv.who}:</strong> “{item.iv.quote}”{item.iv.from && <span className="bulletin__from"> · {item.iv.from}</span>}</>
          : item.text}
      </p>
    </aside>
  )
}
