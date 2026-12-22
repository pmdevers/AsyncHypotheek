import { inject, ref, type InjectionKey, type Ref } from "vue"

/** The "overgedragen aan <naam>" notice: set by the drawer, shown (and dismissed) by the overview. */
export interface OverdrachtMelding {
  naam: Ref<string | null>
  toon(naam: string): void
  verberg(): void
}

export function maakOverdrachtMelding(): OverdrachtMelding {
  const naam = ref<string | null>(null)
  return { naam, toon: (n) => (naam.value = n), verberg: () => (naam.value = null) }
}

export const overdrachtMeldingKey: InjectionKey<OverdrachtMelding> = Symbol("overdrachtMelding")

export function useOverdrachtMelding(): OverdrachtMelding {
  const melding = inject(overdrachtMeldingKey)
  if (!melding) throw new Error("Geen overdrachtsmelding beschikbaar: provide overdrachtMeldingKey in het overzicht.")
  return melding
}
