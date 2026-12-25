// Builds a pretend TV snapshot from a question being edited, so the admin can see it on the
// real TV screen (rendered in a 1920×1080 iframe). Shapes mirror each game's server HostView.

import type { GameInfo, HostView, Who } from '../lib/types'

export interface PreviewDraft { prompt: string; answer: string; alternates: string; note: string; tags: string }
export interface PreviewRequest { game: GameInfo; phase: 'ask' | 'reveal'; draft: PreviewDraft }

const ELVES: Who[] = [
  { id: 'p1', name: 'Grandma June', avatar: 'reindeer' },
  { id: 'p2', name: 'Uncle Rob', avatar: 'snowman' },
  { id: 'p3', name: 'Maya', avatar: 'gingerbread' },
  { id: 'p4', name: 'Leo', avatar: 'penguin' },
  { id: 'p5', name: 'Aunt Sue', avatar: 'fox' },
  { id: 'p6', name: 'Sam', avatar: 'star' },
]

const lines = (s: string) => s.split('\n').map((x) => x.trim()).filter(Boolean)
const tags = (s: string) => s.split(',').map((x) => x.trim()).filter(Boolean)
const or = (s: string, fallback: string) => (s.trim() ? s.trim() : fallback)

/** Games whose answer only shows at the reveal: worth offering both phases. */
export const HAS_REVEAL = new Set(['reindeer-quiz', 'fibbing-elves', 'cocoa-estimates', 'sleigh-sort', 'odd-elf-out', 'gift-auction', 'naughty-or-nice', 'sketchy-santa'])

