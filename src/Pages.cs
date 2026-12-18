// Dubak Tech File Tools - strony narzędzi.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace DubakTech
{
    public sealed partial class MainWindow
    {
        string lastFolder;
        const string DefaultPrefix = "sites/NazwaWitryny/Shared Documents";
        TextBox renamePlanBox;
        /// <summary>Wstawia plan do kroku 2 narzędzia 02 (np. plan poprawek z narzędzia 10).</summary>
        string RenamePlanPath { set { if (renamePlanBox != null) renamePlanBox.Text = value; } }

        void RegisterPages()
        {
            builders["home"] = HomePage;
            builders["paths"] = PathsPage;
            builders["rename"] = RenamePage;
            builders["zip"] = ZipPage;
            builders["mapping"] = MappingPage;
            builders["bulk"] = BulkPage;
            builders["short"] = ShortPage;
            builders["pdf"] = PdfPage;
            builders["reports"] = ReportsPage;
            builders["diag"] = DiagPage;
            RegisterPages31();
        }

        // ---------- wspólne ----------
        static StackPanel Page(string eyebrow, string title, string lead)
        {
            StackPanel p = new StackPanel();
            p.Children.Add(Ui.Eyebrow(eyebrow, new Thickness(0)));
            p.Children.Add(Ui.H1(title));
            TextBlock l = Ui.Lead(lead); l.Margin = new Thickness(0, 12, 0, 28);
            p.Children.Add(l);
            return p;
        }

        TextBox FolderBox(string title, out FrameworkElement field, string label, string value)
        {
            TextBox box = Ui.Box(value);
            Button pick = Ui.Btn("Wybierz…", false);
            pick.Click += delegate
            {
                string start = Directory.Exists(box.Text) ? box.Text : lastFolder;
                string p = Native.PickFolder(this, title, start);
                if (p != null) { box.Text = p; lastFolder = p; }
            };
            field = Ui.Field(label, box, pick);
            return box;
        }

        TextBox FileBox(string title, string filter, out FrameworkElement field, string label, Func<string> initialDir)
        {
            TextBox box = Ui.Box("");
            Button pick = Ui.Btn("Wybierz…", false);
            pick.Click += delegate
            {
                string start = File.Exists(box.Text) ? Path.GetDirectoryName(box.Text) : (initialDir != null ? initialDir() : lastFolder);
                string p = Native.PickFile(this, title, filter, start);
                if (p != null) box.Text = p;
            };
            field = Ui.Field(label, box, pick);
            return box;
        }

        string RequireFolder(TextBox box)
        {
            string p = box.Text.Trim().Trim('"');
            if (p.Length == 0 || !Directory.Exists(p)) throw new UserError("Wybierz istniejący folder.");
            if (p.Length == 2 && p[1] == ':') p += "\\";
            lastFolder = p;
            return Fs.Full(p).TrimEnd('\\');
        }

        string RequireFile(TextBox box, string what)
        {
            string p = box.Text.Trim().Trim('"');
            if (p.Length == 0 || !File.Exists(p)) throw new UserError("Wybierz " + what + ".");
            return p;
        }

        sealed class UserError : Exception { public UserError(string m) : base(m) { } }

        /// <summary>Wykonuje akcję przycisku; błędy walidacji pokazuje jako komunikat.</summary>
        void Guard(Action a)
        {
            try { a(); }
            catch (UserError ex) { Dialog.Info(this, "Brakuje danych", ex.Message); }
            catch (Exception ex) { Dialog.Error(this, "Nie można kontynuować", ex.Message); }
        }

        static Border ResultCard(out StackPanel body)
        {
            body = new StackPanel();
            Border c = Ui.Card(body); c.Visibility = Visibility.Collapsed; c.BorderBrush = Theme.LineStrong;
            return c;
        }

        void ShowResult(Border card, StackPanel body, string eyebrow, string title, UIElement stats, params Button[] actions)
        {
            body.Children.Clear();
            body.Children.Add(Ui.Eyebrow(eyebrow, new Thickness(0)));
            TextBlock t = Ui.H2(title); t.Margin = new Thickness(0, 6, 0, 0); body.Children.Add(t);
            if (stats != null) { FrameworkElement fe = stats as FrameworkElement; if (fe != null) fe.Margin = new Thickness(0, 18, 0, 0); body.Children.Add(stats); }
            if (actions.Length > 0) { StackPanel r = Ui.Row(actions); r.Margin = new Thickness(0, 18, 0, 0); body.Children.Add(r); }
            card.Visibility = Visibility.Visible;
            card.BringIntoView();
        }

        Button OpenBtn(string text, string path, bool reveal)
        {
            Button b = Ui.Btn(text, false);
            b.Click += delegate { if (reveal) Native.Reveal(path); else Native.Open(path); };
            return b;
        }

        static string Desktop { get { return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory); } }

        // ---------- Pulpit ----------
        FrameworkElement HomePage()
        {
            StackPanel p = Page("dubak.tech / file tools", "Porządek w plikach, zanim trafią do SharePoint.",
                "Trzynaście narzędzi do kontroli ścieżek i nazw, duplikatów, porównań, archiwów i raportów. Wszystko działa lokalnie, bez instalacji i bez uprawnień administratora.");
            UniformGrid tiles = new UniformGrid(); tiles.Columns = 3;
            tiles.SizeChanged += (s, e) => { tiles.Columns = e.NewSize.Width >= 860 ? 3 : 2; };
            tiles.Children.Add(Tile("01", "SHAREPOINT", "Kontrola ścieżek", "Raport długości ścieżek przed migracją. Ostrzeżenie od 380, limit 400 znaków.", "paths"));
            tiles.Children.Add(Tile("02", "NAZWY", "Zmiana nazw", "Plan CSV do przejrzenia, wykonanie z dziennikiem i cofanie zmian.", "rename"));
            tiles.Children.Add(Tile("03", "ZIP", "Rozpakuj ZIP-y", "ZIP64, hasła ZipCrypto, długie ścieżki i archiwa w archiwach.", "zip"));
            tiles.Children.Add(Tile("04", "MAPPING", "Mapping dokumentów", "Kategorie, typy, lata i strony umów w jednym zestawieniu CSV.", "mapping"));
            tiles.Children.Add(Tile("05", "NAZWY", "Masowa zmiana nazw", "Zamiana, prefiks, sufiks, data, numeracja i wielkość liter. Podgląd i cofanie.", "bulk"));
            tiles.Children.Add(Tile("06", "KOPIA", "Skrócona kopia", "Kopia z nazwami do 100 i ścieżkami do 235 znaków. Oryginały bez zmian.", "short"));
            tiles.Children.Add(Tile("07", "PDF", "Tekst z PDF", "Wyciąga tekst z PDF-ów do pliku JS. Opcjonalne, wymaga Pythona.", "pdf"));
            tiles.Children.Add(Tile("08", "PORZĄDEK", "Duplikaty", "Identyczne pliki po SHA256. Kwarantanna z dziennikiem zamiast usuwania.", "dup"));
            tiles.Children.Add(Tile("09", "KONTROLA", "Porównanie folderów", "Źródło kontra kopia: różne, brakujące i nadmiarowe pliki.", "compare"));
            tiles.Children.Add(Tile("10", "SHAREPOINT", "Gotowość SharePoint", "Znaki, nazwy zastrzeżone, limity. Plan poprawek do narzędzia 02.", "spready"));
            tiles.Children.Add(Tile("11", "KONTROLA", "Manifest integralności", "Odcisk SHA256 folderu i późniejsza weryfikacja zmian.", "manifest"));
            tiles.Children.Add(Tile("12", "ANALIZA", "Analiza zajętości", "Największe foldery i pliki, typy plików i ich wiek.", "usage"));
            tiles.Children.Add(Tile("13", "ZIP", "Spakuj do ZIP", "ZIP64, UTF-8, długie ścieżki i kontrola SHA256 po spakowaniu.", "pack"));
            tiles.Children.Add(Tile("—", "SYSTEM", "Raporty", "Plany, mapowania i dzienniki operacji w jednym miejscu.", "reports"));
            tiles.Children.Add(Tile("—", "SYSTEM", "Diagnostyka", "Dwie rundy testów na syntetycznych danych. Nic nie zmienia w Twoich plikach.", "diag"));
            tiles.Margin = new Thickness(-7, 0, -7, 0);
            p.Children.Add(tiles);
            return p;
        }

        Button Tile(string no, string tag, string title, string sub, string target)
        {
            Button b = new Button(); b.Style = (Style)FindResource("Tile"); b.Margin = new Thickness(7); b.Focusable = false;
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            DockPanel top = new DockPanel();
            Border pill = Ui.Pill(tag, Theme.Muted); DockPanel.SetDock(pill, Dock.Right);
            top.Children.Add(pill);
            top.Children.Add(Ui.Text(no, 13, Theme.Accent, Theme.MonoMedium, FontWeights.Medium));
            g.Children.Add(top);
            TextBlock t = Ui.Text(title, 18, Theme.Text, Theme.Display, FontWeights.Bold); t.Margin = new Thickness(0, 22, 0, 0); Grid.SetRow(t, 1); g.Children.Add(t);
            TextBlock s = Ui.Small(sub); s.Margin = new Thickness(0, 8, 0, 0); s.MinHeight = 38; Grid.SetRow(s, 2); g.Children.Add(s);
            TextBlock go = Ui.Text("Otwórz  →", 13, Theme.AccentHi, Theme.BodySemi, FontWeights.SemiBold); go.Margin = new Thickness(0, 16, 0, 0); Grid.SetRow(go, 3); g.Children.Add(go);
            b.Content = g;
            b.Click += delegate { Go(target); };
            return b;
        }

        // ---------- 01 Kontrola ścieżek ----------
        FrameworkElement PathsPage()
        {
            StackPanel p = Page("01 / SharePoint", "Kontrola ścieżek",
                "Sprawdza, jak długie będą ścieżki po przeniesieniu do biblioteki SharePoint. Limit to 400 znaków zdekodowanego adresu, od 380 pokazujemy ostrzeżenie.");
            FrameworkElement ff; TextBox folder = FolderBox("Folder do sprawdzenia", out ff, "Folder lokalny", lastFolder);
            TextBox prefix = Ui.Box(DefaultPrefix);
            Button run = Ui.Btn("Sprawdź ścieżki", true); run.HorizontalAlignment = HorizontalAlignment.Left;
            p.Children.Add(Ui.Card(Ui.Stack(18, ff, Ui.Field("Docelowa ścieżka po domenie (zdekodowana)", prefix), run)));
            StackPanel body; Border result = ResultCard(out body); p.Children.Add(result);
            run.Click += delegate
            {
                Guard(() =>
                {
                    string root = RequireFolder(folder); string pre = prefix.Text;
                    Run("Kontrola ścieżek", rep => { rep("Skanowanie folderu…"); return PathCheck.Run(root, pre); }, r =>
                        ShowResult(result, body, "Wynik", r.TooLong == 0 ? "Wszystkie ścieżki mieszczą się w limicie." : "Część ścieżek przekracza limit SharePoint.",
                            Ui.Columns(12, Ui.Stat("Elementy", r.Count.ToString("N0"), null), Ui.Stat("Ostrzeżenia ≥380", r.Warnings.ToString("N0"), r.Warnings > 0 ? Theme.AccentHi : null), Ui.Stat("Za długie ≥400", r.TooLong.ToString("N0"), r.TooLong > 0 ? Theme.Red : Theme.Green)),
                            OpenBtn("Otwórz raport CSV", r.Report, false), OpenBtn("Pokaż w folderze", r.Report, true)));
                });
            };
            p.Children.Add(Ui.Note("Narzędzie tylko czyta. Raport jest posortowany od najdłuższych ścieżek, więc problemy widać na górze."));
            return p;
        }

        // ---------- 02 Zmiana nazw ----------
        FrameworkElement RenamePage()
        {
            StackPanel p = Page("02 / Nazwy", "Zmiana nazw według planu",
                "Najpierw powstaje plan CSV z czytelnymi, krótszymi nazwami (do 100 znaków). Przeglądasz go w Excelu, a potem wykonujesz. Każda zmiana trafia do dziennika, więc można ją cofnąć.");

            FrameworkElement ff; TextBox folder = FolderBox("Folder z dokumentami", out ff, "Folder z dokumentami", lastFolder);
            Button create = Ui.Btn("Utwórz plan", true); create.HorizontalAlignment = HorizontalAlignment.Left;
            TextBlock planInfo = Ui.Small(""); planInfo.Visibility = Visibility.Collapsed;
            StackPanel planActions = Ui.Row(); planActions.Visibility = Visibility.Collapsed;
            p.Children.Add(Ui.Step("1", "Utwórz plan", "Nic nie zmienia na dysku. Daty, numery, wersje i rozszerzenia są chronione, duplikaty dostają (2), (3).", Ui.Stack(16, ff, create, planInfo, planActions)));

            FrameworkElement pf; TextBox plan = FileBox("Plan zmian", "Plan CSV|*.csv", out pf, "Plan CSV (możesz go edytować w Excelu)", () => Reports.Root);
            renamePlanBox = plan;
            Button exec = Ui.Btn("Wykonaj zmiany", true); exec.HorizontalAlignment = HorizontalAlignment.Left;
            p.Children.Add(Ui.Step("2", "Wykonaj plan", "Przed zmianą sprawdzamy każdą nazwę, kolizje i istnienie plików. Najbezpieczniej pracować na kopii danych.", Ui.Stack(16, pf, exec)));

            FrameworkElement jf; TextBox journal = FileBox("Dziennik zmian", "Dziennik|Rename_Execution_*.jsonl;*.jsonl", out jf, "Dziennik wykonania (.jsonl)", () => Reports.Root);
            Button undo = Ui.Btn("Przywróć nazwy", false); undo.HorizontalAlignment = HorizontalAlignment.Left;
            p.Children.Add(Ui.Step("3", "Cofnij zmiany", "Przywraca tylko potwierdzone zmiany z dziennika i sprawdza, czy zawartość plików się nie zmieniła.", Ui.Stack(16, jf, undo)));

            create.Click += delegate
            {
                Guard(() =>
                {
                    string root = RequireFolder(folder);
                    Run("Tworzenie planu", rep => { rep("Analiza nazw…"); return RenamePlan.Create(root); }, r =>
                    {
                        planInfo.Text = r.Proposals == 0 ? "Wszystkie nazwy są już w porządku. Plan jest pusty." : "Propozycje zmian: " + r.Proposals.ToString("N0") + ". Plan: " + r.Report;
                        planInfo.Visibility = Visibility.Visible;
                        planActions.Children.Clear();
                        if (r.Proposals > 0)
                        {
                            planActions.Children.Add(OpenBtn("Otwórz plan w Excelu", r.Report, false));
                            Button reveal = OpenBtn("Pokaż w folderze", r.Report, true); reveal.Margin = new Thickness(10, 0, 0, 0); planActions.Children.Add(reveal);
                            planActions.Visibility = Visibility.Visible;
                            plan.Text = r.Report;
                        }
                    });
                });
            };
            exec.Click += delegate
            {
                Guard(() =>
                {
                    string csv = RequireFile(plan, "plan CSV");
                    RenamePlan.Validated v = RenamePlan.Validate(csv);
                    if (!Dialog.ConfirmTyped(this, "Zmienić " + v.Rows.Count.ToString("N0") + " nazw?", "Zmiany zostaną wykonane na oryginalnych plikach i zapisane w dzienniku. Cofniesz je w kroku 3.")) return;
                    Run("Zmiana nazw", rep => RenamePlan.Execute(v, rep), j =>
                    {
                        journal.Text = j;
                        Dialog.Info(this, "Gotowe", "Zmieniono nazwy: " + v.Rows.Count.ToString("N0") + ".\nDziennik: " + j);
                    });
                });
            };
            undo.Click += delegate
            {
                Guard(() =>
                {
                    string j = RequireFile(journal, "dziennik wykonania");
                    int count = RenamePlan.DoneRecords(j).Count;
                    if (count == 0) throw new UserError("Dziennik nie zawiera potwierdzonych zmian.");
                    if (!Dialog.ConfirmTyped(this, "Przywrócić " + count.ToString("N0") + " nazw?", "Cofnięcie dotyczy tylko potwierdzonych zmian z wybranego dziennika.")) return;
                    Run("Przywracanie nazw", rep => RenamePlan.Restore(j, rep), r => Dialog.Info(this, "Przywrócono", "Przywrócone nazwy: " + r.Restored.ToString("N0") + ".\nLog: " + r.Log));
                });
            };
            return p;
        }

        // ---------- 03 ZIP ----------
        FrameworkElement ZipPage()
        {
            StackPanel p = Page("03 / ZIP", "Rozpakuj ZIP-y",
                "Rozpakowuje archiwum razem z archiwami w środku. Obsługuje ZIP64, hasła ZipCrypto i ścieżki dłuższe niż 260 znaków. Wybrane archiwum zostaje nietknięte.");
            FrameworkElement af; TextBox archive = FileBox("Archiwum ZIP", "Archiwa ZIP|*.zip", out af, "Archiwum ZIP", () => lastFolder);
            PasswordBox pass = new PasswordBox();
            FrameworkElement df; TextBox dest = FolderBox("Miejsce zapisu", out df, "Miejsce zapisu", Desktop);
            StackPanel enc = new StackPanel(); enc.Orientation = Orientation.Horizontal;
            int[] pages = { 852, 1250, 437 }; string[] names = { "852 · starsze polskie", "1250 · Windows", "437 · standard ZIP" };
            List<RadioButton> encButtons = new List<RadioButton>();
            for (int i = 0; i < 3; i++) { RadioButton r = new RadioButton(); r.Content = names[i]; r.GroupName = "enc"; r.Style = (Style)FindResource("Segment"); r.IsChecked = i == 0; encButtons.Add(r); enc.Children.Add(r); }
            Button run = Ui.Btn("Rozpakuj", true); run.HorizontalAlignment = HorizontalAlignment.Left;
            p.Children.Add(Ui.Card(Ui.Stack(18, af, Ui.Columns(16, Ui.Field("Hasło (puste, jeśli niepotrzebne)", pass), df),
                Ui.Field("Kodowanie nazw w starszych archiwach", enc), run)));
            StackPanel body; Border result = ResultCard(out body); p.Children.Add(result);
            p.Children.Add(Ui.Note("Archiwa wewnętrzne po poprawnym rozpakowaniu są usuwane z wyniku. Nazwy z „..” lub ścieżkami absolutnymi są blokowane."));
            run.Click += delegate
            {
                Guard(() =>
                {
                    string zip = RequireFile(archive, "archiwum ZIP");
                    string target = RequireFolder(dest);
                    string password = pass.Password;
                    int cp = pages[encButtons.FindIndex(r => r.IsChecked == true)];
                    string outDir = target + "\\Rozpakowane_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + Guid.NewGuid().ToString("N").Substring(0, 4);
                    Run("Rozpakowywanie", rep =>
                    {
                        Fs.Mkdir(outDir);
                        ZipExtractor z = new ZipExtractor(); z.LegacyCodePage = cp;
                        ZipTreeResult r = ZipTree.Expand(z, Fs.Full(zip), outDir + "\\Pliki", password, outDir + "\\raport.txt", rep);
                        r.Output = outDir; r.Log = outDir + "\\raport.txt";
                        return r;
                    }, r =>
                    {
                        pass.Clear();
                        ShowResult(result, body, "Wynik", r.Errors == 0 ? "Rozpakowano bez błędów." : "Część archiwów nie została rozpakowana.",
                            Ui.Columns(12, Ui.Stat("Archiwa OK", r.Ok.ToString("N0"), Theme.Green), Ui.Stat("Błędy", r.Errors.ToString("N0"), r.Errors > 0 ? Theme.Red : null)),
                            OpenBtn("Otwórz wynik", r.Output, false), OpenBtn("Raport", r.Log, false));
                    });
                });
            };
            return p;
        }

        // ---------- 04 Mapping ----------
        FrameworkElement MappingPage()
        {
            StackPanel p = Page("04 / Mapping", "Mapping dokumentów",
                "Zestawienie CSV dokumentów (PDF, Word, Excel, PowerPoint) z kategorią, typem, rokiem, tagami i stronami umów. Działa na zwykłym folderze i na lokalnej kopii biblioteki SharePoint.");
            FrameworkElement ff; TextBox folder = FolderBox("Folder z dokumentami", out ff, "Folder lub zsynchronizowana biblioteka", lastFolder);
            TextBox prefix = Ui.Box(DefaultPrefix);
            Button parties = Ui.Btn("Edytuj listę stron", false);
            parties.Click += delegate
            {
                Guard(() =>
                {
                    if (!Fs.Exists(Mapping.PartiesFile)) Fs.WriteAllBytes(Mapping.PartiesFile, new byte[] { 0xEF, 0xBB, 0xBF });
                    System.Diagnostics.Process.Start("notepad.exe", "\"" + Mapping.PartiesFile + "\"");
                });
            };
            Button run = Ui.Btn("Utwórz mapping", true);
            p.Children.Add(Ui.Card(Ui.Stack(18, ff, Ui.Field("Docelowa ścieżka biblioteki (opcjonalnie)", prefix), Ui.Row(run, parties))));
            StackPanel body; Border result = ResultCard(out body); p.Children.Add(result);
            p.Children.Add(Ui.Note("Lista stron to zwykły plik tekstowy: jedna nazwa kontrahenta w wierszu. Pliki OneDrive dostępne tylko online pobierz wcześniej („Zawsze zachowuj na tym urządzeniu”)."));
            run.Click += delegate
            {
                Guard(() =>
                {
                    string root = RequireFolder(folder); string pre = prefix.Text;
                    Run("Mapping dokumentów", rep => { rep("Indeksowanie dokumentów…"); return Mapping.Run(root, pre); }, r =>
                        ShowResult(result, body, "Wynik", "Mapping gotowy.", Ui.Columns(12, Ui.Stat("Dokumenty", r.Files.ToString("N0"), null), Ui.Stat("Strony na liście", Mapping.Parties().Count.ToString("N0"), null)),
                            OpenBtn("Otwórz CSV", r.Report, false), OpenBtn("Pokaż w folderze", r.Report, true)));
                });
            };
            return p;
        }

        // ---------- 05 Masowa zmiana nazw ----------
        FrameworkElement BulkPage()
        {
            StackPanel p = Page("05 / Nazwy", "Masowa zmiana nazw",
                "Zamienia fragment nazw (dosłownie, bez wyrażeń regularnych), dodaje prefiks, sufiks, datę lub numerację albo zmienia wielkość liter. Rozszerzenia zostają. Zanim cokolwiek zmienisz, widzisz pełny podgląd z kolizjami.");
            FrameworkElement ff; TextBox folder = FolderBox("Folder z plikami", out ff, "Folder z plikami", lastFolder);
            TextBox find = Ui.Box(""), repl = Ui.Box("");
            CheckBox recursive = new CheckBox(); recursive.Content = "Także podfoldery"; recursive.IsChecked = true;
            CheckBox caseSens = new CheckBox(); caseSens.Content = "Rozróżniaj wielkość liter";
            StackPanel checks = Ui.Row(recursive, caseSens); ((FrameworkElement)checks.Children[1]).Margin = new Thickness(28, 0, 0, 0);
            Button preview = Ui.Btn("Pokaż podgląd", true); preview.HorizontalAlignment = HorizontalAlignment.Left;
            string[] modeNames = { "Znajdź i zamień", "Prefiks", "Sufiks", "Data", "Numeracja", "Wielkość liter" };
            StackPanel modeBar = new StackPanel(); modeBar.Orientation = Orientation.Horizontal;
            List<RadioButton> modes = new List<RadioButton>();
            TextBox affix = Ui.Box(""), dateFmt = Ui.Box("yyyy-MM-dd"), numStart = Ui.Box("1"), numDigits = Ui.Box("3"), numSep = Ui.Box("_");
            ComboBox caseMode = new ComboBox(); caseMode.Items.Add("małe litery"); caseMode.Items.Add("WIELKIE LITERY"); caseMode.Items.Add("Jak W Tytule"); caseMode.SelectedIndex = 2;
            FrameworkElement[] panels = {
                Ui.Columns(16, Ui.Field("Znajdź", find), Ui.Field("Zamień na (puste = usuń)", repl)),
                Ui.Field("Prefiks (na początku nazwy)", affix),
                null,
                Ui.Field("Format daty modyfikacji (prefiks, np. yyyy-MM-dd lub yyyyMMdd)", dateFmt),
                Ui.Columns(16, Ui.Field("Start", numStart), Ui.Field("Cyfry", numDigits), Ui.Field("Separator", numSep)),
                Ui.Field("Wielkość liter", caseMode) };
            TextBox suffixBox = Ui.Box(""); panels[2] = Ui.Field("Sufiks (przed rozszerzeniem)", suffixBox);
            StackPanel modeHost = new StackPanel(); foreach (FrameworkElement pe in panels) { pe.Visibility = Visibility.Collapsed; modeHost.Children.Add(pe); }
            panels[0].Visibility = Visibility.Visible;
            for (int i = 0; i < modeNames.Length; i++)
            {
                RadioButton r = new RadioButton(); r.Content = modeNames[i]; r.GroupName = "bulkmode"; r.Style = (Style)FindResource("Segment"); r.IsChecked = i == 0;
                int idx = i; r.Checked += delegate { for (int k = 0; k < panels.Length; k++) panels[k].Visibility = k == idx ? Visibility.Visible : Visibility.Collapsed; caseSens.Visibility = idx == 0 ? Visibility.Visible : Visibility.Collapsed; };
                modes.Add(r); modeBar.Children.Add(r);
            }
            p.Children.Add(Ui.Card(Ui.Stack(18, ff, Ui.Field("Tryb", modeBar), modeHost, checks, preview)));
            Func<Func<TreeItem, int, string, string>> rule = () =>
            {
                int m = modes.FindIndex(x => x.IsChecked == true);
                switch (m)
                {
                    case 1: if (affix.Text.Length == 0) throw new UserError("Podaj prefiks."); return BulkPatterns.Prefix(affix.Text);
                    case 2: if (suffixBox.Text.Length == 0) throw new UserError("Podaj sufiks."); return BulkPatterns.Suffix(suffixBox.Text);
                    case 3: try { DateTime.Now.ToString(dateFmt.Text); } catch (FormatException) { throw new UserError("Nieprawidłowy format daty."); } return BulkPatterns.Date(dateFmt.Text);
                    case 4:
                        int st, dg;
                        if (!int.TryParse(numStart.Text, out st) || st < 0 || !int.TryParse(numDigits.Text, out dg) || dg < 1 || dg > 9) throw new UserError("Start: liczba od 0, cyfry: 1-9.");
                        return BulkPatterns.Number(st, dg, numSep.Text);
                    case 5: return BulkPatterns.Case((BulkPatterns.CaseMode)caseMode.SelectedIndex);
                    default:
                        if (string.IsNullOrEmpty(find.Text)) throw new UserError("Podaj fragment nazwy do znalezienia.");
                        string fx = find.Text, rx = repl.Text; bool csx = caseSens.IsChecked == true;
                        StringComparison cmp = csx ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
                        return (x, i, stem) => stem.IndexOf(fx, cmp) < 0 ? null : Naming.LiteralReplace(stem, fx, rx, csx);
                }
            };

            StackPanel pv = new StackPanel(); Border pvCard = Ui.Card(pv); pvCard.Visibility = Visibility.Collapsed;
            TextBlock summary = Ui.H2(""); DataGrid grid = Ui.Table("Status", "Status", "190", "Obecna nazwa", "OldName", "*", "Nowa nazwa", "NewName", "*");
            grid.Margin = new Thickness(0, 16, 0, 0);
            Button exec = Ui.Btn("Zmień nazwy", true); Button openPlan = Ui.Btn("Plan CSV", false);
            StackPanel actions = Ui.Row(exec, openPlan); actions.Margin = new Thickness(0, 16, 0, 0);
            pv.Children.Add(Ui.Eyebrow("Podgląd", new Thickness(0))); summary.Margin = new Thickness(0, 6, 0, 0); pv.Children.Add(summary); pv.Children.Add(grid); pv.Children.Add(actions);
            p.Children.Add(pvCard);

            FrameworkElement jf; TextBox journal = FileBox("Dziennik", "Dziennik|BulkRename_Journal_*.jsonl;*.jsonl", out jf, "Dziennik zmian (.jsonl)", () => Reports.Root);
            Button undo = Ui.Btn("Cofnij zmiany", false); undo.HorizontalAlignment = HorizontalAlignment.Left;
            p.Children.Add(Ui.Step("↺", "Cofnij masową zmianę", "Przywraca nazwy z dziennika, jeśli zawartość plików się nie zmieniła.", Ui.Stack(16, jf, undo)));

            List<BulkRow> current = null; string currentPlan = null;
            preview.Click += delegate
            {
                Guard(() =>
                {
                    string root = RequireFolder(folder); bool rec = recursive.IsChecked == true;
                    Func<TreeItem, int, string, string> how = rule();
                    Run("Podgląd zmian", rep => { rep("Szukanie plików…"); string plan; List<BulkRow> rows = BulkRename.PreviewWith(root, rec, how, out plan); return Tuple.Create(rows, plan); }, t =>
                    {
                        current = t.Item1; currentPlan = t.Item2;
                        int bad = current.Count(x => x.Status != "OK");
                        summary.Text = current.Count == 0 ? "Żaden plik nie wymaga zmiany." : current.Count.ToString("N0") + " plików do zmiany" + (bad > 0 ? ", problemy: " + bad.ToString("N0") + "." : ", bez kolizji.");
                        grid.ItemsSource = current; grid.Visibility = current.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
                        exec.IsEnabled = current.Count > 0 && bad == 0; openPlan.IsEnabled = currentPlan != null;
                        exec.ToolTip = bad > 0 ? "Usuń kolizje lub zmień frazę, zanim wykonasz zmianę." : null;
                        pvCard.Visibility = Visibility.Visible; pvCard.BringIntoView();
                    });
                });
            };
            openPlan.Click += delegate { if (currentPlan != null) Native.Open(currentPlan); };
            exec.Click += delegate
            {
                Guard(() =>
                {
                    if (current == null || current.Count == 0) return;
                    List<BulkRow> plan = current;
                    if (!Dialog.ConfirmTyped(this, "Zmienić " + plan.Count.ToString("N0") + " nazw?", "Zmiana dotyczy oryginalnych plików. Każda zmiana trafia do dziennika i można ją cofnąć.")) return;
                    Run("Masowa zmiana nazw", rep => { int done; string j = BulkRename.Execute(plan, rep, out done); return Tuple.Create(j, done); }, t =>
                    {
                        journal.Text = t.Item1; current = null; exec.IsEnabled = false; grid.ItemsSource = null;
                        summary.Text = "Zmieniono " + t.Item2.ToString("N0") + " nazw. Dziennik jest gotowy do cofnięcia poniżej.";
                    });
                });
            };
            undo.Click += delegate
            {
                Guard(() =>
                {
                    string j = RequireFile(journal, "dziennik zmian");
                    if (!Dialog.Confirm(this, "Cofnąć zmiany?", "Nazwy z dziennika wrócą do poprzedniej postaci. Pliki zmienione od tego czasu zostaną pominięte.", "Cofnij")) return;
                    Run("Cofanie zmian", rep => { int a, b; string log = BulkRename.Undo(j, out a, out b); return Tuple.Create(a, b, log); },
                        t => Dialog.Info(this, "Cofnięto", "Przywrócone: " + t.Item1.ToString("N0") + ", pominięte: " + t.Item2.ToString("N0") + ".\nLog: " + t.Item3));
                });
            };
            return p;
        }

        // ---------- 06 Skrócona kopia ----------
        FrameworkElement ShortPage()
        {
            StackPanel p = Page("06 / Kopia", "Skrócona kopia",
                "Tworzy kopię folderu z czytelnymi nazwami do 100 znaków i ścieżkami do 235. Każdy plik jest sprawdzany sumą SHA256, a pełne mapowanie trafia do mapowanie.csv. Oryginały zostają bez zmian.");
            FrameworkElement sf; TextBox src = FolderBox("Folder źródłowy", out sf, "Folder z dokumentami", lastFolder);
            FrameworkElement df; TextBox dst = FolderBox("Miejsce zapisu kopii", out df, "Miejsce zapisu kopii (poza folderem źródłowym, krótka ścieżka)", Desktop);
            Button prep = Ui.Btn("Przygotuj podgląd", true); prep.HorizontalAlignment = HorizontalAlignment.Left;
            p.Children.Add(Ui.Card(Ui.Stack(18, sf, df, prep)));

            StackPanel pv = new StackPanel(); Border pvCard = Ui.Card(pv); pvCard.Visibility = Visibility.Collapsed;
            TextBlock summary = Ui.H2(""); summary.Margin = new Thickness(0, 6, 0, 0);
            Grid stats = new Grid(); stats.Margin = new Thickness(0, 16, 0, 0);
            DataGrid grid = Ui.Table("Oryginał", "Original", "*", "Kopia", "Result", "*"); grid.Margin = new Thickness(0, 16, 0, 0);
            Button exec = Ui.Btn("Utwórz kopię", true);
            StackPanel actions = Ui.Row(exec); actions.Margin = new Thickness(0, 16, 0, 0);
            pv.Children.Add(Ui.Eyebrow("Podgląd", new Thickness(0))); pv.Children.Add(summary); pv.Children.Add(stats); pv.Children.Add(grid); pv.Children.Add(actions);
            p.Children.Add(pvCard);
            p.Children.Add(Ui.Note("Gdy struktura folderów nie mieści się w 235 znakach, możesz zgodzić się na kopię płaską: wszystkie pliki w jednym folderze, ścieżki w mapowaniu."));

            ShortCopyPlan current = null; string outDir = null;
            Action<bool> build = null;
            build = allowFlat => Guard(() =>
            {
                string s = RequireFolder(src), d = RequireFolder(dst);
                if (d.StartsWith(s + "\\", StringComparison.OrdinalIgnoreCase) || d.Equals(s, StringComparison.OrdinalIgnoreCase)) throw new UserError("Miejsce zapisu musi być poza folderem źródłowym.");
                string o = d + "\\Skrocone_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + Guid.NewGuid().ToString("N").Substring(0, 4);
                if (o.Length > 100) throw new UserError("Folder wynikowy przekroczy 100 znaków. Wybierz krótsze miejsce zapisu, np. C:\\Wyniki.");
                Run("Planowanie kopii", rep => { rep("Odczyt struktury…"); List<TreeItem> items = Tree.Read(s, true); rep("Skracanie " + items.Count.ToString("N0") + " nazw…"); return ShortCopy.Plan(s, o, items, allowFlat); }, plan =>
                {
                    if (plan.NeedsFlatten)
                    {
                        if (Dialog.Confirm(this, "Struktura nie mieści się w limicie", "Nawet po skróceniu nazw ścieżki przekroczą 235 znaków. Utworzyć kopię płaską: wszystkie pliki w jednym folderze Pliki, z pełnym mapowaniem CSV? Puste foldery nie zostaną odtworzone.", "Kopia płaska"))
                            build(true);
                        return;
                    }
                    current = plan; outDir = o;
                    int files = plan.Rows.Count(r => !r.Folder), changed = plan.Rows.Count(r => r.Changed && r.Action != "FOLDER_IN_MAPPING_ONLY");
                    summary.Text = plan.Flatten ? "Kopia płaska: wszystkie pliki w jednym folderze." : "Struktura folderów zostanie zachowana.";
                    stats.Children.Clear(); stats.ColumnDefinitions.Clear();
                    Grid cols = Ui.Columns(12, Ui.Stat("Pliki", files.ToString("N0"), null), Ui.Stat("Foldery", (plan.Rows.Count - files).ToString("N0"), null), Ui.Stat("Skrócone nazwy", changed.ToString("N0"), Theme.AccentHi));
                    stats.Children.Add(cols);
                    int skip = s.Length + 1;
                    grid.ItemsSource = plan.Rows.Where(r => r.Changed && r.Action != "FOLDER_IN_MAPPING_ONLY").Select(r => new CopyRow { Original = r.Original.Substring(Math.Min(skip, r.Original.Length)), Result = r.Result.Substring(Math.Min(o.Length + 7, r.Result.Length)) }).ToList();
                    grid.Visibility = changed == 0 ? Visibility.Collapsed : Visibility.Visible;
                    exec.IsEnabled = true;
                    pvCard.Visibility = Visibility.Visible; pvCard.BringIntoView();
                });
            });
            prep.Click += delegate { build(false); };
            exec.Click += delegate
            {
                Guard(() =>
                {
                    if (current == null) return;
                    ShortCopyPlan plan = current; string o = outDir;
                    if (!Dialog.Confirm(this, "Utworzyć kopię?", "Elementy: " + plan.Rows.Count.ToString("N0") + ". Wynik: " + o + "\nOryginały pozostaną bez zmian.", "Utwórz kopię")) return;
                    Run("Kopiowanie", rep => { ShortCopy.Execute(plan, o, rep); return o; }, r =>
                    {
                        current = null; exec.IsEnabled = false;
                        summary.Text = "Kopia gotowa. Każdy plik zgodny z oryginałem (SHA256).";
                        actions.Children.Clear(); actions.Children.Add(exec);
                        Button open = OpenBtn("Otwórz kopię", r, false); open.Margin = new Thickness(10, 0, 0, 0); actions.Children.Add(open);
                        Button map = OpenBtn("mapowanie.csv", r + "\\mapowanie.csv", false); map.Margin = new Thickness(10, 0, 0, 0); actions.Children.Add(map);
                    });
                });
            };
            return p;
        }

        // ---------- 07 PDF ----------
        FrameworkElement PdfPage()
        {
            StackPanel p = Page("07 / PDF", "Tekst z PDF",
                "Wyciąga tekst z PDF-ów tekstowych do jednego pliku JS z pamięcią podręczną. To narzędzie opcjonalne: potrzebuje Pythona z pakietami pdfplumber i tqdm. Reszta aplikacji działa bez nich.");
            FrameworkElement ff; TextBox folder = FolderBox("Folder z PDF", out ff, "Folder z plikami PDF", lastFolder);
            Button run = Ui.Btn("Wyciągnij tekst", true), check = Ui.Btn("Sprawdź Pythona", false);
            TextBox log = new TextBox(); log.IsReadOnly = true; log.FontFamily = Theme.Mono; log.FontSize = 12; log.Height = 220; log.TextWrapping = TextWrapping.NoWrap;
            log.VerticalScrollBarVisibility = ScrollBarVisibility.Auto; log.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto; log.VerticalContentAlignment = VerticalAlignment.Top;
            p.Children.Add(Ui.Card(Ui.Stack(18, ff, Ui.Row(run, check), Ui.Field("Przebieg", log))));
            StackPanel body; Border result = ResultCard(out body); p.Children.Add(result);
            p.Children.Add(Ui.Note("Instalacja zależności: pip install pdfplumber tqdm. Skany bez warstwy tekstowej wymagają wcześniejszego OCR."));
            check.Click += delegate
            {
                Run("Sprawdzanie Pythona", rep => PdfText.FindPython(), py => Dialog.Info(this, py == null ? "Brak Pythona z pakietami" : "Python gotowy",
                    py == null ? "Nie znaleziono Pythona z pdfplumber i tqdm. Zainstaluj Pythona i wykonaj: pip install pdfplumber tqdm" : "Znaleziono: " + py + ". Ekstrakcja jest dostępna."));
            };
            run.Click += delegate
            {
                Guard(() =>
                {
                    string root = RequireFolder(folder);
                    log.Clear();
                    Action<string> append = line => Dispatcher.BeginInvoke(new Action(() => { if (log.LineCount > 4000) log.Clear(); log.AppendText(line + "\n"); log.ScrollToEnd(); }));
                    Run("Ekstrakcja PDF", rep => PdfText.Run(root, line => { append(line); rep(line.Length > 120 ? line.Substring(0, 120) : line); }), r =>
                        ShowResult(result, body, "Wynik", "Tekst zapisany.", null, OpenBtn("Pokaż plik", r, true)));
                });
            };
            return p;
        }

        // ---------- Raporty ----------
        FrameworkElement ReportsPage()
        {
            StackPanel p = Page("System / Raporty", "Raporty", "Plany, mapowania, dzienniki i wyniki diagnostyki. Wszystko zapisuje się lokalnie w folderze aplikacji.");
            Button open = Ui.Btn("Otwórz folder raportów", true);
            open.Click += delegate { Native.Open(Reports.Root); };
            TextBlock where = Ui.Small(Reports.Root); where.FontFamily = Theme.Mono; where.FontSize = 12; where.Margin = new Thickness(0, 12, 0, 0);
            ListBox list = new ListBox(); list.MaxHeight = 460;
            Button refresh = Ui.Btn("Odśwież", false);
            Action load = () =>
            {
                list.Items.Clear();
                try
                {
                    foreach (FileInfo f in new DirectoryInfo(Reports.Root).GetFiles().Where(x => !x.Name.StartsWith("selftest_")).OrderByDescending(x => x.LastWriteTime).Take(60))
                    {
                        DockPanel row = new DockPanel(); row.Tag = f.FullName;
                        TextBlock time = Ui.Text(f.LastWriteTime.ToString("yyyy-MM-dd HH:mm"), 12, Theme.Muted, Theme.Mono, FontWeights.Normal); DockPanel.SetDock(time, Dock.Right); time.Margin = new Thickness(16, 0, 0, 0);
                        TextBlock name = Ui.Text(f.Name, 13.5, Theme.Text, Theme.Body, FontWeights.Normal); name.TextTrimming = TextTrimming.CharacterEllipsis;
                        row.Children.Add(time); row.Children.Add(name);
                        list.Items.Add(row);
                    }
                }
                catch (Exception) { }
                if (list.Items.Count == 0) list.Items.Add(Ui.Small("Brak raportów. Pojawią się po pierwszym uruchomieniu narzędzia."));
            };
            list.MouseDoubleClick += delegate { DockPanel row = list.SelectedItem as DockPanel; if (row != null) Native.Open((string)row.Tag); };
            list.KeyDown += (s, e) => { DockPanel row = list.SelectedItem as DockPanel; if (row != null && e.Key == Key.Enter) Native.Open((string)row.Tag); };
            refresh.Click += delegate { load(); };
            load();
            p.Children.Add(Ui.Card(Ui.Stack(0, Ui.Row(open, refresh), where)));
            StackPanel lc = new StackPanel(); lc.Children.Add(Ui.Eyebrow("Ostatnie pliki · dwuklik otwiera", new Thickness(0, 0, 0, 10))); lc.Children.Add(list);
            p.Children.Add(Ui.Card(lc));
            p.IsVisibleChanged += (s, e) => { if (p.IsVisible) load(); };
            return p;
        }

        // ---------- Diagnostyka ----------
        FrameworkElement DiagPage()
        {
            StackPanel p = Page("System / Diagnostyka", "Diagnostyka",
                "Dwie rundy testów na syntetycznych danych w folderze tymczasowym: skracanie nazw, ZIP (ZIP64, hasła, traversal), długie ścieżki, plany, dzienniki i cofanie. Twoje pliki nie są dotykane.");
            Button run = Ui.Btn("Uruchom diagnostykę", true); run.HorizontalAlignment = HorizontalAlignment.Left;
            TextBlock info = Ui.Small("Wersja " + App.Version + "  ·  .NET " + Environment.Version + "  ·  Windows " + Environment.OSVersion.Version + "\nDane aplikacji: " + Reports.DataRoot);
            info.FontFamily = Theme.Mono; info.FontSize = 12;
            p.Children.Add(Ui.Card(Ui.Stack(18, run, info)));
            StackPanel body; Border result = ResultCard(out body); p.Children.Add(result);
            run.Click += delegate
            {
                Run("Diagnostyka", rep => SelfTest.Run(rep), s =>
                {
                    StackPanel fails = new StackPanel();
                    fails.Children.Add(Ui.Columns(12, Ui.Stat("Testy OK", s.Pass.ToString(), Theme.Green), Ui.Stat("Błędy", s.Fail.ToString(), s.Fail > 0 ? Theme.Red : null)));
                    foreach (TestResult r in s.Results.Where(x => x.Status != "PASS"))
                    {
                        TextBlock t = Ui.Small("Runda " + r.Round + " · " + r.Test + ": " + r.Details); t.Foreground = Theme.Red; t.Margin = new Thickness(0, 10, 0, 0); fails.Children.Add(t);
                    }
                    ShowResult(result, body, "Wynik", s.Fail == 0 ? "Wszystkie testy przeszły w obu rundach." : "Część testów nie przeszła.", fails, OpenBtn("Raport CSV", s.Report, false));
                });
            };
            return p;
        }
    }
}
