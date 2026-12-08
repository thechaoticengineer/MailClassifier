# Mail Classifier

A small experiment in email triage with Kev, a local decision model. When an email asks for both a corrected
invoice and a refund, which category should it go in?

Paste an email into the Blazor app or pick a synthetic sample. Kev picks one of ten
categories and one of four urgency levels in a single request. The app shows the probabilities for every option,
so you can see which decisions were close. Kev runs as a separate local Python process and implements the same
System One API as TypeSafe's Jev. [Kev on GitHub](https://github.com/jaredpalmer/kev)

## Quick start

You'll need the .NET 10 SDK specified in `global.json`, uv, and internet access on the first Kev run to download
the model. [Install uv](https://docs.astral.sh/uv/)

### Start Kev

Clone Kev alongside this project and serve its tagged 0.8B checkpoint.

```bash
git clone https://github.com/jaredpalmer/kev.git
cd kev
uv sync --extra serve
uv run --extra serve python -m kev.serve --run jaredpalmer/kev-0.8b@v1.0 --port 8009
```

Kev binds to `127.0.0.1` by default. `curl -fsS http://127.0.0.1:8009/v1/models` lists the available model names
once it is ready. Kev's setup guide covers device selection and larger checkpoints. The app asks for `kev-latest`,
which resolves to the checkpoint the server is running. [Kev setup guide](https://github.com/jaredpalmer/kev#run-it-locally)

### Run Mail Classifier

In a second terminal, run the app from the MailClassifier repository root.

```bash
dotnet run --project src/MailClassifier.Web
```

Open the app and select **Check connection** to see whether it can reach Kev. Choose **English** or **Polski**
in the header to switch the interface, sample emails, category and urgency labels, and prompts together.
[Open Mail Classifier](http://localhost:5293)

For a headless run, set the Development environment so the Blazor assets are served without a launch profile.

```bash
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/MailClassifier.Web --no-launch-profile --urls http://127.0.0.1:5293
```

## Try it with Kev

1. Pick **Borderline — invoice correction or refund?** and select **Classify**. Look at the category and urgency
   bars under **Result**.
2. Edit the email to make the invoice correction the main request. Run it again and compare the probabilities
   for `invoice` and `refund`.
3. Keep the email fixed and edit a category description under **Classification rules**. Select **Save**, run it
   again, and open **Diagnostics** to compare the JSON sent to Kev with its response. Use **Restore defaults**
   and **Save** to load the defaults for the selected language.

**Cancel** cancels an in-flight call and **Clear** clears the form. If a call fails, the email stays in the
form so you can retry. Editing the email or saving different rules clears the previous result.

## English and Polish examples

The two sets cover the same 12 scenarios, including invoice-versus-refund and access-versus-outage cases.
Pick a sample in either mode to run it with that language's category and urgency instructions.

The recorded Kev run lists the category, urgency, confidence, and model latency for each email.
[Verification record](docs/verification.md)

## Configuration reference

Settings use the standard ASP.NET Core configuration system. Later sources override earlier ones:
`appsettings.json`, `appsettings.{Environment}.json`, user-secrets (Development only), environment variables,
command-line arguments.

### `Kev` section

| Key | Default | Meaning |
|---|---|---|
| `Kev:BaseAddress` | `http://127.0.0.1:8009` | Base URL of the Kev server (absolute `http` or `https`). |
| `Kev:Model` | `kev-latest` | Model name sent in every request. `kev-latest` is Kev's own default. |
| `Kev:TimeoutSeconds` | `120` | Timeout of a single HTTP call, from 1 to 3600 seconds. |
| `Kev:ApiKey` | none | Optional API key, see below. |

### `Rules` section

| Key | Default | Meaning |
|---|---|---|
| `Rules:FilePath` | `data/rules.json` | Original rules path. The app saves separate files at `data/rules.en.json` and `data/rules.pl.json` by default. Relative paths start at the application content root. |
| `Rules:LegacyLanguage` | `Polish` | Mode that can read the original rules file when its own file is absent. Set to `English` if the original file contains English custom rules. |

Each mode starts from its built-in defaults when it has no usable rules file. It restores missing categories and
urgency levels from those defaults and keeps the configured labels, descriptions, and prompts. Saving replaces
the active language's file atomically. The original shared rules file is preserved.

### Overriding a setting

Edit `src/MailClassifier.Web/appsettings.json`:

```json
{
  "Kev": { "BaseAddress": "http://127.0.0.1:8009", "Model": "kev-latest", "TimeoutSeconds": 120 },
  "Rules": { "FilePath": "data/rules.json" }
}
```

Or use environment variables, with `__` in place of `:`:

```bash
Kev__BaseAddress=http://127.0.0.1:9000 Kev__TimeoutSeconds=60 Rules__FilePath=/var/tmp/rules.json \
  dotnet run --project src/MailClassifier.Web
```

Or command-line arguments: `dotnet run --project src/MailClassifier.Web -- --Kev:Model=kev-latest`.

An invalid `Kev` section (bad URL, empty model, timeout out of range) stops the app at start with a message
that names the key.

### Optional API key

Kev only needs a key when it was started with `KEV_API_KEY` set. Kev then expects
`Authorization: Bearer <key>` on every `/v1/*` call. The app supports two ways to supply the key:

```bash
# 1. Environment variable, the same name Kev uses (takes precedence over user-secrets)
export KEV_API_KEY='<your key>'
dotnet run --project src/MailClassifier.Web

# 2. user-secrets (stored outside the repository, in your user profile)
dotnet user-secrets set "Kev:ApiKey" "<your key>" --project src/MailClassifier.Web
```

The key is sent only in the `Authorization` header of requests to Kev. **The key is never logged and never
shown in the diagnostics panel or anywhere else in the UI**: the diagnostics panel shows only request and
response bodies, and no HTTP headers. Do not put a key in `appsettings.json` or commit one; the key values
above are placeholders. Neither is the full email body ever logged; the app logs only the subject and the
body length.

## Kev contract used by the app

Verified against Kev's repository (`kev/api.py` and the README "API" section) on 2026-09-23.

Each classification sends **exactly one** `POST /v1/systemone`. Both questions are answered in the same forward
pass and cannot see each other's answers, so each carries complete, standalone instructions:

```jsonc
{
  "model": "kev-latest",
  "state": { "subject": "…", "body": "…" },
  "questions": {
    "mail_type": {
      "type": "choice",
      "instructions": "<classification instructions>",
      "criteria": { "invoice": "<description>", /* … all ten category ids … */ "other": "<description>" }
    },
    "urgency": {
      "type": "choice",
      "instructions": "<urgency instructions>",
      "criteria": { "low": "…", "normal": "…", "high": "…", "critical": "…" }
    }
  }
}
```

The response, as used by the app:

```jsonc
{
  "model": "kev-latest",
  "answers": {
    "mail_type": { "type": "choice", "choice": "<option>", "probabilities": { "<option>": 0.0 }, "confidence": 0.0 },
    "urgency":   { "type": "choice", "choice": "<option>", "probabilities": { "<option>": 0.0 }, "confidence": 0.0 }
  },
  "usage": { "input_tokens": 0, "output_tokens": 0 },
  "latency_ms": 0.0
}
```

The probability bars are drawn from `probabilities`. The connection check is `GET /v1/models`.

### Categories (fixed ids)

| Id | Meaning |
|---|---|
| `invoice` | Invoices, issuing them, corrections. |
| `payment` | Payments, arrears, transfer confirmations. |
| `order` | Placing or changing an order. |
| `delivery` | Delivery status, date or problem. |
| `complaint` | Complaint about product or service quality. |
| `refund` | Request to refund money. |
| `access` | Granting permissions, changing access, password reset. |
| `incident` | Outage or malfunctioning system. |
| `meeting` | Arranging, changing or cancelling a meeting. |
| `other` | A subject that does not fit the other nine categories. |

### Urgency levels (fixed ids)

| Id | Meaning |
|---|---|
| `low` | Information that needs no fast action. |
| `normal` | Standard handling; the default when nothing indicates another level. |
| `high` | Action needed today, for example a near deadline or one person blocked. |
| `critical` | An ongoing outage blocking the team or a key process, needing immediate reaction. |

Urgency is judged from consequences and deadlines. The word "URGENT" alone does not decide it. The ids are fixed
while display names, descriptions and instructions are editable.

### About `other` and confidence

- **`other` is a normal category chosen by the model**, like the other nine. The app does not assign it
  automatically for low confidence, and there is no "needs review" flag.
- **The reported confidence is the model's self-report, not measured accuracy.** Kev computes it from the
  probability distribution (for a choice question with K options: `(p_max − 1/K) / (1 − 1/K)`). A small model
  can be confidently wrong, and you should test it on your own emails before relying on it.

## Troubleshooting

**Could not connect to Kev.** Start Kev with the command above and check
`curl -s http://127.0.0.1:8009/v1/models`. Make sure `Kev:BaseAddress` matches the host and port that Kev
prints on start. Then select **Check connection**.

**Port already in use.** `ss -ltnp | grep 8009` shows what holds the port. Either stop that process (it may
be an earlier Kev) or start Kev on another port with `--port <n>` and set `Kev__BaseAddress=http://127.0.0.1:<n>`.
The same applies to the app's own port 5293, where you can pass `--urls`.

**HTTP 401 from Kev.** Kev was started with `KEV_API_KEY` but the app has no key, or a different one. Set the
same value via `KEV_API_KEY` or user-secrets (see [Optional API key](#optional-api-key)) and restart the app.

**The request timed out.** A CPU-only run is much slower than a GPU run, and a
busy or memory-starved GPU can also slow Kev down. Wait and retry, or raise `Kev:TimeoutSeconds`, and check
Kev's console for errors.

**Not enough VRAM.** If Kev fails to load with a CUDA out-of-memory error, use a smaller checkpoint
(`jaredpalmer/kev-0.8b`), and close other programs that use the GPU (`nvidia-smi` shows who is using memory).
Kev's `KEV_DTYPE` environment variable and other options are described in its README.

**The page loads but buttons do nothing.** The app was probably started without the Development
environment and without a launch profile. Use the headless command under [Run Mail Classifier](#run-mail-classifier).

**Where are my rules?** The default files are `src/MailClassifier.Web/data/rules.en.json` and
`src/MailClassifier.Web/data/rules.pl.json`. Use **Restore defaults** and **Save** to reset the active mode's rules.

**Malformed or unexpected answers.** The app keeps the email. Open **Diagnostics**
to see the real response body.

## Tests

Run the full xUnit suite with Kev offline. Each language filter tests the matching samples, category and
urgency prompts, and option descriptions sent to Kev.

```bash
dotnet test MailClassifier.sln
dotnet test MailClassifier.sln --filter SampleLanguage=English
dotnet test MailClassifier.sln --filter SampleLanguage=Polish
```

To run either set against a live Kev server, set `MAILCLASSIFIER_TEST_KEV_URL` to its base URL. Detailed
console output includes the chosen category, urgency, confidence scores, and latency for each case.

```bash
MAILCLASSIFIER_TEST_KEV_URL=http://127.0.0.1:8009 dotnet test MailClassifier.sln \
  --filter SampleLanguage=Polish --logger 'console;verbosity=detailed'
```

## Project structure

```
MailClassifier.sln
global.json                     pins the .NET SDK (10.0.401)
src/
  MailClassifier.Web/           the Blazor Web App (Interactive Server, .NET 10)
    Components/                 Razor components: pages, layout, rules editor, connection status, diagnostics
    Models/                     domain types: categories, urgency levels, rules, results, sample emails, Kev wire DTOs
    Services/                   Kev HTTP client, classification service, rules store and service, sample emails
    Configuration/              options classes (Kev, Rules), default rules, DI registration
    Localization/               supported languages and interface translations
    Samples/                    Polish sample emails
    wwwroot/                    plain CSS and static assets
tests/
  MailClassifier.Tests/         xUnit tests (rules, persistence, Kev client mapping, orchestration, samples)
docs/
  verification.md               end-to-end verification record
```
