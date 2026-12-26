import { useEffect, useRef, useState } from 'react'
import type { HostPlayer } from '../lib/types'
import { Avatar } from './Avatar'
import { useWords } from '../lib/edition'

/**
 * The TV's signature element: every player hangs as an ornament on a garland.
 * Pass `active` ids (e.g. who has answered) and those ornaments swing and glow.
 */
export function Garland({ players, active = [], showScores = false }: { players: HostPlayer[]; active?: string[]; showScores?: boolean }) {
  const activeSet = new Set(active)
  const n = Math.max(players.length, 1)
  return (
    <div className="garland" aria-label="Players">
      <svg className="garland__rope" viewBox="0 0 1000 60" preserveAspectRatio="none" aria-hidden="true">
        <path d="M0 8 Q 250 58 500 30 T 1000 8" fill="none" stroke="var(--leaf-deep)" strokeWidth="10" strokeLinecap="round" />
        <path d="M0 8 Q 250 58 500 30 T 1000 8" fill="none" stroke="var(--leaf)" strokeWidth="4" strokeDasharray="2 14" strokeLinecap="round" />
      </svg>
      <ol className="garland__list">
        {players.map((p, i) => (
          <Ornament key={p.id} p={p} active={activeSet.has(p.id)} drop={dropFor(i, n)} showScore={showScores} />
        ))}
      </ol>
    </div>
  )
}

// Hang ornaments along the rope's curve.
function dropFor(i: number, n: number) {
  const x = (i + 0.5) / n
  const y = x < 0.5 ? 8 + 50 * Math.sin(Math.PI * x * 1.4) * 0.8 : 30 - 22 * Math.sin(Math.PI * (x - 0.5) * 2) * 0.9
  return Math.max(4, y)
}

function Ornament({ p, active, drop, showScore }: { p: HostPlayer; active: boolean; drop: number; showScore: boolean }) {
  const [swing, setSwing] = useState(false)
  const was = useRef(active)
  const w = useWords()
  useEffect(() => {
    if (active && !was.current) { setSwing(true); const t = setTimeout(() => setSwing(false), 1300); was.current = active; return () => clearTimeout(t) }
    was.current = active
  }, [active])
  return (
    <li className={`ornament${active ? ' ornament--lit' : ''}${swing ? ' ornament--swing' : ''}${p.connected ? '' : ' ornament--away'}`} style={{ marginTop: drop }}>
      <span className="ornament__string" />
      <span className="ornament__cap" />
      <Avatar id={p.avatar} size={84} off={!p.connected} />
      <span className="ornament__name">{p.name}{p.isHeadElf ? ` ${w('hostEmoji')}` : ''}</span>
      {showScore && <span className="ornament__score">{p.score.toLocaleString()}</span>}
    </li>
  )
}
