import { computed, inject, ref, type InjectionKey } from "vue"
import { ApiError, mePath, refreshPath, type ApiClient } from "@/lib/api"

export interface Sessie {
  subjectId: string
  roles: string[]
  email: string
  name: string
  expiresAt: string
}

export const portaal = "beheer"
export const beheerderRol = "Beheerder"
const refreshVoorVerloopMs = 60_000
// Prevents a tight refresh loop when the server hands out a nearly expired session.
const minimaleWachtMs = 5_000
// setTimeout overflows (and fires at once) beyond 32-bit milliseconds.
const maximaleWachtMs = 2_147_483_647

export interface SessionDeps {
  api: ApiClient
  /** Called when the session is gone and the user must log in again. */
  naarLogin: () => void
  now?: () => number
}

export function createSession({ api, naarLogin, now = Date.now }: SessionDeps) {
  const sessie = ref<Sessie | null>(null)
  const geladen = ref(false)
  let loading: Promise<void> | null = null
  let timer: ReturnType<typeof setTimeout> | null = null

  function stopTimer() {
    if (timer) clearTimeout(timer)
    timer = null
  }

  function set(value: Sessie | null) {
    stopTimer()
    sessie.value = value
    if (!value) return
    const wacht = Math.min(
      Math.max(Date.parse(value.expiresAt) - refreshVoorVerloopMs - now(), minimaleWachtMs),
      maximaleWachtMs,
    )
    timer = setTimeout(() => void refresh(), wacht)
  }

  async function refresh(): Promise<boolean> {
    try {
      set(await api.post<Sessie>(refreshPath))
      return true
    } catch {
      set(null)
      naarLogin()
      return false
    }
  }

  /** Probes GET /auth/me once; the API client refreshes an expired access token itself. */
  function laad(): Promise<void> {
    loading ??= (async () => {
      try {
        set(await api.get<Sessie>(mePath))
      } catch {
        set(null)
      } finally {
        geladen.value = true
      }
    })()
    return loading
  }

  async function login(email: string, password: string): Promise<void> {
    set(await api.post<Sessie>("/auth/login", { email, password, portal: portaal }))
    geladen.value = true
  }

  async function logout(): Promise<void> {
    try {
      await api.post("/auth/logout")
    } catch (error) {
      // The server session may linger, but the user asked to leave: clear locally regardless.
      if (!(error instanceof ApiError)) throw error
    }
    set(null)
    // After a logout the next guard run must probe the server again.
    loading = null
    naarLogin()
  }

  /** Called by the API client when a request ends in an unrecoverable 401. */
  function verlopen() {
    set(null)
    naarLogin()
  }

  return {
    sessie,
    geladen,
    ingelogd: computed(() => sessie.value !== null),
    /** Usability only: the backend (RequireBeheerder) enforces the role. */
    isBeheerder: computed(() => sessie.value?.roles.includes(beheerderRol) ?? false),
    laad,
    login,
    logout,
    refresh,
    verlopen,
  }
}

export type Session = ReturnType<typeof createSession>

export const sessionKey: InjectionKey<Session> = Symbol("session")

export function useSession(): Session {
  const session = inject(sessionKey)
  if (!session) throw new Error("Geen sessie beschikbaar: provide sessionKey in de app.")
  return session
}
