// Minimal pub/sub for ephemeral host events (drawing strokes) that bypass React state.
type Handler = (payload: unknown) => void
const handlers = new Map<string, Set<Handler>>()

export function on(name: string, h: Handler) {
  if (!handlers.has(name)) handlers.set(name, new Set())
  handlers.get(name)!.add(h)
  return () => { handlers.get(name)?.delete(h) }
}
export function emit(name: string, payload: unknown) {
  handlers.get(name)?.forEach((h) => h(payload))
}
