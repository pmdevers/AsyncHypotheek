import { reactive } from "vue"

export interface Dossier {
  id: string
  hypotheekgever: string
  regiseur: string
  financieringen: { naam: string; bedrag: number; leningdelen: number }[]
  offerte: boolean
  flash: number // timestamp of last live update, drives highlight
}

const namen = ["Jansen", "de Vries", "Bakker", "Visser", "Smit", "Meijer", "de Boer", "Mulder", "Bos", "Vos", "Peters", "Hendriks"]
const voor = ["Anna", "Pieter", "Sanne", "Jeroen", "Lisa", "Mark", "Eva", "Tom"]
const rnd = <T,>(a: T[]) => a[Math.floor(Math.random() * a.length)]!

const make = (i: number): Dossier => ({
  id: `d-${1000 + i}`,
  hypotheekgever: `${rnd(voor)} ${namen[i % namen.length]}`,
  regiseur: "Ik",
  financieringen: Array.from({ length: 1 + (i % 3) }, (_, k) => ({
    naam: `Financiering ${k + 1}`,
    bedrag: 150000 + ((i * 37 + k * 11) % 20) * 12500,
    leningdelen: 1 + ((i + k) % 3),
  })),
  offerte: i % 4 === 0,
  flash: 0,
})

export const state = reactive({
  dossiers: Array.from({ length: 14 }, (_, i) => make(i)).sort((a, b) => a.hypotheekgever.split(" ").slice(-1)[0]!.localeCompare(b.hypotheekgever.split(" ").slice(-1)[0]!)),
  zoek: "",
  selected: null as string | null,
  live: "verbonden" as "verbonden" | "verbroken",
})

let n = 100
// Simulated SSE: every few seconds either add a Dossier or change one.
setInterval(() => {
  if (state.live !== "verbonden") return
  if (Math.random() < 0.4) {
    const d = make(n++)
    d.flash = Date.now()
    state.dossiers.push(d)
  } else {
    const d = rnd(state.dossiers)
    d.financieringen.push({ naam: `Financiering ${d.financieringen.length + 1}`, bedrag: 200000, leningdelen: 1 })
    d.flash = Date.now()
  }
}, 4000)

export const filtered = () =>
  state.dossiers.filter((d) => d.hypotheekgever.toLowerCase().includes(state.zoek.toLowerCase()))
export const totaal = (d: Dossier) => d.financieringen.reduce((s, f) => s + f.bedrag, 0)
export const euro = (n: number) => n.toLocaleString("nl-NL", { style: "currency", currency: "EUR", maximumFractionDigits: 0 })
export const isNieuw = (d: Dossier) => Date.now() - d.flash < 4000
