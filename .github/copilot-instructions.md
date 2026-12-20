# Copilot instructions

Read [AGENTS.md](../AGENTS.md) first; it is authoritative (project map, commands, architecture rules).

- Build: `dotnet build AsyncHypotheek.slnx`
- Test (TUnit): `dotnet test test/AsyncHypotheek.FinancielePositie.Tests`
- Read the relevant skill in `.agents/skills` or `.github/skills` before changing that area.
- Keep the service's `src/<Project>/FlowChart.md` current when changing routes, Kafka topics, consumers or projectors.
- Use the custom agents in `.github/agents` for architecture, implementation, data/messaging, Aspire, testing and review.
