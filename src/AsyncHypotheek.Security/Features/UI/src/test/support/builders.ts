import type { Sessie } from "@/features/auth/useSession"
import type { Gebruiker } from "@/features/gebruikers/types"

export type { Sessie }

export const eigenId = "00000000-0000-0000-0000-00000000000a"

export function aSessie(overrides: Partial<Sessie> = {}): Sessie {
  return {
    subjectId: eigenId,
    roles: ["Beheerder"],
    email: "beheer@example.nl",
    name: "Bea Beheer",
    expiresAt: "2030-01-01T13:00:00Z",
    ...overrides,
  }
}

let teller = 0
export function aGebruiker(overrides: Partial<Gebruiker> = {}): Gebruiker {
  teller++
  return {
    subjectId: `00000000-0000-0000-0000-${String(teller).padStart(12, "0")}`,
    email: `gebruiker${teller}@example.nl`,
    name: `Gebruiker ${teller}`,
    roles: ["Klant"],
    status: "Actief",
    isSystem: false,
    ...overrides,
  }
}
