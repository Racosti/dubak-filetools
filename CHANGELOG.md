# Zmiany

## 3.1 — 2026-12-18
- **08 Duplikaty**: wykrywanie po rozmiarze i SHA256, kwarantanna zamiast usuwania, dziennik i cofanie.
- **09 Porównanie folderów**: identyczne / różne / tylko A / tylko B, tryb szybki lub SHA256.
- **10 Gotowość SharePoint**: znaki, nazwy zastrzeżone, pliki systemowe, limity; plan poprawek dla narzędzia 02.
- **11 Manifest integralności**: odcisk SHA256 folderu i weryfikacja (OK / ZMIENIONY / BRAK / NOWY).
- **12 Analiza zajętości**: foldery, największe pliki, rozszerzenia, wiek plików.
- **13 Spakuj do ZIP**: ZIP64, UTF-8, długie ścieżki, kontrola SHA256 po spakowaniu.
- **05 Masowa zmiana nazw**: nowe tryby — prefiks, sufiks, data modyfikacji, numeracja, wielkość liter.
- **Wiersz poleceń**: `--tool <narzędzie>` dla narzędzi raportujących, kody wyjścia 0/1/2.
- Diagnostyka: 35 testów w każdej z dwóch rund (było 27).
- `BUDUJ.cmd` buduje do `bin\` i zwraca kod wyjścia selftestu (CI).

## 3.0
- Natywna aplikacja C#/WPF zamiast skryptów PowerShell: narzędzia 01–07, diagnostyka, motyw dubak.tech.
