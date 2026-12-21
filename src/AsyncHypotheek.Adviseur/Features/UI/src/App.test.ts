import { flushPromises, mount } from "@vue/test-utils"
import { createMemoryHistory, createRouter } from "vue-router"
import { describe, expect, it } from "vitest"
import App from "./App.vue"
import { routes } from "@/router"
import { createTestI18n } from "@/test/support/i18n"

describe("App", () => {
  it("toont de topbalk met productnaam op een gewone route", async () => {
    const router = createRouter({ history: createMemoryHistory(), routes })
    await router.push("/dossiers")
    const wrapper = mount(App, { global: { plugins: [router, createTestI18n()] } })
    await flushPromises()
    expect(wrapper.get("header").text()).toContain("AsyncHypotheek Adviseur")
  })

  it("toont geen topbalk op /login", async () => {
    const router = createRouter({ history: createMemoryHistory(), routes })
    await router.push("/login")
    const wrapper = mount(App, { global: { plugins: [router, createTestI18n()] } })
    await flushPromises()
    expect(wrapper.find("header").exists()).toBe(false)
  })
})
