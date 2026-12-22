<script setup lang="ts">
import { useI18n } from "vue-i18n"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"

export type Verbindingsstatus = "verbinden" | "verbonden" | "opnieuw" | "verbroken"

defineProps<{ status: Verbindingsstatus }>()
defineEmits<{ opnieuw: [] }>()

const { t } = useI18n()
</script>

<template>
  <div aria-live="polite" data-testid="verbinding">
    <Badge v-if="status === 'verbonden'" variant="secondary">{{ t("verbinding.live") }}</Badge>
    <Alert v-else-if="status !== 'verbinden'" data-testid="verbinding-verbroken">
      <AlertDescription class="flex items-center justify-between gap-4">
        <span>{{ status === "verbroken" ? t("verbinding.verbroken") : t("verbinding.opnieuwVerbinden") }}</span>
        <Button v-if="status === 'verbroken'" variant="outline" size="sm" @click="$emit('opnieuw')">
          {{ t("verbinding.maakOpnieuw") }}
        </Button>
      </AlertDescription>
    </Alert>
  </div>
</template>
