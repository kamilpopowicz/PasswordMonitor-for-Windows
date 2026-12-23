<p align="center">
  <a href="README.md">English</a> · <strong>Polski</strong>
</p>

<h1 align="center">PasswordMonitor for Windows</h1>

<p align="center">
  Natywna aplikacja zasobnika systemowego Windows 10/11 do monitorowania wygasania haseł Active Directory, przesuwania przypomnień o weekendy i święta, ochrony przed blokadą w weekend (<strong>Weekend Guard</strong>) oraz bezpiecznej zmiany hasła domenowego.
</p>

<p align="center">
  <a href="https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/releases"><img src="https://img.shields.io/github/v/release/kamilpopowicz/PasswordMonitor-for-Windows?include_prereleases&display_name=tag&sort=semver" alt="Najnowsze wydanie" /></a>
  <a href="https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/actions/workflows/pr-tests.yml"><img src="https://img.shields.io/github/actions/workflow/status/kamilpopowicz/PasswordMonitor-for-Windows/pr-tests.yml?branch=main&label=PR%20Tests" alt="Status testów CI" /></a>
  <img src="https://img.shields.io/badge/Windows-10%20%2F%2011%20(19041%2B)-0078D4?logo=windows&logoColor=white" alt="Platforma: Windows 10/11" />
  <img src="https://img.shields.io/badge/.NET-10%20LTS%20%7C%20WinUI%203-512BD4?logo=dotnet&logoColor=white" alt="Technologia: .NET 10 LTS i WinUI 3" />
  <a href="LICENSE"><img src="https://img.shields.io/github/license/kamilpopowicz/PasswordMonitor-for-Windows" alt="Licencja: MIT" /></a>
  <a href="#instalacja"><img src="https://img.shields.io/badge/Instalacja-Szybki%20start-2EA043" alt="Zainstaluj PasswordMonitor for Windows" /></a>
</p>

