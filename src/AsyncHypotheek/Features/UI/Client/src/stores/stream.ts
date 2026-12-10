import { defineStore } from 'pinia'
import { ref, shallowRef } from 'vue'

export interface StreamEvent {
  id: string
  data: unknown
  receivedAt: string
}

export const useStreamStore = defineStore('stream', () => {
  const status = ref<'idle' | 'connecting' | 'connected' | 'reconnecting' | 'error'>('idle')
  const error = ref('')
  const events = shallowRef<StreamEvent[]>([])
  let source: EventSource | undefined

  function disconnect() {
    if (source) {
      source.onopen = null
      source.onmessage = null
      source.onerror = null
      source.close()
    }
    source = undefined
    status.value = 'idle'
  }

  function connect(url: string) {
    disconnect()
    error.value = ''
    if (!url.trim()) {
      status.value = 'error'
      error.value = 'No SSE endpoint is configured.'
      return
    }

    status.value = 'connecting'
    try {
      source = new EventSource(url)
    } catch (cause) {
      status.value = 'error'
      error.value = cause instanceof Error ? cause.message : 'Could not open the event stream.'
      return
    }

    source.onopen = () => {
      status.value = 'connected'
      error.value = ''
    }
    source.onerror = () => {
      status.value = source?.readyState === EventSource.CLOSED ? 'error' : 'reconnecting'
      error.value = status.value === 'error'
        ? 'The event stream closed.'
        : 'Connection lost. The browser will retry.'
    }
    source.onmessage = (event: MessageEvent<string>) => {
      try {
        const data: unknown = JSON.parse(event.data)
        events.value = [{ id: event.lastEventId, data, receivedAt: new Date().toISOString() }, ...events.value].slice(0, 50)
        error.value = ''
      } catch {
        error.value = 'Received an event that is not valid JSON.'
      }
    }
  }

  return { status, error, events, connect, disconnect }
})
