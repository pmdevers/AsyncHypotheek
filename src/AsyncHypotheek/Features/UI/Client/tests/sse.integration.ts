import { mkdtemp, rm } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { fileURLToPath } from 'node:url'

const container = `asynchypotheek-sse-test-${crypto.randomUUID().slice(0, 8)}`
const output = await mkdtemp(join(tmpdir(), 'asynchypotheek-sse-test-'))
const project = fileURLToPath(new URL('../../../../AsyncHypotheek.csproj', import.meta.url))
const processes: ReturnType<typeof Bun.spawn>[] = []
let containerStarted = false

async function command(args: string[], input?: string) {
  const proc = Bun.spawn(args, { stdin: input === undefined ? 'ignore' : 'pipe', stdout: 'pipe', stderr: 'pipe' })
  if (input !== undefined) {
    proc.stdin.write(input)
    proc.stdin.end()
  }
  const [out, err, code] = await Promise.all([new Response(proc.stdout).text(), new Response(proc.stderr).text(), proc.exited])
  if (code !== 0) throw new Error(`${args[0]} failed (${code}): ${err} ${out}`)
  return out
}

async function waitFor<T>(description: string, operation: () => Promise<T | undefined>): Promise<T> {
  const end = Date.now() + 60_000
  let lastError: unknown
  while (Date.now() < end) {
    const value = await operation().catch(error => {
      lastError = error
      return undefined
    })
    if (value !== undefined) return value
    await Bun.sleep(500)
  }
  throw new Error(`Timed out waiting for ${description}`, { cause: lastError })
}

function freePort() {
  const server = Bun.serve({ port: 0, fetch: () => new Response() })
  const port = server.port
  server.stop()
  return port
}

try {
  await command(['dotnet', 'build', project, '--no-restore', '-o', output])
  const kafkaPort = freePort()
  await command(['podman', 'run', '--pull=never', '-d', '--rm', '--name', container, '-p', `127.0.0.1:${kafkaPort}:9093`,
    'docker.io/redpandadata/redpanda:v24.2.5', 'redpanda', 'start', '--overprovisioned', '--smp', '1',
    '--memory', '512M', '--reserve-memory', '0M', '--node-id', '0', '--check=false',
    '--kafka-addr', 'internal://0.0.0.0:9092,external://0.0.0.0:9093',
    '--advertise-kafka-addr', `internal://127.0.0.1:9092,external://127.0.0.1:${kafkaPort}`])
  containerStarted = true
  await waitFor('Kafka broker', async () => {
    await command(['podman', 'exec', container, 'rpk', 'cluster', 'info', '-X', 'brokers=127.0.0.1:9092'])
    return true
  })
  await command(['podman', 'exec', container, 'rpk', 'topic', 'create', 'mortgage-events', '-p', '2', '-X', 'brokers=127.0.0.1:9092'])

  const ports = [freePort(), freePort()]
  const environment = Object.fromEntries(Object.entries(process.env)
    .filter(([key]) => !key.toLowerCase().startsWith('kafka__') && !key.toLowerCase().startsWith('mortgageevents__')))
  for (const port of ports) {
    processes.push(Bun.spawn(['dotnet', join(output, 'AsyncHypotheek.dll'), '--urls', `http://127.0.0.1:${port}`], {
      env: { ...environment, ASPNETCORE_ENVIRONMENT: 'Testing', 'Kafka__Common__bootstrap.servers': `127.0.0.1:${kafkaPort}` },
      stdout: 'inherit', stderr: 'inherit',
    }))
  }
  const responses = await Promise.all(ports.map(port => waitFor(`SSE endpoint on ${port}`, async () => {
    const response = await fetch(`http://127.0.0.1:${port}/api/events`)
    if (response.status !== 200) {
      await response.body?.cancel()
      return undefined
    }
    if (!response.headers.get('content-type')?.startsWith('text/event-stream'))
      throw new Error('Unexpected SSE content type')
    return response
  })))
  const readers = responses.map(response => response.body!.getReader())
  for (const reader of readers) {
    const first = await reader.read()
    if (!new TextDecoder().decode(first.value).includes(': connected'))
      throw new Error('Missing SSE connection comment')
  }
  await command(['podman', 'exec', '-i', container, 'rpk', 'topic', 'produce', 'mortgage-events', '-X', 'brokers=127.0.0.1:9092'],
    'not-json\n{"kind":"test","value":42}\n')
  const received = await Promise.all(readers.map(async reader => {
    let text = ''
    const deadline = Date.now() + 15_000
    while (Date.now() < deadline) {
      const read = await Promise.race([reader.read(), Bun.sleep(15_000).then(() => null)])
      if (!read || read.done) break
      text += new TextDecoder().decode(read.value)
      if (text.includes('"value":42')) return text
    }
    throw new Error(`Event not received: ${text}`)
  }))
  for (const text of received) {
    if (text.includes('not-json') || !text.includes('data: {"kind":"test","value":42}\n\n'))
      throw new Error(`Unexpected SSE data: ${text}`)
  }
  await Promise.all(readers.map(reader => reader.cancel()))
  console.log('PASS: both instances received the JSON event; invalid JSON was skipped')
} finally {
  for (const proc of processes) proc.kill()
  await Promise.all(processes.map(proc => proc.exited))
  try {
    if (containerStarted)
      await command(['podman', 'stop', '-t', '3', container])
  } finally {
    await rm(output, { recursive: true, force: true })
  }
}
