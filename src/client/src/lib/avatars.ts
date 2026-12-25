// Avatar ids come from the server (Core/Players/Avatars.cs); this maps them to art + colour.

export const AVATARS: Record<string, { emoji: string; label: string; color: string }> = {
  reindeer: { emoji: '🦌', label: 'Reindeer', color: '#C42B3A' },
  snowman: { emoji: '⛄', label: 'Snowman', color: '#8FD3F4' },
  gingerbread: { emoji: '🍪', label: 'Gingerbread', color: '#C98B4B' },
  penguin: { emoji: '🐧', label: 'Penguin', color: '#3A6EA5' },
  'polar-bear': { emoji: '🐻‍❄️', label: 'Polar bear', color: '#EAF6FF' },
  elf: { emoji: '🧝', label: 'Elf', color: '#3FA34D' },
  santa: { emoji: '🎅', label: 'Santa', color: '#E04A4A' },
  owl: { emoji: '🦉', label: 'Owl', color: '#9B7653' },
  fox: { emoji: '🦊', label: 'Fox', color: '#F08A24' },
  moose: { emoji: '🫎', label: 'Moose', color: '#7A5230' },
  cookie: { emoji: '🥛', label: 'Milk', color: '#F3E2C3' },
  star: { emoji: '⭐', label: 'Star', color: '#F2B53A' },
  tree: { emoji: '🎄', label: 'Tree', color: '#2E8B57' },
  present: { emoji: '🎁', label: 'Present', color: '#B65FCF' },
}

export const avatarOf = (id: string) => AVATARS[id] ?? AVATARS.star
