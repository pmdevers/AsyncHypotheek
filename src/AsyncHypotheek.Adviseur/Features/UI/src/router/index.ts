import { createRouter, createWebHistory } from "vue-router"
import LoginView from "@/features/auth/LoginView.vue"
import WachtwoordView from "@/features/auth/WachtwoordView.vue"

const Placeholder = { render: () => null }

// Dossier screens come with the overview tickets.
export const routes = [
  { path: "/login", name: "login", component: LoginView, meta: { layout: "bare", public: true } },
  { path: "/wachtwoord", name: "wachtwoord", component: WachtwoordView, meta: { layout: "bare", public: true } },
  { path: "/dossiers", name: "dossiers", component: Placeholder },
  { path: "/dossiers/:id", name: "dossier", component: Placeholder },
  { path: "/:pathMatch(.*)*", redirect: "/dossiers" },
]

export const router = createRouter({ history: createWebHistory(), routes })
