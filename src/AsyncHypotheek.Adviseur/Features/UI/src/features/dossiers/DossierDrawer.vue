<script setup lang="ts">
import { computed, inject, onBeforeUnmount, ref, watch } from "vue"
import { useI18n } from "vue-i18n"
import { useRoute, useRouter } from "vue-router"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Sheet, SheetContent, SheetDescription, SheetHeader, SheetTitle } from "@/components/ui/sheet"
import { Skeleton } from "@/components/ui/skeleton"
import { foutSleutel } from "@/i18n"
import { ApiError } from "@/lib/api"
import { cn } from "@/lib/utils"
import { useApi } from "@/features/auth/useApi"
import { haalDossier } from "./api"
import DossierOverdracht from "./DossierOverdracht.vue"
import Financieringsacties from "./Financieringsacties.vue"
import { datum, hypotheekgever } from "./formatteer"
import { dossierStreamKey } from "./useDossierStream"
import { useOverdrachtMelding } from "./useOverdrachtMelding"
import type { DossierDetail, DossierEvent } from "./types"

const flashDuurMs = 1_500

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const api = useApi()
const stream = inject(dossierStreamKey, null)
const melding = useOverdrachtMelding()

const dossierId = computed(() => String(route.params.id))
const dossier = ref<DossierDetail | null>(null)
let heeftFinancieringsdetail = false
const laden = ref(true)
const fout = ref<unknown>(null)
const verwijderd = ref(false)
const flash = ref(false)
let volgnummer = 0
let controller: AbortController | null = null
let flashTimer: ReturnType<typeof setTimeout> | undefined

const nietGevonden = computed(() => fout.value instanceof ApiError && fout.value.status === 404)
const foutMelding = computed(() =>
  t(fout.value instanceof ApiError ? foutSleutel(fout.value.code) : "fouten.onbekend"),
)

async function laad(): Promise<void> {
  const huidig = ++volgnummer
  controller?.abort()
  controller = new AbortController()
  laden.value = dossier.value === null
  fout.value = null
  try {
    const resultaat = await haalDossier(api, dossierId.value, controller.signal)
    if (huidig !== volgnummer) return
    heeftFinancieringsdetail = resultaat.financieringIds !== undefined
    dossier.value = resultaat
    verwijderd.value = false
  } catch (error) {
    if (huidig !== volgnummer) return
    dossier.value = null
    fout.value = error
  } finally {
    if (huidig === volgnummer) laden.value = false
  }
}

watch(
  dossierId,
  () => {
    heeftFinancieringsdetail = false
    dossier.value = null
    verwijderd.value = false
    void laad()
  },
  { immediate: true },
)

function markeer() {
  flash.value = true
  clearTimeout(flashTimer)
  flashTimer = setTimeout(() => (flash.value = false), flashDuurMs)
}

function bijEvent(event: DossierEvent) {
  if (event.dossierId !== dossierId.value) return
  if (dossier.value && event.versie < dossier.value.versie) return
  if (event.type === "verwijderd") {
    ++volgnummer
    controller?.abort()
    laden.value = false
    verwijderd.value = true
    dossier.value = null
    return
  }
  if (!event.dossier) return
  const gewijzigd = !dossier.value || event.versie > dossier.value.versie
  dossier.value = event.dossier
  verwijderd.value = false
  fout.value = null
  if (gewijzigd) markeer()
  if (heeftFinancieringsdetail) void laad()
}

const afmelden = [stream?.abonneer(bijEvent), stream?.registreerHerlaad(laad)]
onBeforeUnmount(() => {
  for (const f of afmelden) f?.()
  controller?.abort()
  clearTimeout(flashTimer)
})

// --- closing: Escape, overlay and the close button all end up here ---------------------------

function sluit(open: boolean) {
  if (!open) void router.push({ name: "dossiers", query: route.query })
}

/** Focus goes back to the row the drawer was opened from; without that row (reload) the default applies. */
function focusTerug(event: Event) {
  const rij = [...document.querySelectorAll<HTMLElement>("[data-dossier-id]")].find(
    (r) => r.dataset.dossierId === dossierId.value,
  )
  if (!rij) return
  event.preventDefault()
  rij.focus()
}

