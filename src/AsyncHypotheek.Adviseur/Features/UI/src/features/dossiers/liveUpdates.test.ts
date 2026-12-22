import { describe, expect, it } from "vitest"
import { aDossier, aDossierDetail, aDossierEvent, aDossierPagina } from "@/test/support/builders"
import { pasEventToe } from "./liveUpdates"
import type { DossierZoekopdracht } from "./types"

const standaard: DossierZoekopdracht = { zoek: "", sorteer: "aangemaakt", status: null, pagina: 1 }
const id = aDossier().dossierId

describe("pasEventToe", () => {
  it("werkt een zichtbare rij ter plekke bij", () => {
    const pagina = aDossierPagina([aDossier({ versie: 1 })])
    const event = aDossierEvent({ dossier: aDossierDetail({ versie: 2, aantalFinancieringen: 3 }), versie: 2 })
    const { pagina: nieuw, effect } = pasEventToe(pagina, standaard, event)
    expect(nieuw.items[0]!.aantalFinancieringen).toBe(3)
    expect(nieuw.items[0]!.versie).toBe(2)
    expect(effect).toEqual({ soort: "bijgewerkt", dossierId: id })
  })

  it("negeert een event met een lagere versie dan de vastgehouden versie", () => {
    const pagina = aDossierPagina([aDossier({ versie: 5, aantalFinancieringen: 2 })])
    const event = aDossierEvent({ dossier: aDossierDetail({ versie: 4, aantalFinancieringen: 9 }), versie: 4 })
    const { pagina: nieuw, effect } = pasEventToe(pagina, standaard, event)
    expect(nieuw).toBe(pagina)
    expect(effect.soort).toBe("geen")
  })

  it("toont een vernieuw-banner voor een Dossier dat niet op de pagina staat", () => {
    const pagina = aDossierPagina([aDossier({ dossierId: "andere" })])
    expect(pasEventToe(pagina, standaard, aDossierEvent()).effect.soort).toBe("vernieuwen")
  })

  it("negeert een nieuw Dossier dat buiten het statusfilter valt", () => {
    const pagina = aDossierPagina([])
    const zoek = { ...standaard, status: "OfferteAangevraagd" as const }
    expect(pasEventToe(pagina, zoek, aDossierEvent()).effect.soort).toBe("geen")
  })

  it("vraagt om vernieuwen als een rij uit het statusfilter valt", () => {
    const pagina = aDossierPagina([aDossier({ versie: 1 })])
    const zoek = { ...standaard, status: "Open" as const }
    const event = aDossierEvent({ dossier: aDossierDetail({ versie: 2, status: "OfferteAangevraagd" }), versie: 2 })
    const { pagina: nieuw, effect } = pasEventToe(pagina, zoek, event)
    expect(effect.soort).toBe("vernieuwen")
    expect(nieuw.items).toHaveLength(1)
  })

  it("vraagt om vernieuwen als een naamwijziging de sortering op achternaam kan raken", () => {
    const pagina = aDossierPagina([aDossier({ versie: 1 })])
    const zoek = { ...standaard, sorteer: "achternaam" as const }
    const event = aDossierEvent({ dossier: aDossierDetail({ versie: 2, hypotheekgeverNaam: "Piet Aaa" }), versie: 2 })
    expect(pasEventToe(pagina, zoek, event).effect.soort).toBe("vernieuwen")
  })

  it("verwijdert de rij bij 'verwijderd'", () => {
    const pagina = aDossierPagina([aDossier({ versie: 1 })])
    const { pagina: nieuw, effect } = pasEventToe(pagina, standaard, aDossierEvent({ type: "verwijderd", versie: 2 }))
    expect(nieuw.items).toHaveLength(0)
    expect(nieuw.totaal).toBe(0)
    expect(effect).toEqual({ soort: "verwijderd", dossierId: id })
  })

  it("negeert 'verwijderd' voor een Dossier dat niet op een enkele pagina staat", () => {
    const pagina = aDossierPagina([aDossier({ dossierId: "andere" })])
    expect(pasEventToe(pagina, standaard, aDossierEvent({ type: "verwijderd", versie: 2 })).effect.soort).toBe("geen")
  })
})
