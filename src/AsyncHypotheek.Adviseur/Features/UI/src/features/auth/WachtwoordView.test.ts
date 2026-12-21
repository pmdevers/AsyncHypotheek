import { flushPromises, mount } from "@vue/test-utils"
import { createMemoryHistory, createRouter } from "vue-router"
import { describe, expect, it } from "vitest"
import { createApiClient } from "@/lib/api"
import { routes } from "@/router"
import { apiFout, createFakeFetch, text } from "@/test/support/fakeFetch"
import { createTestI18n } from "@/test/support/i18n"
import WachtwoordView from "./WachtwoordView.vue"
import { apiKey } from "./useApi"

async function opzet() {
  const fake = createFakeFetch()
  fake.on("GET", "/auth/antiforgery/token", text("xsrf"))
  const router = createRouter({ history: createMemoryHistory(), routes: [...routes] })
  await router.push("/wachtwoord?token=abc")
  const wrapper = mount(WachtwoordView, {
    global: { plugins: [router, createTestI18n()], provide: { [apiKey as symbol]: createApiClient({ fetch: fake.fetch }) } },
  })
  const vul = async (a: string, b: string) => {
    await wrapper.get("#nieuw").setValue(a)
    await wrapper.get("#herhaling").setValue(b)
    await wrapper.get("form").trigger("submit")
    await flushPromises()
  }
  return { fake, wrapper, vul }
}

describe("WachtwoordView", () => {
  it("stelt het wachtwoord in met het token uit de url", async () => {
    const { fake, wrapper, vul } = await opzet()
    fake.on("POST", "/auth/password", new Response(null, { status: 202 }))
    await vul("langgenoeg123", "langgenoeg123")
    expect(JSON.parse(fake.calls.find((c) => c.url === "/auth/password")!.body!)).toEqual({
      token: "abc",
      password: "langgenoeg123",
    })
    expect(wrapper.text()).toContain("Uw wachtwoord is ingesteld")
  })

  it("verstuurt niets als de wachtwoorden verschillen", async () => {
    const { fake, wrapper, vul } = await opzet()
    await vul("een", "twee")
    expect(fake.count("POST", "/auth/password")).toBe(0)
    expect(wrapper.get("[role=alert]").text()).toContain("komen niet overeen")
  })

  it("toont de melding voor een ongeldige uitnodiging", async () => {
    const { fake, wrapper, vul } = await opzet()
    fake.on("POST", "/auth/password", apiFout("uitnodiging_ongeldig", 400))
    await vul("langgenoeg123", "langgenoeg123")
    expect(wrapper.get("[role=alert]").text()).toBe("De uitnodiging is ongeldig of verlopen.")
  })
})
