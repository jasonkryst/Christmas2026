import { useEffect, useRef, useState } from 'react'
import { Avatar } from './Avatar'
import type { InboxNote } from '../lib/types'
import { useWords } from '../lib/edition'

const SWIPE_PX = 60 // drag this far (up or sideways) to dismiss

/**
 * The pop-up for a new note or elf whisper. Swipe it up/left/right or tap × to close; it also
 * hides itself. Mid-game a tap only dismisses it (opening the notes sheet would cover the game).
 */
export function NoteToast({ note, playing, onClose, onOpen }: { note: InboxNote; playing: boolean; onClose: () => void; onOpen: () => void }) {
  const [drag, setDrag] = useState<{ x: number; y: number } | null>(null)
  const [leaving, setLeaving] = useState<string | null>(null)
  const start = useRef<{ x: number; y: number; id: number } | null>(null)
  const moved = useRef(false)
  const w = useWords()

  // Auto-hide, quicker mid-game; paused while a finger is on it.
  useEffect(() => {
    if (drag || leaving) return
    const id = setTimeout(onClose, playing ? 4500 : 6500)
    return () => clearTimeout(id)
  }, [note.id, playing, drag, leaving, onClose])

  const flyOut = (transform: string) => { setLeaving(transform); setTimeout(onClose, 180) }

  const onPointerDown = (e: React.PointerEvent) => {
    e.stopPropagation()
    start.current = { x: e.clientX, y: e.clientY, id: e.pointerId }
    moved.current = false
    e.currentTarget.setPointerCapture(e.pointerId)
    setDrag({ x: 0, y: 0 })
  }
  const onPointerMove = (e: React.PointerEvent) => {
    const s = start.current
    if (!s || s.id !== e.pointerId) return
    const x = e.clientX - s.x
    const y = Math.min(0, e.clientY - s.y) // only upward; downward drags stay put
    if (Math.abs(x) > 8 || y < -8) moved.current = true
    setDrag({ x, y })
  }
  const onPointerUp = (e: React.PointerEvent) => {
    e.stopPropagation()
    const d = drag
    start.current = null
    setDrag(null)
    if (!d) return
    if (d.y < -SWIPE_PX) flyOut('translateY(-140%)')
    else if (Math.abs(d.x) > SWIPE_PX) flyOut(`translateX(${d.x > 0 ? 120 : -120}%)`)
    else if (!moved.current) {
      if (playing) onClose()
      else onOpen()
    }
  }

  const style = leaving
    ? { transform: leaving, opacity: 0, transition: 'transform 0.18s ease-in, opacity 0.18s ease-in' }
    : drag
      ? { transform: `translate(${drag.x}px, ${drag.y}px)`, opacity: Math.max(0.3, 1 - (Math.abs(drag.x) + Math.abs(drag.y)) / 250), transition: 'none' }
      : undefined

  return (
    <div
      className={`note-toast${playing ? ' note-toast--compact' : ''}`}
      role="status"
      aria-live="polite"
      style={style}
      onPointerDown={onPointerDown}
      onPointerMove={onPointerMove}
      onPointerUp={onPointerUp}
      onPointerCancel={() => { start.current = null; setDrag(null) }}
    >
      {note.from ? <Avatar id={note.from.avatar} size={playing ? 28 : 36} /> : <span className="note-toast__anon">🤫</span>}
      <span className="note-toast__text">
        <strong>{note.from ? note.from.name : w('anonName')}{note.toAll ? ' (to everyone)' : ''}</strong>
        {note.text}
      </span>
      <button
        type="button"
        className="note-toast__close"
        aria-label="Dismiss"
        onPointerDown={(e) => e.stopPropagation()}
        onPointerUp={(e) => e.stopPropagation()}
        onClick={(e) => { e.stopPropagation(); onClose() }}
      >×</button>
    </div>
  )
}
