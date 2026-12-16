using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace QuoteCompare.Tests;

public class CompareEndpointTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Url = "/api/quotes/compare";

    private Task<HttpResponseMessage> PostRaw(string json) =>
        factory.CreateClient().PostAsync(Url, new StringContent(json, Encoding.UTF8, "application/json"));

    private static string Quote(string supplier = "A", string price = "1.00") =>
        $$"""{"supplier":"{{supplier}}","unitPrice":{{price}},"availableQuantity":100,"deliveryDays":5,"currency":"USD"}""";

    private static string Body(string quotes, string requiredQuantity = "10") =>
        $$"""{"currency":"USD","requiredQuantity":{{requiredQuantity}},"quotes":[{{quotes}}]}""";

    private static async Task<JsonElement> Errors(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("errors");
    }

    [Fact]
    public async Task Compare_returns_ranked_result()
    {
        var response = await PostRaw(Body(Quote("Pricey", "2.00") + "," + Quote("Cheap", "1.50")));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Cheap", body.GetProperty("recommendation").GetProperty("supplier").GetString());
        Assert.Equal(15.00m, body.GetProperty("ranked")[0].GetProperty("totalCost").GetDecimal());
        Assert.Equal("Recommendation only. A person reviews and makes the award.", body.GetProperty("note").GetString());
    }

    [Fact]
    public async Task Null_and_missing_fields_mean_unknown()
    {
        var gap = """{"supplier":"Gap","unitPrice":null,"availableQuantity":100,"currency":"USD"}""";

        var response = await PostRaw(Body(gap));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Not comparable: missing unit price, delivery days",
            body.GetProperty("excluded")[0].GetProperty("reason").GetString());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("recommendation").ValueKind);
    }

    [Fact]
    public async Task Empty_quotes_is_400()
    {
        var errors = await Errors(await PostRaw(Body("")));
        Assert.True(errors.TryGetProperty("quotes", out _));
    }

    [Fact]
    public async Task Fifty_one_quotes_is_400()
    {
        var quotes = string.Join(",", Enumerable.Range(0, 51).Select(i => Quote($"S{i}")));
        var errors = await Errors(await PostRaw(Body(quotes)));
        Assert.Equal("Send between 1 and 50 quotes.", errors.GetProperty("quotes")[0].GetString());
    }

    [Fact]
    public async Task Fifty_quotes_is_allowed()
    {
        var quotes = string.Join(",", Enumerable.Range(0, 50).Select(i => Quote($"S{i}")));
        Assert.Equal(HttpStatusCode.OK, (await PostRaw(Body(quotes))).StatusCode);
    }

    [Fact]
    public async Task Negative_price_is_400()
    {
        var errors = await Errors(await PostRaw(Body(Quote(price: "-1"))));
        Assert.Equal("Unit price must be between 0 and 1,000,000,000.", errors.GetProperty("quotes[0].unitPrice")[0].GetString());
    }

    [Fact]
    public async Task Huge_price_is_400()
    {
        var errors = await Errors(await PostRaw(Body(Quote(price: "1000000001"))));
        Assert.True(errors.TryGetProperty("quotes[0].unitPrice", out _));
    }

    [Fact]
    public async Task Negative_delivery_days_is_400()
    {
        var quote = """{"supplier":"A","unitPrice":1,"availableQuantity":100,"deliveryDays":-2,"currency":"USD"}""";
        var errors = await Errors(await PostRaw(Body(quote)));
        Assert.Equal("Must be 0 or more.", errors.GetProperty("quotes[0].deliveryDays")[0].GetString());
    }

    [Fact]
    public async Task Blank_supplier_is_400()
    {
        var errors = await Errors(await PostRaw(Body(Quote(supplier: "  "))));
        Assert.Equal("Supplier is required.", errors.GetProperty("quotes[0].supplier")[0].GetString());
    }

    [Fact]
    public async Task Zero_required_quantity_is_400()
    {
        var errors = await Errors(await PostRaw(Body(Quote(), requiredQuantity: "0")));
        Assert.Equal("Required quantity must be between 1 and 1,000,000,000.", errors.GetProperty("requiredQuantity")[0].GetString());
    }

    [Fact]
    public async Task Blank_currency_is_400()
    {
        var json = $$"""{"currency":" ","requiredQuantity":10,"quotes":[{{Quote()}}]}""";
        var errors = await Errors(await PostRaw(json));
        Assert.Equal("Currency is required.", errors.GetProperty("currency")[0].GetString());
    }

    [Fact]
    public async Task Missing_body_is_400()
    {
        var response = await factory.CreateClient().PostAsync(Url, new StringContent("", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Null_quote_in_list_is_400()
    {
        var errors = await Errors(await PostRaw(Body("null")));
        Assert.Equal("Supplier is required.", errors.GetProperty("quotes[0].supplier")[0].GetString());
    }
}
