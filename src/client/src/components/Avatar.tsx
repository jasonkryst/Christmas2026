import type { CSSProperties } from 'react'
import { avatarOf } from '../lib/avatars'

export function Avatar({ id, size = 56, off = false, title }: { id: string; size?: number; off?: boolean; title?: string }) {
  const a = avatarOf(id)
  return (
    <span
      className={`avatar${off ? ' avatar--off' : ''}`}
      style={{ '--size': `calc(${size}px * var(--px, 1))`, '--av': a.color } as CSSProperties}
      role="img"
      aria-label={title ?? a.label}
    >
      <span className="avatar__glyph">{a.emoji}</span>
    </span>
  )
}
