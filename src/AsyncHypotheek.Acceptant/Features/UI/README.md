# Acceptant UI

Vue 3, Vite, Vitest, Tailwind CSS and shadcn-vue, using Bun (see ADR 0008).

```powershell
bun install
bun run dev
```

Run `bun run test` for the Vitest tests.
Run `bun run build` to generate `dist` before building the Acceptant backend.
The backend embeds and serves the generated files. Add shadcn-vue components
with `bunx --bun shadcn-vue@latest add <component>`.
