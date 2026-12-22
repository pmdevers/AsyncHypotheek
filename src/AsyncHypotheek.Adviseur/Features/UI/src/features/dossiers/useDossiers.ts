import { ref, watch, type Ref } from "vue"
import type { ApiClient } from "@/lib/api"
import { haalDossiers } from "./api"
import type { DossierPagina, DossierZoekopdracht } from "./types"

/** Loads the Dossier page for the given query; a newer request supersedes an older one. */
export function useDossiers(api: ApiClient, zoekopdracht: Ref<DossierZoekopdracht>) {
  const data = ref<DossierPagina | null>(null)
  const laden = ref(false)
  const fout = ref<unknown>(null)
  let volgnummer = 0
  let controller: AbortController | null = null

  async function laad() {
    const huidig = ++volgnummer
    controller?.abort()
    controller = new AbortController()
    laden.value = true
    fout.value = null
    try {
      const resultaat = await haalDossiers(api, zoekopdracht.value, controller.signal)
      if (huidig !== volgnummer) return
      data.value = resultaat
    } catch (error) {
      if (huidig !== volgnummer) return
      data.value = null
      fout.value = error
    } finally {
      if (huidig === volgnummer) laden.value = false
    }
  }

  watch(
    () => JSON.stringify(zoekopdracht.value),
    () => void laad(),
    { immediate: true },
  )

  return { data, laden, fout, opnieuw: laad }
}
