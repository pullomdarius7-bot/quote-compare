# CLAUDE.md: Quote Compare (.NET + Azure)

Rulebook, not a diary. History goes to the Progress Logs, to-dos to NEXT STEPS in the newest log.

## Who / how
- D.P. (Darius): computer literate, still learning code. Plain English, short and concrete; explain each
  phase before code. Works from an Android phone (Termux); no computer. Steelers fan.
- Always US Eastern time with weekday (server clock is UTC).
- Never save keys or the Azure publish profile anywhere but the GitHub secret. Write only where they live.

## Project
- ASP.NET Core minimal API (.NET 10). `POST /api/quotes/compare`, `GET /health`. Companion service for
  PullomSourceAI, kept SEPARATE from it on purpose (D.P.'s call). Rules: `decimal` money, no currency
  conversion, missing values stay unknown, recommend only (a person awards). Design + plan: `docs/superpowers/`.
- Purpose: real .NET/Azure work for D.P.'s ArchitectNow "Agentic Software Engineer (.NET, Azure)" application.

## Commands
- Cloud sessions have no .NET: install with
  `curl -sSL https://builds.dotnet.microsoft.com/dotnet/scripts/v1/dotnet-install.sh | bash -s -- --channel 10.0 --install-dir /root/.dotnet`
  then `export PATH=/root/.dotnet:$PATH`.
- Tests: `dotnet test` (baseline in the newest Progress Log). Tests first, always.
- Gotcha: `Microsoft.AspNetCore.Mvc.Testing` must stay on `10.0.*` (newest 11.x only supports net11).
- `gh pr create` fails here (GraphQL blocked). Use REST: `gh api repos/pullomdarius7-bot/quote-compare/pulls -f title=... -f head=... -f base=main`,
  merge with `gh api -X PUT .../pulls/<n>/merge`.
- CI (`build-and-deploy.yml`) runs on PRs and pushes to `main` only, not on other branch pushes.

## Where things live
| What | Where |
| --- | --- |
| Code | GitHub `pullomdarius7-bot/quote-compare` (public). Default branch `main`; changes go through a branch + PR |
| Logs + old backup | Drive folder "Quote Compare (.NET + Azure)": `YYYY-MM-DD Progress Log` docs. `quote-compare-code.zip` = pre-GitHub backup (same as PR #1), not updated |
| Deploy | GitHub Actions `.github/workflows/build-and-deploy.yml` -> Azure App Service (Linux, Free F1). Needs repo secret `AZURE_WEBAPP_PUBLISH_PROFILE` + variable `AZURE_WEBAPP_NAME`; steps in README |
| How it works / Azure setup steps | `README.md` |

## Drive rules
- The Drive connector can't overwrite files: upload a new copy, then rename the old one "(OLD - <date>)".
- Restore code from GitHub (add_repo, then clone). The zip is only a fallback if GitHub is unreachable.
