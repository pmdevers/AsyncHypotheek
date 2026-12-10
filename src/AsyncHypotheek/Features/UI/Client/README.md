# AsyncHypotheek UI

Vue 3, Vite, Pinia, Tailwind CSS and shadcn-vue. Bun is the package manager and task runner.

## Development

From this directory:

```powershell
bun install --frozen-lockfile
bun run --bun dev
```

The Vite server proxies `/api` to `http://localhost:5105` by default. Set `VITE_BACKEND_URL` in `.env.local` to change the proxy target. Start the ASP.NET backend separately.

## Event stream and requests

The backend exposes `/api/events` in Development and Testing only. It has **no authentication**: use it only in a trusted environment with non-sensitive data. It is not mapped in Production.

Configure MinimalKafka's `Kafka:Common:bootstrap.servers` and, if needed, its security settings using configuration or a secret provider. The topic is `mortgage-events`. For example, with a local broker in PowerShell:

```powershell
${env:Kafka__Common__bootstrap.servers} = 'localhost:9092'
```

The UI connects to `/api/events` by default. Set `VITE_SSE_URL` in `.env.local` to override it. Vite variables are embedded at build time; rebuild after changing them. The endpoint returns 503 until a Kafka partition for the topic is assigned. After a 503, use the UI's Reconnect button when Kafka becomes available.

MinimalKafka maps the topic and broadcasts each valid JSON value to connected clients. Invalid messages and tombstones are logged and skipped. Slow clients are disconnected when their bounded buffer fills. There is no SSE replay or `Last-Event-ID` support. Each app start uses a fresh Kafka consumer group and starts at the latest offsets; Kafka may still deliver messages after a transient broker interruption. The development/testing group and offset settings apply to all topics handled by this MinimalKafka consumer, not just mortgage events.

The Pinia stream store consumes default SSE `message` events whose `data` is JSON and keeps the latest 50 messages. Named SSE events, domain-specific state projections, authentication and command endpoints remain to be implemented. Cross-origin streams need appropriate CORS; native `EventSource` cannot send arbitrary authorization headers.

Use `request` from `src/lib/request.ts` for HTTP commands or queries. It returns the successful `Response` and throws on non-success HTTP status; callers choose the method, body, and response format according to the eventual API contract.

## Production and tests

```powershell
bun run test
bun run --bun build
dotnet build ..\..\..\AsyncHypotheek.csproj
```

For the Kafka-to-SSE integration test, start Podman, make the `docker.io/redpandadata/redpanda:v24.2.5` image available locally, and run `bun run test:integration`. It builds the backend and starts an isolated temporary broker and two application instances.

Build the client before building or publishing the .NET application. The backend embeds `dist`, serves its static assets, and falls back to the SPA for non-file routes outside `/api`. Repeat the client build after frontend changes.

Add components with `bunx --bun shadcn-vue@latest add <component>`.
