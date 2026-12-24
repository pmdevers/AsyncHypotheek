<script setup lang="ts">
import { onMounted, ref } from "vue"
import { useI18n } from "vue-i18n"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { useApi } from "@/features/auth/useApi"
import { useSession } from "@/features/auth/useSession"
import NieuweGebruikerForm from "./NieuweGebruikerForm.vue"
import { rollen } from "./types"
import { useGebruikers } from "./useGebruikers"
import UitnodigingsLink from "./UitnodigingsLink.vue"

const { t } = useI18n()
const session = useSession()
const g = useGebruikers({ api: useApi(), eigenSubjectId: () => session.sessie.value?.subjectId })
const term = ref("")
const formulier = ref(false)

onMounted(() => void g.laad())

function nieuweGemaakt() {
  formulier.value = false
}
</script>

<template>
  <section class="flex flex-col gap-4">
    <div class="flex items-center justify-between gap-4">
      <h1 class="text-xl font-semibold">{{ t("gebruikers.titel") }}</h1>
      <Button v-if="!formulier" type="button" @click="formulier = true">{{ t("nieuweGebruiker.openen") }}</Button>
    </div>

    <NieuweGebruikerForm
      v-if="formulier"
      :maak-aan="g.maakAan"
      @klaar="nieuweGemaakt"
      @annuleren="formulier = false"
    />
    <UitnodigingsLink v-if="g.uitnodiging.value" :uitnodiging="g.uitnodiging.value" @sluiten="g.sluitUitnodiging()" />

    <form class="flex items-end gap-2" role="search" @submit.prevent="g.zoekOp(term)">
      <div class="flex flex-1 flex-col gap-2">
        <Label for="zoek">{{ t("gebruikers.zoekLabel") }}</Label>
        <Input id="zoek" v-model="term" type="search" :placeholder="t('gebruikers.zoekPlaceholder')" />
      </div>
      <Button type="submit">{{ t("gebruikers.zoeken") }}</Button>
      <Button type="button" variant="outline" @click="g.laad()">{{ t("gebruikers.vernieuwen") }}</Button>
    </form>

    <p v-if="g.foutKey.value" role="alert" class="text-sm text-destructive">{{ t(g.foutKey.value) }}</p>
    <p v-if="g.laden.value" role="status" class="text-sm text-muted-foreground">{{ t("gebruikers.laden") }}</p>

    <p v-else-if="g.items.value.length === 0 && !g.foutKey.value" class="text-sm text-muted-foreground">
      {{ g.zoek.value ? t("gebruikers.geenResultaten") : t("gebruikers.geenGebruikers") }}
    </p>

    <Table v-if="g.items.value.length > 0">
      <TableHeader>
        <TableRow>
          <TableHead>{{ t("gebruikers.kolommen.email") }}</TableHead>
          <TableHead>{{ t("gebruikers.kolommen.naam") }}</TableHead>
          <TableHead>{{ t("gebruikers.kolommen.rollen") }}</TableHead>
          <TableHead>{{ t("gebruikers.kolommen.status") }}</TableHead>
          <TableHead>{{ t("gebruikers.kolommen.acties") }}</TableHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        <TableRow v-for="gebruiker in g.items.value" :key="gebruiker.subjectId" :data-testid="`gebruiker-${gebruiker.email}`">
          <TableCell>
            {{ gebruiker.email }}
            <Badge v-if="gebruiker.isSystem" variant="secondary" class="ml-2">{{ t("gebruikers.systeem") }}</Badge>
            <Badge v-else-if="gebruiker.subjectId === session.sessie.value?.subjectId" variant="outline" class="ml-2">
              {{ t("gebruikers.eigenAccount") }}
            </Badge>
          </TableCell>
          <TableCell>{{ gebruiker.name }}</TableCell>
          <TableCell>
            <div v-if="g.alleenLezen(gebruiker)" class="flex flex-wrap gap-1" :title="gebruiker.isSystem ? t('gebruikers.systeemUitleg') : t('gebruikers.eigenAccountUitleg')">
              <Badge v-for="rol in gebruiker.roles" :key="rol" variant="secondary">{{ t(`rollen.${rol}`) }}</Badge>
            </div>
            <div v-else class="flex flex-wrap gap-1">
              <Button
                v-for="rol in rollen"
                :key="rol"
                type="button"
                size="sm"
                :variant="gebruiker.roles.includes(rol) ? 'default' : 'outline'"
                :aria-pressed="gebruiker.roles.includes(rol)"
                :aria-label="gebruiker.roles.includes(rol)
                  ? t('gebruikers.rolVerwijderen', { rol: t(`rollen.${rol}`), email: gebruiker.email })
                  : t('gebruikers.rolToevoegen', { rol: t(`rollen.${rol}`), email: gebruiker.email })"
                :disabled="g.bezig.value.has(gebruiker.subjectId)"
                @click="g.wijzigRol(gebruiker, rol)"
              >
                {{ t(`rollen.${rol}`) }}
              </Button>
            </div>
          </TableCell>
          <TableCell>{{ t(`gebruikers.status.${gebruiker.status}`) }}</TableCell>
          <TableCell>
            <div v-if="!g.alleenLezen(gebruiker)" class="flex flex-wrap gap-2">
              <Button
                v-if="gebruiker.status === 'Gedeactiveerd'"
                type="button"
                size="sm"
                variant="outline"
                :disabled="g.bezig.value.has(gebruiker.subjectId)"
                @click="g.zetActief(gebruiker, true)"
              >{{ t("gebruikers.activeren") }}</Button>
              <Button
                v-else
                type="button"
                size="sm"
                variant="outline"
                :disabled="g.bezig.value.has(gebruiker.subjectId)"
                @click="g.zetActief(gebruiker, false)"
              >{{ t("gebruikers.deactiveren") }}</Button>
              <Button
                type="button"
                size="sm"
                variant="outline"
                :disabled="g.bezig.value.has(gebruiker.subjectId)"
                @click="g.nieuweUitnodiging(gebruiker)"
              >{{ t("gebruikers.uitnodigingOpnieuw") }}</Button>
            </div>
          </TableCell>
        </TableRow>
      </TableBody>
    </Table>

    <div v-if="g.aantalPaginas.value > 1" class="flex items-center justify-between text-sm">
      <Button type="button" variant="outline" size="sm" :disabled="g.pagina.value <= 1" @click="g.naarPagina(g.pagina.value - 1)">
        {{ t("gebruikers.vorige") }}
      </Button>
      <span>{{ t("gebruikers.pagina", { pagina: g.pagina.value, totaal: g.aantalPaginas.value }) }}</span>
      <Button type="button" variant="outline" size="sm" :disabled="g.pagina.value >= g.aantalPaginas.value" @click="g.naarPagina(g.pagina.value + 1)">
        {{ t("gebruikers.volgende") }}
      </Button>
    </div>
  </section>
</template>
