# Kev verification

On December 8, 2026, Mail Classifier ran 12 English emails and 12 Polish emails through Kev in separate runs.
The two sets cover the same synthetic scenarios and each uses its own default prompts and criteria.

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
| `invoice` | `invoice` | `normal` | 0.8329 | 0.2188 | 2833.0 |
| `payment` | `payment` | `normal` | 0.5033 | 0.2349 | 3066.0 |
| `order` | `order` | `normal` | 0.9068 | 0.2707 | 2857.5 |
| `delivery` | `delivery` | `low` | 0.9021 | 0.2237 | 2853.0 |
| `complaint` | `complaint` | `normal` | 0.8130 | 0.2354 | 2806.3 |
| `refund` | `refund` | `normal` | 0.8995 | 0.2787 | 3430.0 |
| `access` | `access` | `normal` | 0.7296 | 0.2431 | 3926.8 |
| `incident` | `incident` | `critical` | 0.9170 | 0.2323 | 2870.4 |
| `meeting` | `meeting` | `normal` | 0.9333 | 0.1962 | 2814.1 |
| `other` | `meeting` | `low` | 0.5916 | 0.2592 | 3481.4 |
| `borderline-invoice-refund` | `invoice` | `normal` | 0.5888 | 0.2086 | 3440.6 |
| `borderline-access-incident` | `incident` | `low` | 0.3292 | 0.0687 | 3165.5 |

## Polish emails

| Sample | Category | Urgency | Category confidence | Urgency confidence | Latency (ms) |
| --- | --- | --- | ---: | ---: | ---: |
| `invoice` | `invoice` | `normal` | 0.6331 | 0.1171 | 4965.6 |
| `payment` | `payment` | `normal` | 0.4265 | 0.1628 | 4990.0 |
| `order` | `order` | `normal` | 0.7527 | 0.1472 | 4830.9 |
| `delivery` | `delivery` | `low` | 0.7717 | 0.1793 | 4861.2 |
| `complaint` | `complaint` | `normal` | 0.7151 | 0.1681 | 4892.7 |
| `refund` | `refund` | `normal` | 0.6470 | 0.1555 | 5541.9 |
| `access` | `access` | `normal` | 0.7348 | 0.1578 | 4845.3 |
| `incident` | `incident` | `critical` | 0.8005 | 0.1826 | 4857.1 |
| `meeting` | `meeting` | `normal` | 0.8570 | 0.0952 | 4813.9 |
| `other` | `other` | `normal` | 0.4798 | 0.2038 | 5378.7 |
| `borderline-invoice-refund` | `refund` | `normal` | 0.2172 | 0.1350 | 5074.9 |
| `borderline-access-incident` | `access` | `normal` | 0.6181 | 0.1185 | 4920.0 |

## Observations

The selected category matched the intended category for 9 of 10 single-category samples in English and
10 of 10 in Polish. The English partnership proposal returned `meeting`. Most samples returned
`normal` or `low` urgency, and the sales outage returned `critical` in both languages.

For the invoice correction and refund request, Kev chose `invoice` in English and `refund` in Polish.
For the reporting dashboard request, it chose `incident` with `low` urgency in English and `access` with
`normal` urgency in Polish.

## Browser checks

The same 24 emails were classified in Chromium using the sample picker in both modes. The language switch
updated the interface, sample text, category and urgency labels, and the two prompts and their criteria in
Diagnostics. Each result showed 10 category bars and 4 urgency bars and matched the choices above.

Chromium also confirmed the connection check and empty-body validation in both languages. A rule edited and
saved in Polish was still present after switching back to Polish, while the English rule kept its own value.
The running app loaded the original saved Polish prompt in Polish mode and used the English default in English mode.
