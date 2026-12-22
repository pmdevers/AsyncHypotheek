# ADR 0008: Frontend technology and embedded delivery

- Status: Accepted (amended 2026-12-21: vue-router, vue-i18n)
- Date: 2026-12-20

## Context
The Klant, Adviseur and Acceptant services each serve a browser frontend. The
frontends should be uniform, small and servable from the service itself without
a separate web host.

## Decision
- Each of these services has its frontend in `Features/UI/` in its project root.
- For now the frontends are limited to: **Bun** (package manager and script
  runner), **Vite**, **Vitest** (the Vite-based test runner), **Tailwind CSS**
  and **shadcn** (shadcn-vue components with Vue 3), plus **vue-router**
  (history mode) and **vue-i18n** (added by the 2026-12-21 amendment). Add
  nothing outside this list without a new ADR. Explicitly not allowed: a state
  library (Pinia, TanStack Query), a form or validation library, a date
  library (use `Intl`) or an HTTP library (use a thin `fetch` client).
- Scripts: `bun install`, `bun run dev`, `bun run test`, `bun run build`.
  `bun run build` type-checks (`vue-tsc`) and writes `Features/UI/dist`.
- The `dist` folder is not committed (git-ignored) and is embedded in the
  service assembly: `EmbeddedResource Include="Features\UI\dist\**\*"` with
  `GenerateEmbeddedFilesManifest` and `Microsoft.Extensions.FileProviders.Embedded`.
  All other `Features\UI` files are excluded from compile and content.
- The service serves the files with `app.MapUI(path)` from
  `AsyncHypotheek.Shared.Features.UI`, called last in `UseAppMiddleware()`
  (static files plus an index.html fallback under the portal path). The Vite
  base and Vue Router history base, where used, match that path. The gateway
  preserves it when proxying to the service.
- Frontends talk to the backend of their own service over HTTP/SSE only;
  they do not call other services (ADR 0001).

## Amendment 2026-12-21: vue-router and vue-i18n

- `vue-router` provides routing; the Dossier drawer is a nested child route.
- `vue-i18n` provides all visible text: `nl` is the default and fallback,
  messages live in `src/locales/<locale>.json` keyed per feature, and there are
  no literal UI strings in components. Dates, numbers and currency use `Intl`
  with the active locale. `GLOSSARY.md` stays the Dutch source of truth.
- The backend returns stable error codes / problem-details types; the UI maps
  them to messages and never shows server text.
- The UI talks to a single origin (the gateway, see ADR 0001 amendment), so
  there is no CORS; it still only calls its own service's API (via the gateway).

## Consequences
- `src/Frontend.targets` (imported by the three projects) runs
  `bun install --frozen-lockfile && bun run build` before the .NET build when
  the UI sources are newer than `dist/index.html`, then embeds `dist`. Bun must
  be installed; skip with `-p:BuildFrontend=false`. CI and the Dockerfile need
  Bun available.
- Unmatched non-file routes under a portal path return its index.html. API
  routes are mapped separately, before `MapUI(path)`.
- Components are added with `bunx --bun shadcn-vue@latest add <component>`.
