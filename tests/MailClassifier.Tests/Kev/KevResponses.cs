namespace MailClassifier.Tests.Kev;

/// <summary>Literal Kev response bodies used by the client tests.</summary>
internal static class KevResponses
{
    /// <summary>A complete answer shaped exactly like the documented response.</summary>
    public const string Complete =
        """
        {
          "model": "kev-latest",
          "answers": {
            "mail_type": {
              "type": "choice",
              "choice": "invoice",
              "confidence": 0.82,
              "probabilities": {
                "invoice": 0.61, "payment": 0.19, "order": 0.04, "delivery": 0.03,
                "complaint": 0.03, "refund": 0.03, "access": 0.02, "incident": 0.02,
                "meeting": 0.02, "other": 0.01
              }
            },
            "urgency": {
              "type": "choice",
              "choice": "normal",
              "confidence": 0.44,
              "probabilities": { "low": 0.21, "normal": 0.55, "high": 0.18, "critical": 0.06 }
            }
          },
          "usage": { "input_tokens": 512, "output_tokens": 173 },
          "latency_ms": 812.4
        }
        """;

    /// <summary>A winning "other" category, answered like any other option.</summary>
    public const string OtherCategory =
        """
        {
          "model": "kev-latest",
          "answers": {
            "mail_type": {
              "type": "choice",
              "choice": "other",
              "confidence": 0.31,
              "probabilities": { "other": 0.44, "meeting": 0.30, "incident": 0.26 }
            },
            "urgency": {
              "type": "choice",
              "choice": "low",
              "confidence": 0.5,
              "probabilities": { "low": 0.62, "normal": 0.30, "high": 0.06, "critical": 0.02 }
            }
          },
          "usage": { "input_tokens": 120, "output_tokens": 90 },
          "latency_ms": 301
        }
        """;

    /// <summary>Valid answers without any probability distribution.</summary>
    public const string WithoutProbabilities =
        """
        {
          "model": "kev-latest",
          "answers": {
            "mail_type": { "type": "choice", "choice": "delivery" },
            "urgency": { "type": "choice", "choice": "high", "probabilities": {} }
          }
        }
        """;

    public const string InvalidJson = "{ \"model\": \"kev-latest\", \"answers\": ";

    public const string WithoutAnswers =
        """
        { "model": "kev-latest", "usage": { "input_tokens": 10, "output_tokens": 5 }, "latency_ms": 12 }
        """;

    public const string WithoutUrgencyQuestion =
        """
        {
          "model": "kev-latest",
          "answers": {
            "mail_type": { "type": "choice", "choice": "invoice", "probabilities": { "invoice": 1.0 } }
          }
        }
        """;

    public const string UnknownChoice =
        """
        {
          "model": "kev-latest",
          "answers": {
            "mail_type": { "type": "choice", "choice": "unlisted", "probabilities": { "unlisted": 1.0 } },
            "urgency": { "type": "choice", "choice": "normal", "probabilities": { "normal": 1.0 } }
          }
        }
        """;

    public const string EmptyChoice =
        """
        {
          "model": "kev-latest",
          "answers": {
            "mail_type": { "type": "choice", "choice": "", "probabilities": { "invoice": 1.0 } },
            "urgency": { "type": "choice", "choice": "normal", "probabilities": { "normal": 1.0 } }
          }
        }
        """;

    public const string Models =
        """
        {
          "models": [
            { "name": "kev-latest", "description": "Kev pointer head", "release_date": "2026-01-01" },
            { "name": "jaredpalmer/kev-0.8b", "description": "Kev pointer head", "release_date": "2026-01-01" }
          ]
        }
        """;
}
