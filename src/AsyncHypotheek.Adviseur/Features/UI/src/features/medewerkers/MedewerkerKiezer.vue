<script setup lang="ts">
import ZoekKiezer from "@/components/ZoekKiezer.vue"
import { useApi } from "@/features/auth/useApi"
import { zoekMedewerkers, type MedewerkerItem } from "./api"

defineProps<{ id: string; label: string; modelValue: MedewerkerItem | null; disabled?: boolean }>()
defineEmits<{ "update:modelValue": [waarde: MedewerkerItem | null] }>()

const api = useApi()
const zoek = (term: string, signal: AbortSignal) => zoekMedewerkers(api, term, signal)
</script>

<template>
  <ZoekKiezer
    :id="id"
    :label="label"
    :model-value="modelValue"
    :zoek="zoek"
    :disabled="disabled"
    @update:model-value="$emit('update:modelValue', $event)"
  />
</template>
