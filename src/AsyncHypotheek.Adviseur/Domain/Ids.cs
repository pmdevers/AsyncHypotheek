namespace AsyncHypotheek.Adviseur.Domain;

// Local strongly typed ids (ADR 0004) for the events this service produces. They serialize as plain
// GUID strings, identical to the producing services' ids, so keys and values stay wire-compatible.

[GenerateId]
public readonly partial record struct DossierId;

[GenerateId]
public readonly partial record struct MedewerkerId;

[GenerateId]
public readonly partial record struct HypotheekgeverId;
