<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref } from "vue"
import { useRoute, useRouter } from "vue-router"

type Variant = "A" | "B" | "C"

const route = useRoute()
const router = useRouter()
const variants: Array<{ key: Variant; name: string }> = [
  { key: "A", name: "Actie eerst" },
  { key: "B", name: "Historie eerst" },
  { key: "C", name: "Diagnose eerst" },
]

const currentVariant = computed<Variant>(() => {
  const value = String(route.query.variant ?? "A").toUpperCase()
  return variants.some((item) => item.key === value) ? value as Variant : "A"
})

const submitted = ref(false)

function selectVariant(key: Variant) {
  void router.replace({ query: { ...route.query, variant: key } })
}

function cycle(direction: 1 | -1) {
  const index = variants.findIndex((item) => item.key === currentVariant.value)
  const next = (index + direction + variants.length) % variants.length
  selectVariant(variants[next].key)
}

function handleKeydown(event: KeyboardEvent) {
  const target = event.target as HTMLElement | null
  if (target?.matches("input, textarea, [contenteditable='true']")) return
  if (event.key === "ArrowLeft") cycle(-1)
  if (event.key === "ArrowRight") cycle(1)
}

onMounted(() => window.addEventListener("keydown", handleKeydown))
onUnmounted(() => window.removeEventListener("keydown", handleKeydown))

const steps = computed(() => [
  { label: "Workflow geregistreerd", detail: "Actie-id wf-7e2a", state: "done" },
  { label: "MedewerkerCreated", detail: "Medewerker-id 01J...", state: submitted.value ? "done" : "pending" },
  { label: "UserInvited", detail: "Verwacht op user-events", state: submitted.value ? "active" : "pending" },
])
</script>