> **Kandydat do wydania pre-PROD (`0.9.x`)**: Implementacja funkcji i automatyczne testy CI osiągnęły pełny parytet z [PasswordMonitor dla macOS](https://github.com/kamilpopowicz/PasswordMonitor) (`v1.13.0` + 24-godzinny cooldown sprawdzania aktualizacji + kalendarz świąt offline + wbudowane FAQ). Publiczne wydanie produkcyjne `v1.0.0` nastąpi po weryfikacji na fizycznej maszynie Windows w domenie AD ([Macierz QA](docs/qa-matrix.md), [#30](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/issues/30)) oraz konfiguracji podpisywania wydań.

---

## Kluczowe funkcje

### Monitorowanie wygasania, Weekend Guard i kalendarz świąt offline

- **Odliczanie na żywo**: Pokazuje pozostały czas w dniach, poniżej 24 godzin w godzinach, a poniżej 1 godziny w minutach, wraz z dokładną datą wygaśnięcia, dniem tygodnia i paskiem postępu ważności hasła.
- **Weekend Guard**: Jeśli wygaśnięcie hasła przypada między piątkiem 16:00 a poniedziałkiem 08:00:00, dzień tygodnia wyróżniany jest wyraźną czerwienią, aby użytkownik zdążył zmienić hasło przed wyjściem z pracy i uniknął blokady konta w weekend lub w poniedziałek rano.
- **Przesuwanie powiadomień o weekendy i święta (100% offline)**: Gdy pierwszy dzień ostrzegania (`expirationDate - warningThresholdDays`) wypada w weekend lub święto ustawowe, aplikacja automatycznie cofa efektywny próg powiadomień do ostatniego dnia roboczego oraz dodatkowego zapasu dni roboczych (`0`–`5`, domyślnie `1`).
  - Zero zewnętrznych zapytań sieciowych — deterministyczne kalendarze offline dla: **Auto** (z ustawień regionalnych Windows), **PL**, **US**, **GB**, **DE**, **CZ**, **SK**, **HU** oraz **Tylko weekendy**.
  - Jedno źródło prawdy wspólne dla powiadomień, statusu/koloru w zasobniku i zadań w tle.
- **Natywny odczyt Active Directory i cache offline**: Odczytuje atrybuty domenowe (`msDS-UserPasswordExpiryTimeComputed` / `pwdLastSet` / `userAccountControl`) z limitem czasu 30 s, deduplikacją równoległych zapytań oraz lokalnym cache offline (chronionym ACL) podczas pracy bez VPN.

### Modalny alert wygasania i przewodnik Windows SSO po zmianie hasła

- Dedykowane **modalne okno alertu wygasania** z dwuliniowym odliczaniem (dni + zegar `GG:MM:SS` na żywo), wyróżnieniem Weekend Guard oraz odłożeniem na 3 godziny (bezpiecznie nadpisywanym o zaplanowanej godzinie dziennego alertu).
- Wbudowana **karta kroków po zmianie hasła w Windows**: przeprowadza użytkownika przez zablokowanie i odblokowanie sesji (`Win+L`), ponowne połączenie VPN oraz odświeżenie sesji Kerberos/SSO — **bez modyfikowania ani usuwania wpisów Menedżera poświadczeń Windows (Credential Manager)**.

### Zmiana hasła Active Directory bezpośrednio w aplikacji

- Bezpieczna zmiana hasła konta domenowego bez otwierania systemowych okien zabezpieczeń ani portali webowych.
- Doradczy wskaźnik siły nowego hasła w czasie rzeczywistym oraz test dostępności kontrolera domeny przed zmianą.
- Stabilne kody diagnostyczne bez wycieku sekretów (`PM-PWD-001` – `PM-PWD-010`) wraz z czytelnym wyjaśnieniem błędów polityki (w tym minimalnego wieku hasła) i przyciskiem kontekstowej pomocy.

### Ustawienia z lewym menu nawigacyjnym, praca w tle i powiadomienia

- Natywne okno **Ustawienia** z 5-sekcyjnym lewym menu (`Ogólne`, `Powiadomienia`, `Katalog`, `Zaawansowane` oraz oddzielona sekcja `Pomoc` z ikoną znaku zapytania; skróty `Ctrl+1`..`Ctrl+5` oraz `F1`):
  - **Progressive Disclosure**: główny przełącznik uwzględniania weekendów i świąt oraz rozwijana sekcja własnego kalendarza i bufora dni roboczych.
  - **Godziny ciszy i pora powiadomienia**: tłumienie szumu w tle w nocy (domyślnie `18:01`–`05:59`) z zachowaniem zaplanowanego dziennego alertu oraz przycisk **Test powiadomienia**.
  - **Praca bez uprawnień administratora**: autostart per użytkownik, odświeżanie po wybudzeniu/odblokowaniu, pojedyncza instancja z przywracaniem okna na wierzch oraz akcja usunięcia danych lokalnych.

### Wbudowane Centrum Pomocy i diagnostyki kontekstowej (`F1`)

- Działające w 100% offline **Centrum Pomocy i FAQ**, dostępne z zasobnika systemowego, głównego okna (`F1`), lewego menu Ustawień (`Pomoc` lub `F1`), banera wyniku zmiany hasła oraz okna O aplikacji przy błędach aktualizacji.
- **17 natywnych dla Windows tematów** obejmujących łączność z AD/VPN, wykrywanie kont Entra-only, politykę haseł, powiadomienia i autostart, weryfikację aktualizacji, kalendarz świąt oraz eksport logów.
- Kontekstowe kierowanie oparte na priorytetach (z bezpiecznym przejściem do ogólnego FAQ przy remisie), wyszukiwarka wielowyrazowa ignorująca polskie znaki (`ł`/`Ł`, diakrytyki), kopiowalne bezpieczne polecenia diagnostyczne (`nltest /dsgetdc:%USERDNSDOMAIN%`, `dsregcmd /status`) oraz szybkie akcje otwierające Ustawienia Windows (`ms-settings:notifications`, `ms-settings:signinoptions`, `ms-settings:startupapps`).

### Logi diagnostyczne, prywatność i natywny design WinUI 3

- **Wbudowane okno logów (`Ctrl+L`)**: kolorowany podgląd z filtrami poziomu (`Wszystkie`, `Info`, `Ostrzeżenia`, `Błędy`, `Debug`), wyszukiwaniem, auto-odświeżaniem (`Natychmiast`, `1 min`, `5 min`), otwieraniem w Eksploratorze i zanonimizowanym eksportem.
- **100% lokalnie i zero telemetrii**: brak analityki, śledzenia czy wysyłania raportów awarii.
- **Uprawnienia NTFS tylko dla właściciela i maskowanie PII**: ustawienia, cache i logi w `%LOCALAPPDATA%\PasswordMonitor\` mają ACL ograniczone do bieżącego użytkownika; hasła, bilety Kerberos, e-maile, loginy i ścieżki LDAP nigdy nie trafiają otwartym tekstem do logów.
- **Motywy Summer Night / Clear Sky / Wysoki Kontrast**: natywny interfejs WinUI 3 pilnowany przez Theme Guard CI, skalowanie 100–200% DPI oraz przełączanie języka **Polski / English** w locie (pilnowane przez Localization Guard CI).

### Kryptograficznie weryfikowany auto-updater

- Dystrybucja aktualizacji przez GitHub Releases ze ścisłą białą listą przekierowań HTTPS.
- Każda paczka przed instalacją przechodzi weryfikację podpisu Ed25519 manifestu (`PasswordMonitorForWindowsUpdateManifest/v1`), sumy SHA-256, wydawcy Authenticode oraz ochronę przed downgrade.
- Obsługa pilności `normal` (dyskretne powiadomienie + odznaka + 7 dni „Przypomnij później”) i `critical` (blokujący monit) z 24-godzinnym cooldownem przy sukcesie, 1-godzinnym ponawianiem błędu i 2-minutową deduplikacją zapytań.

---

## Wymagania

- **System operacyjny**: Windows 10 (wersja 2004 / kompilacja 19041 lub nowsza) albo Windows 11 (`x64` lub `ARM64`).
- **Typ konta**: Klasyczne konto domenowe Active Directory lub hybrydowe Entra ID / Active Directory.
  - *Konta wyłącznie chmurowe Entra ID (Azure AD) oraz konta lokalne (Workgroup) są jawnie rozpoznawane i komunikowane jako nieobsługiwane.*
- **Praca offline / poza biurem**: Bez firmowego Wi-Fi lub VPN aplikacja działa nadal na podstawie lokalnego cache, prezentując zapisany czas wygaśnięcia, logi i pomoc offline. Odświeżenie na żywo i zmiana hasła wymagają łączności z kontrolerem domeny (sieć firmowa lub VPN).

---

## Instalacja

### Opcja 1: Szybka instalacja przez PowerShell (Zalecane, bez uprawnień administratora)

Wykonaj w PowerShell, aby pobrać najnowsze wydanie z GitHub Releases, zweryfikować SHA-256, zainstalować aplikację w `%LOCALAPPDATA%\Programs\PasswordMonitor`, dodać skrót w Menu Start i uruchomić program:

```powershell
irm https://raw.githubusercontent.com/kamilpopowicz/PasswordMonitor-for-Windows/main/scripts/install.ps1 | iex
```

### Opcja 2: Ręczne pobranie

1. Pobierz `PasswordMonitorForWindows-x64.zip` oraz `PasswordMonitorForWindows-x64.zip.sha256` z [GitHub Releases](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/releases) (lub z najnowszego artefaktu `windows-release-unsigned` w [Windows Release Pipeline](https://github.com/kamilpopowicz/PasswordMonitor-for-Windows/actions/workflows/release.yml)).
2. Zweryfikuj sumę SHA-256 w PowerShell:
   ```powershell
   $expected = (Get-Content .\PasswordMonitorForWindows-x64.zip.sha256).Split(' ')[0].ToLower()
   $actual = (Get-FileHash .\PasswordMonitorForWindows-x64.zip -Algorithm SHA256).Hash.ToLower()
   if ($expected -eq $actual) { "SHA-256 OK" } else { throw "SHA-256 MISMATCH" }
   ```
3. Rozpakuj `PasswordMonitorForWindows-x64.zip` do wybranego folderu użytkownika (np. `%LOCALAPPDATA%\Programs\PasswordMonitor`) i uruchom `PasswordMonitor.Windows.App.exe` (paczka self-contained — nie wymaga osobnego pobierania `.NET 10`).

> **Uwaga dotycząca Windows SmartScreen**: Niepodpisane kompilacje testowe pre-PROD wywołają przy pierwszym uruchomieniu ostrzeżenie SmartScreen. Wybierz **Więcej informacji** → **Uruchom mimo to** wyłącznie po zweryfikowaniu sumy SHA-256. Wydania `v1.0.0+` będą podpisywane w izolowanym środowisku `release-signing`.

---

## Budowanie ze źródeł

### Wymagania wstępne

- Windows 10 (19041+) lub Windows 11
- [.NET 10 LTS SDK](https://dotnet.microsoft.com/) (wersja zdefiniowana w `global.json`)
- Python 3.9+ (dla skryptów Theme Guard oraz Localization Guard)

### Polecenia

```powershell
# 1. Uruchom Theme Guard i Localization Guard
python scripts/check_theme_guard.py
python scripts/check_localizations.py

# 2. Uruchom testy jednostkowe, integracyjne (mock) i negatywne bezpieczeństwa
dotnet test tests/PasswordMonitor.Windows.Tests/PasswordMonitor.Windows.Tests.csproj -c Release --filter "Tier=Unit|Tier=MockedIntegration|Tier=SecurityNegative"

# 3. Opublikuj samodzielną paczkę x64
dotnet publish src/PasswordMonitor.Windows.App/PasswordMonitor.Windows.App.csproj -c Release -r win-x64 --self-contained true -p:Platform=x64 -p:PublishTrimmed=false -p:PublishSingleFile=false -p:PublishReadyToRun=false -o publish/win-x64
```

---

## Rozwiązywanie problemów i FAQ

<details>
<summary><strong>Błąd „Domena niedostępna” (PM-PWD-003 / PM-AD-003) przy sprawdzaniu lub zmianie hasła</strong></summary>

Odczyt Active Directory oraz zmiana hasła wymagają bezpośredniej łączności z kontrolerem domeny (sieć firmowa lub VPN).
- Połącz się z firmowym VPN i kliknij **Sprawdź teraz** w głównym oknie lub w zasobniku systemowym.
- Możesz sprawdzić wykrywanie kontrolera domeny w Wierszu polecenia:
  ```cmd
  nltest /dsgetdc:%USERDNSDOMAIN%
  ```
</details>

<details>
<summary><strong>Aplikacja pokazuje „Nieobsługiwana tożsamość” lub „Brak domeny”</strong></summary>

PasswordMonitor obsługuje konta klasycznego i hybrydowego Active Directory. Konta wyłącznie chmurowe Entra ID oraz lokalne konta Workgroup nie udostępniają domenowych atrybutów `pwdLastSet`.
- Wykonaj `dsregcmd /status` w Wierszu polecenia, aby sprawdzić flagi `DomainJoined` i `AzureAdJoined`.
</details>

<details>
<summary><strong>Windows lub VPN po zmianie hasła nadal pytają o stare hasło</strong></summary>

Po pomyślnej zmianie hasła AD w PasswordMonitor:
1. Zablokuj komputer (`Win+L`) i zaloguj się **nowym** hasłem, aby odświeżyć lokalny cache logowania oraz bilet Kerberos TGT.
2. Połącz się ponownie z firmowym VPN, jeśli był aktywny.
3. Otwórz **Pomoc (`F1`)**, aby zobaczyć pełny przewodnik Windows SSO po zmianie hasła. PasswordMonitor celowo nigdy nie modyfikuje ani nie usuwa wpisów Menedżera poświadczeń Windows.
</details>

<details>
<summary><strong>Gdzie zapisywane są logi aplikacji i co oznaczają kody diagnostyczne?</strong></summary>

- Lokalne logi zapisywane są w katalogu użytkownika z uprawnieniami NTFS tylko dla właściciela:
  `%LOCALAPPDATA%\PasswordMonitor\Logs\`
- Naciśnij **`Ctrl+L`** w aplikacji, aby przeglądać, filtrować lub wyeksportować oczyszczone z PII logi.
- Najważniejsze stałe kody diagnostyczne:
  - `PM-PWD-001`: Niepoprawne bieżące hasło
  - `PM-PWD-002`: Nowe hasło odrzucone przez politykę złożoności lub historii domeny
  - `PM-PWD-003`: Kontroler domeny nieosiągalny / brak VPN
  - `PM-PWD-005`: Nie upłynął minimalny wiek hasła (zbyt niedawna zmiana)
  - `PM-PWD-006`: Konto zablokowane lub wyłączone
  - `PM-AD-001` – `PM-AD-006`: Diagnostyka wykrywania AD, limitu czasu i typu tożsamości
  - `PM-UPD-001` – `PM-UPD-005`: Sprawdzanie aktualizacji, weryfikacja Ed25519/SHA-256, downgrade lub błąd instalacji
</details>

---

## Linki do dokumentacji

- [CONTRIBUTING.md](CONTRIBUTING.md) — Środowisko deweloperskie, Theme Guard, Localization Guard, testy i zasady PR
- [SECURITY.md](SECURITY.md) — Polityka bezpieczeństwa, prywatne zgłaszanie podatności, model zaufania aktualizatora i reguły logowania
- [RELEASE.md](RELEASE.md) — Wersjonowanie, Release Please i izolowany pipeline podpisywania `release-signing`
- [docs/windows-product-baseline.md](docs/windows-product-baseline.md) — Kontrakt parytetu produktu i kamienie milowe
- [docs/qa-matrix.md](docs/qa-matrix.md) — Macierz testów QA na Windows i w laboratorium AD
- [docs/password-alert-smoke-test.md](docs/password-alert-smoke-test.md) — Checklista smoke-testu alertów, Weekend Guard i przesunięć świątecznych
- [docs/e2e-update-notification-flow.md](docs/e2e-update-notification-flow.md) — Checklista weryfikacji E2E aktualizatora i powiadomień
- [docs/release-checklist.md](docs/release-checklist.md) — Checklista przed wydaniem i publikacją `v1.0.0`
- [docs/assets/README.md](docs/assets/README.md) — Instrukcja wykonania zrzutów ekranu EN/PL przed `v1.0.0`
- [LICENSE](LICENSE) — Treść licencji MIT

---

## Licencja

Projekt jest udostępniany na warunkach [Licencji MIT](LICENSE). Prawa autorskie © Kamil Popowicz.