function round(gameId: string, reveal: boolean, d: PreviewDraft): { phase: string; round: unknown } | null {
  const prompt = or(d.prompt, 'Your question appears here')
  const ids = ELVES.map((e) => e.id)
  switch (gameId) {
    case 'reindeer-quiz': {
      const choices = [or(d.answer, 'Right answer'), ...lines(d.alternates).slice(0, 3)]
      while (choices.length < 4) choices.push(`Wrong answer ${choices.length}`)
      return {
        phase: reveal ? 'reveal' : 'question',
        round: {
          index: 0, total: 7, prompt, isEmoji: tags(d.tags).includes('emoji'), category: tags(d.tags)[0] ?? null,
          choices, answered: ids.slice(0, 3), correct: reveal ? 0 : null, note: reveal ? d.note || null : null,
          results: reveal ? ELVES.map((p, i) => ({ player: p, choice: i % 4, points: i % 4 === 0 ? 820 : 0 })) : null,
        },
      }
    }
    case 'naughty-or-nice':
      return {
        phase: reveal ? 'reveal' : 'vote',
        round: {
          index: 0, total: 5, prompt, theme: tags(d.tags).includes('naughty') ? 'naughty' : 'nice', voted: ids.slice(0, 4),
          tally: reveal ? ELVES.map((p, i) => ({ player: p, votes: Math.max(0, 3 - i), voters: ids.slice(0, Math.max(0, 3 - i)) })) : null,
          winners: reveal ? [ELVES[0].id] : null,
        },
      }
    case 'fibbing-elves': {
      const truth = or(d.answer, 'the truth')
      const fibs = [...lines(d.alternates), 'a reindeer', 'cocoa'].slice(0, 3)
      const opts = [truth, ...fibs].map((text, i) => ({
        id: `o${i}`, text, isTruth: reveal && i === 0, isHouse: reveal && i === 3,
        authors: reveal ? (i === 0 || i === 3 ? [] : [ELVES[i]]) : null,
        pickers: reveal ? [ELVES[(i + 2) % ELVES.length]] : null,
      }))
      return {
        phase: reveal ? 'reveal' : 'pick',
        round: { index: 0, total: 3, prompt, written: ids, picked: ids.slice(0, 3), options: opts, truth: reveal ? truth : null, note: reveal ? d.note || null : null },
      }
    }
    case 'merry-minds':
      return { phase: 'answer', round: { index: 0, total: 4, prompt, answered: ids.slice(0, 2), groups: null } }
    case 'cocoa-estimates': {
      const answer = Number(d.answer) || 0
      return {
        phase: reveal ? 'reveal' : 'guess',
        round: {
          index: 0, total: 4, prompt, guessed: ids.slice(0, 4), answer: reveal ? answer : null, note: reveal ? d.note || null : null,
          results: reveal ? ELVES.slice(0, 4).map((p, i) => ({ player: p, guess: Math.round(answer * (1 + (i - 1.5) / 6)), rank: i + 1, points: [500, 300, 150, 0][i] })) : null,
        },
      }
    }
    case 'sleigh-sort': {
      const items = lines(d.alternates).length ? lines(d.alternates) : ['First item', 'Second item', 'Third item', 'Fourth item']
      const labels = (d.answer || '').split('|').map((x) => x.trim())
      const shuffled = items.map((_, i) => (i * 3 + 1) % items.length)
      const unique = new Set(shuffled).size === items.length ? shuffled : items.map((_, i) => items.length - 1 - i)
      return {
        phase: reveal ? 'reveal' : 'sort',
        round: {
          index: 0, total: 4, prompt, cards: unique.map((t, id) => ({ id, text: items[t] })), locked: ids.slice(0, 2),
          solution: reveal ? items.map((text, k) => ({ text, label: labels[k] ?? '' })) : null, note: reveal ? d.note || null : null,
          results: reveal ? ELVES.slice(0, 4).map((p, i) => ({ player: p, correct: items.length - i, perfect: i === 0, points: 600 - i * 120 })) : null,
        },
      }
    }
    case 'secret-santa':
      return {
        phase: 'guess',
        round: { prompt, promptIndex: 0, promptTotal: 1, written: ids, index: 0, total: 6, text: 'A sample answer someone typed on their phone', guessed: ids.slice(0, 2), guessers: 5, author: null, guesses: null },
      }
    case 'odd-elf-out': {
      const clues = ['jingly', 'sleigh', 'antlers', 'snowy', 'fuzzy', 'north'].map((clue, i) => ({ player: ELVES[i], clue, votes: i === 2 ? 3 : i === 4 ? 1 : 0 }))
      return {
        phase: reveal ? 'reveal' : 'vote',
        round: {
          index: 0, total: 3, clued: ids, voted: ids.slice(0, 3), clues, odd: reveal ? ELVES[2] : null,
          commonWord: reveal ? or(d.prompt, 'Word A') : null, oddWord: reveal ? or(d.answer, 'Word B') : null, escaped: false,
          votes: reveal ? ids.slice(0, 4).map((v) => ({ voter: v, target: 'p3' })) : null,
        },
      }
    }
    case 'gift-auction':
      return {
        phase: reveal ? 'reveal' : 'bid',
        round: {
          index: 0, total: 5, hint: prompt, bid: ids.slice(0, 3), wallets: ELVES.map((p, i) => ({ id: p.id, bucks: 1000 - i * 90 })),
          winner: reveal ? { player: ELVES[1], amount: 340 } : null, gift: reveal ? or(d.answer, 'The gift inside') : null,
          value: reveal ? Number(d.note) || 0 : null, bids: reveal ? ELVES.slice(0, 3).map((p, i) => ({ player: p, amount: 340 - i * 80 })) : null,
        },
      }
    case 'sketchy-santa': {
      const word = or(d.prompt, 'Snowman')
      return {
        phase: reveal ? 'reveal' : 'draw',
        round: {
          turn: 0, turns: 4, artist: ELVES[0], strokeCount: 0, wordLength: reveal ? null : word.length,
          hint: reveal ? null : word.replace(/[^\s]/g, '_'), word: reveal ? word : null,
          solved: reveal ? [{ player: ELVES[1], points: 480 }] : [],
          feed: [{ player: ELVES[2], text: 'a tree?', correct: false }, { player: ELVES[3], text: 'snowball', correct: false }],
          palette: ['#1d1d1d', '#c8102e', '#1f7a3a', '#1e5bb8', '#f2b53a', '#8b4a2b', '#ffffff'],
        },
      }
    }
    default:
      return null
  }
}

/** A full pretend TV snapshot, or null for content types with no TV prompt to preview. */
export function previewView(req: PreviewRequest): HostView | null {
  const now = Date.now()
  const base = {
    roomCode: 'XMAS', gameId: 'preview', version: 1, serverNow: now, pace: 'normal' as const, doubleFinale: false,
    awards: null, finale: false, maxPlayers: 10, ranking: ELVES.map((e) => e.id), playlist: [req.game],
    players: ELVES.map((p, i) => ({ ...p, score: 4200 - i * 550, roundPoints: 0, connected: true, isHeadElf: i === 0 })),
  }
  const r = round(req.game.id, req.phase === 'reveal', req.draft)
  if (!r) return null
  return {
    ...base, stage: 'playing', stageEndsAt: 0, roundIndex: 0, game: req.game, phase: r.phase,
    phaseEndsAt: req.phase === 'reveal' ? 0 : now + 25_000, round: r.round, news: [],
  } as unknown as HostView
}
