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
  await router.push("/login?terug=/dossiers/42")
  const wrapper = mount(LoginView, {
    global: { plugins: [router, createTestI18n()], provide: { [apiKey as symbol]: api, [sessionKey as symbol]: session } },
  })
  const vul = async () => {
    await wrapper.get("#email").setValue("adviseur@example.nl")
    await wrapper.get("#wachtwoord").setValue("geheim")
    await wrapper.get("form").trigger("submit")
    await flushPromises()
  }
  return { fake, router, wrapper, vul }
}

describe("LoginView", () => {
  it("logt in en gaat terug naar de oorspronkelijke pagina", async () => {
    const { fake, router, vul } = await opzet()
    fake.on("POST", "/auth/login", json(aSessie()))
    await vul()
    expect(router.currentRoute.value.path).toBe("/dossiers/42")
  })

  it.each([
    ["onjuiste_gegevens", 401, "Onjuiste gegevens."],
    ["onbekende_code", 500, "Er ging iets mis, probeer het later opnieuw."],
  ])("toont voor %s een Nederlandse melding", async (code, status, melding) => {
    const { fake, wrapper, vul } = await opzet()
    fake.on("POST", "/auth/login", apiFout(code, status))
    await vul()
    expect(wrapper.get("[role=alert]").text()).toBe(melding)
  })

  it("toont de rate-limit melding met Retry-After", async () => {
    const { fake, wrapper, vul } = await opzet()
    fake.on("POST", "/auth/login", () =>
      new Response(JSON.stringify({ code: "te_veel_pogingen", message: "x" }), {
        status: 429,
        headers: { "Content-Type": "application/json", "Retry-After": "42" },
      }),
    )
    await vul()
    expect(wrapper.get("[role=alert]").text()).toBe("Te veel pogingen, probeer het over 42 seconden opnieuw.")
  })

  it("toont zonder Retry-After de algemene te-veel-pogingen melding", async () => {
    const { fake, wrapper, vul } = await opzet()
    fake.on("POST", "/auth/login", apiFout("te_veel_pogingen", 429))
    await vul()
    expect(wrapper.get("[role=alert]").text()).toBe("Te veel pogingen, probeer het later opnieuw.")
  })
})
