<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref } from "vue"
import { useI18n } from "vue-i18n"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { useApi } from "@/features/auth/useApi"
import { foutSleutel } from "@/i18n"
import { ApiError } from "@/lib/api"
import { dossiersPath } from "./api"
import FinancieringVoorbereiden from "./FinancieringVoorbereiden.vue"
import type { Financieringsopzet } from "./financieringsopzet"
import { maakVerzoeksleutel, type Ontvangst } from "./verzoeken"

const props = defineProps<{ dossierId: string; financieringIds?: string[]; aantalFinancieringen: number }>()
const emit = defineEmits<{ verzoek: [id: string] }>()
const { t } = useI18n()
const api = useApi()
const beschikbaar = ref(false)
const financieringId = ref("")
const gekozenId = ref("")
const gekoppeld = computed(() => props.financieringIds ?? [])
const kanIndienen = computed(() => gekoppeld.value.includes(gekozenId.value))
const bezig = ref(false)
const fout = ref<string | null>(null)
const controller = new AbortController()
const verzoeksleutel = maakVerzoeksleutel()
const geldig = computed(() => /^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/i.test(financieringId.value.trim())
  && financieringId.value.trim() !== "00000000-0000-0000-0000-000000000000")

onMounted(async () => {
  try {
    beschikbaar.value = (await api.get<{ enabled: boolean }>(`${dossiersPath}/aanvragen`, { signal: controller.signal })).enabled
  } catch {
    // Not available in legacy mode.
  }
})
onUnmounted(() => controller.abort())

async function verstuur(actie: string, gegevens: { financieringId: string } | { opzet: Financieringsopzet }) {
  if (bezig.value) return
  fout.value = null
  bezig.value = true
  try {
    const invoer = `${props.dossierId}:${actie}:${JSON.stringify(gegevens)}`
    const antwoord = await api.post<Ontvangst>(`${dossiersPath}/${encodeURIComponent(props.dossierId)}/${actie}`,
      gegevens, verzoeksleutel.voor(invoer))
    verzoeksleutel.bevestig(invoer)
    if (antwoord.verzoekId) emit("verzoek", antwoord.verzoekId)
  } catch (error) {
    fout.value = foutSleutel(error instanceof ApiError ? error.code : null)
  } finally {
    bezig.value = false
  }
}
</script>

<template>
  <section v-if="beschikbaar" class="mt-4 flex flex-col gap-3">
    <FinancieringVoorbereiden :bezig="bezig" @voorbereiden="opzet => verstuur('financieringen/voorbereiden', { opzet })" />

    <Label for="dossier-financiering">{{ t("dossierVerzoek.financieringId") }}</Label>
    <Input id="dossier-financiering" v-model="financieringId" :disabled="bezig" autocomplete="off" maxlength="36" />
    <p class="text-sm text-muted-foreground">{{ t("dossierVerzoek.financieringHulp") }}</p>
    <Button class="self-start" variant="outline" :disabled="!geldig || bezig"
      @click="verstuur('financieringen', { financieringId: financieringId.trim().toLowerCase() })">
      {{ t("dossierVerzoek.koppelen") }}
    </Button>

    <Label for="gekoppelde-financiering">{{ t("dossierVerzoek.gekoppeld") }}</Label>
    <select id="gekoppelde-financiering" v-model="gekozenId" :disabled="bezig || !gekoppeld.length"
      class="border-input bg-background rounded-md border px-3 py-2 text-sm">
      <option disabled value="">{{ t("dossierVerzoek.kiesFinanciering") }}</option>
      <option v-for="id in gekoppeld" :key="id" :value="id">{{ id }}</option>
    </select>
    <p v-if="!gekoppeld.length" class="text-sm text-muted-foreground">
      {{ t(aantalFinancieringen ? "dossierVerzoek.koppelingenOnbeschikbaar" : "dossierVerzoek.geenKoppelingen") }}
    </p>
    <Button class="self-start" :disabled="!kanIndienen || bezig"
      @click="kanIndienen && verstuur('offerte-aanvragen', { financieringId: gekozenId })">
      {{ t("dossierVerzoek.indienen") }}
    </Button>
    <Alert v-if="fout" variant="destructive" role="alert">
      <AlertDescription>{{ t(fout) }}</AlertDescription>
    </Alert>
  </section>
</template>
