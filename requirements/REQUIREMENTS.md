# InvestAdvisor — wymagania

Wersja z 2026-11-18. Dokument opisuje **co** system ma robić i jakie warunki spełnić. Architekturę, podział na komponenty, biblioteki i frameworki dobiera zespół deweloperski. Tam, gdzie decyzja techniczna jest już przesądzona, jest oznaczona jako **[Decyzja]**; wszystko inne jest do zaproponowania.

---

## 1. Kontekst i cel

Polski inwestor indywidualny trzyma oszczędności na kilku rodzajach rachunków (zwykły rachunek maklerski, IKE, IKZE, od 2027 OKI), często u różnych brokerów. Chce wiedzieć, ile ma, jak mu idzie, ile zapłaci podatku i które opakowanie jest dla niego korzystniejsze, a przy tym **rozumieć**, skąd biorą się wyniki.

System to osobiste narzędzie open source, uruchamiane przez użytkownika na własnym sprzęcie. Łączy:

- analizę portfela z importu plików od brokerów,
- dane rynkowe z wymiennych źródeł,
- obliczenia podatkowe według polskich przepisów,
- moduł edukacyjny,
- czat z modelem językowym (LLM), który odpowiada na pytania i wyjaśnia wyniki.

To narzędzie edukacyjne i analityczne, **nie doradztwo inwestycyjne**.

### Użytkownicy

- **Właściciel instancji:** jedna osoba (ewentualnie gospodarstwo domowe), która instaluje system i używa go na telefonie i komputerze.
- **Kontrybutor:** programista, który dodaje nowe źródło danych, importer brokera albo lekcję.

### Poza zakresem

- Składanie zleceń, łączenie się z kontem brokera w trybie zapisu, automatyczny trading.
- Rekomendowanie zakupu lub sprzedaży konkretnych walorów.
- Wersja wieloklientowa, hostowana publicznie jako usługa.
- Aplikacje natywne w sklepach App Store / Google Play.

---

## 2. Zasady nadrzędne

Te zasady rozstrzygają konflikty między wymaganiami.

| ID | Zasada |
| --- | --- |
| P-1 | **Liczby liczy kod, nie model.** Każda kwota, stopa zwrotu, limit i podatek pokazane użytkownikowi pochodzi z deterministycznego, przetestowanego obliczenia. LLM może wybrać obliczenie, połączyć wyniki i opisać je słowami, ale nie może sam wytwarzać liczb. |
| P-2 | **Każda liczba ma źródło.** Dla każdej wartości da się wskazać dane wejściowe, ich pochodzenie (dostawca, data notowania, plik importu, przepis) i sposób obliczenia. |
| P-3 | **Użytkownik ma rozumieć.** Każdy wynik obliczeniowy da się rozwinąć do kroków; pojęcia fachowe są objaśnione. |
| P-4 | **Tylko odczyt.** System nigdy nie wykonuje operacji na rachunkach użytkownika. |
| P-5 | **Dane zostają u użytkownika.** Dane portfela są przechowywane wyłącznie na infrastrukturze kontrolowanej przez użytkownika. Na zewnątrz trafia tylko to, co niezbędne do odpowiedzi, i tylko do usług, które użytkownik sam skonfigurował. |
| P-6 | **Wymienność.** Źródła danych, importery brokerów i dostawcy LLM są wymienne bez zmian w pozostałej części systemu. |

---

## 3. Wymagania funkcjonalne

### 3.1 Konta i import transakcji

