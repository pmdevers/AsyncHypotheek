<script setup lang="ts">
// Variant B: permanent split pane, compact list left, rich detail right (no overlay, no navigation).
import { computed } from "vue"
import { state, filtered, totaal, euro, isNieuw } from "./store"
import LiveBadge from "./LiveBadge.vue"
const sel = computed(() => state.dossiers.find((d) => d.id === state.selected) ?? filtered()[0])
</script>
<template>
  <div class="flex h-screen">
    <nav class="flex w-80 flex-col border-r bg-white">
      <div class="p-3"><div class="mb-2 flex justify-between"><b>Dossiers</b><LiveBadge /></div>
        <input v-model="state.zoek" placeholder="Zoek…" class="w-full rounded border px-2 py-1" /></div>
      <ul class="flex-1 overflow-auto">
        <li v-for="d in filtered()" :key="d.id" class="cursor-pointer border-b px-3 py-2 transition-colors duration-1000"
            :class="[sel?.id === d.id && 'bg-blue-50', isNieuw(d) && 'bg-yellow-100']" @click="state.selected = d.id">
          <div class="font-medium">{{ d.hypotheekgever }}</div>
          <div class="text-xs text-slate-500">{{ d.financieringen.length }} financiering(en) · {{ euro(totaal(d)) }}</div>
        </li>
      </ul>
    </nav>
    <main v-if="sel" class="flex-1 overflow-auto p-8">
      <h1 class="text-2xl font-semibold">{{ sel.hypotheekgever }}</h1>
      <p class="mb-6 text-slate-500">Dossier {{ sel.id }} · Regiseur {{ sel.regiseur }} · offerte {{ sel.offerte ? "aangevraagd" : "nog niet aangevraagd" }}</p>
      <div class="grid grid-cols-2 gap-4">
        <section v-for="f in sel.financieringen" :key="f.naam" class="rounded bg-white p-4 shadow transition-colors duration-1000" :class="isNieuw(sel) && 'bg-yellow-100'">
          <h3 class="font-semibold">{{ f.naam }}</h3><p class="text-2xl">{{ euro(f.bedrag) }}</p>
          <p class="text-sm text-slate-500">{{ f.leningdelen }} leningdeel/delen</p>
        </section>
      </div>
    </main>
  </div>
</template>
