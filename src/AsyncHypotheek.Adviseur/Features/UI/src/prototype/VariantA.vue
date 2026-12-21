<script setup lang="ts">
// Variant A: dense table, row click opens a right-hand drawer; list stays visible.
import { computed } from "vue"
import { state, filtered, totaal, euro, isNieuw } from "./store"
import LiveBadge from "./LiveBadge.vue"
const sel = computed(() => state.dossiers.find((d) => d.id === state.selected))
</script>
<template>
  <div class="mx-auto max-w-5xl p-6">
    <div class="mb-4 flex items-center justify-between">
      <h1 class="text-xl font-semibold">Mijn dossiers <span class="text-sm text-slate-500">({{ filtered().length }})</span></h1>
      <LiveBadge />
    </div>
    <input v-model="state.zoek" placeholder="Zoek op hypotheekgever…" class="mb-3 w-full rounded border bg-white px-3 py-2" />
    <table class="w-full overflow-hidden rounded bg-white text-sm shadow">
      <thead class="bg-slate-100 text-left"><tr><th class="p-2">Hypotheekgever</th><th>Financieringen</th><th>Totaal</th><th>Offerte</th></tr></thead>
      <tbody>
        <tr v-for="d in filtered()" :key="d.id" class="cursor-pointer border-t hover:bg-slate-50 transition-colors duration-1000"
            :class="[isNieuw(d) && 'bg-yellow-100', state.selected === d.id && 'bg-blue-50']" @click="state.selected = d.id">
          <td class="p-2 font-medium">{{ d.hypotheekgever }}</td><td>{{ d.financieringen.length }}</td><td>{{ euro(totaal(d)) }}</td>
          <td>{{ d.offerte ? "aangevraagd" : "–" }}</td>
        </tr>
      </tbody>
    </table>
    <div class="mt-3 flex justify-between text-sm text-slate-500"><span>Pagina 1 van 1</span><span>25 per pagina</span></div>
    <aside v-if="sel" class="fixed right-0 top-0 h-full w-96 overflow-auto bg-white p-5 shadow-2xl">
      <button class="float-right" @click="state.selected = null">✕</button>
      <h2 class="text-lg font-semibold">{{ sel.hypotheekgever }}</h2>
      <p class="mb-3 text-xs text-slate-500">Regiseur: {{ sel.regiseur }} · {{ sel.id }}</p>
      <div v-for="f in sel.financieringen" :key="f.naam" class="mb-2 rounded border p-2" :class="isNieuw(sel) && 'bg-yellow-100'">
        <div class="font-medium">{{ f.naam }}</div><div class="text-sm">{{ euro(f.bedrag) }} · {{ f.leningdelen }} leningdeel/delen</div>
      </div>
    </aside>
  </div>
</template>
