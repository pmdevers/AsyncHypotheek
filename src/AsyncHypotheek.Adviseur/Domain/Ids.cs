namespace AsyncHypotheek.Adviseur.Domain;

// Local strongly typed ids (ADR 0004) for the events this service produces. They serialize as plain
// GUID strings, identical to the producing services' ids, so keys and values stay wire-compatible.

[GenerateId]
public readonly partial record struct DossierId;

/// <summary>The Security <c>SubjectId</c> of an Adviseur (ADR 0013); the Regiseur of a Dossier.</summary>
[GenerateId]
public readonly partial record struct RegiseurId;

/// <summary>The id of an Adviseur's profile: the Gebruiker's Security <c>SubjectId</c> (ADR 0013).</summary>
[GenerateId]
public readonly partial record struct AdviseurId;

[GenerateId]
public readonly partial record struct HypotheekgeverId;
