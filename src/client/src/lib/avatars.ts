// Avatar ids come from each edition's "avatars" list (Core/Editions/Data/*.json); this maps them to art + colour.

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
  // Party Night (fox and owl are shared)
  balloon: { emoji: '🎈', label: 'Balloon', color: '#FF6B6B' },
  'party-hat': { emoji: '🥳', label: 'Party hat', color: '#FFD166' },
  cake: { emoji: '🎂', label: 'Cake', color: '#F7A6C1' },
  pizza: { emoji: '🍕', label: 'Pizza', color: '#F4A259' },
  controller: { emoji: '🎮', label: 'Game controller', color: '#6C63FF' },
  dice: { emoji: '🎲', label: 'Dice', color: '#EDEDED' },
  rocket: { emoji: '🚀', label: 'Rocket', color: '#4CC9F0' },
  cat: { emoji: '🐱', label: 'Cat', color: '#F6BD60' },
  dog: { emoji: '🐶', label: 'Dog', color: '#B08968' },
  sloth: { emoji: '🦥', label: 'Sloth', color: '#A68A64' },
  dinosaur: { emoji: '🦖', label: 'Dinosaur', color: '#06D6A0' },
  unicorn: { emoji: '🦄', label: 'Unicorn', color: '#C77DFF' },
}

export const avatarOf = (id: string) => AVATARS[id] ?? AVATARS.star
