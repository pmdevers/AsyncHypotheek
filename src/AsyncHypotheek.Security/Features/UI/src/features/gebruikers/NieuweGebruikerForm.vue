<script setup lang="ts">
import { ref } from "vue"
import { useI18n } from "vue-i18n"
import { Button } from "@/components/ui/button"
import { Card, CardContent, CardFooter, CardHeader, CardTitle } from "@/components/ui/card"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { foutSleutel } from "@/i18n"
import { ApiError } from "@/lib/api"
import { rollen, type NieuweGebruiker, type Rol } from "./types"

const props = defineProps<{ maakAan: (gebruiker: NieuweGebruiker) => Promise<void> }>()
const emit = defineEmits<{ klaar: []; annuleren: [] }>()

const { t } = useI18n()
const email = ref("")
const voornaam = ref("")
const achternaam = ref("")
const gekozen = ref<Rol[]>([])
const bezig = ref(false)
const fout = ref<string | null>(null)

async function submit() {
  if (bezig.value) return
  if (gekozen.value.length === 0) {
    fout.value = t("nieuweGebruiker.rolVerplicht")
    return
  }
  bezig.value = true
  fout.value = null
  try {
    await props.maakAan({
      email: email.value.trim(),
      voornaam: voornaam.value.trim(),
      achternaam: achternaam.value.trim(),
      roles: rollen.filter((r) => gekozen.value.includes(r)),
    })
    emit("klaar")
  } catch (error) {
    fout.value = t(foutSleutel(error instanceof ApiError ? error.code : null))
  } finally {
    bezig.value = false
  }
}
</script>

<template>
  <Card>
    <form @submit.prevent="submit">
      <CardHeader>
        <CardTitle>{{ t("nieuweGebruiker.titel") }}</CardTitle>
      </CardHeader>
      <CardContent class="flex flex-col gap-4 py-4">
        <p v-if="fout" role="alert" class="text-sm text-destructive">{{ fout }}</p>
        <div class="flex flex-col gap-2">
          <Label for="nieuw-email">{{ t("nieuweGebruiker.email") }}</Label>
          <Input id="nieuw-email" v-model="email" type="email" autocomplete="off" required />
        </div>
        <div class="grid gap-4 sm:grid-cols-2">
          <div class="flex flex-col gap-2">
            <Label for="nieuw-voornaam">{{ t("nieuweGebruiker.voornaam") }}</Label>
            <Input id="nieuw-voornaam" v-model="voornaam" autocomplete="off" required />
          </div>
          <div class="flex flex-col gap-2">
            <Label for="nieuw-achternaam">{{ t("nieuweGebruiker.achternaam") }}</Label>
            <Input id="nieuw-achternaam" v-model="achternaam" autocomplete="off" required />
          </div>
        </div>
        <fieldset class="flex flex-col gap-2">
          <legend class="mb-1 text-sm font-medium">{{ t("nieuweGebruiker.rollen") }}</legend>
          <label v-for="rol in rollen" :key="rol" class="flex items-center gap-2 text-sm">
            <input v-model="gekozen" type="checkbox" :value="rol" :data-testid="`nieuw-rol-${rol}`" />
            {{ t(`rollen.${rol}`) }}
          </label>
        </fieldset>
      </CardContent>
      <CardFooter class="gap-2">
        <Button type="submit" :disabled="bezig">{{ t("nieuweGebruiker.aanmaken") }}</Button>
        <Button type="button" variant="outline" @click="emit('annuleren')">{{ t("nieuweGebruiker.annuleren") }}</Button>
      </CardFooter>
    </form>
  </Card>
</template>
