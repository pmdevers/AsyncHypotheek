import { flushPromises, mount } from "@vue/test-utils"
import { createMemoryHistory, createRouter } from "vue-router"
import { describe, expect, it, vi } from "vitest"
import App from "./App.vue"
import { routes } from "@/router"
import { apiKey } from "@/features/auth/useApi"
import { createSession, sessionKey } from "@/features/auth/useSession"
import { createApiClient } from "@/lib/api"
import { createTestI18n } from "@/test/support/i18n"

const api = createApiClient({ fetch: (async () => new Response(null, { status: 401 })) as typeof fetch })
const session = createSession({ api, naarLogin: () => {} })
const provide = { [apiKey as symbol]: api, [sessionKey as symbol]: session }

describe("App", () => {
  it("maakt login- en gebruikerslinks onder /beheer", async () => {
    vi.resetModules()
    vi.stubEnv("BASE_URL", "/beheer/")
    try {
      const { router } = await import("@/router")
      expect(router.resolve({ name: "login" }).href).toBe("/beheer/login")
      expect(router.resolve({ name: "gebruikers" }).href).toBe("/beheer/gebruikers")
    } finally {
      vi.unstubAllEnvs()
    }
  })

  it("toont de topbalk met productnaam op een gewone route", async () => {
    const router = createRouter({ history: createMemoryHistory(), routes })
    await router.push("/gebruikers")
    const wrapper = mount(App, { global: { plugins: [router, createTestI18n()], provide } })
    await flushPromises()
    expect(wrapper.get("header").text()).toContain("AsyncHypotheek Beheer")
  })

  it("toont geen topbalk op /login", async () => {
    const router = createRouter({ history: createMemoryHistory(), routes })
    await router.push("/login")
    const wrapper = mount(App, { global: { plugins: [router, createTestI18n()], provide } })
    await flushPromises()
    expect(wrapper.find("header").exists()).toBe(false)
  })
})
