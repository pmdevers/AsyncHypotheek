import type { RouteLocationNormalized, Router } from "vue-router"
import type { Session } from "./useSession"

export const standaardRoute = "/gebruikers"

/** Only same-origin paths are allowed as return target (no open redirect). */
export function veiligeTerug(value: unknown): string {
  return typeof value === "string" &&
    value.startsWith("/") &&
    !value.startsWith("//") &&
    !value.startsWith("/login") &&
    !value.startsWith("/geen-toegang")
    ? value
    : standaardRoute
}

// Usability only: the backend (RequireBeheerder) enforces authentication and the Beheerder role.
export function installAuthGuard(router: Router, session: Session) {
  router.beforeEach(async (to: RouteLocationNormalized) => {
    await session.laad()

    if (to.name === "login") {
      return session.ingelogd.value && session.isBeheerder.value ? veiligeTerug(to.query.terug) : true
    }
    if (!session.ingelogd.value) return { name: "login", query: { terug: to.fullPath } }
    if (to.name === "geen-toegang") return true
    if (!session.isBeheerder.value) return { name: "geen-toegang" }
    return true
  })
}
