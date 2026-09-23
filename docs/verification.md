# Verification record

This file records what was actually executed while verifying the Mail Classifier prototype against a real,
local Kev server, and what was not. Every value below was observed in the run described here. Nothing is
estimated, and no result was supplied by a stub or a canned answer.

- Date of the run: 2026-09-23 (local time, UTC+02:00; commands were issued between about 22:26 and 22:33).
- The results of a single run of a small local model say nothing about the model's accuracy. The tables
  record which ids were returned, not whether they are semantically right.

## 1. Environment

| Item | Observed value |
|---|---|
| OS | Linux 7.2.5-3-omarchy (x86_64) |
| .NET SDK | 10.0.401 (`dotnet --version`, pinned by `global.json`) |
| GPU | NVIDIA GeForce RTX 3060 Laptop GPU, 6144 MiB, driver 610.57.04 |
| Kev source | `~/.local/share/kev`, a clone of `https://github.com/jaredpalmer/kev.git`, HEAD `7405b72e73e2d24787f3720d162a21c974ff2ad2` (2026-09-23) |
| Kev README vs. upstream | Re-read before writing the README. `https://raw.githubusercontent.com/jaredpalmer/kev/main/README.md` fetched on the day of the run was byte-identical to the local clone's `README.md`, and `git fetch` showed no newer commits. |
| Kev checkpoint | `jaredpalmer/kev-0.8b` (base `Qwen/Qwen3.5-0.8B-Base`, LoRA rank 16, release date 2026-09-21), served in bf16 on CUDA via torch, calibration temperature 2.41 |
| Model names reported by `GET /v1/models` | `kev-latest` and `jev-latest` (both pointing at the checkpoint above) |
| Kev environment | Python 3.13.15, torch 2.8.0+cu128, transformers 5.17.0, uv 0.12.10 |
| GPU memory taken by Kev | about 3.8 GB (`nvidia-smi`: 3798 MiB for the Kev process) of the 6 GB available |
| Browser used to drive the UI | Chromium 152.0.7977.82 (`/usr/bin/chromium`, headless), driven by Playwright 1.63.0 scripts kept outside the repository |

### Commands

Kev, exactly as specified for this stage:

```bash
cd ~/.local/share/kev && uv run --extra serve python -m kev.serve --run jaredpalmer/kev-0.8b --port 8009
```

A Kev process started earlier from this same command was already listening on port 8009 when verification
began (its start time was 21:16:47). It was used for the 12-sample run and for the first failure-path checks.
It was then stopped for the no-connection check and restarted by the same command, and the restarted process
became ready about 10 seconds after launch.

The app:

```bash
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/MailClassifier.Web --no-launch-profile --urls http://127.0.0.1:5293
```

This is `dotnet run --project src/MailClassifier.Web` with the project's own `http` launch profile replaced
by explicit settings, because the profile sets `launchBrowser: true` and the run was headless. The launch
profile itself would have set `ASPNETCORE_ENVIRONMENT=Development` and `http://localhost:5293`.

A first attempt used `--no-launch-profile` without `ASPNETCORE_ENVIRONMENT=Development`. The app then ran in
the Production environment, where `dotnet run` does not serve the framework static assets, so
`/_framework/blazor.web.js` returned HTTP 500 and the page stayed non-interactive. This is a consequence of
that flag choice and not an application defect: `dotnet run --project src/MailClassifier.Web` with the launch
profile, and the command above, both serve the assets. The README states this.

## 2. Automated build and tests

Run on the working tree before verification started (baseline) and again after the documentation was
written (final). Results of the final run are in section 9.

| Command | Baseline result |
|---|---|
| `dotnet build MailClassifier.sln` | exit 0, 0 warnings, 0 errors |
| `dotnet test MailClassifier.sln` | exit 0, 117 passed, 0 failed, 0 skipped |

## 3. Connection check

In the running app, "Sprawdź połączenie" was clicked with Kev up.

- Before the click the header showed `nieznane – nie sprawdzono`.
- After the click it showed `połączono`, with address `http://127.0.0.1:8009/` and model `kev-latest`.
- The message was: `Połączono z serwerem Kev. Modele zgłoszone przez serwer: kev-latest, jev-latest.`

## 4. All 12 samples through the real model

Each sample was chosen in the sample picker and "Klasyfikuj" was clicked. Each row is one real
`POST /v1/systemone` to Kev (HTTP 200). "Latency" is the `latency_ms` field of Kev's response, read from
the diagnostics panel. Confidence is Kev's self-reported value, not a measured accuracy.

