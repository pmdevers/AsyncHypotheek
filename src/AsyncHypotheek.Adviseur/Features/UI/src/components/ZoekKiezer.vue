<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from "vue"
import { useI18n } from "vue-i18n"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { cn } from "@/lib/utils"

interface Optie {
  id: string
  naam: string
}

const props = withDefaults(
  defineProps<{
    id: string
    label: string
    modelValue: Optie | null
    /** Loads the options for a search term (already debounced). */
    zoek: (term: string, signal: AbortSignal) => Promise<Optie[]>
    placeholder?: string
    vertraging?: number
    disabled?: boolean
  }>(),
  { placeholder: "", vertraging: 300, disabled: false },
)
const emit = defineEmits<{ "update:modelValue": [waarde: Optie | null] }>()

const { t } = useI18n()
const tekst = ref(props.modelValue?.naam ?? "")
const open = ref(false)
const opties = ref<Optie[]>([])
const laden = ref(false)
const fout = ref(false)
const actief = ref(-1)
let timer: ReturnType<typeof setTimeout> | undefined
let controller: AbortController | null = null
let volgnummer = 0

const lijstId = computed(() => `${props.id}-lijst`)
const optieId = (index: number) => `${props.id}-optie-${index}`

async function laad(term: string) {
  const huidig = ++volgnummer
  controller?.abort()
  controller = new AbortController()
  laden.value = true
  fout.value = false
  try {
    const resultaat = await props.zoek(term, controller.signal)
    if (huidig !== volgnummer) return
    opties.value = resultaat
    actief.value = resultaat.length ? 0 : -1
  } catch {
    if (huidig !== volgnummer) return
    opties.value = []
    fout.value = true
  } finally {
    if (huidig === volgnummer) laden.value = false
  }
}

function bijTypen() {
  // Typing invalidates an earlier choice.
  if (props.modelValue) emit("update:modelValue", null)
  open.value = true
  clearTimeout(timer)
  timer = setTimeout(() => void laad(tekst.value), props.vertraging)
}

function bijFocus() {
  if (props.disabled) return
  open.value = true
  // With a choice already made, show the full list so another option is one click away.
  if (!opties.value.length && !laden.value) void laad(props.modelValue ? "" : tekst.value)
}

function kies(optie: Optie) {
  tekst.value = optie.naam
  open.value = false
  emit("update:modelValue", optie)
}

function bijToets(event: KeyboardEvent) {
  if (event.key === "ArrowDown" || event.key === "ArrowUp") {
    event.preventDefault()
    open.value = true
    if (!opties.value.length) return
    const stap = event.key === "ArrowDown" ? 1 : -1
    actief.value = (actief.value + stap + opties.value.length) % opties.value.length
  } else if (event.key === "Enter" && open.value && actief.value >= 0 && opties.value[actief.value]) {
    event.preventDefault()
    kies(opties.value[actief.value]!)
  } else if (event.key === "Escape" && open.value) {
    // Close the list only; do not let the surrounding sheet close.
    event.stopPropagation()
    open.value = false
  }
}

// Programmatic changes (a default, a reset) keep the box in step.
watch(
  () => props.modelValue,
  (waarde) => {
    if (waarde) tekst.value = waarde.naam
  },
)
onBeforeUnmount(() => {
  clearTimeout(timer)
  controller?.abort()
})
</script>

<template>
  <div class="relative flex flex-col gap-2">
    <Label :for="id">{{ label }}</Label>
    <Input
      :id="id"
      v-model="tekst"
      role="combobox"
      autocomplete="off"
      aria-autocomplete="list"
      :aria-expanded="open"
      :aria-controls="lijstId"
      :aria-activedescendant="open && actief >= 0 ? optieId(actief) : undefined"
      :placeholder="placeholder"
      :disabled="disabled"
      @input="bijTypen"
      @focus="bijFocus"
      @keydown="bijToets"
      @blur="open = false"
    />
    <ul
      v-show="open"
      :id="lijstId"
      role="listbox"
      :aria-label="label"
      class="absolute top-full z-50 mt-1 max-h-60 w-full overflow-auto rounded-md border bg-popover p-1 text-popover-foreground shadow-md"
    >
      <li v-if="laden" class="px-2 py-1.5 text-sm text-muted-foreground" role="presentation">{{ t("status.laden") }}</li>
      <li v-else-if="fout" class="px-2 py-1.5 text-sm text-destructive" role="presentation">{{ t("fouten.onbekend") }}</li>
      <li v-else-if="!opties.length" class="px-2 py-1.5 text-sm text-muted-foreground" role="presentation">
        {{ t("status.leeg") }}
      </li>
      <li
        v-for="(optie, index) in opties"
        :id="optieId(index)"
        :key="optie.id"
        role="option"
        :aria-selected="modelValue?.id === optie.id"
        :class="cn('cursor-pointer rounded-sm px-2 py-1.5 text-sm', index === actief && 'bg-accent text-accent-foreground')"
        data-testid="kies-optie"
        @mousedown.prevent="kies(optie)"
        @mousemove="actief = index"
      >
        {{ optie.naam }}
      </li>
    </ul>
  </div>
</template>
