import type { ConnStatus } from '../lib/hub'

export function ConnectionPill({ status }: { status: ConnStatus }) {
  if (status === 'connected') return null
  const text = status === 'connecting' ? 'Connecting to the North Pole…' : 'Reconnecting… hang tight!'
  return <div className="conn" role="status">{text}</div>
}
