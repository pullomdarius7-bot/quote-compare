namespace QuoteCompare.Api.Comparison;

/// <summary>
/// Ranks supplier quotes with exact decimal math. No AI, no currency conversion,
/// no guessing missing values. It recommends; a person makes the award.
/// </summary>
public static class QuoteComparer
{
    public const string Note = "Recommendation only. A person reviews and makes the award.";

    private sealed record Candidate(string Supplier, decimal UnitPrice, decimal ExactTotal, int DeliveryDays);

    public static CompareResult Compare(string currency, int requiredQuantity, IReadOnlyList<QuoteInput> quotes)
    {
        var wanted = Normalize(currency);
        var excluded = new List<ExcludedQuote>();
        var candidates = new List<Candidate>();

        foreach (var quote in quotes)
        {
            var supplier = quote.Supplier!.Trim();
            var reason = ExclusionReason(quote, wanted, requiredQuantity);
            if (reason is not null)
            {
                excluded.Add(new ExcludedQuote(supplier, reason));
                continue;
            }

            var price = quote.UnitPrice!.Value;
            candidates.Add(new Candidate(supplier, price, price * requiredQuantity, quote.DeliveryDays!.Value));
        }

        var ordered = candidates
            .OrderBy(c => c.ExactTotal)
            .ThenBy(c => c.DeliveryDays)
            .ThenBy(c => c.Supplier, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var ranked = ordered
            .Select((c, i) => new RankedQuote(i + 1, c.Supplier, c.UnitPrice, RoundMoney(c.ExactTotal), c.DeliveryDays))
            .ToList();

        return new CompareResult(ranked, excluded, Recommend(ordered, wanted, requiredQuantity), Note);
    }

    private static string? ExclusionReason(QuoteInput quote, string wanted, int requiredQuantity)
    {
        var missing = new List<string>();
        if (quote.UnitPrice is null) missing.Add("unit price");
        if (quote.AvailableQuantity is null) missing.Add("available quantity");
        if (quote.DeliveryDays is null) missing.Add("delivery days");
        if (string.IsNullOrWhiteSpace(quote.Currency)) missing.Add("currency");
        if (missing.Count > 0) return "Not comparable: missing " + string.Join(", ", missing);

        var quoteCurrency = Normalize(quote.Currency!);
        if (quoteCurrency != wanted) return $"Different currency ({quoteCurrency}); no conversion is done";

        if (quote.AvailableQuantity!.Value < requiredQuantity)
            return $"Can only supply {quote.AvailableQuantity.Value} of {requiredQuantity} required";

        return null;
    }

    private static Recommendation? Recommend(List<Candidate> ordered, string currency, int requiredQuantity)
    {
        if (ordered.Count == 0) return null;

        var best = ordered[0];
        var reason = $"Lowest total cost: {RoundMoney(best.ExactTotal):0.00} {currency} for {requiredQuantity} units, delivery in {best.DeliveryDays} days.";

        if (ordered.Count > 1 && ordered[1].ExactTotal == best.ExactTotal)
        {
            reason += ordered[1].DeliveryDays == best.DeliveryDays
                ? " Tied on cost and delivery; picked by name."
                : " Tied on cost; faster delivery wins.";
        }

        return new Recommendation(best.Supplier, reason);
    }

    private static string Normalize(string currency) => currency.Trim().ToUpperInvariant();

    private static decimal RoundMoney(decimal amount) => Math.Round(amount, 2, MidpointRounding.AwayFromZero);
}
