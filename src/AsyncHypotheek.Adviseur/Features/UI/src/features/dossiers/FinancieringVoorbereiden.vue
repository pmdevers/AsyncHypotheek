<script setup lang="ts">
import { ref } from "vue"
import { useI18n } from "vue-i18n"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { maakOpzet, type Financieringsopzet, type LeningdeelFormulier } from "./financieringsopzet"

defineProps<{ bezig: boolean }>()
const emit = defineEmits<{ voorbereiden: [opzet: Financieringsopzet] }>()
const { t } = useI18n()
const totaal = ref("")
const valuta = ref<"EUR" | "USD">("EUR")
const fout = ref(false)

function nieuwDeel(): LeningdeelFormulier {
  // Generate once per row, so retrying the same form also retries the same payload.
  return { leningdeelId: crypto.randomUUID(), startdatum: "", looptijd: "", rentevasteperiode: "", bedrag: "" }
}

const delen = ref([nieuwDeel()])

function voorbereiden() {
  const opzet = maakOpzet(totaal.value, valuta.value, delen.value)
  fout.value = opzet === null
  if (opzet) emit("voorbereiden", opzet)
}
</script>

<template>
  <details class="rounded-md border p-3">
    <summary class="cursor-pointer font-medium">{{ t("financieringsopzet.titel") }}</summary>
    <form class="mt-3" @submit.prevent="voorbereiden">
      <fieldset :disabled="bezig" class="flex flex-col gap-3">
        <Label for="financiering-totaal">{{ t("financieringsopzet.totaal") }}</Label>
        <Input id="financiering-totaal" v-model="totaal" inputmode="decimal" required />
        <Label for="financiering-valuta">{{ t("financieringsopzet.valuta") }}</Label>
        <select id="financiering-valuta" v-model="valuta" class="border-input bg-background rounded-md border px-3 py-2 text-sm">
          <option value="EUR">EUR</option>
          <option value="USD">USD</option>
        </select>

        <fieldset v-for="(deel, index) in delen" :key="deel.leningdeelId" class="flex flex-col gap-3 rounded-md border p-3">
          <legend class="px-1 text-sm font-medium">{{ t("financieringsopzet.leningdeel", { nummer: index + 1 }) }}</legend>
          <Label :for="`leenbedrag-${index}`">{{ t("financieringsopzet.bedrag") }}</Label>
          <Input :id="`leenbedrag-${index}`" v-model="deel.bedrag" inputmode="decimal" required />
          <Label :for="`startdatum-${index}`">{{ t("financieringsopzet.startdatum") }}</Label>
          <Input :id="`startdatum-${index}`" v-model="deel.startdatum" type="date" required />
          <Label :for="`looptijd-${index}`">{{ t("financieringsopzet.looptijd") }}</Label>
          <Input :id="`looptijd-${index}`" v-model="deel.looptijd" type="number" min="1" step="1" required />
          <Label :for="`rentevast-${index}`">{{ t("financieringsopzet.rentevast") }}</Label>
          <Input :id="`rentevast-${index}`" v-model="deel.rentevasteperiode" type="number" min="1" step="1" required />
          <Button v-if="delen.length > 1" type="button" class="self-start" variant="outline"
            @click="delen.splice(index, 1)">{{ t("financieringsopzet.verwijderen") }}</Button>
        </fieldset>

        <Button type="button" class="self-start" variant="outline" :disabled="delen.length >= 100"
          @click="delen.push(nieuwDeel())">{{ t("financieringsopzet.toevoegen") }}</Button>
        <p v-if="fout" role="alert" class="text-sm text-destructive">{{ t("financieringsopzet.ongeldig") }}</p>
        <Button type="submit" class="self-start">{{ t("financieringsopzet.versturen") }}</Button>
      </fieldset>
    </form>
  </details>
</template>
