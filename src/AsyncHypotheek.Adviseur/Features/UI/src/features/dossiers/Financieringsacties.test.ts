import { flushPromises, mount } from "@vue/test-utils"
import { expect, it } from "vitest"
import { apiKey } from "@/features/auth/useApi"
import { createApiClient } from "@/lib/api"
import { apiFout, createFakeFetch, json, text } from "@/test/support/fakeFetch"
import { createTestI18n } from "@/test/support/i18n"
import Financieringsacties from "./Financieringsacties.vue"

it.each([
  ["financieringen", 0],
  ["offerte-aanvragen", 1],
] as const)("%s behoudt de sleutel bij 503 en vernieuwt deze na een ontvangstbewijs", async (actie, knop) => {
  const dossierId = "e281866e-5ecb-4144-8852-3085ab351f84"
  const financieringId = "43c59247-1821-43b0-8d0b-a87adc633faf"
  const pad = `/api/dossiers/${dossierId}/${actie}`
  const fake = createFakeFetch()
  fake.on("GET", "/api/dossiers/aanvragen", json({ enabled: true }))
  fake.on("GET", "/auth/antiforgery/token", text("token"))
  fake.on("POST", pad, apiFout("verzoek_niet_bevestigd", 503),
    json({ dossierId, verzoekId: "eerste" }, 202), json({ dossierId, verzoekId: "tweede" }, 202))
  const wrapper = mount(Financieringsacties, {
    props: { dossierId },
    global: {
      plugins: [createTestI18n()],
      provide: { [apiKey as symbol]: createApiClient({ fetch: fake.fetch }) },
    },
  })

  try {
    await flushPromises()
    await wrapper.get("#dossier-financiering").setValue(financieringId)
    for (let poging = 0; poging < 3; poging++) {
      await wrapper.findAll("button")[knop]!.trigger("click")
      await flushPromises()
    }

    const sleutels = fake.calls.filter(call => call.method === "POST").map(call => call.headers.get("Idempotency-Key"))
    expect(sleutels[0]).toBeTruthy()
    expect(sleutels[1]).toBe(sleutels[0])
    expect(sleutels[2]).not.toBe(sleutels[1])
    expect(wrapper.emitted("verzoek")).toEqual([["eerste"], ["tweede"]])
  } finally {
    wrapper.unmount()
  }
})
