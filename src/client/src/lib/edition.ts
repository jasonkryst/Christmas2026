// The party's edition (Christmas, Party Night…): its words, avatars and look. One tab plays one
// party, so the current edition is a small global store. Setting it also flips the theme
// (<html data-edition="…">, see styles/editions.css) and the music.
import { useEffect, useSyncExternalStore } from 'react'
import { api } from './api'
import { setMusicEdition } from './sound'

export interface Edition {
  id: string
  name: string
  label: string
  emoji: string
  avatars: string[]
  words: Record<string, string>
  quickNotes: string[]
  /** Emoji players can float up the TV (the server accepts only these). */
  reactions: string[]
}

let current: Edition | null = null
const cache = new Map<string, Edition>()
const loading = new Map<string, Promise<Edition>>()
const listeners = new Set<() => void>()

export function setEdition(e: Edition) {
  cache.set(e.id, e)
  if (current?.id === e.id && current === e) return
  current = e
  document.documentElement.dataset.edition = e.id
  setMusicEdition(e.id)
  listeners.forEach((l) => l())
}

export function loadEdition(id: string): Promise<Edition> {
  const hit = cache.get(id)
  if (hit) { setEdition(hit); return Promise.resolve(hit) }
  let p = loading.get(id)
  if (!p) {
    p = api<Edition>(`/api/editions/${encodeURIComponent(id)}`).finally(() => loading.delete(id))
    loading.set(id, p)
  }
  return p.then((e) => { setEdition(e); return e })
}

const subscribe = (l: () => void) => { listeners.add(l); return () => { listeners.delete(l) } }

/** The current edition; pass an id to load it (returns null until it's loaded). */
export function useEdition(id?: string | null): Edition | null {
  const e = useSyncExternalStore(subscribe, () => current)
  useEffect(() => { if (id && e?.id !== id) void loadEdition(id).catch(() => {}) }, [id, e?.id])
  if (id && e?.id !== id) return null
  return e
}

/** Shown only before any edition has loaded (e.g. the very first connection). */
const FALLBACK: Record<string, string> = { tvLoading: 'Getting ready…', joining: 'Joining…', connecting: 'Connecting…' }

let today: Promise<Edition> | null = null

/** Today's edition (from /api/config), for pages outside a party: home, host start, Hall of Fame. */
export function useTodayEdition(): Edition | null {
  const e = useEdition()
  useEffect(() => {
    today ??= api<{ edition: Edition }>('/api/config').then((c) => c.edition)
    void today.then((t) => { if (!current) setEdition(t) }).catch(() => { today = null })
  }, [])
  return e
}

export type Words = (key: string, vars?: Record<string, string | number>) => string

/** Fills {placeholders}; an unknown key falls back to itself so nothing ever renders blank. */
export function wordsOf(e: Edition | null): Words {
  return (key, vars) => {
    let s = e?.words[key] ?? FALLBACK[key] ?? key
    if (vars) for (const [k, v] of Object.entries(vars)) s = s.split(`{${k}}`).join(String(v))
    return s
  }
}

/** The current edition's words: w('host') → "Head Elf", w('winTv', { name }) → "Bo wins Christmas!". */
export function useWords(): Words {
  return wordsOf(useEdition())
}
