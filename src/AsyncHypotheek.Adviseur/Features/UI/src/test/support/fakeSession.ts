import type { Session } from "@/features/auth/useSession"

/** Only what the Dossier stream needs from the session. */
export function aFakeSession() {
  const session = {
    verlopenAantal: 0,
    verlopen() {
      session.verlopenAantal++
    },
  }
  return session as typeof session & Session
}
