import { createRouter, createWebHistory } from "vue-router"
import GeenToegangView from "@/features/auth/GeenToegangView.vue"
import LoginView from "@/features/auth/LoginView.vue"
import GebruikersView from "@/features/gebruikers/GebruikersView.vue"

// Every route except /login needs a Beheerder session; the guard enforces it (the backend does too).
export const routes = [
  { path: "/login", name: "login", component: LoginView, meta: { layout: "bare" } },
  { path: "/geen-toegang", name: "geen-toegang", component: GeenToegangView, meta: { layout: "bare" } },
  { path: "/gebruikers", name: "gebruikers", component: GebruikersView },
  { path: "/:pathMatch(.*)*", redirect: "/gebruikers" },
]

export const router = createRouter({ history: createWebHistory(import.meta.env.BASE_URL), routes })
