import { createApiClient } from "@/lib/api"
import { router } from "@/router"

// Shared client: a lost session sends the user to /login?terug=<path>.
export const api = createApiClient({
  onUnauthorized: () => {
    const current = router.currentRoute.value
    if (current.path === "/login") return
    void router.push({ path: "/login", query: { terug: current.fullPath } })
  },
})
