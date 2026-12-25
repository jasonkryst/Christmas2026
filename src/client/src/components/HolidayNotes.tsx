import { useEffect, useRef, useState } from 'react'
import { Avatar } from './Avatar'
import { serverTime } from '../lib/clock'
import { buzz } from '../lib/sound'
import type { InboxNote, PlayerView } from '../lib/types'

const QUICK = ['Merry Christmas! 🎄', 'Nice one! 👏', "You're going down 😈", 'How?! 🤯', 'Cheater! 😂', 'Pass the cookies 🍪']
const MAX = 80

/** Phone: compose a note to one person or everyone (optionally anonymous), and see what you've received. */
export function HolidayNotes({ view, send }: { view: PlayerView; send: (to: string | null, text: string, anonymous: boolean) => Promise<string | null | undefined> }) {
  const [open, setOpen] = useState(false)
  const [to, setTo] = useState<string>('')
  const [text, setText] = useState('')
  const [anon, setAnon] = useState(false)
  const [msg, setMsg] = useState<{ ok: boolean; text: string } | null>(null)
  const [busy, setBusy] = useState(false)
  const [toast, setToast] = useState<InboxNote | null>(null)
  const others = view.players.filter((p) => p.id !== view.you.id)
  const inbox = view.inbox ?? []

  // Pop a toast for notes that arrive after this phone loaded.
  const lastSeen = useRef<number | null>(null)
  useEffect(() => {
    const newest = inbox.length ? inbox[inbox.length - 1] : null
    if (lastSeen.current === null) { lastSeen.current = newest?.id ?? 0; return }
    if (newest && newest.id > lastSeen.current) {
      lastSeen.current = newest.id
      setToast(newest)
      buzz([30, 60, 30])
      const id = setTimeout(() => setToast(null), 6500)
      return () => clearTimeout(id)
    }
  }, [inbox])

  const submit = async (body: string) => {
    if (!body.trim() || busy) return
    const wait = Math.ceil((view.noteCooldownUntil - serverTime()) / 1000)
    if (wait > 0) { setMsg({ ok: false, text: `Wait ${wait}s before the next note.` }); return }
    setBusy(true)
    const err = await send(to || null, body.trim(), anon)
    setBusy(false)
    if (err) setMsg({ ok: false, text: err })
    else {
      setMsg({ ok: true, text: to ? `Sent to ${others.find((p) => p.id === to)?.name ?? 'them'}! 💌` : 'Sent to the TV! 📺' })
      setText('')
    }
  }

  return (
    <>
      {toast && (
        <button type="button" className="note-toast" onClick={() => { setToast(null); setOpen(true) }}>
          {toast.from ? <Avatar id={toast.from.avatar} size={36} /> : <span className="note-toast__anon">🤫</span>}
          <span>
            <strong>{toast.from ? toast.from.name : 'A Secret Santa'}{toast.toAll ? ' (to everyone)' : ''}</strong>
            {toast.text}
          </span>
        </button>
      )}
      <button type="button" className="notes__toggle" aria-label="Holiday Notes" onClick={() => { setOpen(true); setMsg(null) }}>💌</button>
      {open && (
        <div className="sheet" role="dialog" aria-modal="true" aria-label="Holiday Notes">
          <div className="sheet__backdrop" onClick={() => setOpen(false)} />
          <form className="sheet__panel stack" onSubmit={(e) => { e.preventDefault(); void submit(text) }}>
            <header className="sheet__head">
              <h2>💌 Holiday Notes</h2>
              <button type="button" className="key key--ghost key--small" onClick={() => setOpen(false)}>Close</button>
            </header>
            <label className="field">
              <span>To</span>
              <select className="input notes__to" value={to} onChange={(e) => setTo(e.target.value)}>
                <option value="">📺 Everyone (on the TV)</option>
                {others.map((p) => <option key={p.id} value={p.id}>{p.name} (private)</option>)}
              </select>
            </label>
            <div className="chips notes__quick">
              {QUICK.map((q) => <button key={q} type="button" className="chip" onClick={() => void submit(q)}>{q}</button>)}
            </div>
            <textarea className="input" rows={2} maxLength={MAX} placeholder="Or write your own…" value={text} onChange={(e) => setText(e.target.value)} />
            <div className="notes__row">
              <label className="notes__anon"><input type="checkbox" checked={anon} onChange={(e) => setAnon(e.target.checked)} /> 🤫 Send anonymously</label>
              <span className="muted small">{text.length}/{MAX}</span>
            </div>
            {msg && <p className={msg.ok ? 'notes__ok' : 'error'} role="status">{msg.text}</p>}
            <button className="key key--gilt key--block" disabled={!text.trim() || busy}>Send note</button>
            {inbox.length > 0 && (
              <section>
                <h3 className="notes__inboxhead">Your notes</h3>
                <ul className="notes__inbox">
                  {[...inbox].reverse().map((n) => (
                    <li key={`${n.id}`}>
                      {n.from ? <Avatar id={n.from.avatar} size={28} /> : <span>🤫</span>}
                      <span><strong>{n.from?.name ?? 'Secret Santa'}{n.toAll ? ' → all' : ''}:</strong> {n.text}</span>
                    </li>
                  ))}
                </ul>
              </section>
            )}
          </form>
        </div>
      )}
    </>
  )
}
