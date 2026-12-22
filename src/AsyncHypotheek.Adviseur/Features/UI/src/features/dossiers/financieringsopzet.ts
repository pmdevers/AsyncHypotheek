type Valuta = "EUR" | "USD"
type Geldbedrag = { bedrag: number; valuta: Valuta }

export interface LeningdeelFormulier {
  leningdeelId: string
  startdatum: string
  looptijd: string | number
  rentevasteperiode: string | number
  bedrag: string
}

export interface Financieringsopzet {
  totaalTeFinancieren: Geldbedrag
  leningdelen: {
    leningdeelId: string
    startdatum: string
    looptijdInMaanden: number
    rentevasteperiodeInMaanden: number
    leenbedrag: Geldbedrag
  }[]
}

function centen(invoer: string): number | null {
  const delen = /^(\d+)(?:[,.](\d{1,2}))?$/.exec(invoer.trim())
  if (!delen) return null
  const bedrag = Number(delen[1]) * 100 + Number((delen[2] ?? "").padEnd(2, "0"))
  // Keep the cent precision when converting to the JSON number expected by the API.
  return bedrag > 0 && bedrag < 2 ** 52 ? bedrag : null
}

export function maakOpzet(totaal: string, valuta: Valuta, delen: LeningdeelFormulier[]): Financieringsopzet | null {
  const bedrag = centen(totaal)
  if (bedrag === null || delen.length < 1 || delen.length > 100) return null

  let rest = bedrag
  const leningdelen: Financieringsopzet["leningdelen"] = []
  for (const deel of delen) {
    const leenbedrag = centen(deel.bedrag)
    const looptijd = Number(deel.looptijd)
    const rentevast = Number(deel.rentevasteperiode)
    const [jaar, maand] = deel.startdatum.split("-").map(Number)
    if (!/^\d{4}-\d{2}-\d{2}$/.test(deel.startdatum) || deel.startdatum === "0001-01-01"
      || !jaar || !maand || !Number.isInteger(looptijd) || looptijd < 1 || jaar * 12 + maand + looptijd > 120000
      || !Number.isInteger(rentevast) || rentevast < 1 || rentevast > looptijd
      || leenbedrag === null || leenbedrag > rest) return null
    rest -= leenbedrag
    leningdelen.push({
      leningdeelId: deel.leningdeelId, startdatum: deel.startdatum, looptijdInMaanden: looptijd,
      rentevasteperiodeInMaanden: rentevast, leenbedrag: { bedrag: leenbedrag / 100, valuta },
    })
  }
  return rest === 0 ? { totaalTeFinancieren: { bedrag: bedrag / 100, valuta }, leningdelen } : null
}
