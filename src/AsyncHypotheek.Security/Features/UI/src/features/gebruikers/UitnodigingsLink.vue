<script setup lang="ts">
import { computed, ref } from "vue"
import { useI18n } from "vue-i18n"
import { Button } from "@/components/ui/button"
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import type { Uitnodiging } from "./types"

const props = defineProps<{ uitnodiging: Uitnodiging }>()
defineEmits<{ sluiten: [] }>()

const { t } = useI18n()
const gekopieerd = ref<boolean | null>(null)

// The API returns a path relative to the portal host; make it a full link for hand-over.
const link = computed(() =>
  props.uitnodiging.inviteLink.startsWith("/")
    ? `${globalThis.location.origin}${props.uitnodiging.inviteLink}`
    : props.uitnodiging.inviteLink,
)
const verlooptOp = computed(() => new Date(props.uitnodiging.expiresAt).toLocaleString("nl-NL"))

async function kopieer() {
  try {
    await navigator.clipboard.writeText(link.value)
    gekopieerd.value = true
  } catch {
    gekopieerd.value = false
  }
}
</script>

<template>
  <Card role="region" :aria-label="t('uitnodiging.titel', { email: uitnodiging.email })">
    <CardHeader>
      <CardTitle>{{ t("uitnodiging.titel", { email: uitnodiging.email }) }}</CardTitle>
    </CardHeader>
    <CardContent class="flex flex-col gap-3">
      <p class="text-sm font-medium" data-testid="eenmalig">{{ t("uitnodiging.eenmalig") }}</p>
      <div class="flex flex-col gap-2">
        <Label for="uitnodigingslink">{{ t("uitnodiging.linkLabel") }}</Label>
        <div class="flex gap-2">
          <Input id="uitnodigingslink" :model-value="link" readonly @focus="($event.target as HTMLInputElement).select()" />
          <Button type="button" @click="kopieer">{{ t("uitnodiging.kopieren") }}</Button>
        </div>
        <p v-if="gekopieerd === true" role="status" class="text-sm text-muted-foreground">{{ t("uitnodiging.gekopieerd") }}</p>
        <p v-if="gekopieerd === false" role="alert" class="text-sm text-destructive">{{ t("uitnodiging.kopierenMislukt") }}</p>
      </div>
      <p class="text-sm text-muted-foreground">{{ t("uitnodiging.verlooptOp", { datum: verlooptOp }) }}</p>
      <div>
        <Button type="button" variant="outline" @click="$emit('sluiten')">{{ t("uitnodiging.sluiten") }}</Button>
      </div>
    </CardContent>
  </Card>
</template>
