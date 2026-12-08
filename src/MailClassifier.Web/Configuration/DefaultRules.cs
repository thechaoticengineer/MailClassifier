using MailClassifier.Web.Localization;
using MailClassifier.Web.Models;

namespace MailClassifier.Web.Configuration;

/// <summary>
/// Defines the canonical identifiers, their order, and the default rules for each language.
/// Persisted files are never trusted for identifiers or ordering; only the editable texts
/// are taken from them.
/// </summary>
public static class DefaultRules
{
    /// <summary>The ten canonical category identifiers, in canonical order.</summary>
    public static IReadOnlyList<string> CategoryIds { get; } =
    [
        "invoice",
        "payment",
        "order",
        "delivery",
        "complaint",
        "refund",
        "access",
        "incident",
        "meeting",
        "other",
    ];

    /// <summary>The four canonical urgency identifiers, in canonical order.</summary>
    public static IReadOnlyList<string> UrgencyIds { get; } =
    [
        "low",
        "normal",
        "high",
        "critical",
    ];

    /// <summary>
    /// Complete standalone instructions for the mail type question. Every question is answered
    /// independently in one forward pass, so this text must not refer to the urgency answer.
    /// </summary>
    public const string MailTypeInstructions =
        """
        Read the email subject and body and choose exactly one category that matches the sender's main purpose.
        Focus on what the sender is asking for or reporting. Ignore isolated keywords, greetings, and signatures.
        If the email covers several topics, choose the one that prompted the sender to write.
        Choose "other" when the main purpose falls outside the available categories.
        Classify the topic of the message only. Urgency, deadlines, and the consequences of inaction are outside the scope of this question.
        """;

    /// <summary>
    /// Complete standalone instructions for the urgency question. Every question is answered
    /// independently in one forward pass, so this text must not refer to the mail type answer.
    /// </summary>
    public const string UrgencyInstructions =
        """
        Read the email subject and body and choose exactly one urgency level.
        Consider the consequences of inaction, who is blocked, how many people or processes are affected, and when action is due.
        Base the decision on the impact and timing. Ignore emphasis such as "URGENT", capital letters, exclamation marks, or an emotional tone.
        Choose "normal" when the message gives no reason for a different level.
        Assess urgency only. The topic of the message is outside the scope of this question.
        """;

    /// <summary>Creates a fresh, independent copy of the seed rules.</summary>
    public static ClassificationRules Create(AppLanguage language = AppLanguage.English) =>
        language == AppLanguage.Polish ? PolishDefaultRules.Create() : CreateEnglish();

    private static ClassificationRules CreateEnglish() => new()
    {
        MailTypeInstructions = MailTypeInstructions,
        UrgencyInstructions = UrgencyInstructions,
        Categories =
        [
            new MailCategory(
                "invoice",
                "Invoices",
                "Requests to issue, copy, or correct an invoice, or questions about its details."),
            new MailCategory(
                "payment",
                "Payments",
                "Payment reminders, overdue balances, transfer confirmations, or requests to set or move a payment date."),
            new MailCategory(
                "order",
                "Orders",
                "Placing a new order or changing an existing one, including quantities, products, or cancellations."),
            new MailCategory(
                "delivery",
                "Deliveries",
                "Shipment status, delivery dates, address changes, or problems getting goods delivered."),
            new MailCategory(
                "complaint",
                "Complaints",
                "Reports of product or service quality problems such as defects, damage, missing parts, or poor workmanship."),
            new MailCategory(
                "refund",
                "Refunds",
                "Requests to return money for an overpayment, canceled order, duplicate charge, or unused service."),
            new MailCategory(
                "access",
                "Access",
                "Account and permission requests such as granting or revoking access, changing permissions, resetting a password, or unlocking an account."),
            new MailCategory(
                "incident",
                "Incidents",
                "Reports of a system outage or malfunction, such as an unavailable service, application errors, or interrupted operation."),
            new MailCategory(
                "meeting",
                "Meetings",
                "Scheduling, rescheduling, or canceling meetings, or sending invitations or agendas."),
            new MailCategory(
                "other",
                "Other",
                "Topics outside the other categories, such as partnership proposals, recruiting, surveys, or thank-you messages."),
        ],
        UrgencyLevels =
        [
            new UrgencyLevel(
                "low",
                "Low",
                "Informational message that can wait, with no stated deadline or blocked work."),
            new UrgencyLevel(
                "normal",
                "Normal",
                "Routine handling during normal business operations. Use this level when no other level applies."),
            new UrgencyLevel(
                "high",
                "High",
                "Action needed today because a deadline is close, a penalty is likely, or one person is blocked."),
            new UrgencyLevel(
                "critical",
                "Critical",
                "An ongoing outage or disruption that blocks an entire team or a key process and requires immediate action."),
        ],
    };
}
