using MailClassifier.Web.Models;

namespace MailClassifier.Web.Services;

/// <summary>
/// Twelve synthetic Polish sample emails: one for each category plus two deliberately borderline
/// cases. All names, companies, numbers and addresses are invented. Samples only fill the form;
/// they are never used as ready-made classification answers.
/// </summary>
public sealed class SampleEmailProvider : ISampleEmailProvider
{
    private static readonly IReadOnlyList<SampleEmail> Samples =
    [
        new SampleEmail(
            "invoice",
            "Faktura – prośba o duplikat",
            "Prośba o duplikat faktury 2026/08/431",
            """
            Dzień dobry,
            nasza księgowość nie odnalazła faktury 2026/08/431 za licencje na sierpień.
            Proszę o przesłanie duplikatu w formacie PDF na ten adres.
            Dane do faktury pozostają bez zmian: Kontinuo Studio sp. z o.o., NIP 5540011223.
            Z góry dziękuję za pomoc.
            Pozdrawiam,
            Marta Zielewicz
            """),
        new SampleEmail(
            "payment",
            "Płatność – potwierdzenie przelewu",
            "Potwierdzenie przelewu do faktury 2026/09/108",
            """
            Dzień dobry,
            wczoraj wieczorem zlecaliśmy przelew na kwotę 4 320,00 zł tytułem faktury 2026/09/108.
            W załączniku zwykle przesyłamy potwierdzenie z banku, ale tym razem przekazuję numer referencyjny operacji: REF-99120-AK.
            Proszę o sprawdzenie, czy wpłata została już zaksięgowana na Państwa koncie.
            Jeśli czegoś brakuje, chętnie uzupełnię dane.
            Pozdrawiam,
            Tomasz Rudnik
            """),
        new SampleEmail(
            "order",
            "Zamówienie – zmiana liczby sztuk",
            "Zmiana zamówienia ZAM-2026-0774",
            """
            Dzień dobry,
            w zamówieniu ZAM-2026-0774 prosimy zmienić liczbę monitorów z sześciu na dziewięć sztuk.
            Pozostałe pozycje zostawiamy bez zmian, model i konfiguracja się nie zmieniają.
            Jeżeli zmiana wpływa na cenę jednostkową, proszę o nową wycenę przed realizacją.
            Czekam na potwierdzenie zmiany.
            Z poważaniem,
            Anna Brzoskwinia
            """),
        new SampleEmail(
            "delivery",
            "Dostawa – brak przesyłki w terminie",
            "Gdzie jest przesyłka LG-4471902?",
            """
            Dzień dobry,
            przesyłka LG-4471902 miała dotrzeć do naszego magazynu w poniedziałek, a w systemie kuriera od trzech dni widnieje ten sam status.
            Magazyn przyjmuje dostawy do godziny 15:00 i potrzebujemy wiedzieć, na kiedy zaplanować odbiór.
            Proszę o sprawdzenie, gdzie zatrzymała się paczka, i o nowy przewidywany termin dostawy.
            Dziękuję,
            Rafał Cieślak
            """),
        new SampleEmail(
            "complaint",
            "Reklamacja – uszkodzony towar",
            "Reklamacja partii krzeseł z zamówienia ZAM-2026-0651",
            """
            Dzień dobry,
            z dostarczonych dwudziestu krzeseł cztery mają pęknięte oparcia, a w dwóch kolejnych chwieje się podstawa.
            Zdjęcia uszkodzeń zrobiliśmy przy odbiorze razem z kurierem, protokół jest podpisany.
            Zgłaszamy reklamację jakościową i prosimy o wymianę wadliwych egzemplarzy.
            Proszę o informację, jak przebiega dalsza procedura.
            Z poważaniem,
            Katarzyna Nowicka
            """),
        new SampleEmail(
            "refund",
            "Zwrot pieniędzy – podwójne obciążenie",
            "Zwrot podwójnie pobranej opłaty za abonament",
            """
            Dzień dobry,
            w tym miesiącu opłata abonamentowa została pobrana dwa razy: 3 i 5 września, obie na kwotę 249,00 zł.
            Prosimy o zwrot nadpłaty na rachunek, z którego wyszła płatność.
            Nie chcemy zamieniać tej kwoty na środki na koncie w serwisie, zależy nam na zwrocie na konto bankowe.
            Proszę o potwierdzenie i przewidywany termin zwrotu.
            Pozdrawiam,
            Michał Zaborski
            """),
        new SampleEmail(
            "access",
            "Dostęp – nowy pracownik",
            "Nadanie uprawnień do systemu magazynowego dla nowej osoby",
            """
            Dzień dobry,
            od pierwszego października w dziale logistyki pracuje Weronika Sadowska.
            Proszę o utworzenie dla niej konta w systemie magazynowym z takim samym zakresem uprawnień, jaki ma Paweł Dembski.
            Konto ma pozwalać na wystawianie dokumentów przyjęcia, ale bez korekt stanów magazynowych.
            Zgłoszenie jest zaakceptowane przez kierownika działu.
            Z poważaniem,
            Grzegorz Malec
            """),
        new SampleEmail(
            "incident",
            "Awaria – niedostępny system sprzedaży",
            "System sprzedaży nie odpowiada od godziny 9:10",
            """
            Dzień dobry,
            od 9:10 panel sprzedaży nie ładuje się na żadnym stanowisku, przy logowaniu pojawia się błąd 503.
            Cały zespół obsługi klienta, jedenaście osób, nie może przyjmować zamówień, a klienci czekają na linii.
            Restart przeglądarki i ponowne logowanie nie pomagają, sprawdziliśmy to na dwóch różnych łączach.
            Proszę o pilne sprawdzenie stanu usługi i informację, kiedy wróci do działania.
            Pozdrawiam,
            Dorota Klimek
            """),
        new SampleEmail(
            "meeting",
            "Spotkanie – przesunięcie terminu",
            "Przesunięcie spotkania projektowego z czwartku na piątek",
            """
            Dzień dobry,
            niestety w czwartek o 11:00 nie będziemy w pełnym składzie, dwie osoby z zespołu wdrożeniowego są na szkoleniu.
            Proponuję przenieść spotkanie projektowe na piątek na godzinę 10:00 lub 14:00.
            Agenda pozostaje ta sama, dochodzi tylko krótkie podsumowanie testów.
            Proszę o wybór godziny, wtedy wyślę nowe zaproszenie.
            Pozdrawiam,
            Jakub Wieczorek
            """),
        new SampleEmail(
            "other",
            "Inne – propozycja współpracy",
            "Propozycja współpracy przy jesiennej konferencji branżowej",
            """
            Dzień dobry,
            organizujemy jesienną konferencję dla firm z branży logistycznej i szukamy partnerów merytorycznych.
            Chcielibyśmy zaproponować Państwu wystąpienie w panelu o automatyzacji magazynów oraz stoisko w strefie partnerów.
            W załączniku zwykle wysyłamy pakiet informacyjny, ale najpierw chciałabym wiedzieć, czy temat jest dla Państwa interesujący.
            Jeśli tak, chętnie umówię krótką rozmowę w dogodnym terminie.
            Z poważaniem,
            Iwona Pasternak
            """),
        new SampleEmail(
            "borderline-invoice-refund",
            "Przypadek graniczny – korekta faktury czy zwrot pieniędzy?",
            "Korekta faktury 2026/09/114 i nadpłata 1 200 zł",
            """
            Dzień dobry,
            na fakturze 2026/09/114 wykazano pięć stanowisk, a zgodnie z umową korzystamy z czterech.
            Zapłaciliśmy pełną kwotę z faktury, więc na Państwa koncie została nadpłata 1 200,00 zł.
            Najbardziej zależy nam na tym, żeby te pieniądze wróciły na nasz rachunek bankowy, a nie zostały rozliczone przy kolejnej płatności.
            Jeśli do zwrotu potrzebna jest korekta dokumentu, proszę ją wystawić, ale kluczowy jest sam przelew zwrotny.
            Pozdrawiam,
            Sebastian Łoś
            """),
        new SampleEmail(
            "borderline-access-incident",
            "Przypadek graniczny – awaria czy sprawa dostępu?",
            "Nie mogę wejść do panelu raportów, czy to awaria?",
            """
            Dzień dobry,
            od wczoraj po wejściu do panelu raportów widzę komunikat „brak uprawnień do tego widoku”, wcześniej wszystko działało.
            Na początku myślałem, że to awaria, ale koledzy z zespołu otwierają ten sam panel bez problemu, więc system chyba działa normalnie.
            W poniedziałek zmieniono mi rolę w związku z przejściem do nowego zespołu i prawdopodobnie przy tej zmianie zniknął mój dostęp do raportów.
            Proszę o sprawdzenie moich uprawnień i przywrócenie dostępu, bo w piątek muszę oddać raport miesięczny.
            Pozdrawiam,
            Adrian Kępa
            """),
    ];

    public IReadOnlyList<SampleEmail> GetSamples() => Samples;
}
