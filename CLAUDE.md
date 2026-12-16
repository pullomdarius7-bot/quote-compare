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

## Where things live
| What | Where |
| --- | --- |
| Code | GitHub `pullomdarius7-bot/quote-compare` (public, once D.P. creates it). Until pushed: Drive backup zip |
| Drive backup + logs | Drive folder "Quote Compare (.NET + Azure)": `quote-compare-code.zip` (has full git history), `YYYY-MM-DD Progress Log` docs |
| Deploy | GitHub Actions `.github/workflows/build-and-deploy.yml` -> Azure App Service (Linux, Free F1). Needs repo secret `AZURE_WEBAPP_PUBLISH_PROFILE` + variable `AZURE_WEBAPP_NAME`; steps in README |
| How it works / Azure setup steps | `README.md` |

## Drive rules
- The Drive connector can't overwrite: upload the new zip, then rename the old one "(OLD - <date>)".
- Restore: download the zip, unzip, `cd quote-compare && git log` (history is inside).
