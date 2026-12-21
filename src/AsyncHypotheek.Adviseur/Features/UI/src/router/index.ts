import { createRouter, createWebHistory } from "vue-router"

const Placeholder = { render: () => null }

// Screens come with the login and overview tickets.
export const routes = [
  { path: "/login", name: "login", component: Placeholder, meta: { layout: "bare" } },
  { path: "/dossiers", name: "dossiers", component: Placeholder },
  { path: "/dossiers/:id", name: "dossier", component: Placeholder },
  { path: "/:pathMatch(.*)*", redirect: "/dossiers" },
]

export const router = createRouter({ history: createWebHistory(), routes })
