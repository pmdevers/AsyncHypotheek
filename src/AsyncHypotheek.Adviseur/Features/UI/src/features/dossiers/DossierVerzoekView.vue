<script setup lang="ts">
import { computed, ref, watch } from "vue"
import { useI18n } from "vue-i18n"
import { RouterLink, useRoute } from "vue-router"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { useApi } from "@/features/auth/useApi"
import { foutSleutel } from "@/i18n"
import { ApiError } from "@/lib/api"
import { haalUitkomst, type DossierUitkomst } from "./verzoeken"

const { t } = useI18n()
const route = useRoute()
const api = useApi()
const verzoekId = computed(() => String(route.params.verzoekId))
const uitkomst = ref<DossierUitkomst | null>(null)
const status = ref<"wachten" | "onbekend" | "fout" | "klaar">("wachten")
const versie = ref(0)
const succesCodes = new Set([
  "aangemaakt", "regisseur-gewijzigd", "financiering-aangevraagd", "financiering-gekoppeld", "offerte-aangevraagd",
])
const bericht = computed(() => {
  const resultaat = uitkomst.value
  if (!resultaat) return `dossierVerzoek.${status.value}`
  if (!resultaat.geslaagd) return foutSleutel(resultaat.code)
  return `dossierVerzoek.${succesCodes.has(resultaat.code) ? resultaat.code : "geslaagd"}`
})

watch([verzoekId, versie], ([id], _, onCleanup) => {
  const controller = new AbortController()
  let timer: ReturnType<typeof setTimeout> | undefined
  let pogingen = 0
  onCleanup(() => {
    controller.abort()
    clearTimeout(timer)
  })

  uitkomst.value = null
  status.value = "wachten"

  async function lees() {
    try {
      const antwoord = await haalUitkomst(api, id, controller.signal)
      if (controller.signal.aborted) return
      uitkomst.value = antwoord
      status.value = "klaar"
    } catch (error) {
      if (controller.signal.aborted) return
      if (error instanceof ApiError && error.status === 404) {
        if (++pogingen < 16) timer = setTimeout(() => void lees(), 2000)
        else status.value = "onbekend"
      } else {
        status.value = "fout"
      }
    }
  }
  void lees()
}, { immediate: true })
</script>

<template>
  <section class="mx-auto flex max-w-xl flex-col gap-4 p-6">
    <h1 class="text-xl font-semibold">{{ t("dossierVerzoek.titel") }}</h1>
    <Alert v-if="uitkomst" :variant="uitkomst.geslaagd ? 'default' : 'destructive'" role="status">
      <AlertDescription>
        {{ t(bericht) }}
        <p v-if="uitkomst.geslaagd && uitkomst.financieringId">
          {{ t("dossierVerzoek.financieringId") }}: <code>{{ uitkomst.financieringId }}</code>
        </p>
      </AlertDescription>
    </Alert>
    <p v-else role="status">{{ t(bericht) }}</p>
    <Button v-if="status === 'onbekend' || status === 'fout'" class="self-start" variant="outline" @click="versie++">
      {{ t("status.opnieuw") }}
    </Button>
    <RouterLink v-if="uitkomst?.geslaagd && uitkomst.financieringId && uitkomst.code !== 'offerte-aangevraagd'"
      class="self-start underline" :to="{ name: 'dossier', params: { id: uitkomst.dossierId } }">
      {{ t("dossierVerzoek.naarDossier") }}
    </RouterLink>
    <RouterLink class="self-start underline" :to="{ name: 'dossiers' }">
      {{ t("dossierVerzoek.terug") }}
    </RouterLink>
  </section>
</template>
