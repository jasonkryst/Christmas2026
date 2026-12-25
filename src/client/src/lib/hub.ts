import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr'
import { useCallback, useEffect, useRef, useState } from 'react'
import { syncClock } from './clock'
import type { RoomEvent } from './types'

export type ConnStatus = 'connecting' | 'connected' | 'reconnecting' | 'disconnected'

export interface JoinReply<V> {
  ok: boolean
  error?: string
  view?: V
  [extra: string]: unknown
}

interface Options<V> {
  /** Connect only when true (e.g. after the player has typed their name). */
  enabled: boolean
  /** Changing this reconnects from scratch. */
  key: string
  /** Called after every (re)connect to (re)join the room. */
  join: (conn: HubConnection) => Promise<JoinReply<V>>
  onEvents?: (events: RoomEvent[]) => void
  onKicked?: () => void
}

/**
 * One resilient SignalR connection to a room. Phones sleep, Wi-Fi drops, TVs get
 * refreshed: this reconnects forever and re-joins each time, and the server simply
 * sends the latest snapshot — so the UI is always a pure function of `view`.
 */
export function useRoomHub<V extends { serverNow: number; version: number }>(opts: Options<V>) {
  const [view, setView] = useState<V | null>(null)
  const [status, setStatus] = useState<ConnStatus>('connecting')
  const [error, setError] = useState<string | null>(null)
  const connRef = useRef<HubConnection | null>(null)
  const optsRef = useRef(opts)
  optsRef.current = opts

  useEffect(() => {
    if (!opts.enabled) return
    let disposed = false
    let retryTimer: ReturnType<typeof setTimeout> | undefined
    let latest = -1

    const conn = new HubConnectionBuilder()
      .withUrl('/hub')
      .withAutomaticReconnect({ nextRetryDelayInMilliseconds: (ctx) => Math.min(500 + ctx.previousRetryCount * 1000, 4000) })
      .configureLogging(LogLevel.Warning)
      .build()
    conn.serverTimeoutInMilliseconds = 30_000
    conn.keepAliveIntervalInMilliseconds = 10_000
    connRef.current = conn

    const apply = (v: V) => {
      syncClock(v.serverNow)
      if (v.version < latest) return
      latest = v.version
      setView(v)
    }

    conn.on('state', apply)
    conn.on('events', (events: RoomEvent[]) => optsRef.current.onEvents?.(events))
    conn.on('kicked', () => optsRef.current.onKicked?.())

    const join = async () => {
      try {
        const reply = await optsRef.current.join(conn)
        if (!reply.ok) { setError(reply.error ?? 'Could not join.'); return }
        setError(null)
        latest = -1
        if (reply.view) apply(reply.view)
      } catch (e) {
        setError(e instanceof Error ? e.message : 'Could not join.')
      }
    }

    const scheduleStart = () => {
      clearTimeout(retryTimer)
      retryTimer = setTimeout(() => { if (!disposed && conn.state === HubConnectionState.Disconnected) void start() }, 2000)
    }

    const start = async () => {
      try {
        setStatus('connecting')
        await conn.start()
        if (disposed) return
        setStatus('connected')
        await join()
      } catch {
        if (disposed) return
        setStatus('disconnected')
        scheduleStart()
      }
    }

    conn.onreconnecting(() => setStatus('reconnecting'))
    conn.onreconnected(async () => { setStatus('connected'); await join() })
    conn.onclose(() => { if (!disposed) { setStatus('disconnected'); scheduleStart() } })

    // Phones suspend background tabs; reconnect the moment we're visible again.
    const onVisible = () => {
      if (document.visibilityState === 'visible' && conn.state === HubConnectionState.Disconnected) void start()
    }
    document.addEventListener('visibilitychange', onVisible)
    void start()

    return () => {
      disposed = true
      clearTimeout(retryTimer)
      document.removeEventListener('visibilitychange', onVisible)
      void conn.stop()
      connRef.current = null
    }
  }, [opts.enabled, opts.key])

  const invoke = useCallback(async <T = unknown>(method: string, ...args: unknown[]): Promise<T | undefined> => {
    const c = connRef.current
    if (!c || c.state !== HubConnectionState.Connected) return undefined
    return c.invoke<T>(method, ...args)
  }, [])

  const send = useCallback((method: string, ...args: unknown[]) => {
    const c = connRef.current
    if (c && c.state === HubConnectionState.Connected) void c.send(method, ...args)
  }, [])

  return { view, status, error, invoke, send }
}
