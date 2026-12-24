<script setup lang="ts">
import { useI18n } from "vue-i18n"
import { RouterLink } from "vue-router"
import { useSession } from "@/features/auth/useSession"
import { Button } from "@/components/ui/button"
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu"

const { t } = useI18n()
const session = useSession()
</script>

<template>
  <header class="fixed inset-x-0 top-0 z-40 border-b bg-background">
    <div class="mx-auto flex h-14 max-w-6xl items-center gap-6 px-6">
      <span class="font-semibold">{{ t("app.naam") }}</span>
      <nav class="flex flex-1 items-center gap-4 text-sm">
        <RouterLink to="/gebruikers" class="text-muted-foreground hover:text-foreground">
          {{ t("navigatie.gebruikers") }}
        </RouterLink>
      </nav>
      <DropdownMenu>
        <DropdownMenuTrigger as-child>
          <Button variant="ghost" :aria-label="t('navigatie.gebruikersmenu')">
            {{ session.sessie.value?.name ?? t("navigatie.gebruikersmenu") }}
          </Button>
        </DropdownMenuTrigger>
        <DropdownMenuContent align="end">
          <DropdownMenuItem @select="session.logout()">{{ t("navigatie.uitloggen") }}</DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>
    </div>
  </header>
</template>
