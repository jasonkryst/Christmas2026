// How each game uses the generic content fields. Keep in sync with the game classes on the server.

export interface FieldSpec { label: string; help?: string }
export interface ContentSpec {
  prompt: FieldSpec
  answer?: FieldSpec
  alternates?: FieldSpec
  note?: FieldSpec
  tags?: FieldSpec
}

export const CONTENT_FIELDS: Record<string, ContentSpec> = {
  'reindeer-quiz': {
    prompt: { label: 'Question', help: 'Or an emoji puzzle like 🔔🔔🔔🛷 (then add the tag "emoji").' },
    answer: { label: 'Correct answer' },
    alternates: { label: 'Wrong answers', help: 'One per line. At least 3; 3 are picked at random.' },
    note: { label: 'Fun fact', help: 'Shown after the answer is revealed. Optional.' },
    tags: { label: 'Tags', help: 'Comma-separated. Use "emoji" for emoji puzzles.' },
  },
  'naughty-or-nice': {
    prompt: { label: '"Most likely to…" prompt', help: 'e.g. "Most likely to sneak a cookie meant for Santa".' },
    tags: { label: 'List', help: 'Type "naughty" or "nice" — it picks the list on the TV.' },
  },
  'fibbing-elves': {
    prompt: { label: 'True fact with a blank', help: 'Write the missing word as ___ (three underscores).' },
    answer: { label: 'The true answer' },
    alternates: { label: 'House fibs', help: 'One per line. Used to pad the options when few people play.' },
    note: { label: 'Extra detail', help: 'Optional, shown at the reveal.' },
  },
  'merry-minds': {
    prompt: { label: 'Category', help: 'e.g. "Name a Christmas cookie".' },
  },
  'cocoa-estimates': {
    prompt: { label: 'Question with a number answer' },
    answer: { label: 'The number', help: 'Digits only, e.g. 364 or 12.5.' },
    note: { label: 'Explanation', help: 'Optional, shown at the reveal.' },
  },
  'sleigh-sort': {
    prompt: { label: 'Sorting rule', help: 'e.g. "Christmas films — oldest first".' },
    alternates: { label: 'Items in the CORRECT order', help: 'One per line, 3 to 6. Players see them shuffled.' },
    answer: { label: 'Labels (optional)', help: 'One per item, separated by |, shown at the reveal. e.g. 1946|1990|2003|2019' },
    note: { label: 'Fun fact', help: 'Optional, shown at the reveal.' },
  },
  'secret-santa': {
    prompt: { label: 'Personal question', help: 'Something everyone can answer about themselves, e.g. "Best present you ever got?"' },
  },
  'odd-elf-out': {
    prompt: { label: 'Word A', help: 'e.g. "Reindeer". Either word may be the odd one.' },
    answer: { label: 'Word B (similar but different)', help: 'e.g. "Moose". Close enough that clues could fit both.' },
  },
  'gift-auction': {
    prompt: { label: 'Hint on the wrapping', help: 'e.g. "It\'s soft and squishy." Reusing a hint for a treasure AND a dud is extra fun.' },
    answer: { label: "What's inside", help: 'e.g. "Grandpa\'s old socks".' },
    note: { label: 'Points value', help: 'Whole number. Negative for duds (e.g. -300 for coal), up to 2000.' },
  },
  'ticker-facts': {
    prompt: { label: 'Fun fact', help: 'Start with an emoji, e.g. "🦌 Reindeer…". Keep it to one sentence.' },
  },
  'ticker-interviews': {
    prompt: { label: 'What they told our reporter', help: 'One or two short lines. Played straight like a news clip.' },
    answer: { label: 'Who is being interviewed', help: 'e.g. "Kevin, 8, home alone in suburban Chicago".' },
    note: { label: 'Film or song', help: 'Optional, shown after the quote, e.g. "Home Alone".' },
  },
  'sketchy-santa': {
    prompt: { label: 'Thing to draw' },
    alternates: { label: 'Other accepted guesses', help: 'One per line, e.g. "Sled" for Sleigh.' },
  },
}
