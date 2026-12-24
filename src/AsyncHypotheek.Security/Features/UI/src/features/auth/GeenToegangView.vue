<script setup lang="ts">
import { useI18n } from "vue-i18n"
import { Button } from "@/components/ui/button"
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card"
import { useSession } from "./useSession"

const { t } = useI18n()
const session = useSession()
</script>

<template>
  <Card class="w-full max-w-sm">
    <CardHeader>
      <CardTitle>{{ t("geenToegang.titel") }}</CardTitle>
      <CardDescription>{{ t("app.naam") }}</CardDescription>
    </CardHeader>
    <CardContent class="py-4">
      <p role="alert" class="text-sm text-destructive">{{ t("geenToegang.uitleg") }}</p>
    </CardContent>
    <CardFooter>
      <Button class="w-full" @click="session.logout()">{{ t("navigatie.uitloggen") }}</Button>
    </CardFooter>
  </Card>
</template>
