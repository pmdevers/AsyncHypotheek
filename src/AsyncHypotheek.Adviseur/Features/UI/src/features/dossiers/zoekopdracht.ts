import type { LocationQuery, LocationQueryRaw } from "vue-router"
import {
  dossierstatussen,
  sorteringen,
  type DossierZoekopdracht,
  type Dossierstatus,
  type Sortering,
} from "./types"

function eerste(waarde: LocationQuery[string] | undefined): string {
  const value = Array.isArray(waarde) ? waarde[0] : waarde
  return value ?? ""
}

/** Reads the overview state from the URL query; invalid values fall back to the defaults. */
export function leesZoekopdracht(query: LocationQuery): DossierZoekopdracht {
  const sorteer = eerste(query.sorteer)
  const status = eerste(query.status)
  const pagina = Number.parseInt(eerste(query.pagina), 10)
  return {
    zoek: eerste(query.zoek).trim(),
    sorteer: (sorteringen as readonly string[]).includes(sorteer) ? (sorteer as Sortering) : "achternaam",
    status: (dossierstatussen as readonly string[]).includes(status) ? (status as Dossierstatus) : null,
    pagina: Number.isInteger(pagina) && pagina >= 1 ? pagina : 1,
  }
}

/** Writes only non-default values, so the default overview has a clean URL. */
export function schrijfQuery(zoekopdracht: DossierZoekopdracht): LocationQueryRaw {
  const query: LocationQueryRaw = {}
  if (zoekopdracht.zoek) query.zoek = zoekopdracht.zoek
  if (zoekopdracht.sorteer !== "achternaam") query.sorteer = zoekopdracht.sorteer
  if (zoekopdracht.status) query.status = zoekopdracht.status
  if (zoekopdracht.pagina > 1) query.pagina = String(zoekopdracht.pagina)
  return query
}
