import type { HubConnection } from '@microsoft/signalr'
import { track } from '../lib/analytics'
import { useCallback, useEffect, useRef, useState } from 'react'
import { ReactionLayer } from '../components/Reactions'
import { ConnectionPill } from '../components/ConnectionPill'
import { Snowfall } from '../components/Snowfall'
import { HostStage } from '../host/HostStage'
import { api } from '../lib/api'
import { emit } from '../lib/bus'
import { useRoomHub, type JoinReply } from '../lib/hub'
import { playCue, unlockAudio } from '../lib/sound'
import { saveHost, savedHost, type SavedHost } from '../lib/storage'
import type { AppConfig, HostView, RoomEvent } from '../lib/types'
import { setEdition, useEdition, useWords } from '../lib/edition'

/** /host — the TV. Start a party (with PIN if required), then show the stage. */
export function HostPage() {
  const [host, setHost] = useState<SavedHost | null>(savedHost())
  const [message, setMessage] = useState<string | null>(null)

  if (!host) return <HostGate message={message} onCreated={(h) => { saveHost(h); setHost(h); setMessage(null) }} />
  return (
    <HostLive
      host={host}
      onGone={(msg) => { saveHost(null); setHost(null); setMessage(msg) }}
    />
  )
}

function HostGate({ message, onCreated }: { message: string | null; onCreated: (h: SavedHost) => void }) {
  const [config, setConfig] = useState<AppConfig | null>(null)
  const [pin, setPin] = useState('')
  const [error, setError] = useState<string | null>(message)
  const [busy, setBusy] = useState(false)
  const w = useWords()
  useEffect(() => { api<AppConfig>('/api/config').then((c) => { setEdition(c.edition); setConfig(c) }).catch((e) => setError(e.message)) }, [])

  const start = async () => {
    unlockAudio() // this click is our one chance to enable sound on the TV
    setBusy(true)
    setError(null)
    try {
      const r = await api<{ code: string; hostToken: string }>('/api/rooms', { method: 'POST', json: { pin } })
      onCreated({ code: r.code, hostToken: r.hostToken })
      track('party_created')
      document.documentElement.requestFullscreen?.().catch(() => {})
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not start a party.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="hostgate">
      <Snowfall />
      <div className="hostgate__card">
        <h1>{w('titleTop')}<br />{w('titleBottom')}</h1>
        <p>Put this screen where everyone can see it, turn the sound up, and start the party.</p>
        <form onSubmit={(e) => { e.preventDefault(); void start() }}>
          {config?.hostPinRequired && (
            <div className="field">
              <label htmlFor="pin">Host PIN</label>
              <input id="pin" className="input" type="password" inputMode="numeric" autoComplete="off" value={pin} onChange={(e) => setPin(e.target.value)} autoFocus />
            </div>
          )}
          {error && <p className="error" role="alert">{error}</p>}
          <button className="key key--gilt key--block" disabled={busy || !config}>Start a party</button>
        </form>
      </div>
    </div>
  )
}

function HostLive({ host, onGone }: { host: SavedHost; onGone: (msg: string) => void }) {
  const [needsTap, setNeedsTap] = useState(true)
  const join = useCallback(async (conn: HubConnection) => {
    const reply = await conn.invoke<JoinReply<HostView> & { strokes?: unknown }>('JoinAsHost', host.code, host.hostToken)
    if (!reply.ok) onGone(reply.error ?? 'That party has ended.')
    else if (reply.strokes) emit('draw:replace', reply.strokes)
    return reply
  }, [host.code, host.hostToken, onGone])

  const onEvents = useCallback((events: RoomEvent[]) => {
    for (const e of events) {
      if (e.name === 'cue') playCue(String(e.payload))
      else emit(e.name, e.payload)
    }
  }, [])

  const { view, status, invoke, send } = useRoomHub<HostView>({ enabled: true, key: host.code, join, onEvents })
  const edition = useEdition(view?.edition)
  const w = useWords()
  const query = useCallback(<T,>(what: string) => what === 'strokes' ? invoke<T>('GetStrokes') : Promise.resolve(undefined), [invoke])

  // After a TV refresh the browser blocks audio until someone clicks once.
  useEffect(() => {
    const unlock = () => { unlockAudio(); setNeedsTap(false) }
    window.addEventListener('pointerdown', unlock, { once: true })
    window.addEventListener('keydown', unlock, { once: true })
    return () => { window.removeEventListener('pointerdown', unlock); window.removeEventListener('keydown', unlock) }
  }, [])

  // Chime when someone new hangs their ornament.
  const count = view?.players.length ?? 0
  const lastCount = useRef(count)
  useEffect(() => { if (count > lastCount.current) playCue('join'); lastCount.current = count }, [count])

  return (
    <>
      <Snowfall />
      {view && edition
        ? <HostStage view={view} query={query} onNext={() => send('HostAdvance')} onLeave={() => onGone('Party closed. Start a new one any time!')} />
        : <div className="hostgate"><div className="hostgate__card"><h1>{w('tvLoading')}</h1></div></div>}
      {needsTap && view && <div className="conn" style={{ background: 'var(--pine-deep)' }}>Click anywhere to turn on sound</div>}
      <ReactionLayer />
      <ConnectionPill status={status} />
    </>
  )
}