<template>
  <main class="min-h-screen bg-slate-950 px-6 py-10 text-slate-100">
    <div class="mx-auto max-w-7xl">
      <div class="mb-8 flex items-end justify-between gap-6">
        <div>
          <p class="mb-2 text-xs font-semibold uppercase tracking-[0.3em] text-cyan-300">Prototype</p>
          <h1 class="text-3xl font-semibold tracking-tight">Developer workflows</h1>
          <p class="mt-2 max-w-2xl text-sm text-slate-400">
            Drie mogelijke manieren om een geregistreerde Kafka-workflow te starten en te inspecteren.
          </p>
        </div>
        <div class="rounded-full border border-amber-300/30 bg-amber-300/10 px-4 py-2 text-xs text-amber-200">
          Alleen voorbeelddata
        </div>
      </div>

      <!-- Variant A: actie eerst -->
      <section v-if="currentVariant === 'A'" class="grid gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
        <form class="rounded-3xl border border-slate-800 bg-slate-900 p-8 shadow-2xl" @submit.prevent="submitted = true">
          <div class="mb-8 flex items-start justify-between gap-4">
            <div>
              <p class="text-sm text-cyan-300">Actie 01</p>
              <h2 class="mt-1 text-2xl font-semibold">Adviseur aanmaken</h2>
              <p class="mt-2 text-sm text-slate-400">Start één veilige, geregistreerde workflow.</p>
            </div>
            <span class="rounded-full bg-emerald-400/10 px-3 py-1 text-xs text-emerald-300">Beschikbaar</span>
          </div>
          <div class="grid gap-5 md:grid-cols-2">
            <label class="text-sm text-slate-300">Voornaam<input class="mt-2 w-full rounded-xl border border-slate-700 bg-slate-950 px-4 py-3 text-slate-100 outline-none focus:border-cyan-300" value="Patrick" /></label>
            <label class="text-sm text-slate-300">Achternaam<input class="mt-2 w-full rounded-xl border border-slate-700 bg-slate-950 px-4 py-3 text-slate-100 outline-none focus:border-cyan-300" value="Evers" /></label>
            <label class="text-sm text-slate-300 md:col-span-2">E-mail<input class="mt-2 w-full rounded-xl border border-slate-700 bg-slate-950 px-4 py-3 text-slate-100 outline-none focus:border-cyan-300" value="patrick@example.test" type="email" /></label>
          </div>
          <div class="mt-8 flex items-center justify-between border-t border-slate-800 pt-6">
            <p class="text-xs text-slate-500">Target: Aspire lokaal · geen raw Kafka</p>
            <button class="rounded-xl bg-cyan-300 px-5 py-3 text-sm font-semibold text-slate-950 transition hover:bg-cyan-200" type="submit">Workflow starten</button>
          </div>
        </form>
        <aside class="rounded-3xl border border-slate-800 bg-slate-900 p-6">
          <p class="text-xs font-semibold uppercase tracking-widest text-slate-500">Live resultaat</p>
          <div class="mt-6 space-y-6">
            <div v-for="step in steps" :key="step.label" class="flex gap-4">
              <div :class="['mt-1 h-3 w-3 shrink-0 rounded-full', step.state === 'done' ? 'bg-emerald-300' : step.state === 'active' ? 'bg-cyan-300 shadow-[0_0_16px_#67e8f9]' : 'bg-slate-700']" />
              <div><p class="text-sm font-medium">{{ step.label }}</p><p class="mt-1 text-xs text-slate-500">{{ step.detail }}</p></div>
            </div>
          </div>
        </aside>
      </section>

      <!-- Variant B: historie eerst -->
      <section v-else-if="currentVariant === 'B'" class="grid gap-6 lg:grid-cols-[minmax(0,1.3fr)_minmax(18rem,0.7fr)]">
        <div class="rounded-3xl border border-slate-800 bg-slate-900 p-6">
          <div class="mb-6 flex items-center justify-between"><div><p class="text-xs uppercase tracking-widest text-slate-500">Workflow history</p><h2 class="mt-2 text-2xl font-semibold">Recente acties</h2></div><button class="rounded-xl border border-slate-700 px-4 py-2 text-sm text-slate-300">Nieuwe actie</button></div>
          <div class="overflow-hidden rounded-2xl border border-slate-800">
            <div v-for="(row, index) in ['Adviseur aanmaken · Uitgenodigd', 'Adviseur aanmaken · Unknown', 'Adviseur aanmaken · Failed']" :key="row" class="flex items-center justify-between border-b border-slate-800 px-5 py-5 last:border-0">
              <div><p class="text-sm font-medium">{{ row.split(" · ")[0] }}</p><p class="mt-1 font-mono text-xs text-slate-500">wf-{{ 7 - index }}e2a · 2 min geleden</p></div>
              <span :class="['rounded-full px-3 py-1 text-xs', index === 0 ? 'bg-emerald-400/10 text-emerald-300' : index === 1 ? 'bg-amber-400/10 text-amber-300' : 'bg-rose-400/10 text-rose-300']">{{ row.split(" · ")[1] }}</span>
            </div>
          </div>
        </div>
        <aside class="rounded-3xl border border-cyan-300/20 bg-cyan-300/5 p-6">
          <p class="text-xs uppercase tracking-widest text-cyan-300">Geselecteerd</p>
          <h2 class="mt-2 text-xl font-semibold">Adviseur aanmaken</h2>
          <dl class="mt-6 space-y-4 text-sm"><div class="flex justify-between gap-4"><dt class="text-slate-500">Status</dt><dd class="text-emerald-300">Uitgenodigd</dd></div><div class="flex justify-between gap-4"><dt class="text-slate-500">Action-id</dt><dd class="font-mono text-xs">act-01J...</dd></div><div class="flex justify-between gap-4"><dt class="text-slate-500">Duur</dt><dd>4,2 s</dd></div></dl>
          <button class="mt-8 w-full rounded-xl bg-slate-100 px-4 py-3 text-sm font-semibold text-slate-950">Details bekijken</button>
        </aside>
      </section>

      <!-- Variant C: diagnose eerst -->
      <section v-else class="grid gap-6 lg:grid-cols-[18rem_minmax(0,1fr)]">
        <aside class="rounded-3xl border border-slate-800 bg-slate-900 p-6">
          <p class="text-xs uppercase tracking-widest text-slate-500">Workflow</p>
          <p class="mt-3 font-mono text-sm text-cyan-200">wf-7e2a-91b</p>
          <div class="mt-8 space-y-3"><button class="w-full rounded-xl bg-cyan-300 px-4 py-3 text-left text-sm font-semibold text-slate-950">Overzicht</button><button class="w-full rounded-xl px-4 py-3 text-left text-sm text-slate-400 hover:bg-slate-800">Berichten</button><button class="w-full rounded-xl px-4 py-3 text-left text-sm text-slate-400 hover:bg-slate-800">Reconciliatie</button></div>
        </aside>
        <div class="rounded-3xl border border-slate-800 bg-slate-900 p-8">
          <div class="flex items-start justify-between"><div><p class="text-xs uppercase tracking-widest text-slate-500">Diagnose</p><h2 class="mt-2 text-2xl font-semibold">Adviseur aanmaken</h2></div><span class="rounded-full bg-cyan-400/10 px-3 py-1 text-xs text-cyan-200">CommandPublished</span></div>
          <div class="mt-10 border-l border-slate-700 pl-8">
            <div v-for="step in steps" :key="step.label" class="relative pb-10 last:pb-0"><span class="absolute -left-[2.38rem] top-0 h-4 w-4 rounded-full border-4 border-slate-900 bg-cyan-300" /><p class="text-sm font-medium">{{ step.label }}</p><p class="mt-2 text-sm text-slate-400">{{ step.detail }}</p><p class="mt-2 font-mono text-xs text-slate-600">x-correlation-id · 6ace... · 12:04:31</p></div>
          </div>
          <div class="mt-10 rounded-2xl border border-amber-300/20 bg-amber-300/5 p-5"><p class="text-sm font-medium text-amber-200">Wacht op bevestiging</p><p class="mt-1 text-sm text-slate-400">Geen automatische retry. Reconcileer opnieuw wanneer de read modelstatus beschikbaar is.</p></div>
        </div>
      </section>
    </div>

    <nav aria-label="Prototype variant" class="fixed bottom-6 left-1/2 flex -translate-x-1/2 items-center gap-4 rounded-full border border-slate-700 bg-slate-900/95 px-3 py-2 shadow-2xl backdrop-blur">
      <button class="rounded-full px-3 py-1 text-lg text-slate-300 hover:bg-slate-800" aria-label="Vorige variant" @click="cycle(-1)">←</button>
      <span class="min-w-32 text-center text-xs font-medium text-slate-200">{{ currentVariant }} · {{ variants.find((item) => item.key === currentVariant)?.name }}</span>
      <button class="rounded-full px-3 py-1 text-lg text-slate-300 hover:bg-slate-800" aria-label="Volgende variant" @click="cycle(1)">→</button>
    </nav>
  </main>
</template>
