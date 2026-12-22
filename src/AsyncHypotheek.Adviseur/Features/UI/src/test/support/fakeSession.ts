import { ref } from "vue"
import type { Session } from "@/features/auth/useSession"
import { aSessie, type Sessie } from "./builders"

/** Only what the Dossier stream, the reassign picker and the Nieuw Dossier form need from the session. */
export function aFakeSession(sessie: Partial<Sessie> = {}) {
  const session = {
    sessie: ref(aSessie(sessie)),
    verlopenAantal: 0,
    verlopen() {
      session.verlopenAantal++
    },
  }
  return session as unknown as typeof session & Session
}
