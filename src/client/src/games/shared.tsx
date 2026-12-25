import { Bulletin } from '../components/Bulletin'
import type { ReactNode } from 'react'
import { Avatar } from '../components/Avatar'
import type { Who } from '../lib/types'

export const SHAPES = ['★', '●', '▲', '■']

export function Counter({ index, total, label = 'Question' }: { index: number; total: number; label?: string }) {
  return <p className="counter">{label} <strong>{index + 1}</strong> of {total}</p>
}

export function Faces({ people, size = 40 }: { people: Who[] | null | undefined; size?: number }) {
  if (!people?.length) return null
  return <span className="faces">{people.map((p) => <Avatar key={p.id} id={p.avatar} size={size} title={p.name} />)}</span>
}

/** A "hold on" card. Shows a rotating news bulletin unless the player should be watching the TV instead. */
export function Waiting({ icon = '⏳', title, children, bulletin = true }: { icon?: string; title: string; children?: ReactNode; bulletin?: boolean }) {
  return (
    <div className="waiting-card">
      <span className="big" aria-hidden="true">{icon}</span>
      <h2>{title}</h2>
      {children}
      {bulletin && <Bulletin />}
    </div>
  )
}

export function Verdict({ good, children }: { good: boolean; children: ReactNode }) {
  return <p className={`verdict ${good ? 'verdict--yes' : 'verdict--no'}`}>{children}</p>
}

/** Renders a prompt's "___" as a stitched gap on the tag. */
export function Blanked({ text }: { text: string }) {
  const parts = text.split(/_{3,}/)
  return <>{parts.map((p, i) => <span key={i}>{p}{i < parts.length - 1 && <span className="blank" aria-label="blank">&nbsp;</span>}</span>)}</>
}

export const pts = (n: number) => `+${n.toLocaleString()}`
