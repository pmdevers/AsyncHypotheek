<script setup lang="ts">
import { computed, ref } from "vue"
import { useI18n } from "vue-i18n"
import { RouterLink, useRoute } from "vue-router"
import { Button } from "@/components/ui/button"
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { foutSleutel } from "@/i18n"
import { ApiError } from "@/lib/api"
import { useApi } from "./useApi"

const { t } = useI18n()
const route = useRoute()
const api = useApi()

const token = computed(() => (typeof route.query.token === "string" ? route.query.token : ""))
const password = ref("")
const herhaling = ref("")
const bezig = ref(false)
const klaar = ref(false)
const fout = ref<string | null>(null)

async function submit() {
  if (bezig.value) return
  if (password.value !== herhaling.value) {
    fout.value = t("auth.wachtwoordenVerschillen")
    return
  }
  bezig.value = true
  fout.value = null
  try {
    await api.post("/auth/password", { token: token.value, password: password.value })
    klaar.value = true
  } catch (error) {
    fout.value = t(foutSleutel(error instanceof ApiError ? error.code : null))
  } finally {
    bezig.value = false
  }
}
</script>

<template>
  <Card class="w-full max-w-sm">
    <form v-if="!klaar" @submit.prevent="submit">
      <CardHeader>
        <CardTitle>{{ t("auth.wachtwoordInstellen") }}</CardTitle>
        <CardDescription>{{ t("app.naam") }}</CardDescription>
      </CardHeader>
      <CardContent class="flex flex-col gap-4 py-4">
        <p v-if="!token" role="alert" class="text-sm text-destructive">{{ t("fouten.uitnodiging_ongeldig") }}</p>
        <p v-if="fout" role="alert" class="text-sm text-destructive">{{ fout }}</p>
        <div class="flex flex-col gap-2">
          <Label for="nieuw">{{ t("auth.nieuwWachtwoord") }}</Label>
          <Input id="nieuw" v-model="password" type="password" autocomplete="new-password" required />
        </div>
        <div class="flex flex-col gap-2">
          <Label for="herhaling">{{ t("auth.herhaalWachtwoord") }}</Label>
          <Input id="herhaling" v-model="herhaling" type="password" autocomplete="new-password" required />
        </div>
      </CardContent>
      <CardFooter>
        <Button type="submit" class="w-full" :disabled="bezig || !token">{{ t("auth.wachtwoordOpslaan") }}</Button>
      </CardFooter>
    </form>
    <template v-else>
      <CardHeader>
        <CardTitle>{{ t("auth.wachtwoordIngesteld") }}</CardTitle>
      </CardHeader>
      <CardFooter>
        <Button as-child class="w-full"><RouterLink to="/login">{{ t("auth.inloggen") }}</RouterLink></Button>
      </CardFooter>
    </template>
  </Card>
</template>
