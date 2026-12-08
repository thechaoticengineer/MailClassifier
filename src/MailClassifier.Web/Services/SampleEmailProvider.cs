using System.Text.Json;
using MailClassifier.Web.Localization;
using MailClassifier.Web.Models;

namespace MailClassifier.Web.Services;

/// <summary>
/// Twelve synthetic scenarios in English and Polish, one for each category and two borderline cases.
/// All names, companies, numbers, and addresses are invented.
/// </summary>
public sealed class SampleEmailProvider : ISampleEmailProvider
{
    private static readonly Lazy<IReadOnlyList<SampleEmail>> PolishSamples = new(LoadPolishSamples);

    private static readonly IReadOnlyList<SampleEmail> EnglishSamples =
    [
        new SampleEmail(
            "invoice",
            "Invoice — duplicate copy",
            "Copy of invoice 2026/08/431",
            """
            Hello,
            Our accounting team could not find invoice 2026/08/431 for the August licenses.
            Could you send a PDF copy to this address?
            The billing details are unchanged. The company is Kontinuo Studio and the tax ID is 5540011223.
            Thanks for your help.
            Marta
            """),
        new SampleEmail(
            "payment",
            "Payment — bank transfer confirmation",
            "Transfer confirmation for invoice 2026/09/108",
            """
            Hello,
            We sent a bank transfer of PLN 4,320 last night for invoice 2026/09/108.
            Instead of attaching a bank receipt, I am sending the transfer reference, REF-99120-AK.
            Could you check whether the payment has cleared on your side?
            Let me know if you need anything else.
            Tomasz
            """),
        new SampleEmail(
            "order",
            "Order — change the quantity",
            "Change to order ZAM-2026-0774",
            """
            Hello,
            Please update order ZAM-2026-0774 from six monitors to nine.
            Keep the remaining items, model, and configuration as they are.
            If the quantity affects the unit price, please send us a new quote before processing the order.
            Please confirm when the change is made.
            Anna
            """),
        new SampleEmail(
            "delivery",
            "Delivery — overdue shipment",
            "Where is shipment LG-4471902?",
            """
            Hello,
            Shipment LG-4471902 was due at our warehouse on Monday, and the tracking status has been the same for three days.
            Our warehouse accepts deliveries until 3 p.m. and we need to plan for the arrival.
            Could you check where the package is and give us a new estimated delivery date?
            Thanks,
            Rafal
            """),
        new SampleEmail(
            "complaint",
            "Complaint — damaged products",
            "Damaged chairs from order ZAM-2026-0651",
            """
            Hello,
            Four of the twenty chairs we received have cracked backs, and two more have loose bases.
            We photographed the damage with the driver at delivery and signed the damage report.
            We would like to file a quality complaint and have the defective chairs replaced.
            Please let us know the next steps.
            Katarzyna
            """),
        new SampleEmail(
            "refund",
            "Refund — duplicate subscription charge",
            "Refund for a duplicate subscription charge",
            """
            Hello,
            Our subscription was charged twice this month, on September 3 and September 5, for PLN 249 each time.
            Please refund the duplicate charge to the bank account that made the payment.
            We need the funds returned to the bank account rather than added as account credit.
            Please confirm when we can expect the refund.
            Michal
            """),
        new SampleEmail(
            "access",
            "Access — new team member",
            "Warehouse system access for a new employee",
            """
            Hello,
            Weronika Sadowska is joining the logistics team on October 1.
            Please create a warehouse system account for her with the same permissions as Pawel Dembski.
            The account should allow her to create goods receipt documents without adjusting stock levels.
            The department manager has approved this request.
            Grzegorz
            """),
        new SampleEmail(
            "incident",
            "Incident — sales system outage",
            "Sales system has been down since 9:10 a.m.",
            """
            Hello,
            Since 9:10 a.m. the sales dashboard has failed to load on every workstation. Signing in returns HTTP 503.
            All eleven customer support staff are unable to take orders and customers are waiting on the phone.
            Restarting the browser and signing in again did not help. We also tried two different networks.
            Please check the service immediately and let us know when it will be back.
            Dorota
            """),
        new SampleEmail(
            "meeting",
            "Meeting — reschedule a project meeting",
            "Move the project meeting from Thursday to Friday",
            """
            Hello,
            Two members of the implementation team are in training at 11 a.m. Thursday, so we will not have the full team available.
            Could we move the project meeting to Friday at either 10 a.m. or 2 p.m.?
            The agenda is the same, with a short testing update added.
            Please pick a time and I will send an updated invitation.
            Jakub
            """),
        new SampleEmail(
            "other",
            "Other — conference partnership proposal",
            "Partnership invitation for our autumn logistics conference",
            """
            Hello,
            We are organizing an autumn conference for logistics companies and are looking for program partners.
            We would like to invite your team to speak on a warehouse automation panel and host a booth in the partner area.
            We can send an information pack if you are interested.
            Please let me know if you would like to set up a short call.
            Iwona
            """),
        new SampleEmail(
            "borderline-invoice-refund",
            "Borderline — invoice correction or refund?",
            "Invoice 2026/09/114 correction and PLN 1,200 overpayment",
            """
            Hello,
            Invoice 2026/09/114 lists five seats, but our agreement covers four.
            We paid the full invoice, leaving an overpayment of PLN 1,200 on your account.
            Our priority is to have the money returned to our bank account rather than credited against the next payment.
            If a corrected invoice is needed for the refund, please issue it, but the bank transfer is what matters most.
            Sebastian
            """),
        new SampleEmail(
            "borderline-access-incident",
            "Borderline — lost access or a service outage?",
            "I cannot open the reporting dashboard. Is it down?",
            """
            Hello,
            Since yesterday the reporting dashboard has displayed a permission error when I open it. It worked before.
            I first thought it was an outage, but my teammates can still access the dashboard.
            My role changed on Monday when I joined a new team, and I may have lost reporting permissions at the same time.
            Please check my permissions and restore access. My monthly report is due on Friday.
            Adrian
            """),
    ];

    public IReadOnlyList<SampleEmail> GetSamples(AppLanguage language = AppLanguage.English) =>
        language == AppLanguage.Polish ? PolishSamples.Value : EnglishSamples;

    private static IReadOnlyList<SampleEmail> LoadPolishSamples()
    {
        using var resource = typeof(SampleEmailProvider).Assembly.GetManifestResourceStream("MailClassifier.Web.Samples.polish-emails.json")
            ?? throw new InvalidOperationException("The Polish sample emails are missing.");
        return JsonSerializer.Deserialize<SampleEmail[]>(resource, JsonSerializerOptions.Web)
            ?? throw new InvalidOperationException("The Polish sample email list is empty.");
    }
}
