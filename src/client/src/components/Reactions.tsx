import { useEffect, useState } from 'react'
import { Avatar } from './Avatar'
import { on } from '../lib/bus'
import { buzz, playCue } from '../lib/sound'
import { useEdition } from '../lib/edition'

/** Phone: one-tap reactions in the bottom dock. The set comes from the edition (the server checks it). */
export function ReactionStrip({ onReact }: { onReact: (emoji: string) => void }) {
  const reactions = useEdition()?.reactions ?? []
  const [cool, setCool] = useState(false)
  const send = (e: string) => {
    if (cool) return
    onReact(e)
    buzz(15)
    setCool(true)
    setTimeout(() => setCool(false), 650)
  }
  return (
    <div className="reactstrip" role="group" aria-label="Send a reaction to the TV">
      {reactions.map((e) => (
        <button key={e} type="button" className="reactstrip__emoji" disabled={cool} onClick={() => send(e)} aria-label={`Send ${e}`}>{e}</button>
      ))}
    </div>
  )
}

interface Floater { id: number; emoji: string; avatar: string; name: string; left: number; drift: number }
let seq = 0

/** TV: reactions rise from the bottom edge and fade out. */
export function ReactionLayer() {
  const [items, setItems] = useState<Floater[]>([])
  useEffect(() => on('react', (payload) => {
    const p = payload as { emoji: string; avatar: string; name: string }
    const id = ++seq
    const f: Floater = { id, ...p, left: 6 + Math.random() * 88, drift: (Math.random() - 0.5) * 8 }
    setItems((xs) => [...xs.slice(-24), f])
    playCue('pop')
    setTimeout(() => setItems((xs) => xs.filter((x) => x.id !== id)), 4200)
  }), [])
  return (
    <div className="reactlayer" aria-hidden="true">
      {items.map((f) => (
        <div key={f.id} className="reactfloat" style={{ left: `${f.left}%`, ['--drift' as string]: `${f.drift}em` }}>
          <span className="reactfloat__emoji">{f.emoji}</span>
          <Avatar id={f.avatar} size={36} />
        </div>
      ))}
    </div>
  )
}