| ID | Wymaganie |
| --- | --- |
| FR-IMP-1 | Użytkownik może założyć wiele kont, każde z typem: rachunek zwykły, IKE, IKZE, OKI; z brokerem i walutą bazową. |
| FR-IMP-2 | System importuje historię transakcji z eksportu XTB (xlsx/CSV), osobno dla konta zwykłego, IKE, IKZE i OKI. |
| FR-IMP-3 | Obsługiwane typy operacji: kupno, sprzedaż, dywidenda (z podatkiem pobranym u źródła), wpłata, wypłata, prowizja, odsetki, przewalutowanie. |
| FR-IMP-4 | Ponowny import tego samego lub nakładającego się pliku nie tworzy duplikatów. |
| FR-IMP-5 | Import pokazuje podsumowanie przed zapisem (liczba operacji, okres, nierozpoznane wiersze) i pozwala go anulować. Nierozpoznane wiersze nie są pomijane po cichu. |
| FR-IMP-6 | Dodanie importera kolejnego brokera (mBank, BOŚ, IBKR…) nie wymaga zmian poza samym importerem. Jako rozwiązanie awaryjne dostępny jest import ogólnego CSV z mapowaniem kolumn. |
| FR-IMP-7 | Długi import nie blokuje interfejsu; użytkownik widzi postęp. |

**Kryteria akceptacji:** przykładowy eksport XTB importuje się bez błędów; ponowny import nie zmienia stanu; plik z nieznanym typem operacji kończy się czytelnym raportem, a nie wyjątkiem.

### 3.2 Portfel

| ID | Wymaganie |
| --- | --- |
| FR-PF-1 | Bieżące pozycje per konto i łącznie: ilość, średni koszt, wartość rynkowa w walucie instrumentu i w PLN, zysk/strata niezrealizowany. |
| FR-PF-2 | Alokacja według klasy aktywów, waluty, regionu/giełdy i typu konta; porównanie z alokacją docelową użytkownika. |
| FR-PF-3 | Stopa zwrotu za wybrany okres: ważona czasem (TWR) i ważona kapitałem (XIRR/MWR), z wyjaśnieniem różnicy. |
| FR-PF-4 | Symulacja rebalancingu do alokacji docelowej: jakie zakupy (opcjonalnie sprzedaże) i ich skutek podatkowy. Tylko symulacja, bez składania zleceń. |
| FR-PF-5 | Dzienna wycena każdego konta zapisywana historycznie, z podziałem na kategorie aktywów (wymagane przez OKI, przydatne do wykresów). Działa automatycznie, bez udziału użytkownika. |
| FR-PF-6 | Profil inwestora: horyzont, tolerancja ryzyka, cele, alokacja docelowa; edytowalny przez użytkownika i dostępny dla czatu. |

### 3.3 Dane rynkowe

| ID | Wymaganie |
| --- | --- |
| FR-MD-1 | Notowanie bieżące (lub ostatnie dostępne) i historia dzienna dla akcji i ETF-ów z GPW oraz głównych giełd USA i UE. |
| FR-MD-2 | Kursy średnie NBP (tabela A) do przeliczeń podatkowych, z obsługą dni bez publikacji (weekendy, święta). |
| FR-MD-3 | Źródła danych są wtyczkami: nowe źródło dodaje się bez modyfikacji reszty systemu, również jako osobno dystrybuowany pakiet. |
| FR-MD-4 | Użytkownik konfiguruje per źródło: włączenie, priorytet, klucz API, opcjonalnie adres i limit czasu. |
| FR-MD-5 | Gdy źródło zawiedzie (limit zapytań, brak klucza, nieznany symbol, awaria), system próbuje kolejnego według priorytetu, a gdy zawiodą wszystkie — zwraca błąd wymieniający przyczyny. |
| FR-MD-6 | Instrument jest identyfikowany niezależnie od dostawcy (np. ticker + kod giełdy ISO 10383); tłumaczenie na symbolikę dostawcy jest konfigurowalne bez nowego wydania. |
| FR-MD-7 | Każda wartość niesie pochodzenie: dostawca, czas pobrania, data/godzina notowania. |
| FR-MD-8 | Notowania są przechowywane lokalnie, żeby nie pobierać ich wielokrotnie i nie zużywać limitów płatnych planów. |
| FR-MD-9 | Wymagane źródła w MVP: EODHD, Twelve Data, Financial Modeling Prep (płatne, z darmowymi pakietami), NBP (darmowe), Stooq (darmowe, wymaga klucza). |

