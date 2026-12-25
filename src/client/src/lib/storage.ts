// Remember who you are per room, so a locked phone or refresh rejoins the same seat.

const key = (code: string) => `np.player.${code.toUpperCase()}`

export interface SavedPlayer { token: string; name: string; avatar: string }

export const savedPlayer = (code: string): SavedPlayer | null => {
  try { return JSON.parse(localStorage.getItem(key(code)) ?? 'null') } catch { return null }
}
export const savePlayer = (code: string, p: SavedPlayer) => localStorage.setItem(key(code), JSON.stringify(p))
export const forgetPlayer = (code: string) => localStorage.removeItem(key(code))

export const lastProfile = (): { name: string; avatar: string } | null => {
  try { return JSON.parse(localStorage.getItem('np.profile') ?? 'null') } catch { return null }
}
export const saveProfile = (name: string, avatar: string) => localStorage.setItem('np.profile', JSON.stringify({ name, avatar }))

// The TV keeps its host token for the session (refreshing the TV keeps the party).
export interface SavedHost { code: string; hostToken: string }
export const savedHost = (): SavedHost | null => {
  try { return JSON.parse(sessionStorage.getItem('np.host') ?? 'null') } catch { return null }
}
export const saveHost = (h: SavedHost | null) =>
  h ? sessionStorage.setItem('np.host', JSON.stringify(h)) : sessionStorage.removeItem('np.host')
