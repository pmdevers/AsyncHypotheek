<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref } from "vue"

type Workflow = { workflowId: string; status: string; lastUpdated: string; steps: unknown[] }

const workflows = ref<Workflow[]>([])
const selected = ref<Workflow | null>(null)
let source: EventSource | undefined

async function request<T>(url: string, init?: RequestInit): Promise<T> {
  const response = await fetch(url, { ...init, headers: { "Content-Type": "application/json", ...(init?.headers ?? {}) } })
  if (!response.ok) throw new Error(`HTTP ${response.status}`)
  return await response.json() as T
}

async function load() {
  workflows.value = await request<Workflow[]>("/api/developer/workflows?limit=50")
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
    <p>Gebruikers en rollen worden beheerd in het beheerportaal (/beheer).</p>
    <h2>Recente workflows</h2>
    <button v-for="workflow in workflows" :key="workflow.workflowId" @click="selected = workflow">
      {{ workflow.status }} — {{ workflow.workflowId }}
    </button>
    <pre v-if="selected">{{ selected }}</pre>
  </main>
</template>
