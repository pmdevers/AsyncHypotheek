<script setup lang="ts">
import { onMounted, onUnmounted, ref } from "vue"
import { state } from "./store"
import VariantA from "./VariantA.vue"
import VariantB from "./VariantB.vue"
import VariantC from "./VariantC.vue"

const keys = ["A", "B", "C"]
const names: Record<string, string> = { A: "Tabel + zijpaneel", B: "Master-detail", C: "Zoek eerst, detail op eigen pagina" }
const variant = ref(new URLSearchParams(location.search).get("variant") ?? "A")
const go = (d: number) => {
  variant.value = keys[(keys.indexOf(variant.value) + d + keys.length) % keys.length]!
  history.replaceState(null, "", `?variant=${variant.value}`)
}
const onKey = (e: KeyboardEvent) => {
  if ((e.target as HTMLElement).closest("input,textarea")) return
  if (e.key === "ArrowLeft") go(-1)
  if (e.key === "ArrowRight") go(1)
}
onMounted(() => addEventListener("keydown", onKey))
onUnmounted(() => removeEventListener("keydown", onKey))
</script>

<template>
  <div class="min-h-screen bg-slate-50 text-slate-900">
    <VariantA v-if="variant === 'A'" />
    <VariantB v-else-if="variant === 'B'" />
    <VariantC v-else />
    <div class="fixed bottom-4 left-1/2 flex -translate-x-1/2 items-center gap-3 rounded-full bg-black px-4 py-2 text-sm text-white shadow-xl">
      <button @click="go(-1)">←</button>
      <span>{{ variant }} ({{ names[variant] }})</span>
      <button @click="go(1)">→</button>
      <button class="ml-2 rounded bg-white/20 px-2" @click="state.live = state.live === 'verbonden' ? 'verbroken' : 'verbonden'">
        live: {{ state.live }}
      </button>
    </div>
  </div>
</template>
