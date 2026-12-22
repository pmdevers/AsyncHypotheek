import { createRouter, createWebHistory } from "vue-router"
import LoginView from "@/features/auth/LoginView.vue"
import DossierOverzichtView from "@/features/dossiers/DossierOverzichtView.vue"
import DossierDrawer from "@/features/dossiers/DossierDrawer.vue"
import DossierVerzoekView from "@/features/dossiers/DossierVerzoekView.vue"
import WachtwoordView from "@/features/auth/WachtwoordView.vue"

// The Dossier drawer is a child of the overview so the list stays visible and the URL survives a reload.
export const routes = [
  { path: "/login", name: "login", component: LoginView, meta: { layout: "bare", public: true } },
  { path: "/wachtwoord", name: "wachtwoord", component: WachtwoordView, meta: { layout: "bare", public: true } },
  {
    path: "/dossiers",
    name: "dossiers",
    component: DossierOverzichtView,
    children: [{ path: ":id", name: "dossier", component: DossierDrawer }],
  },
  { path: "/verzoeken/:verzoekId", name: "dossier-verzoek", component: DossierVerzoekView },
  { path: "/:pathMatch(.*)*", redirect: "/dossiers" },
]

export const router = createRouter({ history: createWebHistory(import.meta.env.BASE_URL), routes })
