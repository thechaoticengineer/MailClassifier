# Mail Classifier

A local prototype. You paste an email subject and body into a web form, click **Klasyfikuj**, and get back
one of ten mail types plus an urgency level. The classification is done by a local
[Kev](https://github.com/jaredpalmer/kev) model that runs as a separate Python process and is called over
HTTP by the .NET server.

The user interface is in Polish. Code, configuration and documentation are in English.

## Scope

In scope:

- Emails that you paste in by hand, or load from 12 built-in synthetic sample emails.
- Ten mail types and four urgency levels, with editable Polish display names, descriptions and instructions.
- A result screen with the chosen category, a colour-coded urgency badge, the model's response time and
  probability bars for both questions.
- Editable rules stored in a local JSON file, a Kev connection check, and a diagnostics panel that shows the
  real request and response JSON.

Explicitly out of scope: mailbox integration, user accounts, a database, and fine-tuning.

## Prerequisites

- **.NET SDK 10.0.401** (pinned in `global.json`). Check with `dotnet --version`.
- **Kev on Linux**, which needs [uv](https://docs.astral.sh/uv/) and Python 3.12 or 3.13 (Kev's repository
  pins 3.13 for `uv sync`, because torch has no wheels for 3.14 yet). `uv` installs the Python version
  itself when it is missing.
- A GPU that fits the Kev checkpoint you choose (see below), or enough time to run it on a CPU.
- Network access on the first Kev start, to download the checkpoint and its base model from the Hugging Face Hub.

## Install and run Kev (Linux)

These commands follow Kev's own README (github.com/jaredpalmer/kev, "Quick Start"). Re-check it if something
differs, because Kev is under active development.

```bash
# install (once)
git clone https://github.com/jaredpalmer/kev.git ~/.local/share/kev
cd ~/.local/share/kev
uv sync --extra serve

# start the server on port 8009 with the 0.8B checkpoint
cd ~/.local/share/kev && uv run --extra serve python -m kev.serve --run jaredpalmer/kev-0.8b --port 8009
```

The first start downloads the adapter and the base model. When the server is ready it prints
`serving jaredpalmer/kev-0.8b ... on cuda via torch (bfloat16) :8009`. To check it from another terminal:

```bash
curl -s http://127.0.0.1:8009/v1/models
```

### Choosing a checkpoint

The published checkpoints are `jaredpalmer/kev-0.8b`, `jaredpalmer/kev-4b` and `jaredpalmer/kev-9b`. Kev's
README uses `kev-4b` in its quick start and describes 0.8B as the smallest model. **The checkpoint choice is
driven by the VRAM you have.** This project was verified on an RTX 3060 Laptop GPU with 6 GB of VRAM, where the
0.8B checkpoint fits (it took about 3.8 GB of GPU memory in bf16), and that is why the command above uses
`kev-0.8b`. With more VRAM you can try a larger checkpoint by replacing `kev-0.8b` with `kev-4b` or `kev-9b`
in the command; the app needs no change, because it always sends the model name `kev-latest`, which Kev maps
to whatever checkpoint it is serving. Larger checkpoints are expected to be more accurate, so a result
from 0.8B should not be taken as the limit of what the approach can do.

Kev binds to `127.0.0.1` and is open by default. To require a key, start it with `KEV_API_KEY` set (see
[Optional API key](#optional-api-key)).

## Build, test and run the app

From the repository root:

```bash
dotnet build MailClassifier.sln
dotnet test MailClassifier.sln
dotnet run --project src/MailClassifier.Web
```

Then open **http://localhost:5293** (the URL of the project's `http` launch profile; the `https` profile
also serves `https://localhost:7026`). Kev should already be running; the app starts either way, and the header
shows "nieznane – nie sprawdzono" until you click **Sprawdź połączenie** (or "brak połączenia" if Kev cannot
be reached).

Notes:

- `dotnet run --project src/MailClassifier.Web` uses the launch profile, which sets
  `ASPNETCORE_ENVIRONMENT=Development` and opens a browser. If you pass `--no-launch-profile` (for example on
  a headless machine), set the environment yourself and choose the address, otherwise the framework's static
  assets are not served and the page stays inert:

  ```bash
  ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/MailClassifier.Web --no-launch-profile --urls http://127.0.0.1:5293
  ```

- The tests do not need Kev; they use fake HTTP handlers.

## Using the app

1. Optionally pick a sample email from the list, or type a subject and paste a body.
2. Click **Klasyfikuj**. While the request is in flight the button is disabled and an **Anuluj** button is shown.
3. Read the category, the urgency badge, the response time and the probability bars.
4. **Wyczyść** empties the form. Changing the subject, the body or the rules discards the previous result.
5. Below the form, the rules editor edits the instructions and the display names and descriptions of the
   categories and urgency levels. **Zapisz** saves them to the rules file. **Przywróć domyślne** restores
   the built-in Polish defaults in the editor, and they only take effect after **Zapisz**.
6. The header shows the Kev connection state, and **Sprawdź połączenie** runs `GET /v1/models`.
7. The collapsed **Diagnostyka** panel shows the real request and response JSON of the last call.

On an error (no connection, timeout, HTTP error, malformed answer) the email stays in the form so that you can
retry. The app never shows a made-up result in place of the model's answer.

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
| `Rules:FilePath` | `data/rules.json` | Location of the editable rules JSON file. A relative path is resolved against the application's content root, so by default the file is `src/MailClassifier.Web/data/rules.json`. An absolute path is used as is. |

If the file is missing or damaged, the built-in defaults are used. The category and urgency ids are fixed:
unknown ids in the file are dropped and missing ones are restored. Writes are atomic (a temporary file is
replaced over the target). The `data/` directory is git-ignored.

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

Urgency is judged from consequences and deadlines; the word "PILNE" alone does not decide it. The ids are fixed
while display names, descriptions and instructions are editable.

### About `other` and confidence

- **`other` is a normal category chosen by the model**, like the other nine. The app does not assign it
  automatically for low confidence, and there is no "needs review" flag.
- **The reported confidence is the model's self-report, not measured accuracy.** Kev computes it from the
  probability distribution (for a choice question with K options: `(p_max − 1/K) / (1 − 1/K)`). A small model
  can be confidently wrong, and you should test it on your own emails before relying on it.

## Troubleshooting

**Kev is not running / "Brak połączenia z serwerem Kev".** Start Kev with the command above and check
`curl -s http://127.0.0.1:8009/v1/models`. Make sure `Kev:BaseAddress` matches the host and port that Kev
prints on start. Then click **Sprawdź połączenie**.

**Port already in use.** `ss -ltnp | grep 8009` shows what holds the port. Either stop that process (it may
be an earlier Kev) or start Kev on another port with `--port <n>` and set `Kev__BaseAddress=http://127.0.0.1:<n>`.
The same applies to the app's own port 5293, where you can pass `--urls`.

**HTTP 401 from Kev.** Kev was started with `KEV_API_KEY` but the app has no key, or a different one. Set the
same value via `KEV_API_KEY` or user-secrets (see [Optional API key](#optional-api-key)) and restart the app.

**Timeout / "Przekroczono czas oczekiwania".** A CPU-only run is much slower than a GPU run, and a
busy or memory-starved GPU can also slow Kev down. Wait and retry, or raise `Kev:TimeoutSeconds`, and check
Kev's console for errors.

**Not enough VRAM.** If Kev fails to load with a CUDA out-of-memory error, use a smaller checkpoint
(`jaredpalmer/kev-0.8b`), and close other programs that use the GPU (`nvidia-smi` shows who is using memory).
Kev's `KEV_DTYPE` environment variable and other options are described in its README.

**The page loads but buttons do nothing.** The app was probably started without the Development
environment and without a launch profile; see the note in
[Build, test and run the app](#build-test-and-run-the-app).

**Where are my rules?** In the JSON file set by `Rules:FilePath`, by default
`src/MailClassifier.Web/data/rules.json`. Delete it to return to the defaults on the next start. The app writes
it only after **Zapisz**.

**Malformed or unexpected answers.** The app shows a Polish error and keeps the email. Open **Diagnostyka**
to see the real response body.

## Verification

An end-to-end run against a real local Kev (0.8b checkpoint), with the per-sample results, failure-path
checks, persistence check and an explicit list of what was not executed, is recorded in
[docs/verification.md](docs/verification.md).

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
    wwwroot/                    plain CSS and static assets
tests/
  MailClassifier.Tests/         xUnit tests (rules, persistence, Kev client mapping, orchestration, samples)
docs/
  verification.md               end-to-end verification record
```
