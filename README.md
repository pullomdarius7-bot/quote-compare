# Quote Compare

A small ASP.NET Core (.NET 10) web API that compares supplier quotes and recommends the best deal,
using exact money math and no AI. Built as a companion service for **PullomSourceAI**, following its
rules: no guessing missing values, no currency conversion, and the AI or service never awards. A
person does.

Built spec-first and test-first with Claude Code. The design and plan are in
[`docs/superpowers/specs`](docs/superpowers/specs) and [`docs/superpowers/plans`](docs/superpowers/plans).

## What it does

`POST /api/quotes/compare` takes the quantity you need and a list of quotes, and returns:

- **ranked**: quotes that can be compared, cheapest total first (ties: faster delivery, then name A-Z)
- **excluded**: quotes it set aside, each with a plain reason
- **recommendation**: the top quote and why (or `null` if nothing is comparable)
- **note**: "Recommendation only. A person reviews and makes the award."

### The rules

| Rule | What happens |
| --- | --- |
| Money math | C# `decimal` (exact): 0.1 x 3 is exactly 0.30 |
| Missing price, quantity, delivery days or currency | Quote is excluded as "Not comparable", never filled in |
| Different currency | Excluded: "no conversion is done" |
| Can't supply the full quantity | Excluded: "Can only supply 80 of 100 required" |
| Bad input (no quotes, over 50, negative numbers, blank supplier) | HTTP 400 with readable errors |

### Example

Request:

```json
{
  "currency": "USD",
  "requiredQuantity": 100,
  "quotes": [
    { "supplier": "Acme",      "unitPrice": 12.50, "availableQuantity": 500, "deliveryDays": 7, "currency": "USD" },
    { "supplier": "BoltCo",    "unitPrice": 11.00, "availableQuantity": 80,  "deliveryDays": 3, "currency": "USD" },
    { "supplier": "EuroParts", "unitPrice": 10.00, "availableQuantity": 500, "deliveryDays": 5, "currency": "EUR" },
    { "supplier": "FastFab",   "unitPrice": 12.50, "availableQuantity": 200, "deliveryDays": 4, "currency": "USD" }
  ]
}
```

Response:

```json
{
  "ranked": [
    { "rank": 1, "supplier": "FastFab", "unitPrice": 12.50, "totalCost": 1250.00, "deliveryDays": 4 },
    { "rank": 2, "supplier": "Acme",    "unitPrice": 12.50, "totalCost": 1250.00, "deliveryDays": 7 }
  ],
  "excluded": [
    { "supplier": "BoltCo",    "reason": "Can only supply 80 of 100 required" },
    { "supplier": "EuroParts", "reason": "Different currency (EUR); no conversion is done" }
  ],
  "recommendation": {
    "supplier": "FastFab",
    "reason": "Lowest total cost: 1250.00 USD for 100 units, delivery in 4 days. Tied on cost; faster delivery wins."
  },
  "note": "Recommendation only. A person reviews and makes the award."
}
```

`GET /health` returns `{ "status": "ok" }`.

## Run the tests

```bash
dotnet test
```

## How it gets to Azure

Every push to `main` runs the tests on GitHub. If they pass and Azure is set up, GitHub puts the new
version live on Azure App Service automatically (`.github/workflows/build-and-deploy.yml`).

### One-time Azure setup (works from a phone browser)

1. Open **portal.azure.com** and sign in with your free Azure account.
2. **Create a resource** -> **Web App**. Fill in:
   - Resource group: create new, `quote-compare-rg`
   - Name: something unique, like `quote-compare-dp` (this becomes the web address)
   - Publish: **Code**. Runtime stack: **.NET 10 (LTS)**. Operating system: **Linux**
   - Pricing plan: create new, then pick **Free F1** (no charge)
   - **Review + create** -> **Create**.
3. Open the new app -> **Settings** -> **Configuration** -> **General settings** -> turn
   **SCM Basic Auth Publishing Credentials** **On** -> **Save** (needed for the next step).
4. Go to the app's **Overview** -> **Download publish profile**. Open the file and copy all of its text.
5. On GitHub, in this repo: **Settings** -> **Secrets and variables** -> **Actions**:
   - **Secrets** tab -> **New repository secret**: name `AZURE_WEBAPP_PUBLISH_PROFILE`, paste the text.
   - **Variables** tab -> **New repository variable**: name `AZURE_WEBAPP_NAME`, value = the app name from step 2.
6. **Actions** tab -> **Build, test and deploy** -> **Run workflow** (or push any change). When it's green,
   open `https://<app name>.azurewebsites.net/health`. It should say `{"status":"ok"}`.

The publish profile is a password. It only ever goes into the GitHub secret, never into the code or a chat.
