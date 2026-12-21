import { apiKey } from "@/features/auth/useApi"
import { createSession, sessionKey } from "@/features/auth/useSession"
import { createApiClient } from "@/lib/api"
import { router } from "@/router"
import type { App } from "vue"

// A lost session sends the user to /login?terug=<path>.
function naarLogin() {
  const current = router.currentRoute.value
  if (current.path === "/login") return
  void router.push({ path: "/login", query: { terug: current.fullPath } })
}

export const api = createApiClient({ onUnauthorized: () => session.verlopen() })
export const session = createSession({ api, naarLogin })

export function provideSession(app: App) {
  app.provide(apiKey, api).provide(sessionKey, session)
}
