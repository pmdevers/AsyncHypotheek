<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from "vue"
import { useI18n } from "vue-i18n"
import { RouterView, useRoute, useRouter } from "vue-router"
import { ArrowDownIcon } from "@lucide/vue"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import {
  Pagination,
  PaginationContent,
  PaginationNext,
  PaginationPrevious,
} from "@/components/ui/pagination"
import { Skeleton } from "@/components/ui/skeleton"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { foutSleutel } from "@/i18n"
import { ApiError } from "@/lib/api"
import { useApi } from "@/features/auth/useApi"
import { useDossiers } from "./useDossiers"
import { leesZoekopdracht, schrijfQuery } from "./zoekopdracht"
import { dossierstatussen, standaardGrootte, type DossierRij, type DossierZoekopdracht, type Sortering } from "./types"

const zoekVertraging = 300
const skeletonRijen = 5

const { t } = useI18n()
const route = useRoute()
const router = useRouter()

const zoekopdracht = computed(() => leesZoekopdracht(route.query))
const { data, laden, fout, opnieuw } = useDossiers(useApi(), zoekopdracht)

const datum = new Intl.DateTimeFormat("nl-NL", { dateStyle: "medium", timeZone: "Europe/Amsterdam" })

// --- query state in the URL ---------------------------------------------------------------

function wijzig(deel: Partial<DossierZoekopdracht>, vervang = false) {
  const query = schrijfQuery({ ...zoekopdracht.value, pagina: 1, ...deel })
  return vervang ? router.replace({ query }) : router.push({ query })
}

const zoekTekst = ref(zoekopdracht.value.zoek)
let timer: ReturnType<typeof setTimeout> | undefined

function bijZoeken() {
  clearTimeout(timer)
  timer = setTimeout(() => {
    const zoek = zoekTekst.value.trim()
    if (zoek !== zoekopdracht.value.zoek) void wijzig({ zoek }, true)
  }, zoekVertraging)
}

// Back/forward or a shared URL changes the query: keep the box in step.
watch(
  () => zoekopdracht.value.zoek,
  (zoek) => {
    if (zoek !== zoekTekst.value.trim()) {
      clearTimeout(timer)
      zoekTekst.value = zoek
    }
  },
)
onBeforeUnmount(() => clearTimeout(timer))

const statusWaarde = computed({
  get: () => zoekopdracht.value.status ?? "",
  set: (waarde: string) => void wijzig({ status: waarde ? (waarde as DossierZoekopdracht["status"]) : null }),
})

function sorteerOp(sorteer: Sortering) {
  if (zoekopdracht.value.sorteer !== sorteer) void wijzig({ sorteer })
}

function naarPagina(pagina: number) {
  void wijzig({ pagina })
}

// A page beyond the last one (shrunk result set, hand-edited URL) goes to the last page.
watch(data, (pagina) => {
  if (pagina && pagina.items.length === 0 && pagina.totaal > 0 && zoekopdracht.value.pagina > 1) {
    void router.replace({
      query: schrijfQuery({ ...zoekopdracht.value, pagina: Math.ceil(pagina.totaal / pagina.grootte) }),
    })
  }
})

// --- presentation --------------------------------------------------------------------------

const heeftFilter = computed(() => !!zoekopdracht.value.zoek || !!zoekopdracht.value.status)
const leeg = computed(() => !laden.value && !fout.value && data.value?.items.length === 0)
const foutMelding = computed(() => {
  const error = fout.value
  return t(error instanceof ApiError ? foutSleutel(error.code) : "fouten.onbekend")
})

/** Names can be empty until the Hypotheekgever arrives: fall back to the Dossiernummer. */
function hypotheekgever(rij: DossierRij): string {
  return rij.hypotheekgeverNaam.trim() || rij.dossiernummer
}

function openen(rij: DossierRij) {
  void router.push({ name: "dossier", params: { id: rij.dossierId }, query: route.query })
}
</script>

