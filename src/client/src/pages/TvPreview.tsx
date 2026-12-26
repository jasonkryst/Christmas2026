import { useEffect, useState } from 'react'
import { previewView, type PreviewRequest } from '../admin/preview'
import { HostStage } from '../host/HostStage'
import type { HostView } from '../lib/types'
import { useEdition } from '../lib/edition'

/**
 * The real TV screen showing a pretend round, for the admin's "Preview on TV". The admin page
 * puts this in an iframe sized like the TV and posts the question being edited.
 */
export function TvPreview() {
  const [view, setView] = useState<HostView | null>(null)
  useEffect(() => {
    const onMessage = (e: MessageEvent) => {
      if (e.origin !== window.location.origin || e.data?.type !== 'np-preview') return
      const req = e.data.request as PreviewRequest
      // Preview in the item's first edition (items for every edition preview as Christmas).
      const edition = (req as { draft?: { editions?: string[] } }).draft?.editions?.[0] ?? 'christmas'
      const v = previewView(req)
      setView(v ? { ...v, edition } : null)
    }
    window.addEventListener('message', onMessage)
    window.parent.postMessage({ type: 'np-preview-ready' }, window.location.origin)
    return () => window.removeEventListener('message', onMessage)
  }, [])
  const edition = useEdition(view?.edition ?? null)
  if (!view || !edition) return <div className="tv" />
  return <HostStage view={view} query={async () => undefined} onNext={() => {}} onLeave={() => {}} />
}
