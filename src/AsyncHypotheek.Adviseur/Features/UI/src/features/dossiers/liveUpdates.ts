import type { DossierEvent, DossierPagina, DossierRij, DossierZoekopdracht } from "./types"

export type Effect =
  /** Nothing to show: stale event, or a Dossier outside this view. */
  | { soort: "geen" }
  /** The row was updated in place (flash it). */
  | { soort: "bijgewerkt"; dossierId: string }
  | { soort: "verwijderd"; dossierId: string }
  /** The change does not fit the current page (paging, sort, filter): offer a refresh instead of reshuffling. */
  | { soort: "vernieuwen" }

export interface Toepassing {
  pagina: DossierPagina
  effect: Effect
}

const geen = (pagina: DossierPagina): Toepassing => ({ pagina, effect: { soort: "geen" } })
const vernieuwen = (pagina: DossierPagina): Toepassing => ({ pagina, effect: { soort: "vernieuwen" } })

/**
 * Applies one stream event to the loaded page. Events are full state and the highest `versie` wins;
 * only a refetch reorders rows (decision ticket #9).
 */
export function pasEventToe(pagina: DossierPagina, zoekopdracht: DossierZoekopdracht, event: DossierEvent): Toepassing {
  const index = pagina.items.findIndex((rij) => rij.dossierId === event.dossierId)
  const bestaand = index >= 0 ? pagina.items[index]! : null
  if (bestaand && event.versie < bestaand.versie) return geen(pagina)

  if (event.type === "verwijderd") {
    if (!bestaand) return pagina.totaal > pagina.grootte ? vernieuwen(pagina) : geen(pagina)
    return {
      pagina: { ...pagina, items: pagina.items.filter((_, i) => i !== index), totaal: Math.max(0, pagina.totaal - 1) },
      effect: { soort: "verwijderd", dossierId: event.dossierId },
    }
  }

  const dossier = event.dossier
  if (!dossier) return geen(pagina)
  const rij: DossierRij = {
    dossierId: dossier.dossierId,
    dossiernummer: dossier.dossiernummer,
    aangemaaktOp: dossier.aangemaaktOp,
    status: dossier.status,
    hypotheekgeverNaam: dossier.hypotheekgeverNaam,
    regiseurNaam: dossier.regiseurNaam,
    aantalFinancieringen: dossier.aantalFinancieringen,
    versie: dossier.versie,
  }

  const valtBuitenFilter = zoekopdracht.status !== null && rij.status !== zoekopdracht.status
  if (!bestaand) {
    // New, or moved in via WijzigRegiseur: never reshuffle the page, unless the status filter rules it out anyway.
    return valtBuitenFilter ? geen(pagina) : vernieuwen(pagina)
  }
  if (valtBuitenFilter) return vernieuwen(pagina)

  // A changed name or number can change the order (sort on achternaam) or the search match (zoek).
  const identiteitGewijzigd =
    rij.hypotheekgeverNaam !== bestaand.hypotheekgeverNaam || rij.dossiernummer !== bestaand.dossiernummer
  if (identiteitGewijzigd && (zoekopdracht.zoek || zoekopdracht.sorteer === "achternaam")) return vernieuwen(pagina)

  if (event.versie === bestaand.versie) return geen(pagina)
  const items = pagina.items.map((r, i) => (i === index ? rij : r))
  return { pagina: { ...pagina, items }, effect: { soort: "bijgewerkt", dossierId: rij.dossierId } }
}
