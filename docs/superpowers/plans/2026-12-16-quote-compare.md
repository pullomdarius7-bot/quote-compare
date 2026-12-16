# Quote Compare Service Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A small ASP.NET Core API that ranks supplier quotes with exact decimal math and recommends one, live on Azure App Service (free tier), auto-deployed from GitHub.

**Architecture:** One minimal-API project (`src/QuoteCompare.Api`) with a pure comparison class (no web code inside) and a thin endpoint + validation layer. One xUnit project (`tests/QuoteCompare.Tests`) with unit tests for the comparer and in-memory HTTP tests via `WebApplicationFactory`. A GitHub Actions workflow builds, tests and deploys.

**Tech Stack:** .NET 10 SDK, C#, ASP.NET Core minimal API, xUnit, Microsoft.AspNetCore.Mvc.Testing, GitHub Actions, Azure App Service (Linux, F1 free).

**Spec:** `docs/superpowers/specs/2026-12-16-quote-compare-design.md`

## Global Constraints

- Money is C# `decimal` everywhere; never `double`/`float`.
- No currency conversion; no filling in missing values.
- The service never awards. Every response carries the note: `Recommendation only. A person reviews and makes the award.`
- Ranking: lowest total cost, then fewer delivery days, then supplier name A-Z (ordinal, case-insensitive).
- Max 50 quotes per request; `requiredQuantity` 1 to 1,000,000,000; `unitPrice` 0 to 1,000,000,000 (stops overflow).
- Free tier only. No secrets in git (deploy uses a GitHub secret `AZURE_WEBAPP_PUBLISH_PROFILE`).

## Review Focus

- Currency case and spaces: `"usd "` must match `"USD"` (trim + case-insensitive). Test in Task 2.
- Quote fields sent as JSON `null` or left out must mean "unknown" and exclude the quote, never crash or count as 0. Test in Task 3.
- Available quantity exactly equal to required quantity is enough (not excluded). Test in Task 2.
- Exact math: unit price 0.1 x 3 must total exactly 0.30, not 0.30000000000000004. Test in Task 2.
- Two suppliers with the same name both appear (no de-duplication, no crash). Test in Task 2.

---

### Task 1: Project skeleton + health check

**Files:**
- Create: `QuoteCompare.sln`, `src/QuoteCompare.Api/QuoteCompare.Api.csproj`, `src/QuoteCompare.Api/Program.cs`
- Create: `tests/QuoteCompare.Tests/QuoteCompare.Tests.csproj`, `tests/QuoteCompare.Tests/HealthTests.cs`
- Create: `.gitignore` (`dotnet new gitignore`)

**Interfaces:**
- Produces: `public partial class Program {}` at the end of `Program.cs` so tests can use `WebApplicationFactory<Program>`.

- [ ] **Step 1:** Install .NET 10 SDK (`dotnet-install.sh --channel 10.0`), `dotnet new sln`, `dotnet new web` (Api), `dotnet new xunit` (Tests), reference Api from Tests, add `Microsoft.AspNetCore.Mvc.Testing`.
- [ ] **Step 2: Failing test** `HealthTests.Health_returns_ok`: `GET /health` -> 200 and body JSON `status` == `"ok"`.
- [ ] **Step 3:** Run `dotnet test` -> FAIL (404).
- [ ] **Step 4:** Map `GET /health` -> `Results.Ok(new { status = "ok" })`; remove the template's `/` hello route.
- [ ] **Step 5:** Run `dotnet test` -> PASS. Commit "Add API skeleton and health check".

### Task 2: Comparison rules (pure logic)

**Files:**
- Create: `src/QuoteCompare.Api/Comparison/Models.cs`, `src/QuoteCompare.Api/Comparison/QuoteComparer.cs`
- Test: `tests/QuoteCompare.Tests/QuoteComparerTests.cs`

**Interfaces:**
- Produces (in `Models.cs`, namespace `QuoteCompare.Api.Comparison`):
  - `record QuoteInput(string? Supplier, decimal? UnitPrice, int? AvailableQuantity, int? DeliveryDays, string? Currency)`
  - `record CompareRequest(string? Currency, int? RequiredQuantity, List<QuoteInput>? Quotes)`
  - `record RankedQuote(int Rank, string Supplier, decimal UnitPrice, decimal TotalCost, int DeliveryDays)`
  - `record ExcludedQuote(string Supplier, string Reason)`
  - `record Recommendation(string Supplier, string Reason)`
  - `record CompareResult(IReadOnlyList<RankedQuote> Ranked, IReadOnlyList<ExcludedQuote> Excluded, Recommendation? Recommendation, string Note)`
- Produces: `static CompareResult QuoteComparer.Compare(string currency, int requiredQuantity, IReadOnlyList<QuoteInput> quotes)` (inputs already validated by Task 3; suppliers non-blank).

