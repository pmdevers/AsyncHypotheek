export type FetchLike = typeof fetch

export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly code: string | null,
    message?: string,
    /** Seconds from the Retry-After header, when present. */
    readonly retryAfter: number | null = null,
  ) {
    super(message ?? code ?? `HTTP ${status}`)
    this.name = "ApiError"
  }
}

export interface ApiClientOptions {
  fetch?: FetchLike
  /** Called once when the session is gone (refresh failed or retry still 401). */
  onUnauthorized?: () => void
}

export interface ApiClient {
  get<T>(path: string, init?: RequestInit): Promise<T>
  post<T>(path: string, body?: unknown, init?: RequestInit): Promise<T>
  put<T>(path: string, body?: unknown, init?: RequestInit): Promise<T>
  delete<T>(path: string, init?: RequestInit): Promise<T>
}

export const antiforgeryPath = "/auth/antiforgery/token"
export const refreshPath = "/auth/refresh"
export const mePath = "/auth/me"
const antiforgeryHeader = "X-XSRF-TOKEN"
const antiforgeryInvalid = "antiforgery_ongeldig"
// Auth calls whose 401 is a real answer, not an expired session.
const noRefreshPaths = ["/auth/login", refreshPath]

export function createApiClient(options: ApiClientOptions = {}): ApiClient {
  const doFetch: FetchLike = options.fetch ?? ((...args) => globalThis.fetch(...args))
  let token: string | null = null
  let tokenRequest: Promise<string> | null = null
  let refreshing: Promise<boolean> | null = null

  function antiforgeryToken(): Promise<string> {
    if (token) return Promise.resolve(token)
    tokenRequest ??= (async () => {
      try {
        const response = await doFetch(antiforgeryPath, { credentials: "same-origin" })
        if (!response.ok) throw await toApiError(response)
        token = (await response.text()).trim()
        return token
      } finally {
        tokenRequest = null
      }
    })()
    return tokenRequest
  }

  async function send(method: string, path: string, body: unknown, init?: RequestInit): Promise<Response> {
    const headers = new Headers(init?.headers)
    if (body !== undefined) headers.set("Content-Type", "application/json")
    if (method !== "GET") headers.set(antiforgeryHeader, await antiforgeryToken())
    return doFetch(path, {
      ...init,
      method,
      headers,
      credentials: "same-origin",
      body: body === undefined ? undefined : JSON.stringify(body),
    })
  }

  function refresh(): Promise<boolean> {
    refreshing ??= (async () => {
      try {
        const response = await send("POST", refreshPath, undefined)
        return response.ok
      } catch {
        return false
      } finally {
        refreshing = null
      }
    })()
    return refreshing
  }

  async function request<T>(method: string, path: string, body?: unknown, init?: RequestInit): Promise<T> {
    let response = await send(method, path, body, init)

    // The antiforgery token can go stale (cookie rotated): fetch a new one once.
    if (method !== "GET" && response.status === 400 && (await errorCode(response)) === antiforgeryInvalid) {
      token = null
      response = await send(method, path, body, init)
    }

    if (response.status === 401 && !noRefreshPaths.includes(path)) {
      if (await refresh()) response = await send(method, path, body, init)
      // /auth/me is the session probe: its caller decides where to go.
      if (response.status === 401 && path !== mePath) options.onUnauthorized?.()
    }

    if (!response.ok) throw await toApiError(response)
    if (response.status === 204) return undefined as T
    const text = await response.text()
    return (text ? JSON.parse(text) : undefined) as T
  }

  return {
    get: (path, init) => request("GET", path, undefined, init),
    post: (path, body, init) => request("POST", path, body, init),
    put: (path, body, init) => request("PUT", path, body, init),
    delete: (path, init) => request("DELETE", path, undefined, init),
  }
}

async function errorCode(response: Response): Promise<string | null> {
  try {
    const data = (await response.clone().json()) as { code?: unknown }
    return typeof data.code === "string" ? data.code : null
  } catch {
    return null
  }
}

async function toApiError(response: Response): Promise<ApiError> {
  const header = Number(response.headers.get("Retry-After"))
  return new ApiError(response.status, await errorCode(response), undefined, header > 0 ? header : null)
}
