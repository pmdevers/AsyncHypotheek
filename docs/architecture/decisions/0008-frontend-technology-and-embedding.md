# ADR 0008: Frontend technology and embedded delivery

- Status: Accepted
- Date: 2026-12-20

## Context
The Klant, Adviseur and Acceptant services each serve a browser frontend. The
frontends should be uniform, small and servable from the service itself without
a separate web host.

## Decision
- Each of these services has its frontend in `Features/UI/` in its project root.
- For now the frontends are limited to: **Bun** (package manager and script
  runner), **Vite**, **Vitest** (the Vite-based test runner), **Tailwind CSS**
  and **shadcn** (shadcn-vue components with Vue 3). Add nothing outside this
  list without a new ADR.
- Scripts: `bun install`, `bun run dev`, `bun run test`, `bun run build`.
  `bun run build` type-checks (`vue-tsc`) and writes `Features/UI/dist`.
- The `dist` folder is not committed (git-ignored) and is embedded in the
  service assembly: `EmbeddedResource Include="Features\UI\dist\**\*"` with
  `GenerateEmbeddedFilesManifest` and `Microsoft.Extensions.FileProviders.Embedded`.
  All other `Features\UI` files are excluded from compile and content.
- The service serves the files with `app.MapUI()` from
  `AsyncHypotheek.Shared.Features.UI`, called last in `UseAppMiddleware()`
  (static files plus an index.html fallback for unmatched routes).
- Frontends talk to the backend of their own service over HTTP/SSE only;
  they do not call other services (ADR 0001).

## Consequences
- `src/Frontend.targets` (imported by the three projects) runs
  `bun install --frozen-lockfile && bun run build` before the .NET build when
  the UI sources are newer than `dist/index.html`, then embeds `dist`. Bun must
  be installed; skip with `-p:BuildFrontend=false`. CI and the Dockerfile need
  Bun available.
- Because of the fallback route, unknown routes return index.html, so map API
  routes before `MapUI()`.
- Components are added with `bunx --bun shadcn-vue@latest add <component>`.
