namespace NextGenMinds.Api.Modules.Portfolio.Pdf;

/// <summary>A finished portfolio PDF and the name to download it as.</summary>
public sealed record PortfolioFile(byte[] Content, string FileName);
