import type { HubConnection } from '@microsoft/signalr'
import { track } from '../lib/analytics'
import { useCallback, useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { Avatar } from '../components/Avatar'
import { avatarOf } from '../lib/avatars'
import { ConnectionPill } from '../components/ConnectionPill'
import { Snowfall } from '../components/Snowfall'
import { PlayerController } from '../player/PlayerController'
import { api } from '../lib/api'
import { useRoomHub, type JoinReply } from '../lib/hub'
import { buzz } from '../lib/sound'
import { forgetPlayer, lastProfile, profileId, savedPlayer, savePlayer, saveProfile } from '../lib/storage'
import type { PlayerView } from '../lib/types'
import { setEdition, useEdition, useWords, type Edition } from '../lib/edition'

interface RoomPeek { code: string; stage: string; playerCount: number; maxPlayers: number; full: boolean; takenAvatars: string[]; edition: Edition }

/** /join/:code — pick a name + avatar, then become a controller. Rejoins automatically. */
export function JoinPage() {
  const { code: rawCode = '' } = useParams()
  const code = rawCode.toUpperCase()
  const nav = useNavigate()
  const saved = savedPlayer(code)
  const [joined, setJoined] = useState<{ name: string; avatar: string } | null>(saved ? { name: saved.name, avatar: saved.avatar } : null)
  const [kicked, setKicked] = useState(false)
  const w = useWords()

  if (kicked) {
    return (
      <Shell>
        <h1>You've left the party</h1>
        <p className="muted">The {w('host')} removed you from room {code}. Ask them to let you back in!</p>
        <button className="key" onClick={() => { setKicked(false); setJoined(null) }}>Join again</button>
      </Shell>
    )
  }

  if (!joined) return <JoinForm code={code} onJoin={(p) => setJoined(p)} onBack={() => nav('/')} />
  return (
    <Playing
      code={code}
      profile={joined}
      onKicked={() => { forgetPlayer(code); setKicked(true) }}
      onLeave={() => { forgetPlayer(code); nav('/') }}
      onFailed={() => { forgetPlayer(code); setJoined(null) }}
    />
  )
}

function Shell({ children }: { children: React.ReactNode }) {
  return (
    <div className="joinpage">
      <Snowfall density={0.4} />
      <main className="joinpage__main">{children}</main>
    </div>
  )
}

function JoinForm({ code, onJoin, onBack }: { code: string; onJoin: (p: { name: string; avatar: string }) => void; onBack: () => void }) {
  const profile = lastProfile()
  const [peek, setPeek] = useState<RoomPeek | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [name, setName] = useState(profile?.name ?? '')
  const [avatar, setAvatar] = useState(profile?.avatar ?? '')
  const w = useWords()
  const avatars = peek?.edition.avatars ?? []

  useEffect(() => {
    let live = true
    const load = () => api<RoomPeek>(`/api/rooms/${code}`).then((p) => { if (live) { setEdition(p.edition); setPeek(p); setError(null) } }).catch((e) => live && setError(e.message))
    void load()
    const id = setInterval(load, 4000) // keep taken avatars fresh
    return () => { live = false; clearInterval(id) }
  }, [code])

  useEffect(() => {
    if (!peek) return
    // A remembered avatar from another edition (or taken) gets swapped for a free one from this party's set.
    if (!avatar || !peek.edition.avatars.includes(avatar) || peek.takenAvatars.includes(avatar))
      setAvatar(peek.edition.avatars.find((a) => !peek.takenAvatars.includes(a)) ?? peek.edition.avatars[0])
  }, [peek, avatar])

  if (error && !peek) {
    return (
      <Shell>
        <h1>Hmm, no party here</h1>
        <p className="error">{error}</p>
        <p className="muted">Double-check the 4-letter code on the TV.</p>
        <button className="key" onClick={onBack}>Try another code</button>
      </Shell>
    )
  }

  return (
    <Shell>
      <p className="muted">Joining party <strong>{code}</strong>{peek ? ` · ${peek.playerCount}/${peek.maxPlayers} here` : ''}</p>
      <h1>Who are you?</h1>
      {peek?.full && <p className="error">This party is full. Ask the {w('host')} to make room!</p>}
      <form className="stack" onSubmit={(e) => {
        e.preventDefault()
        if (!name.trim()) return
        saveProfile(name.trim(), avatar)
        buzz(30)
        onJoin({ name: name.trim(), avatar })
        track('player_joined')
      }}>
        <div className="field">
          <label htmlFor="name">Your name</label>
          <input id="name" className="input" maxLength={16} autoComplete="nickname" enterKeyHint="go" placeholder="e.g. Aunt Linda" value={name} onChange={(e) => setName(e.target.value)} autoFocus />
        </div>
        <fieldset className="avatar-grid">
          <legend>{w('pickAvatar')}</legend>
          {avatars.map((id) => {
            const a = avatarOf(id)
            const taken = !!peek?.takenAvatars.includes(id)
            return (
              <label key={id} className={`avatar-pick${avatar === id ? ' avatar-pick--on' : ''}${taken ? ' avatar-pick--taken' : ''}`} title={taken ? `${a.label} (taken)` : a.label}>
                <input type="radio" name="avatar" value={id} checked={avatar === id} disabled={taken} onChange={() => setAvatar(id)} />
                <Avatar id={id} size={56} />
              </label>
            )
          })}
        </fieldset>
        <button className="key key--gilt key--block" disabled={!name.trim() || peek?.full}>Join the party</button>
      </form>
      <Link to="/" className="center">Use a different code</Link>
    </Shell>
  )
}

function Playing({ code, profile, onKicked, onLeave, onFailed }: {
  code: string
  profile: { name: string; avatar: string }
  onKicked: () => void
  onLeave: () => void
  onFailed: () => void
}) {
  const [fatal, setFatal] = useState<string | null>(null)
  const join = useCallback(async (conn: HubConnection) => {
    const token = savedPlayer(code)?.token ?? null
    const reply = await conn.invoke<JoinReply<PlayerView> & { token?: string }>('JoinAsPlayer', code, profile.name, profile.avatar, token)
    if (reply.ok && reply.token) savePlayer(code, { token: reply.token, name: profile.name, avatar: profile.avatar })
    if (reply.ok) void conn.send('SetProfile', profileId()).catch(() => {})
    if (!reply.ok) setFatal(reply.error ?? 'Could not join.')
    return reply
  }, [code, profile.name, profile.avatar])

  const { view, status, invoke, send } = useRoomHub<PlayerView>({ enabled: true, key: code, join, onKicked })
  const edition = useEdition(view?.edition)
  const w = useWords()
  const act = useCallback((action: string, data?: unknown) => send('Act', action, data ?? {}), [send])
  const command = useCallback((cmd: string, data?: unknown) => invoke<string | null>('Command', cmd, data ?? {}), [invoke])
  const react = useCallback((emoji: string) => send('React', emoji), [send])
  const sendNote = useCallback((to: string | null, text: string, anonymous: boolean) => invoke<string | null>('SendNote', to, text, anonymous), [invoke])

  if (fatal) {
    return (
      <Shell>
        <h1>Couldn't join</h1>
        <p className="error">{fatal}</p>
        <button className="key" onClick={onFailed}>Back</button>
      </Shell>
    )
  }

  if (!view || !edition) {
    return (
      <Shell>
        <div className="waiting-card">
          <Avatar id={profile.avatar} size={110} />
          <h1>{w('joining')}</h1>
        </div>
        <ConnectionPill status={status} />
      </Shell>
    )
  }

  return (
    <>
      <PlayerController view={view} act={act} command={command} onLeave={onLeave} react={react} sendNote={sendNote} />
      <ConnectionPill status={status} />
    </>
  )
}