Exact reason text (tests assert these):
- Missing values: `Not comparable: missing ` + the missing fields joined by `, ` in this order: `unit price`, `available quantity`, `delivery days`, `currency`.
- Other currency: `Different currency (EUR); no conversion is done` (quote's currency, trimmed, upper-case).
- Too few: `Can only supply 40 of 100 required`.
- Recommendation: `Lowest total cost: 1250.00 USD for 100 units, delivery in 7 days.` When rank 1 and rank 2 have the same total, append ` Tied on cost; faster delivery wins.` (or ` Tied on cost and delivery; picked by name.` if days also tie).
- `TotalCost` = `UnitPrice * requiredQuantity`, rounded to 2 places with `MidpointRounding.AwayFromZero`; ordering uses the unrounded value.
- No comparable quotes -> `Ranked` empty, `Recommendation` null.

- [ ] **Step 1: Failing tests** (one `[Fact]` each):
  - `Cheapest_total_ranks_first` (A 12.50, B 11.00, C 13.00, qty 100 -> order B, A, C; B total 1100.00)
  - `Tie_on_cost_goes_to_faster_delivery` (same price, 10 vs 5 days -> 5-day wins; reason ends `Tied on cost; faster delivery wins.`)
  - `Tie_on_cost_and_delivery_goes_to_name` (`Zeta`, `Alpha` -> Alpha first)
  - `Missing_values_are_excluded_not_guessed` (null price and null days -> reason `Not comparable: missing unit price, delivery days`)
  - `Other_currency_is_excluded` (EUR quote in USD request -> exact reason above)
  - `Currency_match_ignores_case_and_spaces` (`"usd "` quote in `"USD"` request is ranked)
  - `Too_small_quantity_is_excluded` (40 of 100 -> exact reason) and `Exact_quantity_is_enough` (100 of 100 ranked)
  - `Decimal_math_is_exact` (0.1 x 3 -> TotalCost == 0.30m)
  - `Duplicate_supplier_names_both_listed`
  - `No_comparable_quotes_means_no_recommendation`
  - `Note_says_a_person_awards` (Note equals the Global Constraints text)
- [ ] **Step 2:** `dotnet test` -> FAIL (types missing).
- [ ] **Step 3:** Implement `Models.cs` and `QuoteComparer.Compare` per the rules above.
- [ ] **Step 4:** `dotnet test` -> all PASS. Commit "Add quote comparison rules".

### Task 3: Compare endpoint + input checks

**Files:**
- Create: `src/QuoteCompare.Api/Comparison/RequestValidator.cs`
- Modify: `src/QuoteCompare.Api/Program.cs`
- Test: `tests/QuoteCompare.Tests/CompareEndpointTests.cs`

**Interfaces:**
- Consumes: `CompareRequest`, `QuoteComparer.Compare` (Task 2).
- Produces: `static Dictionary<string, string[]> RequestValidator.Validate(CompareRequest? request)` (empty = valid); `POST /api/quotes/compare` returning `CompareResult` as camelCase JSON, or `Results.ValidationProblem(errors)` (HTTP 400).

Validation errors (key -> message):
- `currency` -> `Currency is required.`
- `requiredQuantity` -> `Required quantity must be between 1 and 1,000,000,000.`
- `quotes` -> `Send between 1 and 50 quotes.`
- `quotes[i].supplier` -> `Supplier is required.`
- `quotes[i].unitPrice` -> `Unit price must be between 0 and 1,000,000,000.` (only when present)
- `quotes[i].availableQuantity` / `quotes[i].deliveryDays` -> `Must be 0 or more.` (only when present)

- [ ] **Step 1: Failing tests:**
  - `Compare_returns_ranked_result` (POST 2 valid quotes -> 200, `recommendation.supplier` is the cheaper one, `note` present)
  - `Null_and_missing_fields_mean_unknown` (raw JSON with `"unitPrice": null` and no `deliveryDays` -> 200, quote in `excluded`)
  - `Empty_quotes_is_400`, `Fifty_one_quotes_is_400`, `Negative_price_is_400` (errors contain `quotes[0].unitPrice`), `Blank_supplier_is_400`, `Zero_required_quantity_is_400`, `Missing_body_is_400`
- [ ] **Step 2:** `dotnet test` -> FAIL (404).
- [ ] **Step 3:** Implement `RequestValidator.Validate` and map the endpoint (empty body -> treat as null request -> errors).
- [ ] **Step 4:** `dotnet test` -> all PASS. Commit "Add compare endpoint with input checks".

### Task 4: Auto test + deploy to Azure, and README

**Files:**
- Create: `.github/workflows/build-and-deploy.yml`, `README.md`

- Workflow: on push to `main` and pull requests: setup .NET 10, `dotnet test`, `dotnet publish src/QuoteCompare.Api -c Release -o publish`; deploy job (push to `main` only, `needs` the test job) uses `azure/webapps-deploy@v3` with `app-name: ${{ vars.AZURE_WEBAPP_NAME }}`, `publish-profile: ${{ secrets.AZURE_WEBAPP_PUBLISH_PROFILE }}`, `package: publish`; the deploy job is skipped when `vars.AZURE_WEBAPP_NAME` is empty so pushes before Azure is set up stay green.
- README (plain English): what it does, the rules, an example request/response, how to run tests, and phone-only Azure setup steps (free account, create App Service F1 Linux .NET 10, download publish profile, add GitHub secret + variable).

- [ ] **Step 1:** Write the workflow; validate YAML parses (`python3 -c "import yaml,sys;yaml.safe_load(open(sys.argv[1]))" .github/workflows/build-and-deploy.yml`).
- [ ] **Step 2:** Run `dotnet publish` locally -> succeeds; run the published app and `curl` `/health` and one compare request -> expected JSON.
- [ ] **Step 3:** Write README; commit "Add CI/deploy workflow and README".
