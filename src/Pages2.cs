// Dubak Tech File Tools - strony narzędzi 08-13 (wersja 3.1).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace DubakTech
{
    public sealed partial class MainWindow
    {
        void RegisterPages31()
        {
            builders["dup"] = DupPage;
            builders["compare"] = ComparePage;
            builders["spready"] = SpReadyPage;
            builders["manifest"] = ManifestPage;
            builders["usage"] = UsagePage;
            builders["pack"] = PackPage;
        }

        // ---------- 08 Duplikaty ----------
        FrameworkElement DupPage()
        {
            StackPanel p = Page("08 / Porządek", "Duplikaty",
                "Szuka plików o identycznej zawartości: najpierw po rozmiarze, potem po SHA256. W każdej grupie zostaje najstarszy plik. Pozostałe możesz przenieść do kwarantanny. Nic nie jest usuwane.");
            FrameworkElement ff; TextBox folder = FolderBox("Folder do przeszukania", out ff, "Folder do przeszukania", lastFolder);
            Button scan = Ui.Btn("Szukaj duplikatów", true); scan.HorizontalAlignment = HorizontalAlignment.Left;
            p.Children.Add(Ui.Step("1", "Skanuj", "Tylko odczyt. Puste pliki są pomijane. Duże foldery mogą chwilę liczyć sumy SHA256.", Ui.Stack(16, ff, scan)));

            StackPanel pv = new StackPanel(); Border pvCard = Ui.Card(pv); pvCard.Visibility = Visibility.Collapsed;
            TextBlock summary = Ui.H2(""); summary.Margin = new Thickness(0, 6, 0, 0);
            Grid stats = new Grid(); stats.Margin = new Thickness(0, 16, 0, 0);
            DataGrid grid = Ui.Table("Grupa", "Group", "70", "Status", "Status", "110", "Rozmiar", "SizeText", "100", "Ścieżka", "Path", "*"); grid.Margin = new Thickness(0, 16, 0, 0); grid.MaxHeight = 420;
            Button report = Ui.Btn("Raport CSV", false);
            StackPanel acts = Ui.Row(report); acts.Margin = new Thickness(0, 16, 0, 0);
            pv.Children.Add(Ui.Eyebrow("Wynik", new Thickness(0))); pv.Children.Add(summary); pv.Children.Add(stats); pv.Children.Add(grid); pv.Children.Add(acts);
            p.Children.Add(pvCard);

            FrameworkElement qf; TextBox quarantine = FolderBox("Folder kwarantanny", out qf, "Folder kwarantanny (poza folderem źródłowym, ten sam dysk)", "");
            Button move = Ui.Btn("Przenieś duplikaty", true); move.HorizontalAlignment = HorizontalAlignment.Left; move.IsEnabled = false;
            p.Children.Add(Ui.Step("2", "Kwarantanna (opcjonalnie)", "Przenosi pliki oznaczone DUPLIKAT z zachowaniem struktury folderów. Wymaga wpisania TAK i zapisuje dziennik.", Ui.Stack(16, qf, move)));

            FrameworkElement jf; TextBox journal = FileBox("Dziennik", "Dziennik|Duplicates_Quarantine_*.jsonl;*.jsonl", out jf, "Dziennik kwarantanny (.jsonl)", () => Reports.Root);
            Button undo = Ui.Btn("Przywróć z kwarantanny", false); undo.HorizontalAlignment = HorizontalAlignment.Left;
            p.Children.Add(Ui.Step("↺", "Cofnij", "Wraca pliki na miejsce, jeśli ich zawartość się nie zmieniła.", Ui.Stack(16, jf, undo)));

            Duplicates.Result current = null; string currentRoot = null;
            scan.Click += delegate
            {
                Guard(() =>
                {
                    string root = RequireFolder(folder);
                    Run("Szukanie duplikatów", rep => Duplicates.Scan(root, rep), r =>
                    {
                        current = r; currentRoot = root;
                        summary.Text = r.Groups == 0 ? "Nie znaleziono duplikatów." : "Grupy duplikatów: " + r.Groups.ToString("N0") + ".";
                        stats.Children.Clear();
                        stats.Children.Add(Ui.Columns(12, Ui.Stat("Grupy", r.Groups.ToString("N0"), null), Ui.Stat("Pliki w grupach", r.Files.ToString("N0"), null), Ui.Stat("Do odzyskania", Usage.Human(r.Wasted), r.Wasted > 0 ? Theme.AccentHi : Theme.Green)));
                        grid.ItemsSource = r.Rows; grid.Visibility = r.Rows.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
                        report.Tag = r.Report;
                        move.IsEnabled = r.Groups > 0;
                        pvCard.Visibility = Visibility.Visible; pvCard.BringIntoView();
                    });
                });
            };
            report.Click += delegate { if (report.Tag != null) Native.Open((string)report.Tag); };
            move.Click += delegate
            {
                Guard(() =>
                {
                    if (current == null) return;
                    string q = RequireFolder(quarantine);
                    if (Fs.IsInside(q, currentRoot)) throw new UserError("Folder kwarantanny musi być poza folderem źródłowym.");
                    List<DupRow> rows = current.Rows; string root = currentRoot;
                    int count = rows.Count(x => !x.Keep);
                    if (!Dialog.ConfirmTyped(this, "Przenieść " + count.ToString("N0") + " duplikatów?", "Pliki trafią do: " + q + "\nW każdej grupie zostaje jeden plik. Przeniesienie można cofnąć w kroku poniżej.")) return;
                    // Ścieżka dziennika trafia do pola cofania od razu: przy błędzie w połowie częściowe przeniesienie też da się cofnąć.
                    string jp = Reports.NewPath("Duplicates_Quarantine", "jsonl");
                    journal.Text = jp;
                    Run("Kwarantanna duplikatów", rep => Duplicates.Quarantine(rows, root, q, jp, rep), j =>
                    {
                        journal.Text = j; current = null; move.IsEnabled = false; grid.ItemsSource = null;
                        summary.Text = "Przeniesiono " + count.ToString("N0") + " plików do kwarantanny.";
                    });
                });
            };
            undo.Click += delegate
            {
                Guard(() =>
                {
                    string j = RequireFile(journal, "dziennik kwarantanny");
                    if (!Dialog.Confirm(this, "Przywrócić pliki?", "Pliki z dziennika wrócą na swoje miejsca. Zmienione od tego czasu zostaną pominięte.", "Przywróć")) return;
                    Run("Przywracanie z kwarantanny", rep => { int a, b; string log = Duplicates.Undo(j, out a, out b); return Tuple.Create(a, b, log); },
                        t => Dialog.Info(this, "Przywrócono", "Przywrócone: " + t.Item1.ToString("N0") + ", pominięte: " + t.Item2.ToString("N0") + ".\nLog: " + t.Item3));
                });
            };
            return p;
        }

        // ---------- 09 Porównanie folderów ----------
        FrameworkElement ComparePage()
        {
            StackPanel p = Page("09 / Kontrola", "Porównanie folderów",
                "Porównuje dwa foldery, np. źródło i kopię po migracji. Pokazuje pliki identyczne, różne i takie, których brakuje po jednej ze stron.");
            FrameworkElement af; TextBox a = FolderBox("Folder A (źródło)", out af, "Folder A (źródło)", lastFolder);
            FrameworkElement bf; TextBox b = FolderBox("Folder B (kopia)", out bf, "Folder B (kopia)", "");
            CheckBox hash = new CheckBox(); hash.Content = "Pełna kontrola zawartości (SHA256, wolniej)"; hash.IsChecked = true;
            Button run = Ui.Btn("Porównaj", true); run.HorizontalAlignment = HorizontalAlignment.Left;
            p.Children.Add(Ui.Card(Ui.Stack(18, Ui.Columns(16, af, bf), hash, run)));
            StackPanel body; Border result = ResultCard(out body); p.Children.Add(result);
            p.Children.Add(Ui.Note("Bez pełnej kontroli porównywany jest rozmiar i data modyfikacji (tolerancja 2 sekundy). Narzędzie tylko czyta."));
            run.Click += delegate
            {
                Guard(() =>
                {
                    string fa = RequireFolder(a), fb = RequireFolder(b); bool h = hash.IsChecked == true;
                    if (Fs.IsInside(fa, fb) || Fs.IsInside(fb, fa)) throw new UserError("Foldery nie mogą być zagnieżdżone jeden w drugim.");
                    Run("Porównanie folderów", rep => FolderCompare.Run(fa, fb, h, rep), r =>
                    {
                        bool same = r.Different + r.OnlyA + r.OnlyB == 0;
                        ShowResult(result, body, "Wynik", same ? "Foldery są zgodne." : "Foldery się różnią.",
                            Ui.Columns(12, Ui.Stat("Identyczne", r.Same.ToString("N0"), Theme.Green), Ui.Stat("Różne", r.Different.ToString("N0"), r.Different > 0 ? Theme.Red : null),
                                Ui.Stat("Tylko w A", r.OnlyA.ToString("N0"), r.OnlyA > 0 ? Theme.AccentHi : null), Ui.Stat("Tylko w B", r.OnlyB.ToString("N0"), r.OnlyB > 0 ? Theme.AccentHi : null)),
                            OpenBtn("Otwórz raport CSV", r.Report, false), OpenBtn("Pokaż w folderze", r.Report, true));
                    });
                });
            };
            return p;
        }

        // ---------- 10 Gotowość SharePoint ----------
        FrameworkElement SpReadyPage()
        {
            StackPanel p = Page("10 / SharePoint", "Gotowość SharePoint",
                "Sprawdza nazwy, których SharePoint i OneDrive nie przyjmą: niedozwolone znaki, spacje i kropki na brzegach, nazwy zastrzeżone, pliki systemowe i tymczasowe, zbyt długie ścieżki, pliki ponad 250 GB i puste foldery.");
            FrameworkElement ff; TextBox folder = FolderBox("Folder do sprawdzenia", out ff, "Folder lokalny", lastFolder);
            TextBox prefix = Ui.Box(DefaultPrefix);
            Button run = Ui.Btn("Sprawdź gotowość", true); run.HorizontalAlignment = HorizontalAlignment.Left;
            p.Children.Add(Ui.Card(Ui.Stack(18, ff, Ui.Field("Docelowa ścieżka po domenie (zdekodowana)", prefix), run)));
            StackPanel body; Border result = ResultCard(out body); p.Children.Add(result);
            p.Children.Add(Ui.Note("Problemy, które naprawia zmiana nazwy, trafiają do planu CSV w formacie narzędzia 02. Wykonujesz go i cofasz w 02 / Zmiana nazw, krok 2 i 3."));
            run.Click += delegate
            {
                Guard(() =>
                {
                    string root = RequireFolder(folder); string pre = prefix.Text;
                    Run("Gotowość SharePoint", rep => { rep("Skanowanie folderu…"); return SpReady.Run(root, pre); }, r =>
                    {
                        List<Button> acts = new List<Button> { OpenBtn("Otwórz raport CSV", r.Report, false) };
                        if (r.Plan != null)
                        {
                            Button use = Ui.Btn("Wykonaj plan w narzędziu 02", true);
                            string plan = r.Plan;
                            use.Click += delegate { Go("rename"); RenamePlanPath = plan; };
                            acts.Insert(0, use);
                            acts.Add(OpenBtn("Plan poprawek CSV", r.Plan, false));
                        }
                        ShowResult(result, body, "Wynik", r.Problems == 0 ? "Nic nie blokuje migracji." : "Znaleziono elementy wymagające uwagi.",
                            Ui.Columns(12, Ui.Stat("Elementy", r.Items.ToString("N0"), null), Ui.Stat("Z problemami", r.Problems.ToString("N0"), r.Problems > 0 ? Theme.AccentHi : Theme.Green), Ui.Stat("Do poprawy w planie", r.Fixable.ToString("N0"), null)),
                            acts.ToArray());
                    });
                });
            };
            return p;
        }

        // ---------- 11 Manifest ----------
        FrameworkElement ManifestPage()
        {
            StackPanel p = Page("11 / Kontrola", "Manifest integralności",
                "Zapisuje odcisk folderu: każdy plik ze ścieżką, rozmiarem, datą i sumą SHA256. Później sprawdzisz, czy nic nie zmieniło się, nie zniknęło ani nie doszło, np. po archiwizacji lub przekazaniu danych.");
            FrameworkElement ff; TextBox folder = FolderBox("Folder", out ff, "Folder", lastFolder);
            Button create = Ui.Btn("Utwórz manifest", true); create.HorizontalAlignment = HorizontalAlignment.Left;
            TextBlock createInfo = Ui.Small(""); createInfo.Visibility = Visibility.Collapsed;
            p.Children.Add(Ui.Step("1", "Utwórz manifest", "Tylko odczyt. Manifest to zwykły CSV, możesz go przechowywać razem z archiwum.", Ui.Stack(16, ff, create, createInfo)));

            FrameworkElement mf; TextBox manifest = FileBox("Manifest", "Manifest|Manifest_*.csv;*.csv", out mf, "Manifest CSV", () => Reports.Root);
            FrameworkElement vf; TextBox vfolder = FolderBox("Folder do sprawdzenia", out vf, "Folder do sprawdzenia", "");
            Button verify = Ui.Btn("Sprawdź zgodność", true); verify.HorizontalAlignment = HorizontalAlignment.Left;
            p.Children.Add(Ui.Step("2", "Sprawdź", "Porównuje folder z manifestem: OK, ZMIENIONY, BRAK, NOWY.", Ui.Stack(16, mf, vf, verify)));
            StackPanel body; Border result = ResultCard(out body); p.Children.Add(result);

            create.Click += delegate
            {
                Guard(() =>
                {
                    string root = RequireFolder(folder);
                    Run("Tworzenie manifestu", rep => Manifest.Create(root, rep), r =>
                    {
                        createInfo.Text = "Pliki: " + r.Files.ToString("N0") + " (" + Usage.Human(r.Bytes) + "). Manifest: " + r.Report;
                        createInfo.Visibility = Visibility.Visible;
                        manifest.Text = r.Report; if (vfolder.Text.Trim().Length == 0) vfolder.Text = root;
                    });
                });
            };
            verify.Click += delegate
            {
                Guard(() =>
                {
                    string m = RequireFile(manifest, "manifest CSV"); string root = RequireFolder(vfolder);
                    Run("Weryfikacja manifestu", rep => Manifest.Verify(m, root, rep), r =>
                        ShowResult(result, body, "Wynik", r.Changed + r.Missing + r.Added == 0 ? "Folder zgodny z manifestem." : "Folder różni się od manifestu.",
                            Ui.Columns(12, Ui.Stat("OK", r.Ok.ToString("N0"), Theme.Green), Ui.Stat("Zmienione", r.Changed.ToString("N0"), r.Changed > 0 ? Theme.Red : null),
                                Ui.Stat("Brakujące", r.Missing.ToString("N0"), r.Missing > 0 ? Theme.Red : null), Ui.Stat("Nowe", r.Added.ToString("N0"), r.Added > 0 ? Theme.AccentHi : null)),
                            OpenBtn("Otwórz raport CSV", r.Report, false)));
                });
            };
            return p;
        }

        // ---------- 12 Analiza zajętości ----------
        FrameworkElement UsagePage()
        {
            StackPanel p = Page("12 / Analiza", "Analiza zajętości",
                "Pokazuje, co zajmuje miejsce: foldery pierwszego poziomu, 50 największych plików, typy plików i ich wiek. Przydaje się przed migracją, żeby wiedzieć, co warto zarchiwizować.");
            FrameworkElement ff; TextBox folder = FolderBox("Folder", out ff, "Folder do analizy", lastFolder);
            Button run = Ui.Btn("Analizuj", true); run.HorizontalAlignment = HorizontalAlignment.Left;
            p.Children.Add(Ui.Card(Ui.Stack(18, ff, run)));
            StackPanel body; Border result = ResultCard(out body); p.Children.Add(result);
            run.Click += delegate
            {
                Guard(() =>
                {
                    string root = RequireFolder(folder);
                    Run("Analiza zajętości", rep => Usage.Run(root, rep), r =>
                    {
                        StackPanel s = new StackPanel();
                        s.Children.Add(Ui.Columns(12, Ui.Stat("Rozmiar", Usage.Human(r.Bytes), null), Ui.Stat("Pliki", r.Files.ToString("N0"), null), Ui.Stat("Foldery", r.Folders.ToString("N0"), null),
                            Ui.Stat("Najstarszy plik", r.Files == 0 ? "—" : r.Oldest.ToLocalTime().ToString("yyyy-MM-dd"), null)));
                        foreach (KeyValuePair<string, long> t in r.TopFolders.Take(8))
                        {
                            DockPanel row = new DockPanel(); row.Margin = new Thickness(0, 12, 0, 0);
                            TextBlock size = Ui.Text(Usage.Human(t.Value), 12, Theme.Muted, Theme.Mono, FontWeights.Normal); size.Width = 90; DockPanel.SetDock(size, Dock.Right); size.TextAlignment = TextAlignment.Right;
                            TextBlock name = Ui.Text(t.Key, 13, Theme.Text, Theme.Body, FontWeights.Normal); name.Width = 260; name.TextTrimming = TextTrimming.CharacterEllipsis; DockPanel.SetDock(name, Dock.Left);
                            ProgressBar bar = new ProgressBar(); bar.Maximum = Math.Max(1, r.Bytes); bar.Value = t.Value; bar.Height = 6; bar.Margin = new Thickness(12, 0, 12, 0); bar.VerticalAlignment = VerticalAlignment.Center;
                            row.Children.Add(size); row.Children.Add(name); row.Children.Add(bar);
                            s.Children.Add(row);
                        }
                        ShowResult(result, body, "Wynik", "Analiza gotowa.", s, OpenBtn("Otwórz raport CSV", r.Report, false));
                    });
                });
            };
            p.Children.Add(Ui.Note("Narzędzie tylko czyta. Raport CSV zawiera sekcje: Podsumowanie, Folder, Plik, Rozszerzenie i Wiek."));
            return p;
        }

        // ---------- 13 Spakuj do ZIP ----------
        FrameworkElement PackPage()
        {
            StackPanel p = Page("13 / ZIP", "Spakuj do ZIP",
                "Pakuje folder do nowego archiwum ZIP. Obsługuje długie ścieżki, polskie znaki (UTF-8) i duże pliki (ZIP64). Po spakowaniu każdy plik w archiwum jest porównywany ze źródłem (SHA256).");
            FrameworkElement sf; TextBox src = FolderBox("Folder do spakowania", out sf, "Folder do spakowania", lastFolder);
            FrameworkElement df; TextBox dst = FolderBox("Miejsce zapisu", out df, "Miejsce zapisu archiwum (poza pakowanym folderem)", Desktop);
            Button run = Ui.Btn("Spakuj", true); run.HorizontalAlignment = HorizontalAlignment.Left;
            p.Children.Add(Ui.Card(Ui.Stack(18, sf, df, run)));
            StackPanel body; Border result = ResultCard(out body); p.Children.Add(result);
            p.Children.Add(Ui.Note("Archiwum powstaje jako nowy plik, a folder źródłowy zostaje bez zmian. Gdy kontrola wykryje niezgodność, archiwum jest usuwane."));
            run.Click += delegate
            {
                Guard(() =>
                {
                    string s = RequireFolder(src), d = RequireFolder(dst);
                    if (Fs.IsInside(d, s)) throw new UserError("Miejsce zapisu musi być poza pakowanym folderem.");
                    string zip = Pack.DefaultZip(s, d);
                    Run("Pakowanie", rep => Pack.Run(s, zip, rep), r =>
                        ShowResult(result, body, "Wynik", "Archiwum gotowe i sprawdzone.",
                            Ui.Columns(12, Ui.Stat("Pliki", r.Files.ToString("N0"), null), Ui.Stat("Dane", Usage.Human(r.Bytes), null), Ui.Stat("Archiwum", Usage.Human(r.ZipBytes), Theme.Green)),
                            OpenBtn("Pokaż archiwum", r.Zip, true)));
                });
            };
            return p;
        }
    }
}
