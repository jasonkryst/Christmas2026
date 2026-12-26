import { useState } from 'react'
import { Avatar } from '../components/Avatar'
import type { Who } from '../lib/types'
import { Verdict, Waiting, pts } from './shared'
import type { GameUi, HostGameProps, PlayerGameProps } from './types'
import { useWords } from '../lib/edition'

const bucks = (n: number) => `🪙 ${n.toLocaleString()}`
const signed = (n: number) => (n >= 0 ? `+${n.toLocaleString()}` : `−${Math.abs(n).toLocaleString()}`)

interface Saving { player: Who; bucks: number; points: number; gifts: string[] }

function Host({ view, round }: HostGameProps) {
  const w = useWords()
  if (round?.savings) {
    const rows: Saving[] = round.savings
    return (
      <div className="stagecol">
        <h2 className="auction__title">Cashing out leftover bucks 🪙 → ⭐</h2>
        <ol className="estimates">
          {rows.map((r) => (
            <li key={r.player.id}>
              <Avatar id={r.player.avatar} size={40} />
              <span className="grow">{r.player.name}<small className="auction__gifts">{r.gifts.length ? ` · won ${r.gifts.join(', ')}` : ` · no ${w('auctionItems')}`}</small></span>
              <span className="estimates__guess">{bucks(r.bucks)}</span>
              <span className="estimates__pts">{pts(r.points)}</span>
            </li>
          ))}
        </ol>
      </div>
    )
  }
  if (round?.hint == null) return null
  const revealing = view.phase === 'reveal'
  const connected = view.players.filter((p) => p.connected)
  const wallet = new Map<string, number>((round.wallets ?? []).map((w: { id: string; bucks: number }) => [w.id, w.bucks]))
  const good = (round.value ?? 0) > 0
  return (
    <div className="stagecol">
      <p className="counter">Lot <strong>{round.index + 1}</strong> of {round.total}</p>
      <div className="auction">
        <div className={`gift${revealing ? (good ? ' gift--open gift--good' : ' gift--open gift--bad') : ''}`} aria-hidden="true">
          <div className="gift__lid" />
          <div className="gift__box" />
          {revealing && <div className="gift__burst">{good ? '✨' : '💨'}</div>}
        </div>
        <div className="auction__side">
          <div className="tag prompt-tag prompt-tag--compact">“{round.hint}”</div>
          {!revealing && (
            <>
              <p className="counter">Sealed bids: <strong>{round.bid.length}</strong> of {connected.length}</p>
              <ul className="auction__wallets">
                {connected.map((p) => (
                  <li key={p.id} className={round.bid.includes(p.id) ? 'is-in' : ''}>
                    <Avatar id={p.avatar} size={34} /> <span>{p.name}</span> <strong>{bucks(wallet.get(p.id) ?? 0)}</strong>
                  </li>
                ))}
              </ul>
            </>
          )}
          {revealing && (
            <div className="auction__result">
              {round.winner
                ? <p className="auction__winner"><Avatar id={round.winner.player.avatar} size={48} /> <strong>{round.winner.player.name}</strong> won it for {bucks(round.winner.amount)}</p>
                : <p className="auction__winner">{w('auctionNobody')}</p>}
              <p className={`auction__gift ${good ? 'is-good' : 'is-bad'}`}>It's… {round.gift}! <span>{signed(round.value)} pts</span></p>
              {round.bids?.length > 1 && <p className="muted">Bids: {round.bids.map((b: { player: Who; amount: number }) => `${b.player.name} ${b.amount}`).join(' · ')}</p>}
            </div>
          )}
        </div>
      </div>
    </div>
  )
}

function Player(props: PlayerGameProps) {
  return <Inner key={props.round?.index ?? 'end'} {...props} />
}

function Inner({ view, round, act }: PlayerGameProps) {
  const w = useWords()
  const [amount, setAmount] = useState(0)
  if (round?.savings != null) {
    return (
      <div className="stack center">
        <Verdict good>{round.gifts.length ? `You won ${round.gifts.length} ${w(round.gifts.length > 1 ? 'auctionItems' : 'auctionItem')}!` : w('auctionThrifty')}</Verdict>
        <p className="muted">{bucks(round.bucks)} left over</p>
        <p className="phone__score">{pts(round.savings)} savings</p>
      </div>
    )
  }
  if (round?.hint == null) return null
  if (view.phase === 'reveal') {
    return (
      <div className="stack center">
        {round.won
          ? <Verdict good={round.value > 0}>{round.value > 0 ? 'You won it! 🎁' : 'You won… oh no. 🪨'}</Verdict>
          : <Verdict good={false}>{round.winner ? `${round.winner.player.name} won it` : 'Nobody bid'}</Verdict>}
        <p className="auction__gift-phone">Inside: {round.gift}<br /><strong>{signed(round.value)} pts</strong></p>
        <p className="muted">You have {bucks(round.bucks)}</p>
      </div>
    )
  }
  const max = round.bucks as number
  const steps = [0, 50, 100, 250, Math.floor(max / 2), max].filter((v, i, a) => v <= max && a.indexOf(v) === i)
  return (
    <div className="stack">
      <p className="phone-prompt">“{round.hint}”</p>
      <p className="muted small">Lot {round.index + 1} of {round.total}. You have <strong>{bucks(max)}</strong>. Highest secret bid wins; leftovers are worth points at the end.</p>
      {round.myBid != null && <Waiting icon="🤫" title={`Your sealed bid: ${bucks(round.myBid)}`}><p className="muted">You can change it until time's up.</p></Waiting>}
      <div className="auction__amount">{bucks(amount)}</div>
      <input type="range" className="auction__slider" min={0} max={max} step={10} value={Math.min(amount, max)} onChange={(e) => setAmount(Number(e.target.value))} aria-label="Bid amount" />
      <div className="chips">
        {steps.map((v) => <button key={v} type="button" className="chip" onClick={() => setAmount(v)}>{v === max && max > 0 ? 'All in!' : v === 0 ? 'Pass (0)' : v.toLocaleString()}</button>)}
      </div>
      <button className="key key--gilt key--block" onClick={() => act('bid', { amount: Math.min(amount, max) })}>{round.myBid != null ? 'Change my bid' : amount === 0 ? 'Pass on this one' : 'Place sealed bid'}</button>
    </div>
  )
}

export const GiftAuction: GameUi = { Host, Player, music: 0.5 }
