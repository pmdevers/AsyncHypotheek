import { flushPromises, mount } from "@vue/test-utils"
import { expect, it } from "vitest"
import { apiKey } from "@/features/auth/useApi"
import { createApiClient } from "@/lib/api"
import { apiFout, createFakeFetch, json, text } from "@/test/support/fakeFetch"
import { createTestI18n } from "@/test/support/i18n"
import Financieringsacties from "./Financieringsacties.vue"

it.each([
  ["financieringen", "#dossier-financiering", "Financiering koppelen"],
  ["offerte-aanvragen", "#gekoppelde-financiering", "Offerte aanvragen"],
] as const)("%s behoudt de sleutel bij 503 en vernieuwt deze na een ontvangstbewijs", async (actie, veld, knop) => {
  const dossierId = "e281866e-5ecb-4144-8852-3085ab351f84"
  const financieringId = "43c59247-1821-43b0-8d0b-a87adc633faf"
  const pad = `/api/dossiers/${dossierId}/${actie}`
  const fake = createFakeFetch()
  fake.on("GET", "/api/dossiers/aanvragen", json({ enabled: true }))
  fake.on("GET", "/auth/antiforgery/token", text("token"))
  fake.on("POST", pad, apiFout("verzoek_niet_bevestigd", 503),
    json({ dossierId, verzoekId: "eerste" }, 202), json({ dossierId, verzoekId: "tweede" }, 202))
  const wrapper = mount(Financieringsacties, {
    props: { dossierId, financieringIds: ["c4dd7112-aa26-44d0-8389-2aa1070a1fdf", financieringId], aantalFinancieringen: 2 },
    global: {
      plugins: [createTestI18n()],
      provide: { [apiKey as symbol]: createApiClient({ fetch: fake.fetch }) },
    },
  })

  try {
    await flushPromises()
    const button = wrapper.findAll("button").find(b => b.text() === knop)!
    expect(button.attributes("disabled")).toBeDefined()
    await wrapper.get(veld).setValue(financieringId)
    for (let poging = 0; poging < 3; poging++) {
      await button.trigger("click")
      await flushPromises()
    }

    const posts = fake.calls.filter(call => call.method === "POST")
    expect(posts.map(call => JSON.parse(call.body!))).toEqual(Array(3).fill({ financieringId }))
    const sleutels = posts.map(call => call.headers.get("Idempotency-Key"))
    expect(sleutels[0]).toBeTruthy()
    expect(sleutels[1]).toBe(sleutels[0])
    expect(sleutels[2]).not.toBe(sleutels[1])
    expect(wrapper.emitted("verzoek")).toEqual([["eerste"], ["tweede"]])
  } finally {
    wrapper.unmount()
  }
})

it("bereidt meerdere Leningdelen voor met stabiele IDs en dezelfde verzoeksleutel bij een retry", async () => {
  const dossierId = "e281866e-5ecb-4144-8852-3085ab351f84"
  const pad = `/api/dossiers/${dossierId}/financieringen/voorbereiden`
  const fake = createFakeFetch()
  fake.on("GET", "/api/dossiers/aanvragen", json({ enabled: true }))
  fake.on("GET", "/auth/antiforgery/token", text("token"))
  fake.on("POST", pad, apiFout("verzoek_niet_bevestigd", 503), json({ dossierId, verzoekId: "voorbereiding" }, 202))
  const wrapper = mount(Financieringsacties, {
    props: { dossierId, financieringIds: [], aantalFinancieringen: 0 },
    global: {
      plugins: [createTestI18n()],
      provide: { [apiKey as symbol]: createApiClient({ fetch: fake.fetch }) },
    },
  })

  try {
    await flushPromises()
    await wrapper.get("#financiering-totaal").setValue("100000,15")
    await wrapper.get("#financiering-valuta").setValue("USD")
    await wrapper.findAll("button").find(b => b.text() === "Leningdeel toevoegen")!.trigger("click")
    for (const [index, bedrag] of ["60000.12", "40000.02"].entries()) {
      await wrapper.get(`#leenbedrag-${index}`).setValue(bedrag)
      await wrapper.get(`#startdatum-${index}`).setValue("2027-01-01")
      await wrapper.get(`#looptijd-${index}`).setValue("360")
      await wrapper.get(`#rentevast-${index}`).setValue("120")
    }

    await wrapper.get("form").trigger("submit")
    expect(fake.count("POST", pad)).toBe(0) // parts are one cent short
    await wrapper.get("#leenbedrag-1").setValue("40000.03")
    await wrapper.get("form").trigger("submit")
    await flushPromises()
    await wrapper.get("form").trigger("submit")
    await flushPromises()

    const posts = fake.calls.filter(call => call.method === "POST")
    expect(posts).toHaveLength(2)
    const { opzet } = JSON.parse(posts[0]!.body!)
    expect(opzet).toEqual({
      totaalTeFinancieren: { bedrag: 100000.15, valuta: "USD" },
      leningdelen: [60000.12, 40000.03].map(bedrag => ({
        leningdeelId: expect.any(String), startdatum: "2027-01-01", looptijdInMaanden: 360,
        rentevasteperiodeInMaanden: 120, leenbedrag: { bedrag, valuta: "USD" },
      })),
    })
    expect(opzet.leningdelen[0].leningdeelId).not.toBe(opzet.leningdelen[1].leningdeelId)
    expect(posts[1]!.body).toBe(posts[0]!.body)
    expect(posts[1]!.headers.get("Idempotency-Key")).toBe(posts[0]!.headers.get("Idempotency-Key"))
    expect(wrapper.emitted("verzoek")).toEqual([["voorbereiding"]])
  } finally {
    wrapper.unmount()
  }
})
