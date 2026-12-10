import { afterAll, beforeEach, describe, expect, it } from 'bun:test'
import { createPinia, setActivePinia } from 'pinia'
import { useStreamStore } from '../src/stores/stream'

const originalEventSource = globalThis.EventSource

class FakeEventSource {
  static CLOSED = 2
  static instances: FakeEventSource[] = []
  readyState = 0
  onopen: (() => void) | null = null
  onerror: (() => void) | null = null
  onmessage: ((event: MessageEvent<string>) => void) | null = null
  closed = false

  constructor(public url: string) {
    FakeEventSource.instances.push(this)
  }

  close() {
    this.closed = true
  }
}

describe('stream store', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    FakeEventSource.instances = []
    Object.defineProperty(globalThis, 'EventSource', { value: FakeEventSource, configurable: true, writable: true })
  })

  afterAll(() => {
    Object.defineProperty(globalThis, 'EventSource', { value: originalEventSource, configurable: true, writable: true })
  })

  it('updates state from JSON and retains only the latest 50 events', () => {
    const store = useStreamStore()
    store.connect('/api/events')
    const source = FakeEventSource.instances[0]!
    source.onopen?.()
    for (let i = 0; i < 51; i++) {
      source.onmessage?.(new MessageEvent('message', { data: JSON.stringify({ value: i }), lastEventId: `${i}` }))
    }
    expect(store.status).toBe('connected')
    expect(store.events).toHaveLength(50)
    expect(store.events[0]?.data).toEqual({ value: 50 })
    expect(store.events[0]?.id).toBe('50')
    source.onmessage?.(new MessageEvent('message', { data: 'invalid' }))
    expect(store.error).toContain('not valid JSON')
    expect(store.events).toHaveLength(50)
  })

  it('reports reconnection and closes the old stream when reconnecting or disconnecting', () => {
    const store = useStreamStore()
    store.connect('/api/events')
    const first = FakeEventSource.instances[0]!
    first.onerror?.()
    expect(store.status).toBe('reconnecting')
    store.connect('/api/new-events')
    expect(first.closed).toBe(true)
    expect(first.onmessage).toBeNull()
    const second = FakeEventSource.instances[1]!
    second.readyState = FakeEventSource.CLOSED
    second.onerror?.()
    expect(store.status).toBe('error')
    store.disconnect()
    expect(second.closed).toBe(true)
    expect(store.status).toBe('idle')
  })

  it('rejects an empty URL without opening a stream', () => {
    const store = useStreamStore()
    store.connect(' ')
    expect(store.status).toBe('error')
    expect(FakeEventSource.instances).toHaveLength(0)
  })
})
