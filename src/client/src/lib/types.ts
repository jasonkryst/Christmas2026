// Shapes of the snapshots the server pushes. Mirrors Room.BuildHostView / BuildPlayerView.

export type Stage = 'lobby' | 'roundintro' | 'playing' | 'roundresults' | 'finished'

export interface GameInfo {
  id: string
  name: string
  icon: string
  tagline: string
  howTo: string[]
  minPlayers: number
  approxMinutes: number
}

export interface Who {
  id: string
  name: string
  avatar: string
}

export interface HostPlayer extends Who {
  score: number
  roundPoints: number
  connected: boolean
  isHeadElf: boolean
}

interface CommonView {
  roomCode: string
  /** The party's edition id (see lib/edition.ts). */
  edition: string
  stage: Stage
  version: number
  serverNow: number
  stageEndsAt: number
  pace: 'normal' | 'relaxed'
  doubleFinale: boolean
  /** Superlatives, only once the party is finished. */
  awards: PartyAward[] | null
  /** This is the last game and it scores double. */
  finale: boolean
  roundIndex: number
  game: GameInfo | null
  phase: string | null
  phaseEndsAt: number
}

export interface PartyAward { icon: string; title: string; why: string; player: Who }
export interface NewsItem { id: number; kind: string; text: string; avatar: string | null }
export interface InboxNote { id: number; from: Who | null; text: string; toAll: boolean }

export interface HostView extends CommonView {
  gameId: string
  surprises?: { on: boolean; betsOpen: boolean; betCount: number }
  news: NewsItem[]
  maxPlayers: number
  players: HostPlayer[]
  ranking: string[]
  playlist: GameInfo[]
  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  round: any
}

export interface PlayerSurprises {
  on: boolean
  /** Open on the scores screen between games. */
  bet: { nextGame: string | null; nextIcon: string | null; pick: string | null } | null
  /** Your secret mission, if you have one. */
  mission: string | null
  /** Head Elf only: the mission to judge. */
  judge: { name: string; avatar: string; text: string } | null
}

export interface PlayerView extends CommonView {
  surprises?: PlayerSurprises
  inbox: InboxNote[] | null
  noteCooldownUntil: number
  you: Who & { score: number; rank: number; roundPoints: number; isHeadElf: boolean }
  headElfName: string | null
  playerCount: number
  players: (Who & { connected: boolean })[]
  playlist: string[]
  /** Host only, in the lobby: every game, named for this edition. */
  catalog: LobbyGame[] | null
  /** Host only, in the lobby: which editions they may switch to. */
  editionChoice: EditionChoice | null
  roundCount: number
  spectating: boolean
  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  round: any
}

export interface LobbyGame extends GameInfo {
  /** In this edition's default line-up. */
  recommended: boolean
  /** Set for a game themed for another edition, e.g. "🎄 Christmas". */
  themedFor: string | null
}

export interface EditionChoice {
  current: string
  reason: string
  suggested: string | null
  locked: boolean
  options: { id: string; label: string; emoji: string }[]
}

export interface RoomEvent {
  name: string
  payload: unknown
}

export interface AppConfig {
  hostPinRequired: boolean
  version: string
  maxPlayers: number
  maxNameLength: number
  avatars: string[]
  games: GameInfo[]
  edition: import('./edition').Edition
}
