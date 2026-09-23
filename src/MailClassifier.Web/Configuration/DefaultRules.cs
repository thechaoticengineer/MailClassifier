using MailClassifier.Web.Models;

namespace MailClassifier.Web.Configuration;

/// <summary>
/// The single source of the canonical identifiers, their order and the seed Polish texts.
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
        Przeczytaj temat i treść wiadomości e-mail, a następnie wskaż dokładnie jedną kategorię, która odpowiada głównemu celowi nadawcy.
        Kieruj się tym, o co nadawca faktycznie prosi lub co zgłasza, a nie pojedynczymi słowami, uprzejmymi formułami ani stopką wiadomości.
        Jeżeli wiadomość porusza kilka spraw, wybierz tę, która była powodem jej napisania.
        Kategoria „other” jest pełnoprawnym wyborem dla spraw, które nie mieszczą się w pozostałych kategoriach. Nie wybieraj jej tylko dlatego, że decyzja jest trudna.
        W tym pytaniu oceniaj wyłącznie rodzaj sprawy. Nie oceniaj tutaj pilności, terminów ani skutków braku reakcji.
        """;

    /// <summary>
    /// Complete standalone instructions for the urgency question. Every question is answered
    /// independently in one forward pass, so this text must not refer to the mail type answer.
    /// </summary>
    public const string UrgencyInstructions =
        """
        Przeczytaj temat i treść wiadomości e-mail, a następnie wskaż dokładnie jeden poziom pilności.
        Oceniaj rzeczywiste skutki braku reakcji oraz terminy wynikające z wiadomości: kogo sprawa blokuje, ile osób lub procesów obejmuje i kiedy mija termin.
        Samo słowo „PILNE”, wielkie litery, wykrzykniki czy emocjonalny ton nie decydują o poziomie pilności. Liczy się to, co naprawdę się stanie i kiedy.
        Jeżeli nic w wiadomości nie wskazuje na inny poziom, wybierz „normal”.
        W tym pytaniu oceniaj wyłącznie pilność. Nie przypisuj tutaj rodzaju sprawy ani kategorii tematycznej.
        """;

    /// <summary>Creates a fresh, independent copy of the seed rules.</summary>
    public static ClassificationRules Create() => new()
    {
        MailTypeInstructions = MailTypeInstructions,
        UrgencyInstructions = UrgencyInstructions,
        Categories =
        [
            new MailCategory(
                "invoice",
                "Faktury",
                "Sprawy dotyczące faktur: prośba o wystawienie faktury, przesłanie jej kopii, korekta faktury lub pytanie o dane na dokumencie."),
            new MailCategory(
                "payment",
                "Płatności",
                "Sprawy dotyczące płatności: informacja o zaległości, monit, potwierdzenie przelewu, ustalenie lub przesunięcie terminu zapłaty."),
            new MailCategory(
                "order",
                "Zamówienia",
                "Złożenie nowego zamówienia albo zmiana zamówienia już złożonego, na przykład zmiana ilości, asortymentu lub anulowanie pozycji."),
            new MailCategory(
                "delivery",
                "Dostawy",
                "Sprawy dotyczące realizacji dostawy: status przesyłki, termin dostawy, zmiana adresu lub problem z dostarczeniem towaru."),
            new MailCategory(
                "complaint",
                "Reklamacje",
                "Zgłoszenie reklamacji jakości produktu lub usługi, na przykład wada, uszkodzenie, brak w komplecie albo źle wykonana usługa."),
            new MailCategory(
                "refund",
                "Zwrot pieniędzy",
                "Prośba o zwrot pieniędzy, na przykład za nadpłatę, anulowane zamówienie, podwójne obciążenie lub niewykorzystaną usługę."),
            new MailCategory(
                "access",
                "Dostępy",
                "Sprawy dotyczące uprawnień i kont: nadanie lub odebranie dostępu do systemu, zmiana poziomu uprawnień, reset hasła, odblokowanie konta."),
            new MailCategory(
                "incident",
                "Awarie",
                "Zgłoszenie awarii lub nieprawidłowego działania systemu, na przykład niedostępność usługi, błędy aplikacji albo przerwa w działaniu."),
            new MailCategory(
                "meeting",
                "Spotkania",
                "Organizacja spotkań: ustalenie terminu, przesunięcie, odwołanie spotkania, przesłanie zaproszenia lub agendy."),
            new MailCategory(
                "other",
                "Inne",
                "Sprawa, której główny cel nie odpowiada żadnej z pozostałych kategorii, na przykład oferta współpracy, rekrutacja, ankieta lub podziękowanie. To pełnoprawna kategoria, a nie kategoria zapasowa dla niepewnych przypadków."),
        ],
        UrgencyLevels =
        [
            new UrgencyLevel(
                "low",
                "Niska",
                "Informacja, która nie wymaga szybkiego działania. Nadawca nie wskazuje terminu i nic nie jest zablokowane."),
            new UrgencyLevel(
                "normal",
                "Normalna",
                "Standardowa obsługa w zwykłym trybie pracy. To poziom domyślny, gdy nic nie wskazuje na inny poziom."),
            new UrgencyLevel(
                "high",
                "Wysoka",
                "Działanie potrzebne jeszcze dziś, na przykład bliski termin, groźba kary umownej albo jedna osoba zablokowana w pracy."),
            new UrgencyLevel(
                "critical",
                "Krytyczna",
                "Trwająca awaria lub sytuacja blokująca cały zespół albo kluczowy proces, wymagająca natychmiastowej reakcji."),
        ],
    };
}
