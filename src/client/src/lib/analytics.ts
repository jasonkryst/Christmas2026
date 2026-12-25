/**
 * Google Analytics 4, switched on by the server's GA_MEASUREMENT_ID env var (GET /api/analytics).
 * Off = nothing loads. On = gtag.js from Google, page views on route changes, and a few party events.
 *
 * Privacy: kids play this. Never send names, room codes, notes or anything typed: paths are
 * scrubbed (/join/ABCD → /join), no user IDs, and Google Signals / ad personalisation are off.
 */
type Params = Record<string, string | number | boolean>

declare global {
  interface Window { dataLayer?: unknown[] }
}

let ready: Promise<boolean> | null = null
// gtag's own queue: calls made before the script arrives are replayed when it loads.
function gtag(..._args: unknown[]) {
  // gtag.js expects the Arguments object itself, not an array.
  // eslint-disable-next-line prefer-rest-params
  ;(window.dataLayer ??= []).push(arguments)
}

/** Room codes and other ids never leave the device. */
export function scrubPath(path: string): string {
  if (path.startsWith('/join/')) return '/join'
  if (path.startsWith('/admin')) return '/admin'
  return path
}

export function initAnalytics(): Promise<boolean> {
  ready ??= fetch('/api/analytics')
    .then((r) => (r.ok ? r.json() : null))
    .then((cfg: { googleMeasurementId?: string | null } | null) => {
      const id = cfg?.googleMeasurementId
      if (!id || !/^G-[A-Z0-9]{4,20}$/.test(id)) return false
      gtag('js', new Date())
      const page = scrubPath(location.pathname)
      gtag('config', id, {
        send_page_view: false, // the router sends them, with scrubbed paths
        // gtag would otherwise attach the real URL (with the room code) to every hit.
        page_location: location.origin + page,
        page_path: page,
        allow_google_signals: false,
        allow_ad_personalization_signals: false,
      })
      const s = document.createElement('script')
      s.async = true
      s.src = `https://www.googletagmanager.com/gtag/js?id=${encodeURIComponent(id)}`
      document.head.appendChild(s)
      return true
    })
    .catch(() => false)
  return ready
}

export function trackPage(path: string) {
  void initAnalytics().then((on) => {
    if (!on) return
    const page = scrubPath(path)
    // 'set' so later events on this page carry the scrubbed URL too.
    gtag('set', { page_path: page, page_location: location.origin + page })
    gtag('event', 'page_view', { page_title: document.title })
  })
}

export function track(name: string, params: Params = {}) {
  void initAnalytics().then((on) => { if (on) gtag('event', name, params) })
}
