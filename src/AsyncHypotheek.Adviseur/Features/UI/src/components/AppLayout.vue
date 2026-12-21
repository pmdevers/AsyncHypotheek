<script setup lang="ts">
import { computed } from "vue"
import { useRoute } from "vue-router"
import TopBar from "@/components/TopBar.vue"

const route = useRoute()
const bare = computed(() => route.meta.layout === "bare")
</script>

<template>
  <div class="min-h-screen bg-background text-foreground">
    <TopBar v-if="!bare" />
    <main :class="bare ? 'flex min-h-screen items-center justify-center p-6' : 'mx-auto max-w-6xl px-6 pt-20 pb-8'">
      <slot />
    </main>
  </div>
</template>
