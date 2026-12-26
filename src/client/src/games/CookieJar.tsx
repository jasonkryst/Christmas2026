import { useEffect, useState } from 'react'
import { Avatar } from '../components/Avatar'
import { serverTime, useCountdown } from '../lib/clock'
import { buzz } from '../lib/sound'
import type { Who } from '../lib/types'
import { Counter, Faces, Verdict, Waiting, pts } from './shared'
import type { GameUi, HostGameProps, PlayerGameProps } from './types'

/** Same formula as the server's CookieJarGame.Pot. */
const pot = (t: number) => { t = Math.max(0, t); return Math.floor((40 * t + 5 * t * t) / 10) * 10 }

/** The climbing count, drawn locally from the shared start time (the server only says when it began). */
function useLivePot(startedAt: number, running: boolean) {
  const [value, setValue] = useState(() => (startedAt ? pot((serverTime() - startedAt) / 1000) : 0))
  useEffect(() => {
    if (!running || !startedAt) return
    let raf = 0
    const frame = () => { setValue(pot((serverTime() - startedAt) / 1000)); raf = requestAnimationFrame(frame) }
    frame()
    return () => cancelAnimationFrame(raf)
  }, [startedAt, running])
  return value
}

interface Status { player: Who; stash: number | null; points: number; brave: boolean }

function Host({ view, round }: HostGameProps) {
  const left = useCountdown(view.phase === 'ready' ? view.phaseEndsAt : 0)
  const live = useLivePot(round?.grabStartedAt ?? 0, view.phase === 'grab')
  if (round?.total == null) return null
  const players: Status[] = round.players ?? []
  const grabbing = players.filter((p) => p.stash == null)
  const stashed = players.filter((p) => p.stash != null).sort((a, b) => (b.stash ?? 0) - (a.stash ?? 0))
  const phase = view.phase

  if (phase === 'ready') {
    return (
      <div className="stagecol cookiejar">
        <Counter index={round.index} total={round.total} label="Jar" />
        <div className="cookiejar__jar cookiejar__jar--closed" aria-hidden="true">🫙</div>
        <p className="cookiejar__lead">Hands off… the jar opens in <strong>{Math.ceil(left)}</strong></p>
      </div>
    )
  }

  const caughtWho = phase === 'result' && round.caught ? grabbing : []
  return (
    <div className={`stagecol cookiejar${round.footsteps ? ' cookiejar--footsteps' : ''}`}>
      <Counter index={round.index} total={round.total} label="Jar" />
      {phase === 'grab' && (
        <>
          <p className="cookiejar__lead">{round.footsteps ? '👣 Footsteps…!' : 'Grab cookies… stash them on your phone!'}</p>
          <div className="cookiejar__pot" aria-live="off">
            <span className="cookiejar__jar" aria-hidden="true">🫙</span>
            <span className="cookiejar__count">{live.toLocaleString()}</span>
            <span className="cookiejar__unit">🍪</span>
          </div>
        </>
      )}
      {phase === 'result' && (
        round.caught ? (
          <div className="cookiejar__caught">
            <span className="cookiejar__mrs" aria-hidden="true">👵</span>
            <p className="cookiejar__lead">Mrs. Claus walked in at <strong>{round.finalPot?.toLocaleString()}</strong>!</p>
            {caughtWho.length > 0
              ? <div className="cookiejar__busted"><Faces people={caughtWho.map((p) => p.player)} size={52} /><span>Caught with their hands in the jar!</span></div>
              : <p className="muted">…but everyone had already got away. 😇</p>}
          </div>
        ) : (
          <div className="cookiejar__caught">
            <span className="cookiejar__mrs" aria-hidden="true">🏃</span>
            <p className="cookiejar__lead">Everyone got away!</p>
            <p className="muted">Mrs. Claus would have walked in at <strong>{round.finalPot?.toLocaleString()}</strong>.</p>
          </div>
        )
      )}
      <div className="cookiejar__table">
        {phase === 'grab' && grabbing.length > 0 && (
          <div className="cookiejar__still">
            <span className="cookiejar__label">Still grabbing</span>
            <div className="cookiejar__hands">{grabbing.map((p) => <span key={p.player.id} className="cookiejar__hand"><Avatar id={p.player.avatar} size={52} /></span>)}</div>
          </div>
        )}
        {stashed.length > 0 && (
          <ol className="cookiejar__stashes">
            {stashed.map((p) => (
              <li key={p.player.id}>
                <Avatar id={p.player.avatar} size={40} />
                <span className="cookiejar__name">{p.player.name}</span>
                <span className="cookiejar__val">{phase === 'result' ? pts(p.points) : p.stash?.toLocaleString()}{p.brave && ' ⭐'}</span>
              </li>
            ))}
          </ol>
        )}
      </div>
      {phase === 'result' && stashed.some((p) => p.brave) && <p className="muted small">⭐ Bravest stash: +200 bonus</p>}
    </div>
  )
}

function Player({ view, round, act }: PlayerGameProps) {
  const live = useLivePot(round?.grabStartedAt ?? 0, view.phase === 'grab' && round?.myStash == null)
  const footsteps = !!round?.footsteps && view.phase === 'grab'
  useEffect(() => { if (footsteps) buzz([80, 60, 80]) }, [footsteps])
  if (round?.total == null) return null
  const phase = view.phase

  if (phase === 'ready') return <Waiting icon="🫙" title="Get ready…" bulletin={false}><p className="muted">Jar {round.index + 1} of {round.total}. Hands off until it opens!</p></Waiting>

  if (phase === 'grab') {
    if (round.myStash != null) {
      return (
        <Waiting icon="🍪" title={`Stashed ${round.myStash.toLocaleString()}!`} bulletin={false}>
          <p className="muted">Safe! Now watch who gets greedy on the TV.</p>
        </Waiting>
      )
    }
    return (
      <div className={`stack center cookiejar-phone${footsteps ? ' cookiejar-phone--footsteps' : ''}`}>
        <p className="cookiejar-phone__warn" aria-live="assertive">{footsteps ? '👣 Footsteps…!' : 'Wait for more… or stash now?'}</p>
        <button className="cookiejar-phone__btn" onClick={() => act('stash')}>
          <span className="cookiejar-phone__count">{live.toLocaleString()}</span>
          <span className="cookiejar-phone__label">🍪 STASH!</span>
        </button>
        <p className="muted small">{round.stashedCount > 0 ? `${round.stashedCount} already stashed` : 'Nobody has stashed yet'}</p>
      </div>
    )
  }

  // result
  const caughtMe = round.caught && round.myStash == null
  return (
    <div className="stack center">
      <Verdict good={!caughtMe}>{caughtMe ? 'Caught! 👵' : round.myStash == null ? 'Missed it' : 'Got away!'}</Verdict>
      {round.points > 0 && <p className="phone__score">{pts(round.points)}{round.brave ? ' (bravest! ⭐)' : ''}</p>}
      <p className="muted">Mrs. Claus {round.caught ? 'walked in' : 'would have walked in'} at {round.finalPot?.toLocaleString()}.</p>
    </div>
  )
}

export const CookieJar: GameUi = { Host, Player, music: 0.3 }
