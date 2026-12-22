import { fileURLToPath, URL } from "node:url"
import tailwindcss from "@tailwindcss/vite"
import vue from "@vitejs/plugin-vue"
import { loadEnv } from "vite"
import { defineConfig } from "vitest/config"

// Gateway (Aspire YARP) that serves /auth and /api; set GATEWAY_URL for `bun run dev`.
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), "")
  const gateway = env.GATEWAY_URL || "http://localhost:5000"
  return {
    base: "/adviseur/",
    plugins: [vue(), tailwindcss()],
    resolve: {
      alias: { "@": fileURLToPath(new URL("./src", import.meta.url)) },
    },
    server: {
      proxy: {
        "/api": { target: gateway, changeOrigin: true },
        "/auth": { target: gateway, changeOrigin: true },
      },
    },
    test: {
      environment: "jsdom",
      include: ["src/**/*.test.ts"],
    },
  }
})
