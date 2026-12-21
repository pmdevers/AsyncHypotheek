<script setup lang="ts">
import { state } from "./store"
</script>
<template>
  <span class="rounded-full px-2 py-0.5 text-xs" :class="state.live === 'verbonden' ? 'bg-green-100 text-green-800' : 'bg-amber-100 text-amber-800'">
    {{ state.live === "verbonden" ? "● live" : "○ verbinding verbroken, opnieuw verbinden…" }}
  </span>
</template>
