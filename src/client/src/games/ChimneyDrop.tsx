import { useEffect, useRef, useState } from 'react'
import { Avatar } from '../components/Avatar'
import { serverTime, useCountdown } from '../lib/clock'
import { buzz, playCue } from '../lib/sound'
import type { Who } from '../lib/types'
import { Counter, Verdict, pts } from './shared'
import type { GameUi, HostGameProps, PlayerGameProps } from './types'

interface DropRes { player: Who; pos: number; distance: number; points: number; bullseye: boolean }

/** Same triangle wave as ChimneyDropGame.PositionAt on the server (0..1000). */
function positionAt(seconds: number, period: number) {
  const t = (((seconds / period) % 1) + 1) % 1
  return (t < 0.5 ? t * 2 : 2 - t * 2) * 1000
}

/** The rooftop with its chimney and the sliding present, animated outside React for smoothness. */
function Roof({ target, period, dropStart, frozenAt, landed }: { target: number; period: number; dropStart: number; frozenAt?: number | null; landed?: DropRes[] }) {
  const gift = useRef<HTMLDivElement>(null)
  useEffect(() => {
    let raf = 0
    const frame = () => {
      const el = gift.current
      if (el) {
        const pos = frozenAt != null ? frozenAt : dropStart ? positionAt((serverTime() - dropStart) / 1000, period) : 0
        el.style.left = `${pos / 10}%`
      }
      if (frozenAt == null) raf = requestAnimationFrame(frame)
    }
    frame()
    return () => cancelAnimationFrame(raf)
  }, [period, dropStart, frozenAt])
  return (
    <div className="roof">
      <div className="roof__sky">
        <div ref={gift} className={`roof__gift${frozenAt != null ? ' roof__gift--drop' : ''}`} aria-hidden="true">🎁</div>
      </div>
      <div className="roof__top">
        <div className="roof__chimney" style={{ left: `${target / 10}%` }}><span className="roof__smoke" aria-hidden="true">💨</span></div>
        {landed?.map((d) => (
          <div key={d.player.id} className={`roof__landed${d.bullseye ? ' roof__landed--bull' : ''}`} style={{ left: `${d.pos / 10}%` }}>
            <Avatar id={d.player.avatar} size={30} />
          </div>
        ))}
      </div>
    </div>
  )
}

function Host({ view, round }: HostGameProps) {
  const left = useCountdown(view.phase === 'ready' ? view.phaseEndsAt : null)
  if (round?.target == null) return null
  const drops: DropRes[] = round.drops ?? []
  return (
    <div className="stagecol chimney">
      <Counter index={round.index} total={round.total} label="House" />
      {view.phase === 'ready' && <p className="chimney__ready">Get ready… <strong>{Math.ceil(left)}</strong></p>}
      {view.phase === 'drop' && <p className="chimney__ready">Drop it down the chimney! <strong>{drops.length}</strong> of {view.players.filter((p) => p.connected).length} dropped</p>}
      {view.phase === 'result' && <p className="chimney__ready">Special delivery!</p>}
      <Roof target={round.target} period={round.period} dropStart={round.dropStart} landed={drops} frozenAt={view.phase === 'result' ? round.target : null} />
      {view.phase === 'result' && (
        <ol className="estimates">
          {drops.map((d, i) => (
            <li key={d.player.id} className={i === 0 ? 'estimates--win' : ''}>
              <span className="estimates__rank">{i + 1}</span>
              <Avatar id={d.player.avatar} size={40} />
              <span className="grow">{d.player.name}</span>
              <span className="estimates__guess">{d.bullseye ? '🎯 Bullseye!' : `${d.distance} away`}</span>
              <span className="estimates__pts">{d.points > 0 ? pts(d.points) : ''}</span>
            </li>
          ))}
        </ol>
      )}
    </div>
  )
}

function Player({ view, round, act }: PlayerGameProps) {
  return <Dropper key={round?.index ?? -1} view={view} round={round} act={act} />
}

function Dropper({ view, round, act }: PlayerGameProps) {
  const left = useCountdown(view.phase === 'ready' ? view.phaseEndsAt : null)
  const [tappedAt, setTappedAt] = useState<number | null>(null)
  if (round?.target == null) return null
  const mine = round.mine as DropRes | null
  const frozen = mine ? mine.pos : tappedAt != null ? positionAt((tappedAt - round.dropStart) / 1000, round.period) : null

  const drop = () => {
    if (view.phase !== 'drop' || tappedAt != null || mine) return
    const at = serverTime()
    setTappedAt(at)
    buzz(40)
    playCue('whoosh')
    act('drop', { at })
  }

  return (
    <div className="stack center">
      <Counter index={round.index} total={round.total} label="House" />
      <Roof target={round.target} period={round.period} dropStart={round.dropStart} frozenAt={frozen} />
      {view.phase === 'ready' && <p className="chimney__count">{Math.max(1, Math.ceil(left))}</p>}
      {view.phase === 'drop' && !mine && tappedAt == null && (
        <button className="key key--gilt chimney__btn" onPointerDown={(e) => { e.preventDefault(); drop() }}>DROP! 🎁</button>
      )}
      {mine && (
        <>
          <Verdict good={mine.points > 0}>{mine.bullseye ? 'Bullseye! 🎯' : mine.points >= 300 ? 'Nice drop!' : mine.points >= 120 ? 'Close enough!' : mine.points > 0 ? 'Just grazed it!' : 'Missed the chimney!'}</Verdict>
          {mine.points > 0 && <p className="phone__score">{pts(mine.points)}</p>}
        </>
      )}
      {view.phase !== 'ready' && !mine && tappedAt != null && <p className="muted">Bombs away…</p>}
      {view.phase === 'result' && !mine && tappedAt == null && <Verdict good={false}>No drop this time</Verdict>}
    </div>
  )
}

export const ChimneyDrop: GameUi = { Host, Player, music: 0.4 }
