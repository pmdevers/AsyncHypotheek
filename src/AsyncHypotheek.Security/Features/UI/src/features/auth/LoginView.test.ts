import { flushPromises, mount } from "@vue/test-utils"
import { createMemoryHistory, createRouter } from "vue-router"
import { describe, expect, it } from "vitest"
import { createApiClient } from "@/lib/api"
import { routes } from "@/router"
import { aSessie } from "@/test/support/builders"
import { apiFout, createFakeFetch, json, text } from "@/test/support/fakeFetch"
import { createTestI18n } from "@/test/support/i18n"
import LoginView from "./LoginView.vue"
import { apiKey } from "./useApi"
import { createSession, sessionKey } from "./useSession"

async function opzet() {
  const fake = createFakeFetch()
  fake.on("GET", "/auth/antiforgery/token", text("xsrf"))
  const api = createApiClient({ fetch: fake.fetch })
  const session = createSession({ api, naarLogin: () => {} })
  const router = createRouter({ history: createMemoryHistory(), routes: [...routes] })
  await router.push("/login?terug=/gebruikers")
  const wrapper = mount(LoginView, {
    global: { plugins: [router, createTestI18n()], provide: { [apiKey as symbol]: api, [sessionKey as symbol]: session } },
  })
  const vul = async () => {
    await wrapper.get("#email").setValue("beheer@example.nl")
    await wrapper.get("#wachtwoord").setValue("geheim")
    await wrapper.get("form").trigger("submit")
    await flushPromises()
  }
  return { fake, router, wrapper, vul }
}

describe("LoginView", () => {
  it("logt in als Beheerder en gaat terug naar de oorspronkelijke pagina", async () => {
    const { fake, router, vul } = await opzet()
    fake.on("POST", "/auth/login", json(aSessie()))
    await vul()
    expect(router.currentRoute.value.path).toBe("/gebruikers")
    expect(JSON.parse(fake.calls.find((c) => c.url === "/auth/login")!.body!).portal).toBe("beheer")
  })

  it.each([
    ["onjuiste_gegevens", 401, "Onjuiste gegevens."],
    ["geen_toegang", 403, "U heeft hier geen toegang toe."],
    ["onbekende_code", 500, "Er ging iets mis, probeer het later opnieuw."],
  ])("toont voor %s een Nederlandse melding", async (code, status, melding) => {
    const { fake, wrapper, vul } = await opzet()
    fake.on("POST", "/auth/login", apiFout(code, status))
    await vul()
    expect(wrapper.get("[role=alert]").text()).toBe(melding)
  })
})
