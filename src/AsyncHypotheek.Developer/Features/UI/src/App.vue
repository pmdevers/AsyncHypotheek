<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref } from "vue"

type Action = { title: string; fields: { name: string; required: boolean }[] }
type Workflow = { workflowId: string; status: string; lastUpdated: string; steps: unknown[] }

const action = ref<Action | null>(null)
const workflows = ref<Workflow[]>([])
const selected = ref<Workflow | null>(null)
const form = ref({ Voornaam: "", Achternaam: "", Email: "" })
const error = ref("")
let source: EventSource | undefined

async function request<T>(url: string, init?: RequestInit): Promise<T> {
  const response = await fetch(url, { ...init, headers: { "Content-Type": "application/json", ...(init?.headers ?? {}) } })
  if (!response.ok) throw new Error(`HTTP ${response.status}`)
  return await response.json() as T
}

async function load() {
  action.value = (await request<Action[]>("/api/developer/actions"))[0] ?? null
  workflows.value = await request<Workflow[]>("/api/developer/workflows?limit=50")
}

async function start() {
  error.value = ""
  try {
    const response = await request<{ workflowId: string }>("/api/developer/actions/adviseur-aanmaken", {
      method: "POST", body: JSON.stringify(form.value),
    })
    selected.value = await request<Workflow>(`/api/developer/workflows/${response.workflowId}`)
    await load()
  } catch (reason) { error.value = reason instanceof Error ? reason.message : "Serverfout" }
}

onMounted(() => {
  void load()
  source = new EventSource("/api/developer/workflows/realtime")
  source.addEventListener("developer-workflow", () => void load())
})
onBeforeUnmount(() => source?.close())
</script>

<template>
  <main>
    <p>Developer portal</p>
    <h1>{{ action?.title ?? "Adviseur aanmaken" }}</h1>
    <form @submit.prevent="start">
      <input v-model="form.Voornaam" placeholder="Voornaam" required />
      <input v-model="form.Achternaam" placeholder="Achternaam" required />
      <input v-model="form.Email" type="email" placeholder="E-mail" required />
      <button type="submit">Starten</button>
    </form>
    <p v-if="error" class="error">{{ error }}</p>
    <h2>Recente workflows</h2>
    <button v-for="workflow in workflows" :key="workflow.workflowId" @click="selected = workflow">
      {{ workflow.status }} — {{ workflow.workflowId }}
    </button>
    <pre v-if="selected">{{ selected }}</pre>
  </main>
</template>
