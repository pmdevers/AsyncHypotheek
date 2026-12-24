export interface RecordedRequest {
  url: string
  method: string
  headers: Headers
  body: string | null
}

type Responder = Response | ((request: RecordedRequest) => Response | Promise<Response>)

/** Queue-based fetch fake: responses are matched by "METHOD /path" and consumed in order. */
export function createFakeFetch() {
  const routes = new Map<string, Responder[]>()
  const calls: RecordedRequest[] = []

  const fakeFetch = (async (input: RequestInfo | URL, init?: RequestInit) => {
    const request: RecordedRequest = {
      url: String(input),
      method: init?.method ?? "GET",
      headers: new Headers(init?.headers),
      body: typeof init?.body === "string" ? init.body : null,
    }
    calls.push(request)
    const key = `${request.method} ${request.url}`
    const queue = routes.get(key)
    const next = queue && (queue.length > 1 ? queue.shift() : queue[0])
    if (!next) throw new Error(`Geen response voorbereid voor ${key}`)
    return typeof next === "function" ? next(request) : next.clone()
  }) as typeof fetch

  return {
    fetch: fakeFetch,
    calls,
    /** The last response repeats once the queue holds a single entry. */
    on(method: string, url: string, ...responses: Responder[]) {
      routes.set(`${method} ${url}`, responses)
    },
    count(method: string, url: string) {
      return calls.filter((c) => c.method === method && c.url === url).length
    },
  }
}

export const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { "Content-Type": "application/json" } })
export const text = (body: string, status = 200) => new Response(body, { status })
export const noContent = () => new Response(null, { status: 204 })
export const apiFout = (code: string, status: number) => json({ code, message: code }, status)
