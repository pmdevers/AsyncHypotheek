import { inject, type InjectionKey } from "vue"
import type { ApiClient } from "@/lib/api"

export const apiKey: InjectionKey<ApiClient> = Symbol("api")

export function useApi(): ApiClient {
  const api = inject(apiKey)
  if (!api) throw new Error("Geen API-client beschikbaar: provide apiKey in de app.")
  return api
}
