namespace QuoteCompare.Api.Comparison;

/// <summary>One supplier's quote as sent in. Null means "unknown" and is never filled in.</summary>
public record QuoteInput(string? Supplier, decimal? UnitPrice, int? AvailableQuantity, int? DeliveryDays, string? Currency);

/// <summary>The whole compare request as sent in (checked by RequestValidator before use).</summary>
public record CompareRequest(string? Currency, int? RequiredQuantity, List<QuoteInput>? Quotes);

public record RankedQuote(int Rank, string Supplier, decimal UnitPrice, decimal TotalCost, int DeliveryDays);

public record ExcludedQuote(string Supplier, string Reason);

public record Recommendation(string Supplier, string Reason);

public record CompareResult(
    IReadOnlyList<RankedQuote> Ranked,
    IReadOnlyList<ExcludedQuote> Excluded,
    Recommendation? Recommendation,
    string Note);
