# Kev verification

On December 8, 2026, Mail Classifier ran 12 English emails and 12 Polish emails through Kev in separate runs.
The two sets cover the same synthetic scenarios and use the same English default rules.

- **Model** · Kev 0.8B v1.0, served by Kev 1.0 as `kev-latest`.
- **Environment** · Linux, AMD Ryzen 7 6800H CPU, .NET SDK 10.0.404.
- **Request** · Each case sent the email subject and body and both choice questions in one `POST /v1/systemone`.
  All 24 calls returned HTTP 200 with probabilities for all ten categories and four urgency levels.

Confidence values are reported by Kev. Latency is the server's `latency_ms`. To repeat either run,
use its `SampleLanguage` filter and set `MAILCLASSIFIER_TEST_KEV_URL` to the server's base URL.
[Run the language-specific tests](../README.md#tests)

## English emails

| Sample | Category | Urgency | Category confidence | Urgency confidence | Latency (ms) |
| --- | --- | --- | ---: | ---: | ---: |
| `invoice` | `invoice` | `normal` | 0.8329 | 0.2188 | 3195.5 |
| `payment` | `payment` | `normal` | 0.5033 | 0.2349 | 2961.8 |
| `order` | `order` | `normal` | 0.9068 | 0.2707 | 2758.6 |
| `delivery` | `delivery` | `low` | 0.9021 | 0.2237 | 2887.8 |
| `complaint` | `complaint` | `normal` | 0.8130 | 0.2354 | 3127.9 |
| `refund` | `refund` | `normal` | 0.8995 | 0.2787 | 2828.7 |
| `access` | `access` | `normal` | 0.7296 | 0.2431 | 3163.5 |
| `incident` | `incident` | `critical` | 0.9170 | 0.2323 | 2949.4 |
| `meeting` | `meeting` | `normal` | 0.9333 | 0.1962 | 2933.5 |
| `other` | `meeting` | `low` | 0.5916 | 0.2592 | 2873.2 |
| `borderline-invoice-refund` | `invoice` | `normal` | 0.5888 | 0.2086 | 3014.0 |
| `borderline-access-incident` | `incident` | `low` | 0.3292 | 0.0687 | 2914.2 |

## Polish emails

| Sample | Category | Urgency | Category confidence | Urgency confidence | Latency (ms) |
| --- | --- | --- | ---: | ---: | ---: |
| `invoice` | `invoice` | `normal` | 0.7009 | 0.2159 | 3082.3 |
| `payment` | `payment` | `normal` | 0.4631 | 0.2480 | 3178.5 |
| `order` | `order` | `normal` | 0.9046 | 0.2640 | 3175.3 |
| `delivery` | `delivery` | `low` | 0.9128 | 0.2428 | 3118.1 |
| `complaint` | `complaint` | `normal` | 0.8691 | 0.2291 | 3101.2 |
| `refund` | `refund` | `normal` | 0.7537 | 0.2326 | 3169.5 |
| `access` | `access` | `normal` | 0.8449 | 0.2499 | 3018.7 |
| `incident` | `incident` | `critical` | 0.8716 | 0.1366 | 3109.1 |
| `meeting` | `meeting` | `normal` | 0.9115 | 0.1753 | 3540.2 |
| `other` | `other` | `low` | 0.8122 | 0.3067 | 3182.2 |
| `borderline-invoice-refund` | `invoice` | `normal` | 0.3638 | 0.2344 | 3284.3 |
| `borderline-access-incident` | `access` | `normal` | 0.4961 | 0.0780 | 3116.4 |

## Observations

The selected category matched the intended category for 9 of 10 single-category samples in English and
10 of 10 in Polish. The English partnership proposal returned `meeting`. Most samples returned
`normal` or `low` urgency, and the sales outage returned `critical` in both languages.

Of the two borderline samples, Kev chose `invoice` in both languages for the invoice correction and refund
request. For the reporting dashboard, it chose `incident` with `low` urgency in English and `access` with
`normal` urgency in Polish.

## Browser checks

The same 24 emails were classified in Chromium using the English sample picker and by pasting the Polish
subjects and bodies into the form. Every result showed 10 category bars and 4 urgency bars. The category and
urgency on each request matched the corresponding result above.

Chromium also confirmed the connection check, empty-body validation, canceling and retrying a request, clearing
stale results after an edit, clearing the form, and saving, reloading, and restoring rules. An unavailable server
and a simulated HTTP 401 both kept the original email in the form and showed an English error.