<template>
  <section class="flex flex-col gap-4">
    <h1 class="text-xl font-semibold">{{ t("dossiers.titel") }}</h1>

    <div class="flex flex-wrap items-end gap-4">
      <div class="flex flex-col gap-2">
        <Label for="zoek">{{ t("dossiers.zoeken") }}</Label>
        <Input
          id="zoek"
          v-model="zoekTekst"
          type="search"
          class="w-72"
          :placeholder="t('dossiers.zoekPlaceholder')"
          @input="bijZoeken"
        />
      </div>
      <div class="flex flex-col gap-2">
        <Label for="status">{{ t("dossiers.statusFilter") }}</Label>
        <select
          id="status"
          v-model="statusWaarde"
          class="h-9 rounded-md border border-input bg-background px-3 text-sm focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50 focus-visible:outline-none"
        >
          <option value="">{{ t("dossiers.alleStatussen") }}</option>
          <option v-for="status in dossierstatussen" :key="status" :value="status">
            {{ t(`dossiers.status.${status}`) }}
          </option>
        </select>
      </div>
    </div>

    <Alert v-if="fout" variant="destructive" role="alert" data-testid="fout">
      <AlertDescription class="flex items-center justify-between gap-4">
        <span>{{ foutMelding }}</span>
        <Button variant="outline" size="sm" @click="opnieuw">{{ t("status.opnieuw") }}</Button>
      </AlertDescription>
    </Alert>

    <Table v-else>
      <TableHeader>
        <TableRow>
          <TableHead>{{ t("dossiers.kolommen.dossiernummer") }}</TableHead>
          <TableHead :aria-sort="zoekopdracht.sorteer === 'achternaam' ? 'ascending' : 'none'">
            <button
              type="button"
              class="inline-flex items-center gap-1 rounded-sm focus-visible:ring-3 focus-visible:ring-ring/50 focus-visible:outline-none"
              data-testid="sorteer-achternaam"
              @click="sorteerOp('achternaam')"
            >
              {{ t("dossiers.kolommen.hypotheekgever") }}
              <ArrowDownIcon v-if="zoekopdracht.sorteer === 'achternaam'" class="size-3" aria-hidden="true" />
            </button>
          </TableHead>
          <TableHead>{{ t("dossiers.kolommen.regiseur") }}</TableHead>
          <TableHead class="text-right">{{ t("dossiers.kolommen.financieringen") }}</TableHead>
          <TableHead :aria-sort="zoekopdracht.sorteer === 'aangemaakt' ? 'descending' : 'none'">
            <button
              type="button"
              class="inline-flex items-center gap-1 rounded-sm focus-visible:ring-3 focus-visible:ring-ring/50 focus-visible:outline-none"
              data-testid="sorteer-aangemaakt"
              @click="sorteerOp('aangemaakt')"
            >
              {{ t("dossiers.kolommen.aangemaakt") }}
              <ArrowDownIcon v-if="zoekopdracht.sorteer === 'aangemaakt'" class="size-3" aria-hidden="true" />
            </button>
          </TableHead>
          <TableHead>{{ t("dossiers.kolommen.status") }}</TableHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        <template v-if="laden && !data">
          <TableRow v-for="n in skeletonRijen" :key="n" data-testid="skeleton-rij">
            <TableCell v-for="k in 6" :key="k"><Skeleton class="h-4 w-full" /></TableCell>
          </TableRow>
        </template>
        <TableRow v-else-if="leeg" data-testid="leeg">
          <TableCell colspan="6" class="py-8 text-center text-muted-foreground">
            {{ heeftFilter ? t("dossiers.geenResultaten") : t("dossiers.geenDossiers") }}
          </TableCell>
        </TableRow>
        <template v-else>
          <TableRow
            v-for="rij in data?.items"
            :key="rij.dossierId"
            tabindex="0"
            class="cursor-pointer focus-visible:bg-muted focus-visible:ring-3 focus-visible:ring-ring/50 focus-visible:outline-none"
            data-testid="dossier-rij"
            @click="openen(rij)"
            @keydown.enter.prevent="openen(rij)"
          >
            <TableCell class="font-medium">{{ rij.dossiernummer }}</TableCell>
            <TableCell>{{ hypotheekgever(rij) }}</TableCell>
            <TableCell>{{ rij.regiseurNaam }}</TableCell>
            <TableCell class="text-right">{{ rij.aantalFinancieringen }}</TableCell>
            <TableCell>{{ datum.format(new Date(rij.aangemaaktOp)) }}</TableCell>
            <TableCell>
              <Badge :variant="rij.status === 'Open' ? 'secondary' : 'default'">
                {{ t(`dossiers.status.${rij.status}`) }}
              </Badge>
            </TableCell>
          </TableRow>
        </template>
      </TableBody>
    </Table>

    <div v-if="data && data.totaal > data.grootte" class="flex items-center justify-between gap-4">
      <p class="text-sm text-muted-foreground" aria-live="polite">
        {{ t("dossiers.pagina", { pagina: data.pagina, totaal: Math.ceil(data.totaal / data.grootte) }) }}
      </p>
      <Pagination
        :page="zoekopdracht.pagina"
        :total="data.totaal"
        :items-per-page="data.grootte || standaardGrootte"
        :sibling-count="1"
        @update:page="naarPagina"
      >
        <PaginationContent>
          <PaginationPrevious data-testid="vorige">{{ t("dossiers.vorige") }}</PaginationPrevious>
          <PaginationNext data-testid="volgende">{{ t("dossiers.volgende") }}</PaginationNext>
        </PaginationContent>
      </Pagination>
    </div>

    <!-- Child route: the Dossier drawer (#27) renders here. -->
    <RouterView />
  </section>
</template>
