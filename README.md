# DUBAK FileTools

**Porządek w plikach, zanim trafią do SharePoint.** Trzynaście narzędzi do kontroli ścieżek i nazw, duplikatów, porównań, archiwów ZIP i raportów — w jednym pliku `.exe`, bez instalacji i bez uprawnień administratora.

[![build](https://github.com/Racosti/dubak-filetools/actions/workflows/build.yml/badge.svg)](https://github.com/Racosti/dubak-filetools/actions/workflows/build.yml)
![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0b0f17)
![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-0b0f17)
![licencja MIT](https://img.shields.io/badge/licencja-MIT-ff7a1a)

![Pulpit](docs/img/home.png)

> English summary [below](#english).

## Dlaczego

Migracja dysku sieciowego do SharePoint / OneDrive potyka się zawsze o te same rzeczy: ścieżki dłuższe niż 400 znaków, nazwy z `CON` czy spacją na końcu, gigabajty duplikatów, archiwa ZIP z polskimi nazwami w kodowaniu 852 i brak dowodu, że kopia jest zgodna z oryginałem. DUBAK FileTools rozwiązuje to lokalnie, na komputerze bez uprawnień administratora, zostawiając ślad każdej zmiany.

## Zasady

- **Oryginały są nietknięte**, dopóki sam nie zatwierdzisz zmiany. Narzędzia raportujące tylko czytają.
- **Każda zmiana ma plan, potwierdzenie i dziennik.** Najpierw podgląd lub plan CSV, potem wpisanie `TAK`, potem dziennik JSONL. Cofanie sprawdza SHA256, więc nie nadpisze pliku zmienionego w międzyczasie.
- **Nic nie jest usuwane.** Duplikaty trafiają do kwarantanny, a nie do kosza.
- **Długie ścieżki** (ponad 260 znaków) działają wszędzie, przez natywne API `\\?\`.
- **Zero zależności.** Jeden natywny program C#/WPF na .NET Framework 4.8, który jest w każdym Windows 10/11.

## Narzędzia

| # | Narzędzie | Co robi | Zmienia dane? |
|---|---|---|---|
| 01 | Kontrola ścieżek | Długość docelowych ścieżek SharePoint, progi 380 / 400 znaków | nie |
| 02 | Zmiana nazw | Plan CSV z czytelnymi nazwami do 100 znaków → wykonanie → cofanie | tak, z dziennikiem |
| 03 | Rozpakuj ZIP-y | ZIP64, ZipCrypto, kodowania 852/1250/437, archiwa w archiwach, ochrona przed path traversal | nie (nowy folder) |
| 04 | Mapping dokumentów | Kategoria, typ, rok, tagi i strony umów (PL/FR/EN) → CSV | nie |
| 05 | Masowa zmiana nazw | Znajdź/zamień, prefiks, sufiks, data modyfikacji, numeracja, wielkość liter | tak, z dziennikiem |
| 06 | Skrócona kopia | Kopia z nazwami ≤ 100 i ścieżkami ≤ 235, `mapowanie.csv`, kontrola SHA256 | nie (nowy folder) |
| 07 | Tekst z PDF | Ekstrakcja tekstu (opcjonalnie, wymaga Pythona z `pdfplumber`) | nie |
| 08 | Duplikaty | Rozmiar → SHA256, zostaje najstarszy, reszta do kwarantanny | tak, z dziennikiem |
| 09 | Porównanie folderów | Źródło kontra kopia: identyczne, różne, tylko A, tylko B | nie |
| 10 | Gotowość SharePoint | Niedozwolone znaki, nazwy zastrzeżone, `~$`, `_vti_`, limity; plan poprawek dla 02 | nie |
| 11 | Manifest integralności | Odcisk SHA256 folderu i późniejsza weryfikacja | nie |
| 12 | Analiza zajętości | Największe foldery i pliki, rozszerzenia, wiek plików | nie |
| 13 | Spakuj do ZIP | ZIP64, UTF-8, długie ścieżki, kontrola SHA256 po spakowaniu | nie (nowy plik) |

<table>
<tr>
<td><img src="docs/img/bulk.png" alt="Masowa zmiana nazw"></td>
<td><img src="docs/img/dup.png" alt="Duplikaty"></td>
</tr>
<tr>
<td><img src="docs/img/spready.png" alt="Gotowość SharePoint"></td>
<td><img src="docs/img/compare.png" alt="Porównanie folderów"></td>
</tr>
</table>

## Pobranie i start

1. Pobierz `DUBAK-FileTools.zip` z [Releases](https://github.com/Racosti/dubak-filetools/releases) i rozpakuj.
2. Uruchom `DUBAK-FileTools.exe`.
3. Na nowym komputerze otwórz **System → Diagnostyka**. To dwie rundy testów na sztucznych danych w folderze tymczasowym. Wynik „Błędy” powinien wynosić 0.

Plik nie jest podpisany cyfrowo, więc SmartScreen może pokazać „Nieznany wydawca”: **Więcej informacji → Uruchom mimo to** (bez admina). Firmowe zasady AppLocker / WDAC mogą zablokować nieznane programy. Aplikacja ich nie omija.

Raporty, plany i dzienniki trafiają do `%LOCALAPPDATA%\dubak.tech\FileTools\Raporty`. CSV są w formacie Excela: separator `;`, UTF-8 z BOM.

## Typowy przebieg migracji

```
12 Analiza zajętości      co tu w ogóle jest i ile to waży
08 Duplikaty              odzyskaj miejsce, kopie do kwarantanny
10 Gotowość SharePoint    nazwy, których SharePoint nie przyjmie → plan poprawek
02 Zmiana nazw            wykonaj plan (TAK), dziennik do cofnięcia
01 Kontrola ścieżek       czy nic nie przekracza 400 znaków; jeśli tak → 06 Skrócona kopia
11 Manifest               odcisk danych przed wysyłką
09 Porównanie folderów    po migracji: źródło kontra zsynchronizowana kopia
```

## Wiersz poleceń

Narzędzia raportujące działają też bez okna, np. w harmonogramie zadań. W tym trybie nic nie zmienia się w danych.

```bat
DUBAK-FileTools.exe --help
DUBAK-FileTools.exe --tool usage --root C:\Dane
DUBAK-FileTools.exe --tool spready --root C:\Dane --prefix "sites/Projekty/Shared Documents"
DUBAK-FileTools.exe --tool compare --a C:\Dane --b "D:\OneDrive\Projekty" [--fast]
DUBAK-FileTools.exe --tool manifest-create --root C:\Archiwum
DUBAK-FileTools.exe --tool manifest-verify --manifest Manifest_Archiwum.csv --root C:\Archiwum
DUBAK-FileTools.exe --tool pack --root C:\Dane --out D:\Kopie
DUBAK-FileTools.exe --selftest
```

Dostępne narzędzia: `paths`, `spready`, `mapping`, `duplicates`, `compare`, `manifest-create`, `manifest-verify`, `usage`, `pack`.
Kody wyjścia: **0** OK, **1** znaleziono problemy lub różnice, **2** błąd. Program jest aplikacją okienkową, więc w `cmd` uruchamiaj go przez `start /wait "" DUBAK-FileTools.exe ...`, a w PowerShell przez `Start-Process -Wait`. Wynik trafia też do `Raporty\cli_last.txt`.

## Budowanie ze źródeł

Nie trzeba instalować Visual Studio ani SDK. Wystarczy kompilator `csc.exe`, który jest częścią Windows:

```bat
BUDUJ.cmd
```

Skrypt tworzy `bin\DUBAK-FileTools.exe`, uruchamia diagnostykę (`--selftest`, obecnie 70 testów) i kończy się kodem wyjścia 0 tylko wtedy, gdy wszystko przeszło. To samo robi [GitHub Actions](.github/workflows/build.yml) przy każdym pushu. Tag `v*` publikuje Release z gotowym plikiem ZIP.

```
src/         kod (logika narzędzi bez UI + strony WPF + diagnostyka)
res/         fonty, ikona, fikstury ZIP do testów
licenses/    licencje fontów (SIL OFL 1.1)
docs/        zrzuty ekranu, projekt i plan zmian
```

## Ograniczenia

- Tylko Windows 10/11.
- ZIP: brak AES i archiwów wieloczęściowych. Limity rozpakowywania: 20 GB, 1000 archiwów, 20 poziomów zagnieżdżenia.
- Zmiana nazw i kwarantanna nie są transakcjami. Przerwanie może zostawić część zmian, a dziennik pokazuje dokładnie które.
- Kopie i archiwa zachowują treść plików, ale nie wszystkie metadane (ACL, alternatywne strumienie danych).
- Pliki OneDrive „tylko online” trzeba najpierw pobrać („Zawsze zachowuj na tym urządzeniu”).

## Licencja

Kod: [MIT](LICENSE). Fonty Bricolage Grotesque, Instrument Sans i IBM Plex Mono: [SIL Open Font License 1.1](licenses/).

---

## English

**DUBAK FileTools** is a portable Windows toolkit for cleaning up file shares before migrating them to SharePoint / OneDrive. It is a single native `.exe` (C#/WPF on the built-in .NET Framework 4.8): no installer, no admin rights, no dependencies.

It has 13 tools: SharePoint path-length check, readable rename plans with an undo journal, a robust ZIP extractor (ZIP64, ZipCrypto, legacy code pages, nested archives), document mapping, bulk rename (find/replace, prefix, suffix, date, numbering, case), short-path copy, PDF text extraction, duplicate finder with quarantine, folder compare, a SharePoint readiness check that produces a fix plan, a SHA256 integrity manifest, disk-usage analysis and a verified ZIP packer.

The safety model: originals stay untouched unless you approve a change. Every change goes through preview → typed confirmation → JSONL journal → SHA256-checked undo, and nothing is ever deleted. Long paths (>260 chars) work everywhere.

The UI is in Polish. Reporting tools can also run headless with `--tool <name>` (see above; exit codes 0/1/2). To build, run `BUDUJ.cmd`, which uses the `csc.exe` that ships with Windows and runs the 70-test self-check. License: MIT, fonts under SIL OFL 1.1.
