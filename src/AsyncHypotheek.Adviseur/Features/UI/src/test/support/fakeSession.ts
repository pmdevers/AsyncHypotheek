import { ref } from "vue"
import type { Session } from "@/features/auth/useSession"
import { aSessie } from "./builders"

/** Only what the Dossier stream and the reassign picker need from the session. */
export function aFakeSession() {
  const session = {
    sessie: ref(aSessie()),
    verlopenAantal: 0,
    verlopen() {
      session.verlopenAantal++
    },
  }
  return session as unknown as typeof session & Session
}
