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
import { maakVerzoeksleutel, type Ontvangst } from "./verzoeken"

const props = defineProps<{ dossierId: string }>()
const emit = defineEmits<{ verzoek: [id: string] }>()
const { t } = useI18n()
const api = useApi()
const beschikbaar = ref(false)
const financieringId = ref("")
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

async function verstuur(actie: "financieringen" | "offerte-aanvragen") {
  if (!geldig.value || bezig.value) return
  fout.value = null
  bezig.value = true
  const id = financieringId.value.trim().toLowerCase()
  try {
    const invoer = `${props.dossierId}:${actie}:${id}`
    const antwoord = await api.post<Ontvangst>(`${dossiersPath}/${encodeURIComponent(props.dossierId)}/${actie}`,
      { financieringId: id }, verzoeksleutel.voor(invoer))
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
    <Label for="dossier-financiering">{{ t("dossierVerzoek.financieringId") }}</Label>
    <Input id="dossier-financiering" v-model="financieringId" :disabled="bezig" autocomplete="off" maxlength="36" />
    <p class="text-sm text-muted-foreground">{{ t("dossierVerzoek.financieringHulp") }}</p>
    <div class="flex flex-wrap gap-2">
      <Button variant="outline" :disabled="!geldig || bezig" @click="verstuur('financieringen')">
        {{ t("dossierVerzoek.koppelen") }}
      </Button>
      <Button :disabled="!geldig || bezig" @click="verstuur('offerte-aanvragen')">
        {{ t("dossierVerzoek.indienen") }}
      </Button>
    </div>
    <Alert v-if="fout" variant="destructive" role="alert">
      <AlertDescription>{{ t(fout) }}</AlertDescription>
    </Alert>
  </section>
</template>
