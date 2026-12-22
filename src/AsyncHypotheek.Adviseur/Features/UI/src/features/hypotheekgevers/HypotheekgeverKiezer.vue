<script setup lang="ts">
import ZoekKiezer from "@/components/ZoekKiezer.vue"
import { useApi } from "@/features/auth/useApi"
import { zoekHypotheekgevers, type HypotheekgeverItem } from "./api"

defineProps<{ id: string; label: string; modelValue: HypotheekgeverItem | null; disabled?: boolean }>()
defineEmits<{ "update:modelValue": [waarde: HypotheekgeverItem | null] }>()

const api = useApi()
const zoek = (term: string, signal: AbortSignal) => zoekHypotheekgevers(api, term, signal)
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
