import { useEffect, useState } from 'react'

export type Orientation = 'portrait' | 'landscape'

// Only phones: a sideways tablet or laptop has room for either layout.
const QUERIES: Record<Orientation, string> = {
  portrait: '(orientation: landscape) and (max-height: 520px) and (pointer: coarse)',
  landscape: '(orientation: portrait) and (max-width: 520px) and (pointer: coarse)',
}

/** Asks the player to turn their phone when it's held the wrong way for the current screen. */
export function RotateHint({ want, id }: { want: Orientation; id: string }) {
  const [wrong, setWrong] = useState(() => window.matchMedia(QUERIES[want]).matches)
  const [dismissed, setDismissed] = useState<string | null>(null)
  useEffect(() => {
    const mq = window.matchMedia(QUERIES[want])
    const on = () => setWrong(mq.matches)
    on()
    mq.addEventListener('change', on)
    return () => mq.removeEventListener('change', on)
  }, [want])
  if (!wrong || dismissed === `${id}:${want}`) return null
  return (
    <div className="rotate" role="alertdialog" aria-labelledby="rotate-title">
      <div className={`rotate__phone rotate__phone--${want}`} aria-hidden="true">📱</div>
      <h2 id="rotate-title">{want === 'portrait' ? 'Turn your phone upright' : 'Turn your phone sideways'}</h2>
      <p>{want === 'portrait' ? 'Everything fits better this way up.' : 'This game plays best in landscape.'}</p>
      <button className="key key--ghost key--small" onClick={() => setDismissed(`${id}:${want}`)}>Keep it this way</button>
    </div>
  )
}