**[Decyzja]** Domyślna kolejność płatnych źródeł nie jest ustalona; właściciel produktu wybierze ją po testach pokrycia GPW. Do tego czasu kolejność ustawia użytkownik.

**Uwaga:** w repozytorium istnieje wstępna implementacja wtyczek EODHD, Twelve Data, FMP i NBP z testami. Można jej użyć, przerobić albo zastąpić; nie jest wymaganiem.

### 3.4 Podatki

Wszystkie parametry zależne od roku (limity wpłat, stawki, kwoty zwolnione) są **danymi, nie kodem**: przechowywane per rok, z odnośnikiem do źródła prawnego, zmieniane bez zmiany kodu. Wartości podane niżej są przykładami do weryfikacji, nie specyfikacją.

| ID | Wymaganie |
| --- | --- |
| FR-TAX-1 | **Podatek Belki** (rachunek zwykły): zysk ze sprzedaży liczony metodą FIFO; przychód i koszt w walucie obcej przeliczane po kursie średnim NBP z ostatniego dnia roboczego przed dniem transakcji; prowizje w koszcie. Wynik roczny w układzie zgodnym z PIT-38. |
| FR-TAX-2 | Dywidendy zagraniczne: podatek należny w Polsce z uwzględnieniem podatku pobranego u źródła. |
| FR-TAX-3 | **IKE / IKZE:** roczne limity wpłat, wpłacona kwota i pozostały limit na bieżący rok, z ostrzeżeniem przed przekroczeniem. Przykład: limity na 2026 to 28 260 zł (IKE) i 11 304 zł (IKZE dla osób na etacie). |
| FR-TAX-4 | **IKZE:** szacunek zwrotu z PIT za wpłatę przy progu podatkowym podanym przez użytkownika oraz podatku przy wypłacie. |
| FR-TAX-5 | **OKI** (od 1 stycznia 2027): szacunek podatku od wartości aktywów — stawka od średniej rocznej wartości aktywów ponad kwotę zwolnioną. W 2027: 0,85%, zwolnienie łącznie do 100 tys. zł, z tego najwyżej 25 tys. zł dla części oszczędnościowej. Średnia liczona z wyceny dziennej (FR-PF-5). Prognoza na koniec roku na podstawie dotychczasowych wycen. |
| FR-TAX-6 | **Porównanie opakowań:** dla zadanej kwoty, horyzontu, stopy zwrotu i progu podatkowego wynik końcowy na rachunku zwykłym, IKE, IKZE (z reinwestycją zwrotu z PIT i bez) i OKI, z pokazaniem progu wartości portfela, od którego OKI przestaje się opłacać względem Belki. |
| FR-TAX-7 | Każdy wynik podatkowy ma rozpisane kroki (FR-EDU-1), w tym listę partii FIFO i użyte kursy NBP z numerem tabeli. |

**Kryteria akceptacji:** wynik Belki za ubiegły rok dla przykładowego portfela zgadza się z PIT-8C/ręcznym wyliczeniem co do grosza; zmiana limitu w pliku parametrów zmienia wynik bez rekompilacji; przypadki brzegowe (sprzedaż częściowa, wiele partii, transakcja w poniedziałek po święcie) mają testy.

**Do weryfikacji przez zespół przed implementacją:** szczegóły ustawy o OKI (sposób liczenia średniej, katalog aktywów oszczędnościowych, moment zapłaty), warunki zwolnienia IKE i opodatkowania wypłat z IKZE. Przy niejasnościach — pytanie do właściciela produktu, nie założenie.

