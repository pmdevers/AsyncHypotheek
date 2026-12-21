import { createI18n } from "vue-i18n"
import nl from "@/locales/nl.json"

export type MessageSchema = typeof nl

export function createAppI18n() {
  return createI18n<[MessageSchema], "nl">({
    legacy: false,
    locale: "nl",
    fallbackLocale: "nl",
    messages: { nl },
  })
}

export const i18n = createAppI18n()

/** Maps a backend error code to a message key; server text is never shown. */
export function foutSleutel(code: string | null | undefined): string {
  return code && code in nl.fouten ? `fouten.${code}` : "fouten.onbekend"
}
