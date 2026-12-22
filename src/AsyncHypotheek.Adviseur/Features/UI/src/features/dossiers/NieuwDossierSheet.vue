<script setup lang="ts">
import { computed, ref, watch } from "vue"
import { useI18n } from "vue-i18n"
import { useRouter } from "vue-router"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { Sheet, SheetContent, SheetDescription, SheetHeader, SheetTitle } from "@/components/ui/sheet"
import { foutSleutel } from "@/i18n"
import { ApiError } from "@/lib/api"
import { useApi } from "@/features/auth/useApi"
import { useSession } from "@/features/auth/useSession"
import type { HypotheekgeverItem } from "@/features/hypotheekgevers/api"
import HypotheekgeverKiezer from "@/features/hypotheekgevers/HypotheekgeverKiezer.vue"
import type { MedewerkerItem } from "@/features/medewerkers/api"
import MedewerkerKiezer from "@/features/medewerkers/MedewerkerKiezer.vue"
import { maakDossier, zorgVoorHypotheekgever, type NieuwDossierOpties } from "./nieuwDossier"
import { maakVerzoeksleutel } from "./verzoeken"

const props = defineProps<{ open: boolean; opties?: NieuwDossierOpties }>()
const emit = defineEmits<{ "update:open": [open: boolean] }>()

const maxLengte = 100
const { t } = useI18n()
const router = useRouter()
const api = useApi()
const session = useSession()

const hypotheekgever = ref<HypotheekgeverItem | null>(null)
const nieuw = ref(false)
const voornaam = ref("")
const achternaam = ref("")
const regiseur = ref<MedewerkerItem | null>(null)
const bezig = ref(false)
const fout = ref<unknown>(null)
const aangemaaktId = ref<string | null>(null)
const wordtAangemaakt = ref(false)
// A Hypotheekgever created in an earlier (failed) attempt is reused, never created twice.
let gemaakteHypotheekgever: { sleutel: string; id: string } | null = null
const verzoeksleutel = maakVerzoeksleutel()

const regiseurStandaard = () =>
  session.sessie.value ? { id: session.sessie.value.subjectId, naam: session.sessie.value.name } : null

function herstel() {
  hypotheekgever.value = null
  nieuw.value = false
  voornaam.value = ""
  achternaam.value = ""
  regiseur.value = regiseurStandaard()
  bezig.value = false
  fout.value = null
  aangemaaktId.value = null
  wordtAangemaakt.value = false
  gemaakteHypotheekgever = null
}
watch(() => props.open, (open) => open && herstel(), { immediate: true })

const geldig = computed(
  () =>
    !!regiseur.value &&
    (nieuw.value ? !!voornaam.value.trim() && !!achternaam.value.trim() : !!hypotheekgever.value),
)
const foutMelding = computed(() =>
  t(fout.value instanceof ApiError ? foutSleutel(fout.value.code) : "fouten.onbekend"),
)

async function verstuur() {
  if (!geldig.value || bezig.value || !regiseur.value) return
  bezig.value = true
  fout.value = null
  try {
    let hypotheekgeverId: string
    if (nieuw.value) {
      const invoer = { voornaam: voornaam.value.trim(), achternaam: achternaam.value.trim() }
      const sleutel = JSON.stringify(invoer)
      if (gemaakteHypotheekgever?.sleutel !== sleutel) {
        gemaakteHypotheekgever = { sleutel, id: await zorgVoorHypotheekgever(api, invoer) }
      }
      hypotheekgeverId = gemaakteHypotheekgever.id
    } else {
      hypotheekgeverId = hypotheekgever.value!.id
    }
    const invoer = `${regiseur.value.id}:${hypotheekgeverId}`
    const resultaat = await maakDossier(api, regiseur.value.id, hypotheekgeverId, {
      ...props.opties,
      request: verzoeksleutel.voor(invoer),
    })
    verzoeksleutel.bevestig(invoer)
    if (resultaat.verzoekId) {
      emit("update:open", false)
      await router.push({ name: "dossier-verzoek", params: { verzoekId: resultaat.verzoekId } })
    } else if (resultaat.zichtbaar) {
      emit("update:open", false)
      await router.push({ name: "dossier", params: { id: resultaat.dossierId } })
    } else {
      aangemaaktId.value = resultaat.dossierId
      wordtAangemaakt.value = true
    }
  } catch (error) {
    fout.value = error
  } finally {
    bezig.value = false
  }
}
</script>

<template>
  <Sheet :open="open" @update:open="emit('update:open', $event)">
    <SheetContent side="right" class="overflow-y-auto p-6" data-testid="nieuw-dossier">
      <SheetHeader class="p-0">
        <SheetTitle>{{ t("nieuwDossier.titel") }}</SheetTitle>
        <SheetDescription>{{ t("nieuwDossier.beschrijving") }}</SheetDescription>
      </SheetHeader>

      <div v-if="wordtAangemaakt" class="flex flex-col gap-4">
        <Alert role="status" aria-live="polite" data-testid="wordt-aangemaakt">
          <AlertDescription>{{ t("nieuwDossier.wordtAangemaakt") }}</AlertDescription>
        </Alert>
        <Button variant="outline" @click="emit('update:open', false)">{{ t("nieuwDossier.sluiten") }}</Button>
      </div>

      <form v-else class="flex flex-col gap-4" novalidate @submit.prevent="verstuur">
        <template v-if="!nieuw">
          <HypotheekgeverKiezer
            id="nieuw-hypotheekgever"
            v-model="hypotheekgever"
            :label="t('nieuwDossier.hypotheekgever')"
            :disabled="bezig"
          />
          <Button type="button" variant="link" class="self-start px-0" :disabled="bezig" data-testid="nieuwe-hypotheekgever" @click="nieuw = true">
            {{ t("nieuwDossier.nieuweHypotheekgever") }}
          </Button>
        </template>
        <fieldset v-else class="flex flex-col gap-4 rounded-md border p-4" :disabled="bezig">
          <legend class="px-1 text-sm font-medium">{{ t("nieuwDossier.nieuweHypotheekgever") }}</legend>
          <div class="flex flex-col gap-2">
            <Label for="nieuw-voornaam">{{ t("nieuwDossier.voornaam") }}</Label>
            <Input id="nieuw-voornaam" v-model="voornaam" :maxlength="maxLengte" autocomplete="off" />
          </div>
          <div class="flex flex-col gap-2">
            <Label for="nieuw-achternaam">{{ t("nieuwDossier.achternaam") }}</Label>
            <Input id="nieuw-achternaam" v-model="achternaam" :maxlength="maxLengte" autocomplete="off" />
          </div>
          <Button type="button" variant="link" class="self-start px-0" data-testid="bestaande-hypotheekgever" @click="nieuw = false">
            {{ t("nieuwDossier.bestaandeHypotheekgever") }}
          </Button>
        </fieldset>

        <MedewerkerKiezer id="nieuw-regiseur" v-model="regiseur" :label="t('nieuwDossier.regiseur')" :disabled="bezig" />

        <Alert v-if="fout" variant="destructive" role="alert" data-testid="nieuw-fout">
          <AlertDescription>{{ foutMelding }}</AlertDescription>
        </Alert>

        <Button type="submit" :disabled="!geldig || bezig" data-testid="aanmaken">
          {{ bezig ? t("nieuwDossier.bezig") : t("nieuwDossier.aanmaken") }}
        </Button>
      </form>
    </SheetContent>
  </Sheet>
</template>
