# Quote Compare Service: Design (short)

Date: Wednesday, Dec 16, 2026. Approved by D.P. ("Sounds right, keep it separate and run with it").

## Why
D.P. is applying for an "Agentic Software Engineer (.NET, Azure, Full-Stack)" role. He has no .NET or
Azure experience yet. This gives him one small, real, deployed .NET-on-Azure feature, built with the
same spec-first, test-first workflow he describes in his application, so his answer can honestly say
he has started building on that stack.

## What it is
A small web service (an API, no screens) for PullomSourceAI that compares supplier quotes and says
which one is the best deal. It uses exact money math, never AI, following PullomSourceAI's rules.

## Goals
- One endpoint: send in a few supplier quotes, get back a ranked list, the excluded quotes with
  reasons, and a recommended supplier with a plain-English reason.
- Built with .NET (C#), tests first (xUnit), live on Azure App Service's free tier.
- Code on GitHub; every push to `main` runs the tests and deploys to Azure automatically.

## Non-goals
- No connection to the live PullomSourceAI site (kept separate on purpose; may plug in later).
- No database, no logins, no web pages.

## Anti-goals (would count as failure even if it "works")
- Guessing a missing value, converting currencies, or using floating-point math for money.
- The service "awarding" a supplier. It only recommends; a person decides.
- Anything that costs D.P. money (stay on Azure's free tier).

## Rules (carried over from PullomSourceAI)
1. Money uses C# `decimal` (exact), rounded to 2 places only for display totals.
2. No currency conversion: a quote in a different currency than the request is excluded, with reason.
3. Unknown stays unknown: a quote missing price, available quantity or delivery days is excluded as
   "not comparable", never filled in.
4. A quote that can't supply the required quantity is excluded, with reason.
5. Ranking: lowest total cost (unit price x required quantity); ties go to faster delivery, then
   supplier name A-Z, so the same input always gives the same answer.
6. The response says it is a recommendation only and a person makes the award.

## Endpoints
- `GET /health` -> `{ "status": "ok" }`
- `POST /api/quotes/compare`
  - Request: `currency`, `requiredQuantity`, `quotes[]` (each: `supplier`, `unitPrice`,
    `availableQuantity`, `deliveryDays`, `currency`).
  - Response: `ranked[]` (supplier, unitPrice, totalCost, deliveryDays, rank), `excluded[]`
    (supplier, reason), `recommendation` (supplier, reason) or null, `note`.
  - Bad input (no quotes, more than 50, negative numbers, required quantity under 1, blank
    supplier or currency) -> HTTP 400 with readable errors.

## Approaches considered
1. **Separate .NET Web API on Azure App Service, auto-deployed from GitHub (PICKED).** Simplest
   path, free tier, no computer needed by D.P., nothing in the live site can break.
2. Plug it straight into PullomSourceAI: better story, but touches a live site. D.P. chose separate.
3. Azure Functions (serverless): also free, but a web API is the more common .NET job skill and
   easier to explain in an interview.

## Builder's calls
- .NET 10 (current long-term-support version), ASP.NET Core minimal API.
- Deploy with GitHub Actions using an Azure publish profile stored as a GitHub secret (D.P. can set
  this up from his phone's browser; no Azure command line needed on his side).
