import { afterEach, expect, it, mock } from 'bun:test'
import { request } from '../src/lib/request'

const originalFetch = globalThis.fetch

afterEach(() => {
  globalThis.fetch = originalFetch
})

it('returns successful responses and rejects HTTP failures', async () => {
  globalThis.fetch = mock(async () => new Response('ok', { status: 200 })) as typeof fetch
  expect(await (await request('/api/example')).text()).toBe('ok')
  globalThis.fetch = mock(async () => new Response(null, { status: 503, statusText: 'Unavailable' })) as typeof fetch
  await expect(request('/api/example')).rejects.toThrow('503 Unavailable')
})
