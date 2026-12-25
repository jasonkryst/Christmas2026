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

// A random id that stays on this phone across parties, so the Hall of Fame can show "your record".
export const profileId = (): string => {
  let id = localStorage.getItem('np.profileId')
  if (!id || !/^[0-9a-f-]{36}$/i.test(id)) {
    const b = crypto.getRandomValues(new Uint8Array(16))
    b[6] = (b[6] & 0x0f) | 0x40
    b[8] = (b[8] & 0x3f) | 0x80
    const h = [...b].map((x) => x.toString(16).padStart(2, '0')).join('')
    id = `${h.slice(0, 8)}-${h.slice(8, 12)}-${h.slice(12, 16)}-${h.slice(16, 20)}-${h.slice(20)}`
    localStorage.setItem('np.profileId', id)
  }
  return id
}

// The TV keeps its host token for the session (refreshing the TV keeps the party).
export interface SavedHost { code: string; hostToken: string }
export const savedHost = (): SavedHost | null => {
  try { return JSON.parse(sessionStorage.getItem('np.host') ?? 'null') } catch { return null }
}
export const saveHost = (h: SavedHost | null) =>
  h ? sessionStorage.setItem('np.host', JSON.stringify(h)) : sessionStorage.removeItem('np.host')
