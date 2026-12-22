<script setup lang="ts">
import { computed, onBeforeUnmount, ref } from "vue"
import { useI18n } from "vue-i18n"
import { useRouter } from "vue-router"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { foutSleutel } from "@/i18n"
import { ApiError } from "@/lib/api"
import { useApi } from "@/features/auth/useApi"
import { useSession } from "@/features/auth/useSession"
import { draagDossierOver, zoekMedewerkers } from "./api"
import { maakVerzoeksleutel } from "./verzoeken"
import type { Medewerker } from "./types"

const props = defineProps<{ dossierId: string; dossiernummer: string }>()
const emit = defineEmits<{ overgedragen: [naam: string] }>()

const zoekVertraging = 300

const { t } = useI18n()
const router = useRouter()
const api = useApi()
const session = useSession()

const open = ref(false)
const zoekTekst = ref("")
const resultaten = ref<Medewerker[]>([])
const zoekenBezig = ref(false)
const zoekFout = ref(false)
const gekozen = ref<Medewerker | null>(null)
const bezig = ref(false)
const fout = ref<unknown>(null)
let volgnummer = 0
let controller: AbortController | null = null
let timer: ReturnType<typeof setTimeout> | undefined
const verzoeksleutel = maakVerzoeksleutel()

// Only the current Regiseur can see (and reassign) the Dossier, so that is the signed-in Medewerker.
const kandidaten = computed(() => resultaten.value.filter((m) => m.id !== session.sessie.value?.subjectId))
const foutMelding = computed(() =>
  t(fout.value instanceof ApiError ? foutSleutel(fout.value.code) : "fouten.onbekend"),
)

async function zoek() {
  const huidig = ++volgnummer
  controller?.abort()
  controller = new AbortController()
  zoekenBezig.value = true
  zoekFout.value = false
  try {
    const lijst = await zoekMedewerkers(api, zoekTekst.value, controller.signal)
    if (huidig === volgnummer) resultaten.value = lijst
  } catch {
    if (huidig === volgnummer) zoekFout.value = true
  } finally {
    if (huidig === volgnummer) zoekenBezig.value = false
  }
}

function openen() {
  open.value = true
  fout.value = null
  void zoek()
}

function annuleer() {
  open.value = false
  gekozen.value = null
  fout.value = null
  zoekTekst.value = ""
  controller?.abort()
  clearTimeout(timer)
}

function bijZoeken() {
  clearTimeout(timer)
  timer = setTimeout(() => void zoek(), zoekVertraging)
}

function kies(medewerker: Medewerker) {
  gekozen.value = medewerker
  fout.value = null
}

async function bevestig() {
  const doel = gekozen.value
  if (!doel || bezig.value) return
  bezig.value = true
  fout.value = null
  try {
    const invoer = `${props.dossierId}:${doel.id}`
    const antwoord = await draagDossierOver(api, props.dossierId, doel.id, verzoeksleutel.voor(invoer))
    verzoeksleutel.bevestig(invoer)
    if (antwoord.verzoekId) {
      // The removal SSE may already have unmounted this form before the receipt arrives.
      if (router.currentRoute.value.params.id === props.dossierId)
        await router.push({ name: "dossier-verzoek", params: { verzoekId: antwoord.verzoekId } })
    } else {
      emit("overgedragen", doel.naam)
    }
  } catch (error) {
    fout.value = error
  } finally {
    bezig.value = false
  }
}

onBeforeUnmount(() => {
  controller?.abort()
  clearTimeout(timer)
})
</script>

<template>
  <div class="mt-6 flex flex-col gap-4" data-testid="overdracht">
    <Button v-if="!open" variant="outline" class="self-start" data-testid="overdragen" @click="openen">
      {{ t("dossiers.overdracht.actie") }}
    </Button>

    <template v-else-if="!gekozen">
      <div class="flex flex-col gap-2">
        <Label for="overdracht-zoek">{{ t("dossiers.overdracht.zoeken") }}</Label>
        <Input
          id="overdracht-zoek"
          v-model="zoekTekst"
          type="search"
          :placeholder="t('dossiers.overdracht.zoekPlaceholder')"
          @input="bijZoeken"
        />
      </div>

      <Alert v-if="zoekFout" variant="destructive" role="alert" data-testid="overdracht-zoekfout">
        <AlertDescription class="flex items-center justify-between gap-4">
          <span>{{ t("dossiers.overdracht.zoekFout") }}</span>
          <Button variant="outline" size="sm" @click="zoek">{{ t("status.opnieuw") }}</Button>
        </AlertDescription>
      </Alert>
      <p v-else-if="!zoekenBezig && kandidaten.length === 0" class="text-sm text-muted-foreground" data-testid="overdracht-leeg">
        {{ t("dossiers.overdracht.geenResultaten") }}
      </p>
      <ul v-else class="flex flex-col gap-1" :aria-busy="zoekenBezig" data-testid="overdracht-resultaten">
        <li v-for="m in kandidaten" :key="m.id">
          <Button variant="ghost" class="w-full justify-start" data-testid="overdracht-kandidaat" @click="kies(m)">
            {{ m.naam }}
          </Button>
        </li>
      </ul>

      <Button variant="outline" size="sm" class="self-start" @click="annuleer">{{ t("dossiers.overdracht.annuleren") }}</Button>
    </template>

    <template v-else>
      <Alert role="status" data-testid="overdracht-bevestiging">
        <AlertDescription>
          {{ t("dossiers.overdracht.bevestigTekst", { nummer: dossiernummer, naam: gekozen.naam }) }}
        </AlertDescription>
      </Alert>
      <Alert v-if="fout" variant="destructive" role="alert" data-testid="overdracht-fout">
        <AlertDescription>{{ foutMelding }}</AlertDescription>
      </Alert>
      <div class="flex gap-2">
        <Button :disabled="bezig" data-testid="overdracht-bevestig" @click="bevestig">
          {{ t("dossiers.overdracht.bevestigen") }}
        </Button>
        <Button variant="outline" :disabled="bezig" @click="gekozen = null">{{ t("dossiers.overdracht.terug") }}</Button>
      </div>
    </template>
  </div>
</template>