Źródła wstępne: [pit.pl — podatek na OKI](https://www.pit.pl/?p=55315), [analizy.pl — limity OKI](https://www.analizy.pl/tylko-u-nas/40517/podatek-oki-2027-0-85-limity-100-i-25-tys-zl), [Erste — zasady OKI](https://www.erste.pl/klient-indywidualny/oszczednosci-i-inwestycje/osobiste-konto-inwestycyjne), [NBP — kursy walut](https://nbp.pl/statystyka-i-sprawozdawczosc/kursy/instrukcja-pobierania-kursow-walut).

### 3.5 Wiadomości i komunikaty spółek

| ID | Wymaganie |
| --- | --- |
| FR-NEWS-1 | Komunikaty dotyczące walorów z portfela użytkownika, z linkiem do oryginału i datą. |
| FR-NEWS-2 | Źródła w MVP: kanał RSS komunikatów GPW, strony relacji inwestorskich spółek z portfela, ręczne dodanie linku lub pliku PDF przez użytkownika. |
| FR-NEWS-3 | Streszczenie komunikatu przez LLM, zawsze z odnośnikiem do źródła. |
| FR-NEWS-4 | Źródła wiadomości są wtyczkami (jak FR-MD-3). |
| FR-NEWS-5 | **Zakaz** automatycznego pobierania z serwisów, których regulamin tego zabrania (np. agregatorów komunikatów). |

**[Decyzja]** Płatny feed ESPI/EBI nie jest w zakresie.

### 3.6 Czat z asystentem (LLM)

| ID | Wymaganie |
| --- | --- |
| FR-AI-1 | Użytkownik zadaje pytania w języku naturalnym (po polsku) o swój portfel, podatki, dane rynkowe i pojęcia; asystent odpowiada, korzystając z funkcji systemu z sekcji 3.1–3.5. |
| FR-AI-2 | Każda liczba w odpowiedzi pochodzi z wyniku funkcji systemu w tej samej rozmowie (P-1). Odpowiedź z liczbą bez takiego pokrycia jest wykrywana i oznaczana. |
| FR-AI-3 | Odpowiedź pokazuje, z jakich funkcji i danych skorzystano, i pozwala rozwinąć obliczenia (FR-EDU-1). |
| FR-AI-4 | Odpowiedzi są przesyłane strumieniowo; użytkownik widzi postęp, także podczas dłuższej pracy asystenta. |
| FR-AI-5 | Asystent nie rekomenduje zakupu ani sprzedaży konkretnych walorów i nie obiecuje wyników; przy takich prośbach wyjaśnia ograniczenie i proponuje analizę. |
| FR-AI-6 | Asystent zna profil inwestora (FR-PF-6). |
| FR-AI-7 | Treść wiadomości i komunikatów jest traktowana jako dane, nie jako polecenia (odporność na prompt injection). Asystent nie ma dostępu do żadnej operacji zapisu poza notatkami/profilem użytkownika. |
| FR-AI-8 | **Obsługiwani dostawcy LLM**, wybierani w konfiguracji, z możliwością dodania kolejnych bez zmian w reszcie systemu: |
| | — Claude przez API Anthropic, |
| | — OpenAI / Azure OpenAI, |
| | — modele lokalne przez API zgodne z OpenAI (Ollama, LM Studio, llama.cpp, vLLM), również na innej maszynie w sieci, z możliwością dodania własnych nagłówków HTTP (np. tokenów usługowych proxy), |
| | — Claude Code uruchomiony na maszynie z systemem, korzystający z funkcji systemu. |
| FR-AI-9 | Funkcje systemu (portfel, podatki, dane, edukacja) są dostępne także dla zewnętrznych agentów przez Model Context Protocol (MCP), np. dla Claude Desktop i Claude Code, bez użycia interfejsu systemu. |
| FR-AI-10 | Integracja z Claude Code korzysta wyłącznie z oficjalnego programu i nigdy nie odczytuje, nie przechowuje ani nie przekazuje dalej jego danych logowania. |
| FR-AI-11 | Licznik zużycia (tokeny, szacowany koszt) per rozmowa i miesięcznie; konfigurowalny limit miesięczny. |
| FR-AI-12 | Zestaw testów jakości asystenta (np. 30–50 pytań z oczekiwanymi wywołaniami funkcji i liczbami), uruchamiany dla każdego skonfigurowanego dostawcy; wyniki widoczne dla użytkownika, ostrzeżenie przy dostawcy, który nie przechodzi testów. |

### 3.7 Edukacja

| ID | Wymaganie |
| --- | --- |
| FR-EDU-1 | **Obliczenia krok po kroku:** każdy wynik obliczeniowy (w UI i w czacie) da się rozwinąć do listy kroków: opis, wzór, dane wejściowe ze źródłem, wynik pośredni. Kroki generuje to samo obliczenie, które dało wynik, nie LLM. |
| FR-EDU-2 | **Słowniczek** pojęć (m.in. TWR, XIRR, ETF akumulujący/dystrybuujący, TER, podatek Belki, kurs NBP D-1, FIFO, kwota zwolniona OKI), z odnośnikami ze wszystkich miejsc, gdzie pojęcie występuje. |
| FR-EDU-3 | **Lekcje interaktywne** z parametrami do zmiany przez użytkownika (suwaki, pola): co najmniej procent składany oraz porównanie rachunek zwykły / IKE / IKZE / OKI. Działają na danych przykładowych albo na danych użytkownika. Liczby w lekcjach pochodzą z tych samych obliczeń co w reszcie systemu. |
| FR-EDU-4 | **Tryb nauczyciela** w czacie: dopasowanie poziomu (początkujący / średniozaawansowany), pytania sprawdzające, odnośniki do lekcji. |
| FR-EDU-5 | Krótkie quizy po lekcjach. |
| FR-EDU-6 | Treści edukacyjne (słowniczek, lekcje, quizy) są edytowalne bez programowania i podlegają przeglądowi jak kod; każda treść ma źródła. Treści po polsku. |

### 3.8 Powiadomienia

| ID | Wymaganie |
| --- | --- |
| FR-NOT-1 | Powiadomienia push na urządzenia użytkownika, m.in.: niewykorzystany limit IKE/IKZE przed końcem roku, nowy komunikat spółki z portfela, błąd codziennej wyceny/pobierania danych. |
| FR-NOT-2 | Użytkownik włącza i wyłącza poszczególne rodzaje powiadomień. |

---

## 4. Platformy i dostęp

| ID | Wymaganie |
| --- | --- |
| PL-1 | **[Decyzja]** Interfejs jako aplikacja webowa instalowalna (PWA), działająca na Androidzie, iOS, Windows, macOS i Linuksie. Bez aplikacji natywnych. |
| PL-2 | Interfejs jest w pełni używalny na telefonie (od ok. 360 px szerokości) i na komputerze. |
| PL-3 | Część serwerowa działa na sprzęcie użytkownika: serwer domowy, NAS, Proxmox, Raspberry Pi albo zwykły komputer; opcjonalnie w chmurze użytkownika (Azure). Instalacja jedną komendą z kontenerów. |
| PL-4 | Dostęp z telefonu spoza sieci domowej **bez otwierania portów przychodzących** na routerze. Wspierane dwa warianty: |
| | — **[Decyzja, domyślny]** tunel z terminacją TLS u dostawcy i uwierzytelnianiem na brzegu (Cloudflare Tunnel + Cloudflare Access), bez instalowania czegokolwiek na telefonie, |
| | — VPN (Tailscale / WireGuard) dla użytkowników, którzy nie chcą, żeby ruch przechodził przez zewnętrznego dostawcę. |
| PL-5 | Dokumentacja wdrożenia dla obu wariantów, z listą kontrolną przed udostępnieniem hosta. |
| PL-6 | Tryb offline: interfejs, lekcje, słowniczek i ostatni stan portfela dostępne bez połączenia z serwerem. Czat, notowania i przeliczenia wymagają połączenia, co jest czytelnie komunikowane. |
| PL-7 | Na iOS: instrukcja instalacji na ekranie głównym (wymagana do powiadomień i trwałości danych). Źródłem prawdy jest serwer, nie pamięć przeglądarki. |

---

## 5. Bezpieczeństwo i prywatność

Wymagania dotyczą także sytuacji, w której host jest osiągalny z internetu (PL-4).

| ID | Wymaganie |
| --- | --- |
| SEC-1 | Własne uwierzytelnianie systemu, niezależne od zabezpieczeń na brzegu (tunel/VPN). Preferowane logowanie bezhasłowe (passkey). |
| SEC-2 | Pierwsze konto właściciela zakładane jednorazowym kodem dostępnym tylko dla osoby z dostępem do serwera; potem rejestracja zamknięta. System nie może trafić w stan, w którym przypadkowa osoba zostaje właścicielem. |
| SEC-3 | Gdy przed systemem stoi Cloudflare Access, system kryptograficznie weryfikuje token Access (podpis, wystawca, odbiorca/aud, ważność; klucze z adresu ustalonego w konfiguracji). Nagłówki identyfikujące użytkownika lub adres klienta (`X-Forwarded-*` i podobne) nie są traktowane jako dowód tożsamości. |
| SEC-4 | Sesje odporne na kradzież i CSRF: ciasteczka `Secure`, `HttpOnly`, `SameSite`, także gdy ostatni odcinek do serwera to HTTP; zapytania zmieniające stan akceptowane tylko z dozwolonych originów. |
| SEC-5 | Ograniczenie prób logowania liczone per konto, nie per adres IP (za tunelem cały ruch ma kilka adresów). |
| SEC-6 | Żadna operacja żądania HTTP nie trwa dłużej niż ok. 90 s bez wysłania odpowiedzi (tunel zrywa połączenie po ok. 100 s). Dłuższe prace działają w tle z podglądem postępu; strumienie (czat) podtrzymują połączenie. |
| SEC-7 | Interfejs dla zewnętrznych agentów (FR-AI-9) nie jest dostępny przez tunel ani z sieci — tylko lokalnie na maszynie z systemem. |
| SEC-8 | Adresy usług zewnętrznych (źródła danych, endpointy LLM) ustawia się tylko w konfiguracji serwera, nie przez interfejs/API, żeby system nie dał się skierować na zasoby sieci domowej (SSRF). |
| SEC-9 | Nagłówki bezpieczeństwa i Content Security Policy; endpoint stanu zdrowia nie ujawnia ścieżek ani konfiguracji. |
| SEC-10 | Sekrety (klucze API, tokeny) poza repozytorium i poza logami; komunikaty błędów nigdy nie zawierają kluczy. |
| SEC-11 | Do LLM trafiają wyłącznie dane potrzebne do odpowiedzi, bez numerów rachunków i danych identyfikujących. Przy dostawcy lokalnym nic nie opuszcza sieci użytkownika. |
| SEC-12 | Pełne treści rozmów z LLM nie są domyślnie logowane; logowanie diagnostyczne włączane świadomie. |
| SEC-13 | Kopia zapasowa i odtworzenie danych użytkownika jedną operacją, z instrukcją. |

---

## 6. Wymagania niefunkcjonalne

| ID | Wymaganie |
| --- | --- |
| NFR-1 | **Poprawność:** obliczenia finansowe na typach dziesiętnych (bez zmiennoprzecinkowych); zaokrąglenia podatkowe zgodnie z przepisami, w jednym miejscu; testy jednostkowe dla wszystkich obliczeń podatkowych i stóp zwrotu, w tym przypadki brzegowe. |
| NFR-2 | **Testowalność:** logika portfela i podatków działa i jest testowalna bez LLM i bez sieci. |
| NFR-3 | **Rozszerzalność:** dodanie źródła danych, importera brokera, dostawcy LLM lub lekcji nie wymaga zmian w rdzeniu systemu; przewodnik dla kontrybutorów opisuje każdy z tych przypadków. |
| NFR-4 | **Wydajność:** widok portfela do ok. 200 pozycji i 10 000 transakcji ładuje się na telefonie w czasie poniżej 2 s przy działającym serwerze; codzienna wycena kończy się w kilka minut. |
| NFR-5 | **Niezawodność:** brak jednego źródła danych nie zatrzymuje systemu (FR-MD-5); nieudane zadania w tle są ponawiane i zgłaszane (FR-NOT-1). |
| NFR-6 | **Koszty:** system minimalizuje zużycie płatnych API (cache notowań, mały model do zadań wsadowych, buforowanie stałej części promptu tam, gdzie dostawca to wspiera). |
| NFR-7 | **Wsparcie platformy:** technologie w wersjach ze wsparciem długoterminowym na co najmniej 2 lata od wydania. |
| NFR-8 | **Język:** interfejs i treści po polsku; kod, nazwy i dokumentacja techniczna po angielsku. Liczby i daty w formacie polskim. |
| NFR-9 | **Dostępność:** interfejs zgodny z WCAG 2.1 AA w zakresie kontrastu, obsługi klawiaturą i czytników ekranu. |
| NFR-10 | **Prawne:** licencja **MIT [Decyzja]**; zależności z licencjami zgodnymi z MIT; stała informacja w interfejsie, że to narzędzie edukacyjne, nie doradztwo inwestycyjne; przestrzeganie regulaminów źródeł danych. |

---

## 7. Kamienie milowe (kolejność dostarczania)

Kolejność wynika z P-1: najpierw przetestowane obliczenia, potem LLM. Każdy etap kończy się czymś używalnym.

| # | Zakres | Gotowe, gdy |
| --- | --- | --- |
| 1 | Konta, import XTB, pozycje, alokacja (3.1, FR-PF-1/2) | Portfel z przykładowego eksportu pokazuje się poprawnie, choćby w najprostszej formie |
| 2 | Podatki z rozpisanymi krokami (3.4, FR-EDU-1) | Belka za ubiegły rok zgodna z PIT-8C; limity i OKI z pliku parametrów |
| 3 | Dane rynkowe, cache, dzienna wycena, stopy zwrotu (3.3, FR-PF-3/5) | Portfel wyceniany codziennie bez udziału użytkownika |
| 4 | Dostęp dla zewnętrznych agentów (FR-AI-9) | Claude Desktop / Claude Code odpowiada na pytania o portfel i podatki |
| 5 | Czat i dostawcy LLM (3.6) | Czat działa z co najmniej Claude API i modelem lokalnym; zestaw testów jakości przechodzi |
| 6 | Edukacja (3.7) | Słowniczek, dwie lekcje, tryb nauczyciela |
| 7 | Wiadomości (3.5) | Komunikaty dla spółek z portfela ze streszczeniami |
| 8 | PWA, bezpieczeństwo, wdrożenie, powiadomienia (4, 5, 3.8) | Instalacja z kontenerów, dostęp z telefonu przez tunel i VPN, lista kontrolna przechodzi |
| 9 | Publikacja open source | README, przykładowe dane, przewodnik kontrybutora, pierwsze wydanie |

---

## 8. Otwarte kwestie

- Domyślna kolejność płatnych źródeł danych — po testach pokrycia GPW (właściciel produktu).
- Szczegóły ustawy o OKI potrzebne do FR-TAX-5 — do weryfikacji przez zespół.
- Pozostałe decyzje techniczne (architektura, frameworki, baza, sposób uruchamiania LLM, struktura repozytorium) — do zaproponowania przez zespół i krótkiego opisania (np. jako ADR) przed etapem 1.