/** Accepted: the Dossier leaves our scope shortly (realtime removal), so close and tell the overview who has it now. */
function bijOvergedragen(naam: string) {
  melding.toon(naam)
  sluit(false)
}

function toonVerzoek(verzoekId: string) {
  void router.push({ name: "dossier-verzoek", params: { verzoekId } })
}

const velden = computed(() => {
  const d = dossier.value
  if (!d) return []
  return [
    ["dossiernummer", d.dossiernummer],
    ["hypotheekgever", hypotheekgever(d)],
    ["regiseur", d.regiseurNaam],
    ["financieringen", String(d.aantalFinancieringen)],
    ["aangemaakt", datum.format(new Date(d.aangemaaktOp))],
  ] as const
})
</script>

<template>
  <Sheet :open="true" @update:open="sluit">
    <SheetContent side="right" class="overflow-y-auto p-6" data-testid="drawer" @close-auto-focus="focusTerug">
      <SheetHeader class="p-0">
        <SheetTitle>{{ t("dossiers.detail.titel", { nummer: dossier?.dossiernummer ?? "" }).trim() }}</SheetTitle>
        <SheetDescription class="sr-only">{{ t("dossiers.detail.beschrijving") }}</SheetDescription>
      </SheetHeader>

      <div v-if="laden" class="flex flex-col gap-3" data-testid="drawer-laden" :aria-label="t('dossiers.detail.laden')">
        <Skeleton v-for="n in 5" :key="n" class="h-5 w-full" />
      </div>

      <Alert v-else-if="verwijderd" role="status" data-testid="drawer-verwijderd">
        <AlertDescription class="flex flex-col gap-3">
          <span>{{ t("dossiers.detail.verwijderd") }}</span>
          <Button variant="outline" size="sm" class="self-start" @click="sluit(false)">
            {{ t("dossiers.detail.sluiten") }}
          </Button>
        </AlertDescription>
      </Alert>

      <Alert v-else-if="nietGevonden" role="status" data-testid="drawer-niet-gevonden">
        <AlertDescription>{{ t("dossiers.detail.nietGevonden") }}</AlertDescription>
      </Alert>

      <Alert v-else-if="fout" variant="destructive" role="alert" data-testid="drawer-fout">
        <AlertDescription class="flex items-center justify-between gap-4">
          <span>{{ foutMelding }}</span>
          <Button variant="outline" size="sm" @click="laad">{{ t("status.opnieuw") }}</Button>
        </AlertDescription>
      </Alert>

      <dl
        v-else-if="dossier"
        :class="cn('grid grid-cols-[auto_1fr] gap-x-4 gap-y-3 rounded-md p-2 text-sm', flash && 'bg-highlight motion-safe:animate-in motion-safe:fade-in')"
        data-testid="drawer-detail"
      >
        <template v-for="[sleutel, waarde] in velden" :key="sleutel">
          <dt class="text-muted-foreground">{{ t(`dossiers.kolommen.${sleutel}`) }}</dt>
          <dd class="font-medium">{{ waarde }}</dd>
        </template>
        <dt class="text-muted-foreground">{{ t("dossiers.kolommen.status") }}</dt>
        <dd>
          <Badge :variant="dossier.status === 'Open' ? 'secondary' : 'default'">
            {{ t(`dossiers.status.${dossier.status}`) }}
          </Badge>
        </dd>
      </dl>

      <DossierOverdracht
        v-if="dossier && !laden && !verwijderd && !fout"
        :dossier-id="dossier.dossierId"
        :dossiernummer="dossier.dossiernummer"
        @overgedragen="bijOvergedragen"
      />
      <Financieringsacties v-if="dossier && !laden && !verwijderd && !fout"
        :key="dossier.dossierId" :dossier-id="dossier.dossierId"
        :financiering-ids="dossier.financieringIds" :aantal-financieringen="dossier.aantalFinancieringen"
        @verzoek="toonVerzoek" />
    </SheetContent>
  </Sheet>
</template>
