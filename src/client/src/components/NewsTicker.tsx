import { useEffect, useMemo, useRef, useState } from 'react'
import { api } from '../lib/api'
import type { HostView, NewsItem } from '../lib/types'
import { useEdition, useWords } from '../lib/edition'

interface Interview { quote: string; who: string; from?: string | null }
interface Slot { key: string; kind: string; text: string; breaking: boolean; interview?: Interview }

/** Ticker shows between questions only, so it never competes with something people must read. */
export function tickerVisible(view: HostView) {
  if (view.stage !== 'playing') return true
  return /reveal|result|unmask/.test(view.phase ?? '')
}

/**
 * The news ticker (named by the edition): a TV-style lower third. Fresh headlines (leader changes, notes to everyone)
 * jump the queue as BREAKING; otherwise it rotates recent news, fun facts and the standings.
 */
export function NewsTicker({ view, hidden }: { view: HostView; hidden: boolean }) {
  const [facts, setFacts] = useState<string[]>([])
  const [interviews, setInterviews] = useState<Interview[]>([])
  const [slot, setSlot] = useState<Slot | null>(null)
  const seen = useRef(new Set<number>())
  const turn = useRef(0)
  const viewRef = useRef(view)
  const edition = useEdition()?.id ?? 'christmas'
  const w = useWords()
  useEffect(() => { viewRef.current = view })

  useEffect(() => {
    const load = () => {
      const q = `?edition=${encodeURIComponent(edition)}`
      api<string[]>(`/api/ticker-facts${q}`).then(setFacts).catch(() => {})
      api<Interview[]>(`/api/ticker-interviews${q}`).then(setInterviews).catch(() => {})
    }
    load()
    const id = setInterval(load, 15 * 60 * 1000)
    return () => clearInterval(id)
  }, [edition])

  // Headlines that existed before the TV loaded aren't "breaking".
  const primed = useRef(false)
  useEffect(() => {
    if (primed.current) return
    primed.current = true
    for (const n of view.news ?? []) seen.current.add(n.id)
  }, [view.news])

  const pickNext = useMemo(() => () => {
    const v = viewRef.current
    const news: NewsItem[] = v.news ?? []
    // Joins are nice in rotation but never "breaking"; otherwise the newest headline wins.
    for (const n of news) if (n.kind === 'join') seen.current.add(n.id)
    const fresh = [...news].reverse().find((n) => !seen.current.has(n.id))
    if (fresh) {
      seen.current.add(fresh.id)
      return { key: `n${fresh.id}`, kind: fresh.kind, text: fresh.text, breaking: true }
    }
    const t = turn.current++
    const standings = v.stage !== 'lobby' && v.players.some((p) => p.score > 0)
    if (standings && t % 4 === 3) {
      const ranked = v.ranking.map((id) => v.players.find((p) => p.id === id)!).filter(Boolean).slice(0, 5)
      return { key: `s${t}`, kind: 'standings', text: '🏁 Standings: ' + ranked.map((p, i) => `${i + 1}. ${p.name} ${p.score.toLocaleString()}`).join('   •   '), breaking: false }
    }
    if (t % 2 === 1 && news.length) {
      const n = news[news.length - 1 - (Math.floor(t / 2) % Math.min(news.length, 6))]
      return { key: `r${t}`, kind: n.kind, text: n.text, breaking: false }
    }
    // Quiet slots alternate between a fun fact and an "on the scene" interview.
    if (interviews.length && (t % 4 === 2 || !facts.length)) {
      const iv = interviews[Math.floor(t / 4) % interviews.length]
      return { key: `i${t}`, kind: 'interview', text: `${iv.who}: "${iv.quote}" ${iv.from ?? ''}`, breaking: false, interview: iv }
    }
    if (facts.length) return { key: `f${t}`, kind: 'fact', text: facts[t % facts.length], breaking: false }
    return { key: `w${t}`, kind: 'fact', text: `🎅 Join the fun at ${window.location.host} with code ${v.roomCode}`, breaking: false }
  }, [facts, interviews])

  // Constant reading speed: longer text scrolls for longer.
  const seconds = slot ? Math.max(9, 6 + slot.text.length * 0.16) : 0

  // Roll to the next item on a timer (animation events don't fire with reduced motion).
  // While hidden it holds still, so breaking news waits for the next reveal instead of being lost.
  useEffect(() => {
    if (hidden) return
    if (!slot) { setSlot(pickNext()); return }
    const id = setTimeout(() => setSlot(pickNext()), seconds * 1000)
    return () => clearTimeout(id)
  }, [slot, pickNext, hidden, seconds])

  if (!slot || hidden) return <div className="ticker-spacer" />
  return (
    <div className="ticker" role="marquee" aria-label={w('newsName')}>
      <span className={`ticker__tab${slot.breaking ? ' ticker__tab--breaking' : ''}${slot.interview ? ' ticker__tab--live' : ''}`}>
        {slot.breaking ? 'BREAKING' : slot.interview ? <><span className="ticker__dot" aria-hidden="true" />🎤 LIVE</> : w('newsName').toUpperCase()}
      </span>
      <div className="ticker__track">
        <span key={slot.key} className={`ticker__item ticker__item--${slot.kind}`} style={{ animationDuration: `${seconds}s` }}>
          {slot.interview
            ? <><span className="ticker__who">{slot.interview.who}:</span> “{slot.interview.quote}”{slot.interview.from && <span className="ticker__from"> · {slot.interview.from}</span>}</>
            : slot.text}
        </span>
      </div>
    </div>
  )
}
