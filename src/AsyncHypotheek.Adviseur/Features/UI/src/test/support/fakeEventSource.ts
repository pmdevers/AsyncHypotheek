type Listener = (event: MessageEvent | Event) => void

export class FakeEventSource {
  static instances: FakeEventSource[] = []
  static reset() {
    FakeEventSource.instances = []
  }
  static get last(): FakeEventSource {
    return FakeEventSource.instances[FakeEventSource.instances.length - 1]!
  }

  readyState = 0
  onopen: Listener | null = null
  onmessage: Listener | null = null
  onerror: Listener | null = null
  closed = false
  private listeners = new Map<string, Listener[]>()

  constructor(readonly url: string) {
    FakeEventSource.instances.push(this)
  }

  addEventListener(type: string, listener: Listener) {
    this.listeners.set(type, [...(this.listeners.get(type) ?? []), listener])
  }

  removeEventListener(type: string, listener: Listener) {
    this.listeners.set(type, (this.listeners.get(type) ?? []).filter((l) => l !== listener))
  }

  open() {
    this.readyState = 1
    this.dispatch("open", new Event("open"), this.onopen)
  }

  message(data: unknown, type = "message") {
    const event = new MessageEvent(type, { data: typeof data === "string" ? data : JSON.stringify(data) })
    this.dispatch(type, event, type === "message" ? this.onmessage : null)
  }

  error() {
    this.dispatch("error", new Event("error"), this.onerror)
  }

  close() {
    this.readyState = 2
    this.closed = true
  }

  private dispatch(type: string, event: Event, handler: Listener | null) {
    handler?.(event)
    for (const listener of this.listeners.get(type) ?? []) listener(event)
  }
}

export const fakeEventSourceFactory = (url: string) => new FakeEventSource(url) as unknown as EventSource
