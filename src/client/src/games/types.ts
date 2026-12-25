import type { ComponentType } from 'react'
import type { HostView, PlayerView } from '../lib/types'

export interface HostGameProps {
  view: HostView
  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  round: any
  /** Ask the server for on-demand round data (e.g. "strokes"). */
  query: <T>(what: string) => Promise<T | undefined>
}

export interface PlayerGameProps {
  view: PlayerView
  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  round: any
  /** Send an in-game action to the server. */
  act: (action: string, data?: unknown) => void
}

export interface GameUi {
  Host: ComponentType<HostGameProps>
  Player: ComponentType<PlayerGameProps>
  /** Music level while this game is on screen (0–1). Lower for games needing focus. */
  music?: number
  /** Which way up the phone controller works best (default portrait); phones held wrong get a hint. */
  orientation?: 'portrait' | 'landscape'
}