| Sample id | Returned category id | Returned urgency id | Latency (`latency_ms`) | Category confidence | Urgency confidence |
|---|---|---|---|---|---|
| `invoice` | `invoice` | `low` | 245.1 ms | 0.5343 | 0.1715 |
| `payment` | `payment` | `normal` | 249.5 ms | 0.3853 | 0.1336 |
| `order` | `order` | `normal` | 247.9 ms | 0.7284 | 0.1293 |
| `delivery` | `delivery` | `low` | 250.3 ms | 0.6870 | 0.1918 |
| `complaint` | `complaint` | `low` | 251.9 ms | 0.7998 | 0.1329 |
| `refund` | `refund` | `low` | 250.4 ms | 0.7252 | 0.1610 |
| `access` | `access` | `low` | 244.4 ms | 0.6388 | 0.1750 |
| `incident` | `incident` | `critical` | 252.7 ms | 0.7755 | 0.3668 |
| `meeting` | `meeting` | `low` | 249.6 ms | 0.7035 | 0.0426 |
| `other` | `other` | `low` | 253.6 ms | 0.7221 | 0.2099 |
| `borderline-invoice-refund` | `refund` | `low` | 253.2 ms | 0.3109 | 0.1062 |
| `borderline-access-incident` | `access` | `normal` | 248.8 ms | 0.5197 | 0.0446 |

Observations, limited to what the run shows:

- All 12 calls returned HTTP 200 and a well-formed response, and every result screen rendered 10 category bars
  and 4 urgency bars from Kev's `probabilities`.
- The `other` sample returned `other`, which shows that the model picks it as an ordinary category.
- For the ten single-category samples the returned category id equals the sample's own id (10 of 10). This is
  one run per sample on a 0.8B model and is not evidence of accuracy. The two borderline samples have no
  designed single answer.
- The urgency ids are much less confident than the category ids (self-reported urgency confidence
  between 0.04 and 0.37). Only the outage sample returned `critical`. Urgency quality was not assessed.
- Latency reported by Kev was 244–254 ms per call on this GPU. The app-measured total per call was 249–268 ms.
  Each request carried about 1000 input tokens (989–1053) because both questions include their full
  instructions and all criteria.

### Request and response shape seen in diagnostics

The diagnostics panel showed the real request body: `model` `kev-latest`; `state` with `subject` and `body`;
and `questions` `mail_type` and `urgency`, each of `type` `choice` with Polish `instructions`, and `criteria` of
all ten category ids and all four urgency ids respectively. The response block showed Kev's JSON:
`model`, `answers.mail_type` and `answers.urgency` (each with `type`, `choice`, `confidence`, `probabilities`),
`usage` and `latency_ms`. Exactly one `POST /v1/systemone` was issued per classification (endpoint shown as
`POST http://127.0.0.1:8009/v1/systemone`, status 200).

## 5. Failure paths

All performed in the running UI against the real Kev process.

| Check | How it was performed | Observed result |
|---|---|---|
| Empty body | Subject filled, body empty, "Klasyfikuj" clicked. Repeated with a whitespace-only body. | Error `Nieprawidłowe dane wejściowe`: `Treść wiadomości nie może być pusta. Wklej wiadomość i spróbuj ponownie.` Subject preserved. No request was sent to Kev: the app's console log has no `POST v1/systemone` entry for these two attempts (the next logged classification call is the one made after the body was filled in). |
| Cancellation | Kev process frozen with `SIGSTOP` so the request stayed in flight (real responses take about 250 ms, too fast to click otherwise). "Klasyfikuj" clicked, loading state shown, "Anuluj" clicked after about 1.5 s, Kev then resumed with `SIGCONT`. | Loading state text `Trwa klasyfikacja wiadomości. Model odpowiada zwykle w kilka sekund.` with an "Anuluj" button. "Klasyfikuj" and "Wyczyść" were disabled while in flight. After "Anuluj": `Klasyfikacja anulowana` / `Klasyfikacja została przerwana.` and the email text was preserved. "Klasyfikuj" was enabled again. |
| Retry after cancellation | "Klasyfikuj" clicked again after Kev was resumed. | Returned a real result (`Spotkania` / `Niska` for the `meeting` sample). |
| Kev stopped | Kev process terminated with `kill`, then "Klasyfikuj" clicked. | Error `Brak połączenia z serwerem Kev`: `Nie udało się połączyć z serwerem Kev pod adresem http://127.0.0.1:8009/. Sprawdź, czy serwer jest uruchomiony.` Subject and body preserved (69 characters), no result shown. |
| Connection check while Kev is down | "Sprawdź połączenie" clicked. | Header showed `brak połączenia`. Diagnostics showed `GET http://127.0.0.1:8009/v1/models`, HTTP status `brak danych`, no payload blocks. |
| HTTP error | Kev started with `KEV_API_KEY` set and the app started without a key. | HTTP 401 mapped to `Serwer Kev zwrócił błąd`: `Serwer Kev zwrócił błąd HTTP 401. …` with the email preserved. The connection check reported `brak połączenia` with the same 401 message. |
| Result invalidation | After a successful result the subject was edited. | Result disappeared and the notice `Wiadomość została zmieniona. Kliknij „Klasyfikuj”, aby uzyskać nowy wynik.` appeared. |
| "Wyczyść" | Clicked after a result. | Subject and body emptied and the result cleared. |

