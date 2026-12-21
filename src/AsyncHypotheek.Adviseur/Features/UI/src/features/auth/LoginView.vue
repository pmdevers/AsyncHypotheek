<script setup lang="ts">
import { ref } from "vue"
import { useI18n } from "vue-i18n"
import { useRoute, useRouter } from "vue-router"
import { Button } from "@/components/ui/button"
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { foutSleutel } from "@/i18n"
import { ApiError } from "@/lib/api"
import { veiligeTerug } from "./guard"
import { useSession } from "./useSession"

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const session = useSession()

const email = ref("")
const password = ref("")
const bezig = ref(false)
const fout = ref<string | null>(null)

async function submit() {
  if (bezig.value) return
  bezig.value = true
  fout.value = null
  try {
    await session.login(email.value.trim(), password.value)
    await router.replace(veiligeTerug(route.query.terug))
  } catch (error) {
    fout.value = foutMelding(error)
  } finally {
    bezig.value = false
  }
}

function foutMelding(error: unknown): string {
  if (!(error instanceof ApiError)) return t("fouten.onbekend")
  if (error.status === 429 && error.retryAfter) return t("auth.wachtOpnieuw", { seconden: error.retryAfter })
  return t(foutSleutel(error.code))
}
</script>

<template>
  <Card class="w-full max-w-sm">
    <form @submit.prevent="submit">
      <CardHeader>
        <CardTitle>{{ t("auth.inloggen") }}</CardTitle>
        <CardDescription>{{ t("app.naam") }}</CardDescription>
      </CardHeader>
      <CardContent class="flex flex-col gap-4 py-4">
        <p v-if="fout" role="alert" class="text-sm text-destructive">{{ fout }}</p>
        <div class="flex flex-col gap-2">
          <Label for="email">{{ t("auth.email") }}</Label>
          <Input id="email" v-model="email" type="email" autocomplete="username" required />
        </div>
        <div class="flex flex-col gap-2">
          <Label for="wachtwoord">{{ t("auth.wachtwoord") }}</Label>
          <Input id="wachtwoord" v-model="password" type="password" autocomplete="current-password" required />
        </div>
      </CardContent>
      <CardFooter>
        <Button type="submit" class="w-full" :disabled="bezig">{{ t("auth.inloggen") }}</Button>
      </CardFooter>
    </form>
  </Card>
</template>
