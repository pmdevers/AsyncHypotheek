import { createRouter, createWebHistory } from "vue-router"
import LoginView from "@/features/auth/LoginView.vue"
import DossierOverzichtView from "@/features/dossiers/DossierOverzichtView.vue"
import WachtwoordView from "@/features/auth/WachtwoordView.vue"

const Placeholder = { render: () => null }

// The Dossier drawer (#27) replaces the placeholder; it is a child of the overview so the list stays visible.
export const routes = [
  { path: "/login", name: "login", component: LoginView, meta: { layout: "bare", public: true } },
  { path: "/wachtwoord", name: "wachtwoord", component: WachtwoordView, meta: { layout: "bare", public: true } },
  {
    path: "/dossiers",
    name: "dossiers",
    component: DossierOverzichtView,
    children: [{ path: ":id", name: "dossier", component: Placeholder }],
  },
  { path: "/:pathMatch(.*)*", redirect: "/dossiers" },
]

export const router = createRouter({ history: createWebHistory(), routes })