## 6. Rules persistence across restart

1. Opened "Edytor kategorii i instrukcji" and changed the `invoice` category's description (appended a marker
   text), the mail-type instructions (appended the same marker on a new line) and the `invoice` display name
   (to `Faktury (edytowane)`).
2. Clicked "Zapisz". The editor showed `Zapisano reguły klasyfikacji. Poprzedni wynik został unieważniony.`
   The file `src/MailClassifier.Web/data/rules.json` was created with the keys `mailTypeInstructions`,
   `urgencyInstructions`, `categories` (10 ids in canonical order) and `urgencyLevels`.
3. Stopped the app process and started it again with the same command.
4. In a new browser session the editor showed the edited description, the edited instructions and the edited
   display name. The marker occurs twice in `rules.json`.
5. With Kev running, a new classification returned `Faktury (edytowane)` as the category display name, and the
   request JSON in the diagnostics panel contained the edited `invoice` description and the edited
   mail-type instructions, so the persisted rules are the ones sent to the model.

The generated `data/` directory (git-ignored) was removed afterwards so the working tree carries no test data.

## 7. Diagnostics and the API key

A throwaway key generated for this check (random, never written to any file, and not reproduced here) was used
to start Kev with `KEV_API_KEY` set.

- `curl` to `/v1/models` without the key returned 401, and with `Authorization: Bearer <key>` returned 200.
- App started with `KEV_API_KEY` in its environment: the connection check succeeded, and a classification of
  the `incident` sample returned a real answer (category `incident`) with HTTP 200.
- After that classification the key was absent from the visible page text, from the full page DOM (HTML), from
  the diagnostics panel, from the app's console log, from `rules.json` and from every file of the repository
  working tree (`grep`, 0 matches each). The word `Bearer` did not appear in the diagnostics payloads.
- App started without a key against the key-protected Kev: 401 was shown as a Polish error. The diagnostics
  response block contained Kev's own body, `missing or invalid API key; send Authorization: Bearer <KEV_API_KEY>`.
  That is Kev's literal placeholder text, not a key.
- The app's console log records, per classification, only the Kev address, model name, the subject and the
  body length (for example `body length 69`), never the body text. It contains no key.

Afterwards Kev was restarted without a key by the documented command (section 1) and the app was stopped.

## 8. Not executed

Everything the stage asked for was executed. The following limits and deviations apply:

- **No manual, human-operated browser session.** The UI was driven by a headless Chromium controlled by
  Playwright scripts, not by a person with a visible browser. Layout and interaction were checked through DOM
  state, text, and screenshots of the result screen (inspected for one sample), not through a full visual
  review of every screen or of a narrow/mobile viewport. Responsive layout below the desktop width was not
  exercised.
- **The command `dotnet run --project src/MailClassifier.Web` was not run literally.** The launch profile
  opens a browser, so the equivalent explicit command in section 1 was used. The `https` launch profile and
  the HTTPS URL were not run.
- **The 0.8B checkpoint only.** `jaredpalmer/kev-4b` and `jaredpalmer/kev-9b` were not started, because this
  machine has 6 GB of VRAM. Statements about them in the README come from Kev's documentation, not from a run.
- **No timeout check with a real server.** The Kev timeout path (`Kev:TimeoutSeconds`) was not triggered
  against the real server. It is covered only by the automated unit test. The configured 120 s default would
  have to elapse, or the option be lowered, to observe it.
- **No malformed-response check against the real server.** Kev never returned a malformed response, and the
  real server cannot be made to do so on demand. This path is covered only by the automated unit tests.
- **Single run per sample.** Each sample was classified once, so run-to-run variation was not measured.
  The prefix cache reported by Kev could have affected latency of later calls and was not isolated.
- **Late-result guard and concurrent-circuit behaviour** (the generation marker, and the shared singleton rules
  service across several browser sessions) were not exercised in the browser with parallel sessions. They rely
  on the automated tests.
- **User-secrets storage of the key** (`dotnet user-secrets set "Kev:ApiKey" …`) was not run. Only the
  `KEV_API_KEY` environment variable route was exercised end to end.

## 9. Final automated verification

Rerun on the final working tree after the documentation was written:

| Command | Result |
|---|---|
| `dotnet build MailClassifier.sln` | exit 0, 0 warnings, 0 errors |
| `dotnet test MailClassifier.sln` | exit 0, 117 passed, 0 failed, 0 skipped |

## 10. Defects found

None. The end-to-end run exposed no defect in the application, so no code was changed in this stage and no
test was added or modified. The only problem encountered was the self-inflicted `--no-launch-profile` /
Production-environment issue described in section 1.
