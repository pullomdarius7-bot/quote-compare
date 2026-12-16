namespace QuoteCompare.Api.Comparison;

/// <summary>Checks a compare request. An empty result means it is valid.</summary>
public static class RequestValidator
{
    public const int MaxQuotes = 50;
    public const int MaxQuantity = 1_000_000_000;
    public const decimal MaxUnitPrice = 1_000_000_000m;

    public static Dictionary<string, string[]> Validate(CompareRequest? request)
    {
        var errors = new Dictionary<string, string[]>();
        void Add(string key, string message) => errors[key] = [message];

        if (string.IsNullOrWhiteSpace(request?.Currency))
            Add("currency", "Currency is required.");

        if (request?.RequiredQuantity is not (>= 1 and <= MaxQuantity))
            Add("requiredQuantity", "Required quantity must be between 1 and 1,000,000,000.");

        var quotes = request?.Quotes;
        if (quotes is null || quotes.Count is < 1 or > MaxQuotes)
        {
            Add("quotes", "Send between 1 and 50 quotes.");
            return errors;
        }

        for (var i = 0; i < quotes.Count; i++)
        {
            var quote = quotes[i];
            if (string.IsNullOrWhiteSpace(quote?.Supplier))
                Add($"quotes[{i}].supplier", "Supplier is required.");
            if (quote is null) continue;

            if (quote.UnitPrice is < 0 or > MaxUnitPrice)
                Add($"quotes[{i}].unitPrice", "Unit price must be between 0 and 1,000,000,000.");
            if (quote.AvailableQuantity is < 0)
                Add($"quotes[{i}].availableQuantity", "Must be 0 or more.");
            if (quote.DeliveryDays is < 0)
                Add($"quotes[{i}].deliveryDays", "Must be 0 or more.");
        }

        return errors;
    }
}
