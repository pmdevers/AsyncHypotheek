<script setup lang="ts">
// Variant C: search-first card list; detail is a full page with a back link (routing-based).
import { computed } from "vue"
import { state, filtered, totaal, euro, isNieuw } from "./store"
import LiveBadge from "./LiveBadge.vue"
const sel = computed(() => state.dossiers.find((d) => d.id === state.selected))
</script>
<template>
  <div class="mx-auto max-w-3xl p-8">
    <template v-if="!sel">
      <div class="mb-6 text-center"><h1 class="mb-3 text-3xl font-semibold">Welk dossier zoekt u?</h1>
        <input v-model="state.zoek" autofocus placeholder="Naam hypotheekgever" class="w-full rounded-full border px-5 py-3 text-lg shadow" />
        <div class="mt-2"><LiveBadge /></div></div>
      <div class="space-y-2">
        <button v-for="d in filtered().slice(0, 8)" :key="d.id" class="flex w-full justify-between rounded-lg bg-white p-4 text-left shadow transition-colors duration-1000"
                :class="isNieuw(d) && 'bg-yellow-100'" @click="state.selected = d.id">
          <span class="font-medium">{{ d.hypotheekgever }}</span><span class="text-slate-500">{{ euro(totaal(d)) }}</span>
        </button>
        <p v-if="filtered().length > 8" class="text-center text-sm text-slate-500">+ {{ filtered().length - 8 }} meer, verfijn uw zoekopdracht</p>
      </div>
    </template>
    <template v-else>
      <button class="mb-4 text-blue-600" @click="state.selected = null">← Terug naar dossiers</button>
      <h1 class="text-2xl font-semibold">{{ sel.hypotheekgever }}</h1><LiveBadge />
      <ol class="mt-6 space-y-3 border-l-2 pl-4">
        <li v-for="f in sel.financieringen" :key="f.naam" class="rounded p-2 transition-colors duration-1000" :class="isNieuw(sel) && 'bg-yellow-100'">
          <b>{{ f.naam }}</b>: {{ euro(f.bedrag) }}, {{ f.leningdelen }} leningdeel/delen</li>
      </ol>
    </template>
  </div>
</template>
