import type { RouteLocationNormalized, Router } from "vue-router"
import type { Session } from "./useSession"

/** Only same-origin paths are allowed as return target (no open redirect). */
export function veiligeTerug(value: unknown): string {
  return typeof value === "string" && value.startsWith("/") && !value.startsWith("//") && !value.startsWith("/login")
    ? value
    : "/dossiers"
}

// Usability only: the backend enforces authentication.
export function installAuthGuard(router: Router, session: Session) {
  router.beforeEach(async (to: RouteLocationNormalized) => {
    if (to.meta.public && to.name !== "login") return true

    await session.laad()
    if (to.name === "login") {
      return session.ingelogd.value ? veiligeTerug(to.query.terug) : true
    }
    if (!session.ingelogd.value) return { name: "login", query: { terug: to.fullPath } }
    return true
  })
}
