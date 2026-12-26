import type { ConnStatus } from '../lib/hub'
import { useWords } from '../lib/edition'

export function ConnectionPill({ status }: { status: ConnStatus }) {
  const w = useWords()
  if (status === 'connected') return null
  const text = status === 'connecting' ? w('connecting') : 'Reconnecting… hang tight!'
  return <div className="conn" role="status">{text}</div>
}
