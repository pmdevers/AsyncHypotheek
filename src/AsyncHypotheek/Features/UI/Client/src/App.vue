<script setup lang="ts">
import { onMounted, onUnmounted } from 'vue'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { useStreamStore } from '@/stores/stream'

const stream = useStreamStore()
const endpoint = import.meta.env.VITE_SSE_URL?.trim() || '/api/events'

onMounted(() => {
  stream.connect(endpoint)
})
onUnmounted(() => stream.disconnect())
</script>

<template>
  <main class="mx-auto max-w-4xl space-y-8 px-6 py-12">
    <header class="space-y-2">
      <p class="text-sm font-medium text-muted-foreground">AsyncHypotheek</p>
      <h1 class="text-3xl font-semibold tracking-tight">Event stream</h1>
      <p class="text-muted-foreground">A starting point for the application's live state.</p>
    </header>

    <Card>
      <CardHeader>
        <div class="flex flex-wrap items-center justify-between gap-4">
          <div class="space-y-1">
            <CardTitle>Connection</CardTitle>
            <CardDescription>{{ endpoint }}</CardDescription>
          </div>
          <Badge :variant="stream.status === 'connected' ? 'default' : 'secondary'">
            {{ stream.status }}
          </Badge>
        </div>
      </CardHeader>
      <CardContent class="space-y-4">
        <p v-if="stream.error" role="alert" class="text-sm text-destructive">{{ stream.error }}</p>
        <Button variant="outline" @click="stream.connect(endpoint)">
          Reconnect
        </Button>
      </CardContent>
    </Card>

    <Card>
      <CardHeader>
        <CardTitle>Recent events</CardTitle>
        <CardDescription>Up to 50 JSON messages from the stream, newest first.</CardDescription>
      </CardHeader>
      <CardContent>
        <p v-if="stream.events.length === 0" class="text-sm text-muted-foreground">
          No events received yet.
        </p>
        <ol v-else class="space-y-3">
          <li v-for="(event, index) in stream.events" :key="`${event.receivedAt}-${index}`"
              class="rounded-lg border bg-muted/40 p-4">
            <div class="flex flex-wrap gap-x-4 text-xs text-muted-foreground">
              <time :datetime="event.receivedAt">{{ event.receivedAt }}</time>
              <span v-if="event.id">ID: {{ event.id }}</span>
            </div>
            <pre class="mt-3 overflow-x-auto whitespace-pre-wrap break-all text-sm">{{ JSON.stringify(event.data, null, 2) }}</pre>
          </li>
        </ol>
      </CardContent>
    </Card>
  </main>
</template>
