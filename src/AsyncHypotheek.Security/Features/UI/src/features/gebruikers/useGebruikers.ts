import { computed, ref } from "vue"
import { foutSleutel } from "@/i18n"
import { ApiError, type ApiClient } from "@/lib/api"
import * as api from "./api"
import type { Gebruiker, NieuweGebruiker, Rol, Uitnodiging } from "./types"

export interface GebruikersDeps {
  api: ApiClient
  /** SubjectId of the signed-in Beheerder; that account is read-only. */
  eigenSubjectId: () => string | undefined
}

export function useGebruikers({ api: client, eigenSubjectId }: GebruikersDeps) {
  const items = ref<Gebruiker[]>([])
  const totaal = ref(0)
  const zoek = ref("")
  const skip = ref(0)
  const laden = ref(false)
  /** i18n key of the last failed action; server text is never shown. */
  const foutKey = ref<string | null>(null)
  const bezig = ref(new Set<string>())
  const uitnodiging = ref<Uitnodiging | null>(null)

  const aantalPaginas = computed(() => Math.max(1, Math.ceil(totaal.value / api.paginaGrootte)))
  const pagina = computed(() => Math.floor(skip.value / api.paginaGrootte) + 1)

  const alleenLezen = (gebruiker: Gebruiker) => gebruiker.isSystem || gebruiker.subjectId === eigenSubjectId()

  function meld(error: unknown) {
    foutKey.value = foutSleutel(error instanceof ApiError ? error.code : null)
  }

  async function laad() {
    laden.value = true
    foutKey.value = null
    try {
      const pagina = await api.lijstGebruikers(client, zoek.value.trim(), skip.value)
      items.value = pagina.items
      totaal.value = pagina.total
    } catch (error) {
      meld(error)
    } finally {
      laden.value = false
    }
  }

  function zoekOp(term: string) {
    zoek.value = term
    skip.value = 0
    return laad()
  }

  function naarPagina(nummer: number) {
    skip.value = (Math.min(Math.max(nummer, 1), aantalPaginas.value) - 1) * api.paginaGrootte
    return laad()
  }

  /** Runs one command for a Gebruiker; the lock keeps double clicks from sending it twice. */
  async function voerUit(gebruiker: Gebruiker, actie: () => Promise<void>, pasToe: (g: Gebruiker) => void) {
    if (bezig.value.has(gebruiker.subjectId)) return
    bezig.value = new Set(bezig.value).add(gebruiker.subjectId)
    foutKey.value = null
    try {
      await actie()
      // The server answers 202 and projects asynchronously, so a reload could still show the old state.
      pasToe(gebruiker)
    } catch (error) {
      meld(error)
    } finally {
      const rest = new Set(bezig.value)
      rest.delete(gebruiker.subjectId)
      bezig.value = rest
    }
  }

  async function wijzigRol(gebruiker: Gebruiker, rol: Rol) {
    if (alleenLezen(gebruiker)) return
    if (gebruiker.roles.includes(rol)) {
      if (gebruiker.roles.length === 1) {
        foutKey.value = foutSleutel("laatste_rol")
        return
      }
      await voerUit(gebruiker, () => api.verwijderRol(client, gebruiker.subjectId, rol), (g) => {
        g.roles = g.roles.filter((x) => x !== rol)
      })
    } else {
      await voerUit(gebruiker, () => api.wijsRolToe(client, gebruiker.subjectId, rol), (g) => {
        g.roles = [...g.roles, rol]
      })
    }
  }

  async function zetActief(gebruiker: Gebruiker, actief: boolean) {
    if (alleenLezen(gebruiker)) return
    await voerUit(
      gebruiker,
      () => (actief ? api.activeer(client, gebruiker.subjectId) : api.deactiveer(client, gebruiker.subjectId)),
      (g) => {
        g.status = actief ? (g.status === "Gedeactiveerd" ? "Actief" : g.status) : "Gedeactiveerd"
      },
    )
  }

  async function nieuweUitnodiging(gebruiker: Gebruiker) {
    if (alleenLezen(gebruiker) || bezig.value.has(gebruiker.subjectId)) return
    bezig.value = new Set(bezig.value).add(gebruiker.subjectId)
    foutKey.value = null
    try {
      uitnodiging.value = await api.nieuweUitnodiging(client, gebruiker.subjectId)
    } catch (error) {
      meld(error)
    } finally {
      const rest = new Set(bezig.value)
      rest.delete(gebruiker.subjectId)
      bezig.value = rest
    }
  }

  /** Throws the ApiError so the form can show its own message. */
  async function maakAan(nieuw: NieuweGebruiker) {
    uitnodiging.value = await api.maakGebruiker(client, nieuw)
    await laad()
  }

  function sluitUitnodiging() {
    uitnodiging.value = null
  }

  return {
    items, totaal, zoek, skip, laden, foutKey, bezig, uitnodiging, aantalPaginas, pagina,
    alleenLezen, laad, zoekOp, naarPagina, wijzigRol, zetActief, nieuweUitnodiging, maakAan, sluitUitnodiging,
  }
}
