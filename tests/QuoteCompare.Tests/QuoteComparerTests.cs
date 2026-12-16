using QuoteCompare.Api.Comparison;

namespace QuoteCompare.Tests;

public class QuoteComparerTests
{
    private static QuoteInput Q(string supplier, decimal? price, int? qty = 1000, int? days = 7, string? currency = "USD")
        => new(supplier, price, qty, days, currency);

    [Fact]
    public void Cheapest_total_ranks_first()
    {
        var result = QuoteComparer.Compare("USD", 100, [Q("A", 12.50m), Q("B", 11.00m), Q("C", 13.00m)]);

        Assert.Equal(["B", "A", "C"], result.Ranked.Select(r => r.Supplier));
        Assert.Equal([1, 2, 3], result.Ranked.Select(r => r.Rank));
        Assert.Equal(1100.00m, result.Ranked[0].TotalCost);
        Assert.Equal("B", result.Recommendation!.Supplier);
        Assert.Equal("Lowest total cost: 1100.00 USD for 100 units, delivery in 7 days.", result.Recommendation.Reason);
    }

    [Fact]
    public void Tie_on_cost_goes_to_faster_delivery()
    {
        var result = QuoteComparer.Compare("USD", 10, [Q("Slow", 5m, days: 10), Q("Fast", 5m, days: 5)]);

        Assert.Equal("Fast", result.Recommendation!.Supplier);
        Assert.EndsWith(" Tied on cost; faster delivery wins.", result.Recommendation.Reason);
    }

    [Fact]
    public void Tie_on_cost_and_delivery_goes_to_name()
    {
        var result = QuoteComparer.Compare("USD", 10, [Q("Zeta", 5m), Q("alpha", 5m)]);

        Assert.Equal(["alpha", "Zeta"], result.Ranked.Select(r => r.Supplier));
        Assert.EndsWith(" Tied on cost and delivery; picked by name.", result.Recommendation!.Reason);
    }

    [Fact]
    public void Missing_values_are_excluded_not_guessed()
    {
        var result = QuoteComparer.Compare("USD", 10, [Q("Gap", null, days: null), Q("Ok", 1m)]);

        var excluded = Assert.Single(result.Excluded);
        Assert.Equal("Gap", excluded.Supplier);
        Assert.Equal("Not comparable: missing unit price, delivery days", excluded.Reason);
        Assert.Equal(["Ok"], result.Ranked.Select(r => r.Supplier));
    }

    [Fact]
    public void Missing_currency_is_listed_last()
    {
        var result = QuoteComparer.Compare("USD", 10, [new QuoteInput("Gap", null, null, null, null)]);

        Assert.Equal("Not comparable: missing unit price, available quantity, delivery days, currency", result.Excluded[0].Reason);
    }

    [Fact]
    public void Other_currency_is_excluded()
    {
        var result = QuoteComparer.Compare("USD", 10, [Q("Euro", 1m, currency: " eur")]);

        Assert.Equal("Different currency (EUR); no conversion is done", Assert.Single(result.Excluded).Reason);
        Assert.Empty(result.Ranked);
    }

    [Fact]
    public void Currency_match_ignores_case_and_spaces()
    {
        var result = QuoteComparer.Compare("USD", 10, [Q("Lower", 1m, currency: "usd ")]);

        Assert.Equal("Lower", Assert.Single(result.Ranked).Supplier);
        Assert.Contains(" USD ", result.Recommendation!.Reason);
    }

    [Fact]
    public void Too_small_quantity_is_excluded()
    {
        var result = QuoteComparer.Compare("USD", 100, [Q("Small", 1m, qty: 40)]);

        Assert.Equal("Can only supply 40 of 100 required", Assert.Single(result.Excluded).Reason);
    }

    [Fact]
    public void Exact_quantity_is_enough()
    {
        var result = QuoteComparer.Compare("USD", 100, [Q("Exact", 1m, qty: 100)]);

        Assert.Single(result.Ranked);
        Assert.Empty(result.Excluded);
    }

    [Fact]
    public void Decimal_math_is_exact()
    {
        var result = QuoteComparer.Compare("USD", 3, [Q("Dime", 0.1m)]);

        Assert.Equal(0.30m, result.Ranked[0].TotalCost);
    }

    [Fact]
    public void Ordering_uses_unrounded_totals()
    {
        // 0.004 x 1 rounds to 0.00 and 0.001 x 1 rounds to 0.00, but 0.001 is cheaper.
        var result = QuoteComparer.Compare("USD", 1, [Q("Pricier", 0.004m), Q("Cheaper", 0.001m)]);

        Assert.Equal("Cheaper", result.Recommendation!.Supplier);
        Assert.DoesNotContain("Tied", result.Recommendation.Reason);
    }

    [Fact]
    public void Duplicate_supplier_names_both_listed()
    {
        var result = QuoteComparer.Compare("USD", 10, [Q("Same", 2m), Q("Same", 1m)]);

        Assert.Equal(2, result.Ranked.Count);
    }

    [Fact]
    public void No_comparable_quotes_means_no_recommendation()
    {
        var result = QuoteComparer.Compare("USD", 10, [Q("Euro", 1m, currency: "EUR")]);

        Assert.Empty(result.Ranked);
        Assert.Null(result.Recommendation);
    }

    [Fact]
    public void Note_says_a_person_awards()
    {
        var result = QuoteComparer.Compare("USD", 10, [Q("A", 1m)]);

        Assert.Equal("Recommendation only. A person reviews and makes the award.", result.Note);
    }
}
