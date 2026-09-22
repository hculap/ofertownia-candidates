namespace Ofertownia.Candidates.Consents;

/// <summary>Validated request to set one consent.</summary>
public sealed record ConsentChange(string Type, bool Granted);
