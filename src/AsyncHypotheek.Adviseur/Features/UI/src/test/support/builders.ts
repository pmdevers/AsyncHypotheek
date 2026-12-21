export interface Sessie {
  subjectId: string
  domain: string
  email: string
  name: string
  expiresAt: string
}

/** Matches Security's SessionResponse contract. */
export function aSessie(overrides: Partial<Sessie> = {}): Sessie {
  return {
    subjectId: "11111111-1111-1111-1111-111111111111",
    domain: "Adviseur",
    email: "adviseur@example.nl",
    name: "Anna de Vries",
    expiresAt: "2030-01-01T12:00:00Z",
    ...overrides,
  }
}
