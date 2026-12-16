using QuoteCompare.Api.Comparison;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapPost("/api/quotes/compare", (CompareRequest? request) =>
{
    var errors = RequestValidator.Validate(request);
    if (errors.Count > 0) return Results.ValidationProblem(errors);

    var result = QuoteComparer.Compare(request!.Currency!, request.RequiredQuantity!.Value, request.Quotes!);
    return Results.Ok(result);
});

app.Run();

public partial class Program { }
