// Every sound in the game is synthesised here with the Web Audio API — no audio files,
// nothing to license. Cue names match what the server sends (ctx.Cue("...")).
//
// Browsers only allow audio after a user gesture, so the TV calls unlockAudio() from
// its "Start a party" click.

let ctx: AudioContext | null = null
let master: GainNode | null = null
let sfxBus: GainNode | null = null
let musicBus: GainNode | null = null
let noiseBuffer: AudioBuffer | null = null

const prefs = {
  get sfx() { return localStorage.getItem('np.sfx') !== 'off' },
  get music() { return localStorage.getItem('np.music') === 'on' },
}

export function unlockAudio() {
  if (!ctx) {
    const AC = window.AudioContext ?? (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext
    if (!AC) return
    ctx = new AC()
    master = ctx.createGain()
    master.gain.value = 0.8
    // Gentle compression keeps the 77" surround system from clipping on stacked cues.
    const comp = ctx.createDynamicsCompressor()
    comp.threshold.value = -14
    comp.ratio.value = 4
    master.connect(comp).connect(ctx.destination)
    sfxBus = ctx.createGain()
    sfxBus.connect(master)
    musicBus = ctx.createGain()
    musicBus.gain.value = 0.22
    musicBus.connect(master)
    noiseBuffer = ctx.createBuffer(1, ctx.sampleRate * 2, ctx.sampleRate)
    const d = noiseBuffer.getChannelData(0)
    for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1
  }
  if (ctx.state === 'suspended') void ctx.resume()
  if (prefs.music) startMusic()
}

export const audioReady = () => !!ctx && ctx.state === 'running'

// ---------------------------------------------------------------- primitives

const NOTE: Record<string, number> = { C: -9, 'C#': -8, D: -7, 'D#': -6, E: -5, F: -4, 'F#': -3, G: -2, 'G#': -1, A: 0, 'A#': 1, B: 2 }
export function freq(note: string): number {
  const m = /^([A-G]#?)(\d)$/.exec(note)
  if (!m) return 440
  return 440 * Math.pow(2, (NOTE[m[1]] + (Number(m[2]) - 4) * 12) / 12)
}

function tone(f: number, at: number, dur: number, opts: { type?: OscillatorType; gain?: number; bus?: GainNode | null; attack?: number; glideTo?: number } = {}) {
  if (!ctx) return
  const osc = ctx.createOscillator()
  const g = ctx.createGain()
  osc.type = opts.type ?? 'sine'
  osc.frequency.setValueAtTime(f, at)
  if (opts.glideTo) osc.frequency.exponentialRampToValueAtTime(opts.glideTo, at + dur)
  const peak = opts.gain ?? 0.3
  g.gain.setValueAtTime(0.0001, at)
  g.gain.exponentialRampToValueAtTime(peak, at + (opts.attack ?? 0.01))
  g.gain.exponentialRampToValueAtTime(0.0001, at + dur)
  osc.connect(g).connect(opts.bus ?? sfxBus!)
  osc.start(at)
  osc.stop(at + dur + 0.05)
}

/** A struck bell: inharmonic partials that ring out. */
function bell(f: number, at: number, gain = 0.25, bus?: GainNode | null) {
  ;[1, 2.76, 5.4, 8.93].forEach((ratio, i) =>
    tone(f * ratio, at, 1.6 / (i + 1), { gain: gain / (i * 1.6 + 1), bus }))
}

function noise(at: number, dur: number, opts: { gain?: number; freq?: number; q?: number; type?: BiquadFilterType; sweepTo?: number } = {}) {
  if (!ctx || !noiseBuffer) return
  const src = ctx.createBufferSource()
  src.buffer = noiseBuffer
  const filter = ctx.createBiquadFilter()
  filter.type = opts.type ?? 'bandpass'
  filter.frequency.setValueAtTime(opts.freq ?? 6000, at)
  if (opts.sweepTo) filter.frequency.exponentialRampToValueAtTime(opts.sweepTo, at + dur)
  filter.Q.value = opts.q ?? 1
  const g = ctx.createGain()
  g.gain.setValueAtTime(0.0001, at)
  g.gain.exponentialRampToValueAtTime(opts.gain ?? 0.2, at + 0.01)
  g.gain.exponentialRampToValueAtTime(0.0001, at + dur)
  src.connect(filter).connect(g).connect(sfxBus!)
  src.start(at, Math.random())
  src.stop(at + dur + 0.05)
}

/** Sleigh bells: quick shimmering jingles. */
function sleighBells(at: number, shakes = 6, spacing = 0.11) {
  for (let i = 0; i < shakes; i++) {
    const t = at + i * spacing + Math.random() * 0.02
    noise(t, 0.12, { freq: 7000 + Math.random() * 2000, q: 8, gain: 0.12 })
    tone(5200 + Math.random() * 800, t, 0.09, { gain: 0.04, type: 'triangle' })
  }
}

// ---------------------------------------------------------------- cues

const cues: Record<string, (t: number) => void> = {
  intro: (t) => {
    sleighBells(t, 8)
    ;['C5', 'E5', 'G5', 'C6'].forEach((n, i) => bell(freq(n), t + 0.15 + i * 0.12, 0.18))
  },
  question: (t) => { bell(freq('G5'), t, 0.22); bell(freq('C6'), t + 0.1, 0.16) },
  lock: (t) => tone(880, t, 0.08, { type: 'triangle', gain: 0.15, glideTo: 1320 }),
  whoosh: (t) => noise(t, 0.5, { freq: 400, sweepTo: 4000, q: 2, gain: 0.18 }),
  reveal: (t) => {
    noise(t, 0.35, { freq: 600, sweepTo: 5000, q: 2, gain: 0.12 })
    ;['E5', 'G5', 'C6'].forEach((n, i) => bell(freq(n), t + 0.25 + i * 0.07, 0.18))
  },
  correct: (t) => { tone(freq('E6'), t, 0.18, { type: 'triangle', gain: 0.2 }); tone(freq('A6'), t + 0.09, 0.3, { type: 'triangle', gain: 0.2 }) },
  wrong: (t) => tone(220, t, 0.35, { type: 'sawtooth', gain: 0.08, glideTo: 150 }),
  drumroll: (t) => {
    for (let i = 0; i < 18; i++) noise(t + i * 0.055, 0.08, { freq: 180, q: 0.8, gain: 0.06 + i * 0.008, type: 'lowpass' })
    noise(t + 1.0, 1.2, { freq: 9000, q: 0.5, gain: 0.16, type: 'highpass' })
    bell(freq('C6'), t + 1.0, 0.2)
  },
  results: (t) => {
    ;[['C5', 0], ['E5', 0.12], ['G5', 0.24], ['C6', 0.36], ['G5', 0.6], ['C6', 0.72]].forEach(([n, d]) =>
      tone(freq(n as string), t + (d as number), 0.35, { type: 'square', gain: 0.07 }))
    sleighBells(t + 0.3, 5)
  },
  fanfare: (t) => {
    ;[['G4', 0], ['C5', 0.15], ['E5', 0.3], ['G5', 0.45]].forEach(([n, d]) =>
      tone(freq(n as string), t + (d as number), 0.5, { type: 'sawtooth', gain: 0.06 }))
  },
  finale: (t) => {
    const chords = [['C5', 'E5', 'G5'], ['F5', 'A5', 'C6'], ['G5', 'B5', 'D6'], ['C5', 'E5', 'G5', 'C6']]
    chords.forEach((c, i) => c.forEach((n) => tone(freq(n), t + i * 0.42, i === 3 ? 1.8 : 0.45, { type: 'sawtooth', gain: 0.045 })))
    sleighBells(t, 16, 0.12)
    for (let i = 0; i < 6; i++) bell(freq(['C6', 'E6', 'G6'][i % 3]), t + 1.3 + i * 0.12, 0.12)
  },
  countdown: (t) => [0, 1, 2].forEach((i) => tone(660, t + i * 1, 0.15, { type: 'square', gain: 0.08 })),
  go: (t) => tone(1320, t, 0.4, { type: 'square', gain: 0.1 }),
  tick: (t) => tone(1500, t, 0.03, { type: 'square', gain: 0.04 }),
  sun: (t) => {
    ;['C5', 'E5', 'G5', 'B5'].forEach((n, i) => tone(freq(n), t + i * 0.04, 0.9, { type: 'triangle', gain: 0.1 }))
    noise(t, 0.6, { freq: 1200, sweepTo: 300, q: 1, gain: 0.08 })
  },
  unsun: (t) => tone(freq('C6'), t, 0.2, { type: 'triangle', gain: 0.08, glideTo: freq('C5') }),
  melt: (t) => noise(t, 0.18, { freq: 3000, sweepTo: 800, q: 4, gain: 0.05 }),
  pop: (t) => tone(500, t, 0.06, { gain: 0.15, glideTo: 900 }),
  join: (t) => { bell(freq('E6'), t, 0.14); sleighBells(t, 3) },
}

let lastPlayed: Record<string, number> = {}
export function playCue(name: string) {
  if (!ctx || !prefs.sfx || ctx.state !== 'running') return
  // Some cues (lock, melt) can arrive in bursts; don't machine-gun them.
  const now = ctx.currentTime
  const minGap = name === 'melt' ? 0.25 : name === 'lock' ? 0.08 : 0.03
  if (now - (lastPlayed[name] ?? -1) < minGap) return
  lastPlayed[name] = now
  cues[name]?.(now + 0.01)
}

export function setSfxEnabled(on: boolean) { localStorage.setItem('np.sfx', on ? 'on' : 'off') }
export const sfxEnabled = () => prefs.sfx

// ---------------------------------------------------------------- music box

// Public-domain carols, as [note, beats]. "-" is a rest.
type Score = { bpm: number; notes: [string, number][] }
const CHRISTMAS_SONGS: Score[] = [
  { // Jingle Bells (chorus)
    bpm: 150,
    notes: [
      ['E4', 1], ['E4', 1], ['E4', 2], ['E4', 1], ['E4', 1], ['E4', 2], ['E4', 1], ['G4', 1], ['C4', 1.5], ['D4', 0.5], ['E4', 4],
      ['F4', 1], ['F4', 1], ['F4', 1.5], ['F4', 0.5], ['F4', 1], ['E4', 1], ['E4', 1], ['E4', 0.5], ['E4', 0.5],
      ['E4', 1], ['D4', 1], ['D4', 1], ['E4', 1], ['D4', 2], ['G4', 2],
      ['E4', 1], ['E4', 1], ['E4', 2], ['E4', 1], ['E4', 1], ['E4', 2], ['E4', 1], ['G4', 1], ['C4', 1.5], ['D4', 0.5], ['E4', 4],
      ['F4', 1], ['F4', 1], ['F4', 1.5], ['F4', 0.5], ['F4', 1], ['E4', 1], ['E4', 1], ['E4', 0.5], ['E4', 0.5],
      ['G4', 1], ['G4', 1], ['F4', 1], ['D4', 1], ['C4', 4], ['-', 2],
    ],
  },
  { // Deck the Halls
    bpm: 132,
    notes: [
      ['G4', 1.5], ['F4', 0.5], ['E4', 1], ['D4', 1], ['C4', 1], ['D4', 1], ['E4', 1], ['C4', 1],
      ['D4', 0.5], ['E4', 0.5], ['F4', 0.5], ['D4', 0.5], ['E4', 1.5], ['D4', 0.5], ['C4', 1], ['B3', 1], ['C4', 2],
      ['G4', 1.5], ['F4', 0.5], ['E4', 1], ['D4', 1], ['C4', 1], ['D4', 1], ['E4', 1], ['C4', 1],
      ['D4', 0.5], ['E4', 0.5], ['F4', 0.5], ['D4', 0.5], ['E4', 1.5], ['D4', 0.5], ['C4', 1], ['B3', 1], ['C4', 2], ['-', 2],
    ],
  },
  { // We Wish You a Merry Christmas
    bpm: 150,
    notes: [
      ['D4', 1], ['G4', 1], ['G4', 0.5], ['A4', 0.5], ['G4', 0.5], ['F#4', 0.5], ['E4', 1], ['C4', 1], ['E4', 1],
      ['A4', 1], ['A4', 0.5], ['B4', 0.5], ['A4', 0.5], ['G4', 0.5], ['F#4', 1], ['D4', 1], ['D4', 1],
      ['B4', 1], ['B4', 0.5], ['C5', 0.5], ['B4', 0.5], ['A4', 0.5], ['G4', 1], ['E4', 1], ['D4', 0.5], ['D4', 0.5],
      ['E4', 1], ['A4', 1], ['F#4', 1], ['G4', 2], ['-', 2],
    ],
  },
]

/** Year-round tunes (public domain) for editions without their own. */
const PARTY_SONGS: Score[] = [
  { // Ode to Joy
    bpm: 132,
    notes: [
      ['E4', 1], ['E4', 1], ['F4', 1], ['G4', 1], ['G4', 1], ['F4', 1], ['E4', 1], ['D4', 1],
      ['C4', 1], ['C4', 1], ['D4', 1], ['E4', 1], ['E4', 1.5], ['D4', 0.5], ['D4', 2],
      ['E4', 1], ['E4', 1], ['F4', 1], ['G4', 1], ['G4', 1], ['F4', 1], ['E4', 1], ['D4', 1],
      ['C4', 1], ['C4', 1], ['D4', 1], ['E4', 1], ['D4', 1.5], ['C4', 0.5], ['C4', 2], ['-', 2],
    ],
  },
  { // Twinkle, Twinkle, Little Star
    bpm: 120,
    notes: [
      ['C4', 1], ['C4', 1], ['G4', 1], ['G4', 1], ['A4', 1], ['A4', 1], ['G4', 2],
      ['F4', 1], ['F4', 1], ['E4', 1], ['E4', 1], ['D4', 1], ['D4', 1], ['C4', 2],
      ['G4', 1], ['G4', 1], ['F4', 1], ['F4', 1], ['E4', 1], ['E4', 1], ['D4', 2],
      ['G4', 1], ['G4', 1], ['F4', 1], ['F4', 1], ['E4', 1], ['E4', 1], ['D4', 2],
      ['C4', 1], ['C4', 1], ['G4', 1], ['G4', 1], ['A4', 1], ['A4', 1], ['G4', 2],
      ['F4', 1], ['F4', 1], ['E4', 1], ['E4', 1], ['D4', 1], ['D4', 1], ['C4', 2], ['-', 2],
    ],
  },
]

let SONGS: Score[] = CHRISTMAS_SONGS

/** Picks the music-box tunes for the party's edition (takes effect at the next song). */
export function setMusicEdition(id: string) {
  const next = id === 'christmas' ? CHRISTMAS_SONGS : PARTY_SONGS
  if (next === SONGS) return
  SONGS = next
  songIndex = 0
  noteIndex = 0
}

let musicTimer: ReturnType<typeof setInterval> | null = null
let songIndex = 0
let noteIndex = 0
let nextNoteAt = 0

function scheduleMusic() {
  if (!ctx) return
  const song = SONGS[songIndex]
  const beat = 60 / song.bpm
  while (nextNoteAt < ctx.currentTime + 0.3) {
    const [n, beats] = song.notes[noteIndex]
    const dur = beats * beat
    if (n !== '-') {
      const f = freq(n) * 2 // music box sits an octave up
      tone(f, nextNoteAt, Math.max(0.25, dur * 1.6), { type: 'sine', gain: 0.22, bus: musicBus })
      tone(f * 2, nextNoteAt, Math.max(0.15, dur), { type: 'triangle', gain: 0.05, bus: musicBus })
      if (noteIndex % 4 === 0) tone(freq(n) / 2, nextNoteAt, dur * 1.5, { type: 'triangle', gain: 0.12, bus: musicBus })
    }
    nextNoteAt += dur
    noteIndex++
    if (noteIndex >= song.notes.length) {
      noteIndex = 0
      songIndex = (songIndex + 1) % SONGS.length
      nextNoteAt += beat * 2
      return
    }
  }
}

export function startMusic() {
  localStorage.setItem('np.music', 'on')
  if (!ctx || musicTimer) return
  nextNoteAt = ctx.currentTime + 0.2
  musicTimer = setInterval(scheduleMusic, 100)
}

export function stopMusic() {
  localStorage.setItem('np.music', 'off')
  if (musicTimer) clearInterval(musicTimer)
  musicTimer = null
}

export const musicEnabled = () => prefs.music

/** Duck the music under game moments that need focus (drawing, quiz). */
export function setMusicLevel(level: number) {
  if (!ctx || !musicBus) return
  musicBus.gain.setTargetAtTime(0.22 * level, ctx.currentTime, 0.4)
}

// ---------------------------------------------------------------- phones

/** Haptic tap on phones that support it (Android). Silently ignored elsewhere. */
export function buzz(pattern: number | number[] = 15) {
  try { navigator.vibrate?.(pattern) } catch { /* not supported */ }
}

// Reset per-cue throttling when the tab is hidden for a while.
document.addEventListener('visibilitychange', () => { lastPlayed = {} })
