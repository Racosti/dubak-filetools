// Dubak Tech File Tools - diagnostyka (dwie rundy testów na syntetycznych danych).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace DubakTech
{
    public sealed class TestResult { public int Round; public string Test, Status, Details; }

    public static class SelfTest
    {
        public const string FixtureSha = "02EA67AA577322C4028304F6725391BE4DC9BB614CBBE55C854A58989C32D0AC";
        public const string FixturePassword = "Test123!";

        /// <summary>Źródło fikstur ZIP (domyślnie zasoby osadzone w exe: fixture.NAZWA.zip).</summary>
        public static Func<string, byte[]> Fixture = DefaultFixture;

        static byte[] DefaultFixture(string name)
        {
            Assembly a = Assembly.GetEntryAssembly() ?? typeof(SelfTest).Assembly;
            using (Stream s = a.GetManifestResourceStream("fixture." + name + ".zip"))
            {
                if (s == null) throw new FileNotFoundException("Brak osadzonej fikstury " + name);
                MemoryStream m = new MemoryStream(); s.CopyTo(m); return m.ToArray();
            }
        }

        static void Assert(bool v, string msg) { if (!v) throw new Exception(msg); }
        static void Touch(string p, string text) { Fs.WriteAllBytes(p, Encoding.UTF8.GetBytes(text)); }

        public sealed class Summary { public int Pass, Fail; public string Report; public List<TestResult> Results; }

        public static Summary Run(Action<string> progress)
        {
            List<TestResult> results = new List<TestResult>();
            string work = Reports.DataRoot + "\\Diag_" + DateTime.Now.ToString("HHmmss") + "_" + Guid.NewGuid().ToString("N").Substring(0, 4);
            Fs.Mkdir(work);
            try
            {
                for (int round = 1; round <= 2; round++)
                {
                    string root = work + "\\R" + round; Fs.Mkdir(root);
                    string fx = root + "\\fx"; Fs.Mkdir(fx);
                    foreach (string n in new[] { "plain", "encrypted", "encrypted-descriptor", "zip64", "long", "nested", "traversal" })
                        Fs.WriteAllBytes(fx + "\\" + n + ".zip", Fixture(n));
                    RunRound(round, root, fx, results, progress);
                }
            }
            finally { try { Fs.DeleteTree(work); } catch { } }
            Summary s = new Summary(); s.Results = results;
            s.Pass = results.Count(r => r.Status == "PASS"); s.Fail = results.Count - s.Pass;
            s.Report = Reports.NewPath("Diagnostic_TwoRounds", "csv");
            Csv.Write(s.Report, new[] { "Round", "Test", "Status", "Details" }, results.Select(r => (IList<string>)new[] { r.Round.ToString(), r.Test, r.Status, r.Details }));
            return s;
        }

        static void RunRound(int round, string root, string fx, List<TestResult> results, Action<string> progress)
        {
            Action<string, Action> check = (title, body) =>
            {
                if (progress != null) progress("Runda " + round + ": " + title);
                TestResult r = new TestResult(); r.Round = round; r.Test = title;
                try { body(); r.Status = "PASS"; r.Details = ""; }
                catch (Exception ex) { r.Status = "FAIL"; r.Details = ex.Message; }
                results.Add(r);
            };

            check("Zamiana dosłowna: polskie znaki, wszystkie wystąpienia", () => Assert(Naming.LiteralReplace("ŁÓDŹ_Łódź.pdf", "łódź", "Gdańsk", false) == "Gdańsk_Gdańsk.pdf", "Zamiana nieudana"));
            check("Zamiana dosłowna: bez regex i $", () => Assert(Naming.LiteralReplace("a[1]_a[1]", "a[1]", "$1", true) == "$1_$1", "Błędna obsługa znaków"));
            check("Zamiana dosłowna: wielkość liter", () => Assert(Naming.LiteralReplace("Abc_abc", "abc", "", true) == "Abc_", "Błąd wielkości liter"));
            check("Numerowanie duplikatów", () =>
            {
                HashSet<string> taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase); taken.Add(@"C:\Out\Umowa.pdf");
                Assert(Naming.UniqueReadableName("Umowa.pdf", 100, true, @"C:\Out", taken) == "Umowa (2).pdf", "Numerowanie nieudane");
            });
            check("Skracanie: powtórzenia zwinięte, liczby zachowane", () =>
            {
                string s = string.Concat(Enumerable.Repeat("Załącznik_", 20)) + ".pdf";
                Assert(Naming.ShortName(s, 100, true) == "Zał.pdf", "Powtórzenia: " + Naming.ShortName(s, 100, true));
                Assert(Naming.ShortName("Umowa 11 11.pdf", 100, true).Contains("11 11"), "Liczby zmienione");
            });
            check("Skracanie: czytelne skróty", () =>
            {
                string v = Naming.ShortName("FINAL_Zalacznik_Nr_24_-_Nota_Informacyjna.docx", 100, true);
                Assert(v == "FINAL Zał. Nr 24 - Nota Informacyjna.docx", v);
                Assert(Naming.ShortName("AB12-00-K-001-REW0.dwg", 100, true) == "AB12-00-K-001-REW0.dwg", "Kod techniczny zmieniony");
            });
            check("Skracanie: limit i rozszerzenie", () =>
            {
                string v = Naming.ShortName(string.Concat(Enumerable.Repeat("Dokumentacja projektowa ", 12)) + ".pdf", 40, true);
                Assert(v.Length <= 40 && v.EndsWith(".pdf"), "Nieprawidłowa nazwa: " + v);
            });
            check("Normalizacja PL/FR", () => Assert(Naming.NormalizeCompare("Łódź Œuvre") == "lodz oeuvre", Naming.NormalizeCompare("Łódź Œuvre")));
            check("Walidacja nazw Windows", () => Assert(!Naming.IsValidName("CON.txt", 100) && !Naming.IsValidName("a:b", 100) && !Naming.IsValidName("x.", 100) && Naming.IsValidName("Umowa.pdf", 100), "Walidacja"));
            check("CSV Unicode w obie strony", () =>
            {
                string f = root + "\\csv.csv";
                Csv.Write(f, new[] { "Nazwa", "Path" }, new[] { (IList<string>)new[] { "Załącznik \"ąćęłńóśźż\"; x", @"C:\test" } });
                List<Dictionary<string, string>> rows = Csv.Read(f);
                Assert(rows.Count == 1 && rows[0]["Nazwa"] == "Załącznik \"ąćęłńóśźż\"; x", "CSV");
            });
            check("JSON dziennika w obie strony", () =>
            {
                string j = Json.Object("Status", "DONE", "OldPath", "C:\\a\\\"ż\"\n", "Folder", true);
                Dictionary<string, string> d = Json.Parse(j);
                Assert(d["OldPath"] == "C:\\a\\\"ż\"\n" && Json.True(d, "Folder"), "JSON");
                Dictionary<string, string> ps = Json.Parse("{\"Status\":\"DONE\",\"OldPath\":\"C:\\\\x\\u0105\",\"Folder\":false,\"Hash\":\"AB\"}");
                Assert(ps["OldPath"] == "C:\\xą" && !Json.True(ps, "Folder"), "JSON PS");
            });
            check("Natywne kopiowanie / hash / zmiana nazwy / powrót", () =>
            {
                string a = root + "\\Załącznik_ąćęłńóśźż.txt"; Touch(a, "Zażółć");
                string b = root + "\\Kopia.txt"; Fs.Copy(a, b, true); Assert(Fs.Digest(a) == Fs.Digest(b), "Kopia");
                string c = root + "\\Nowa.txt"; Fs.Move(b, c); Fs.Move(c, b); Assert(Fs.Exists(b), "Move");
            });
            check("Długie ścieżki i metadane", () =>
            {
                string deep = root + "\\long"; for (int i = 0; i < 5; i++) deep += "\\Folder_" + new string('x', 60);
                Fs.Mkdir(deep); string f = deep + "\\Treść.txt"; Touch(f, "A");
                Assert(deep.Length > 260, "Ścieżka za krótka do testu");
                Assert(Fs.Size(f) == 1, "Rozmiar"); Fs.ModifiedUtc(f);
                Assert(Fs.All(deep).Length == 1, "Wyliczanie");
            });
            foreach (string fixture in new[] { "plain", "encrypted", "encrypted-descriptor", "zip64", "long" })
            {
                string name = fixture;
                check("Rozpakowanie " + name, () =>
                {
                    string dest = root + "\\zip_" + name;
                    new ZipExtractor().Extract(fx + "\\" + name + ".zip", dest, FixturePassword);
                    string[] files = Fs.All(dest).Where(p => !Fs.IsDirectory(p)).ToArray();
                    Assert(files.Length == 1, "Oczekiwano jednego pliku"); Assert(Fs.Digest(files[0]) == FixtureSha, "Hash");
                });
            }
            check("Złe hasło odrzucone", () =>
            {
                bool failed = false; try { new ZipExtractor().Extract(fx + "\\encrypted.zip", root + "\\wrong", "WRONG"); } catch { failed = true; }
                Assert(failed, "Przyjęto złe hasło");
            });
            check("Path traversal odrzucony", () =>
            {
                bool failed = false; try { new ZipExtractor().Extract(fx + "\\traversal.zip", root + "\\safe", ""); } catch { failed = true; }
                Assert(failed, "Przyjęto traversal"); Assert(!Fs.Exists(root + "\\outside.txt"), "Zapis poza katalogiem");
            });
            check("ZIP w ZIP: sprzątanie, źródło nietknięte", () =>
            {
                string src = fx + "\\nested.zip", before = Fs.Digest(src);
                ZipTreeResult r = ZipTree.Expand(new ZipExtractor(), src, root + "\\nested", "", root + "\\nested.log", null);
                Assert(r.Errors == 0 && r.Ok == 2, "Ok=" + r.Ok + " Err=" + r.Errors);
                Assert(Fs.Zips(root + "\\nested").Length == 0, "Wewnętrzny ZIP nie usunięty");
                Assert(Fs.Digest(src) == before, "Źródło zmienione");
            });
            check("Skrócona kopia: limity i hierarchia", () =>
            {
                string src = root + "\\src"; Fs.Mkdir(src);
                string dir = src + "\\" + string.Concat(Enumerable.Repeat("Dokumentacja_", 12)); Fs.Mkdir(dir);
                Touch(dir + "\\" + string.Concat(Enumerable.Repeat("Załącznik_", 12)) + ".pdf", "x");
                ShortCopyPlan p = ShortCopy.Plan(src, root + "\\o", Tree.Read(src, true), false);
                Assert(!p.NeedsFlatten && !p.Flatten, "Niespodziewane spłaszczenie");
                foreach (CopyRow x in p.Rows) { Assert(x.Result.Length <= 235, "Limit ścieżki"); Assert(x.Result.Substring(x.Result.LastIndexOf('\\') + 1).Length <= 100, "Limit nazwy"); }
                ShortCopy.Execute(p, root + "\\o", null);
                Assert(Fs.All(root + "\\o\\Pliki").Length == 2 && Fs.Exists(root + "\\o\\mapowanie.csv"), "Kopia");
            });
            check("Skrócona kopia: spłaszczenie tylko za zgodą", () =>
            {
                string src = root + "\\deep"; Fs.Mkdir(src); string path = src;
                for (int i = 0; i < 20; i++) { path += "\\Folder_" + new string('z', 40); Fs.Mkdir(path); }
                Touch(path + "\\Umowa.pdf", "x");
                List<TreeItem> items = Tree.Read(src, true);
                ShortCopyPlan p = ShortCopy.Plan(src, root + "\\f", items, false); Assert(p.NeedsFlatten, "Brak prośby o zgodę");
                p = ShortCopy.Plan(src, root + "\\f", items, true); Assert(p.Flatten && !p.NeedsFlatten, "Spłaszczenie");
                foreach (CopyRow x in p.Rows) if (!x.Folder) Assert(x.Result.Length <= 235, "Limit");
            });
            check("Kontrola ścieżek SharePoint", () =>
            {
                string src = root + "\\sp"; Fs.Mkdir(src + "\\" + new string('a', 200)); Touch(src + "\\" + new string('a', 200) + "\\" + new string('b', 190) + ".txt", "x");
                PathCheck.Result r = PathCheck.Run(src, "Shared Documents/Projekt");
                Assert(r.Count == 2 && r.TooLong == 1, "Count=" + r.Count + " TooLong=" + r.TooLong);
                Fs.Delete(r.Report);
            });
            check("Zmiana nazw: plan, wykonanie, przywrócenie", () =>
            {
                string src = root + "\\ren"; string d = src + "\\" + string.Concat(Enumerable.Repeat("Dokumentacja_", 10)); Fs.Mkdir(d);
                string f = d + "\\" + string.Concat(Enumerable.Repeat("Załącznik_", 12)) + ".pdf"; Touch(f, "abc");
                RenamePlan.PlanResult pr = RenamePlan.Create(src); Assert(pr.Proposals == 2, "Propozycje=" + pr.Proposals);
                string journal = RenamePlan.Execute(RenamePlan.Validate(pr.Report), null);
                Assert(!Fs.Exists(f) && Fs.All(src).Length == 2, "Wykonanie");
                RenamePlan.RestoreResult rr = RenamePlan.Restore(journal, null);
                Assert(rr.Restored == 2 && Fs.Exists(f), "Przywrócenie");
                Fs.Delete(pr.Report); Fs.Delete(journal); Fs.Delete(rr.Log);
            });
            check("Masowa zmiana nazw: podgląd, kolizje, cofnięcie", () =>
            {
                string src = root + "\\bulk"; Fs.Mkdir(src + "\\sub");
                Touch(src + "\\Raport_DRAFT.pdf", "1"); Touch(src + "\\sub\\Opis_draft.docx", "2"); Touch(src + "\\A_X.txt", "3"); Touch(src + "\\A_Y.txt", "4");
                string plan;
                List<BulkRow> rows = BulkRename.Preview(src, "draft", "FINAL", true, false, out plan);
                Assert(rows.Count == 2 && rows.All(r => r.Status == "OK"), "Podgląd");
                int done; string journal = BulkRename.Execute(rows, null, out done);
                Assert(done == 2 && Fs.Exists(src + "\\Raport_FINAL.pdf") && Fs.Exists(src + "\\sub\\Opis_FINAL.docx"), "Wykonanie");
                int restored, skipped; string undo = BulkRename.Undo(journal, out restored, out skipped);
                Assert(restored == 2 && skipped == 0 && Fs.Exists(src + "\\Raport_DRAFT.pdf"), "Cofnięcie");
                string plan2; List<BulkRow> col = BulkRename.Preview(src, "_X", "_Y", false, true, out plan2);
                Assert(col.Count == 1 && col[0].Status == "KOLIZJA: CEL ISTNIEJE", "Kolizja");
                string plan3; List<BulkRow> cs = BulkRename.Preview(src, "draft", "Draft", true, true, out plan3);
                int d3; string j3 = BulkRename.Execute(cs, null, out d3);
                Assert(d3 == 1 && Fs.All(src + "\\sub").Any(p => p.EndsWith("Opis_Draft.docx")), "Zmiana wielkości liter");
                foreach (string x in new[] { plan, journal, undo, plan2, plan3, j3 }) if (x != null) Fs.Delete(x);
            });
            check("Mapping dokumentów", () =>
            {
                string src = root + "\\map"; Fs.Mkdir(src + "\\Umowy");
                Touch(src + "\\Umowy\\SPA_Signed_2021.pdf", "1"); Touch(src + "\\Umowy\\Procuration notariale.docx", "2"); Touch(src + "\\notatka.txt", "3");
                Mapping.Result r = Mapping.Run(src, "Shared Documents");
                List<Dictionary<string, string>> rows = Csv.Read(r.Report);
                Assert(r.Files == 2, "Pliki=" + r.Files);
                Dictionary<string, string> spa = rows.First(x => x["FileName"].StartsWith("SPA"));
                Assert(spa["TypDokumentu"] == "SPA" && spa["Kategoria"] == "Umowy" && spa["Rok"] == "2021" && spa["Tagi"] == "Signed", "SPA: " + spa["TypDokumentu"] + "/" + spa["Kategoria"] + "/" + spa["Tagi"]);
                Dictionary<string, string> poa = rows.First(x => x["FileName"].StartsWith("Procuration"));
                Assert(poa["TypDokumentu"] == "PoA" && poa["Kategoria"] == "Pelnomocnictwa", "PoA");
                Fs.Delete(r.Report);
            });
            check("Duplikaty: wykrycie, kwarantanna, cofnięcie", () =>
            {
                string src = root + "\\dup"; Fs.Mkdir(src + "\\a\\b");
                Touch(src + "\\Umowa.pdf", "abc"); Touch(src + "\\a\\Umowa kopia.pdf", "abc"); Touch(src + "\\a\\b\\Umowa (2).pdf", "abc");
                Touch(src + "\\inny.pdf", "abd"); Fs.WriteAllBytes(src + "\\pusty1.txt", new byte[0]); Fs.WriteAllBytes(src + "\\pusty2.txt", new byte[0]);
                Duplicates.Result r = Duplicates.Scan(src, null);
                Assert(r.Groups == 1 && r.Files == 3 && r.Rows.Count(x => x.Keep) == 1 && r.Wasted == 6, "Groups=" + r.Groups + " Files=" + r.Files + " Wasted=" + r.Wasted);
                bool refused = false; try { Duplicates.Quarantine(r.Rows, src, src + "\\q", null); } catch (IOException) { refused = true; }
                Assert(refused, "Kwarantanna w folderze źródłowym przyjęta");
                string q = root + "\\dupq";
                string journal = Duplicates.Quarantine(r.Rows, src, q, null);
                Assert(Fs.All(q).Count(p => !Fs.IsDirectory(p)) == 2 && Fs.Exists(r.Rows.First(x => x.Keep).Path), "Kwarantanna");
                int restored, skipped; string log = Duplicates.Undo(journal, out restored, out skipped);
                Assert(restored == 2 && skipped == 0 && Fs.Exists(src + "\\a\\b\\Umowa (2).pdf") && Fs.Exists(src + "\\a\\Umowa kopia.pdf"), "Cofnięcie");
                Duplicates.Result empty = Duplicates.Scan(q, null); Assert(empty.Groups == 0, "Pusty folder");
                foreach (string x in new[] { r.Report, journal, log, empty.Report }) Fs.Delete(x);
            });
            check("Porównanie folderów: identyczne, różne, tylko A/B", () =>
            {
                string a = root + "\\cmpA", b = root + "\\cmpB"; Fs.Mkdir(a + "\\sub"); Fs.Mkdir(b + "\\sub");
                Touch(a + "\\same.txt", "1"); Fs.Copy(a + "\\same.txt", b + "\\same.txt", false);
                Touch(a + "\\sub\\diff.txt", "AAA"); Touch(b + "\\sub\\diff.txt", "BBB");
                Touch(a + "\\onlyA.txt", "x"); Touch(b + "\\onlyB.txt", "y");
                FolderCompare.Result h = FolderCompare.Run(a, b, true, null);
                Assert(h.Different == 1 && h.OnlyA == 1 && h.OnlyB == 1 && h.Same == 1, "hash: S" + h.Same + " D" + h.Different + " A" + h.OnlyA + " B" + h.OnlyB);
                FolderCompare.Result f = FolderCompare.Run(a, b, false, null);
                Assert(f.OnlyA == 1 && f.OnlyB == 1 && f.Same + f.Different == 2, "szybki");
                bool refused = false; try { FolderCompare.Run(a, a + "\\sub", false, null); } catch (IOException) { refused = true; }
                Assert(refused, "Zagnieżdżone foldery przyjęte");
                Fs.Delete(h.Report); Fs.Delete(f.Report);
            });
            check("Gotowość SharePoint: problemy i plan poprawek", () =>
            {
                string src = root + "\\spr"; Fs.Mkdir(src + "\\pusty"); Fs.Mkdir(src + "\\ok");
                // NTFS nie przyjmie * ? : itd., więc test używa tego, co da się zapisać: spacje, kropka, nazwy zastrzeżone.
                Touch(src + "\\ok\\a_b.txt", "1"); Touch(src + "\\ok\\a_b.txt ", "2"); Touch(src + "\\ok\\ plik.txt", "3");
                Touch(src + "\\CON.txt", "4"); Touch(src + "\\desktop.ini", "5"); Touch(src + "\\Raport_vti_.docx", "6"); Touch(src + "\\Dobry plik.pdf", "7");
                SpReady.Result r = SpReady.Run(src, "Shared Documents");
                Assert(r.Problems == 6 && r.Fixable == 4, "Problems=" + r.Problems + " Fixable=" + r.Fixable);
                Assert(SpReady.FixName(" plik?.txt", true) == "plik_.txt", SpReady.FixName(" plik?.txt", true));
                Assert(SpReady.FixName("CON.txt", true) == "CON_.txt" && SpReady.FixName("a*b.txt", true) == "a_b.txt" && SpReady.FixName("Projekt.", false) == "Projekt", "FixName");
                RenamePlan.Validated v = RenamePlan.Validate(r.Plan);
                Assert(v.Rows.Any(x => x[1] == "a_b (2).txt"), "Kolizja bez (2)");
                string journal = RenamePlan.Execute(v, null);
                SpReady.Result after = SpReady.Run(src, "Shared Documents");
                Assert(after.Fixable == 0 && after.Problems == 2, "Po poprawkach: " + after.Problems + "/" + after.Fixable);
                RenamePlan.RestoreResult rr = RenamePlan.Restore(journal, null); Assert(rr.Restored == 4 && Fs.Exists(src + "\\ok\\a_b.txt "), "Przywrócenie");
                foreach (string x in new[] { r.Report, r.Plan, after.Report, journal, rr.Log }) Fs.Delete(x);
            });
            check("Manifest: utworzenie i weryfikacja", () =>
            {
                string src = root + "\\man"; Fs.Mkdir(src + "\\d");
                Touch(src + "\\a.txt", "a"); Touch(src + "\\d\\b.txt", "b"); Touch(src + "\\c.txt", "c");
                Manifest.Result m = Manifest.Create(src, null); Assert(m.Files == 3, "Files=" + m.Files);
                Manifest.VerifyResult same = Manifest.Verify(m.Report, src, null); Assert(same.Ok == 3 && same.Changed + same.Missing + same.Added == 0, "Bez zmian");
                Touch(src + "\\a.txt", "A"); Fs.Delete(src + "\\c.txt"); Touch(src + "\\d\\nowy.txt", "n");
                Manifest.VerifyResult v = Manifest.Verify(m.Report, src, null);
                Assert(v.Ok == 1 && v.Changed == 1 && v.Missing == 1 && v.Added == 1, "O" + v.Ok + " Z" + v.Changed + " B" + v.Missing + " N" + v.Added);
                foreach (string x in new[] { m.Report, same.Report, v.Report }) Fs.Delete(x);
            });
            check("Analiza zajętości", () =>
            {
                string src = root + "\\use"; Fs.Mkdir(src + "\\duzy\\x"); Fs.Mkdir(src + "\\maly");
                Fs.WriteAllBytes(src + "\\duzy\\x\\a.bin", new byte[3000]); Fs.WriteAllBytes(src + "\\maly\\b.txt", new byte[100]); Fs.WriteAllBytes(src + "\\c.txt", new byte[10]);
                Usage.Result r = Usage.Run(src, null);
                Assert(r.Files == 3 && r.Folders == 3 && r.Bytes == 3110, "F" + r.Files + " D" + r.Folders + " B" + r.Bytes);
                Assert(r.TopFolders[0].Key == "duzy" && r.TopFolders[0].Value == 3000, "Top");
                List<Dictionary<string, string>> rows = Csv.Read(r.Report);
                foreach (string s in new[] { "Podsumowanie", "Folder", "Plik", "Rozszerzenie", "Wiek" }) Assert(rows.Any(x => x["Sekcja"] == s), "Brak sekcji " + s);
                Fs.Delete(r.Report);
                Fs.Mkdir(root + "\\useEmpty"); Usage.Result e = Usage.Run(root + "\\useEmpty", null); Assert(e.Files == 0, "Pusty"); Fs.Delete(e.Report);
            });
            check("Spakuj do ZIP: długie ścieżki, polskie znaki, kontrola", () =>
            {
                string src = root + "\\pak"; string deep = src; for (int i = 0; i < 4; i++) deep += "\\Folder_" + new string('ż', 60);
                Fs.Mkdir(deep); Fs.Mkdir(src + "\\pusty");
                Touch(deep + "\\Załącznik.txt", "Zażółć gęślą jaźń"); Touch(src + "\\a.txt", "a");
                bool refused = false; try { Pack.Run(src, src + "\\x.zip", null); } catch (IOException) { refused = true; }
                Assert(refused, "ZIP wewnątrz źródła przyjęty");
                string zip = root + "\\pak.zip";
                Pack.Result r = Pack.Run(src, zip, null);
                Assert(r.Files == 2 && Fs.Exists(zip), "Files=" + r.Files);
                refused = false; try { Pack.Run(src, zip, null); } catch (IOException) { refused = true; }
                Assert(refused, "Nadpisano istniejący ZIP");
                string outDir = root + "\\pakOut"; new ZipExtractor().Extract(zip, outDir, "");
                string back = outDir + "\\pak" + deep.Substring(src.Length) + "\\Załącznik.txt";
                Assert(Fs.Exists(back) && Fs.Digest(back) == Fs.Digest(deep + "\\Załącznik.txt"), "Rozpakowany plik niezgodny");
                Assert(Fs.Exists(outDir + "\\pak\\pusty"), "Pusty folder");
            });
            check("Wiersz poleceń: kody wyjścia", () =>
            {
                string src = root + "\\cli"; Fs.Mkdir(src); Touch(src + "\\a.txt", "a"); Touch(src + "\\b.txt", "a");
                Assert(Cli.Run(new[] { "--tool", "usage", "--root", src }, false) == 0, "usage");
                Assert(Cli.Run(new[] { "--tool", "duplicates", "--root", src }, false) == 1, "duplicates: oczekiwano 1");
                Assert(Cli.Run(new[] { "--tool", "nieznane" }, false) == 2, "nieznane narzędzie");
                Assert(Cli.Run(new[] { "--tool", "usage", "--root", src + "\\brak" }, false) == 2, "brak folderu");
                Assert(Cli.Run(new[] { "--tool", "paths", "--root", src, "--prefix" }, false) == 2, "--prefix bez wartości");
                Assert(Cli.Run(new[] { "/?" }, false) == 0, "/? pokazuje pomoc");
                Assert(Pack.Label("C:\\") == "C", "etykieta katalogu głównego dysku");
            });
            check("Masowa zmiana nazw: wzorce", () =>
            {
                string src = root + "\\pat"; Fs.Mkdir(src + "\\A"); Fs.Mkdir(src + "\\B");
                Touch(src + "\\A\\beta.txt", "1"); Touch(src + "\\A\\alfa.txt", "2"); Touch(src + "\\B\\gamma.txt", "3");
                string plan;
                List<BulkRow> num = BulkRename.PreviewWith(src, true, BulkPatterns.Number(1, 3, "_"), out plan);
                Assert(num.Count == 3 && num.Any(x => x.NewName == "001_alfa.txt") && num.Any(x => x.NewName == "002_beta.txt") && num.Any(x => x.NewName == "001_gamma.txt"), "Numeracja");
                Fs.Delete(plan);
                List<BulkRow> date = BulkRename.PreviewWith(src, true, BulkPatterns.Date("yyyy-MM-dd"), out plan);
                Assert(date.All(x => System.Text.RegularExpressions.Regex.IsMatch(x.NewName, @"^\d{4}-\d{2}-\d{2}_")), "Data");
                Fs.Delete(plan);
                List<BulkRow> up = BulkRename.PreviewWith(src, false, BulkPatterns.Case(BulkPatterns.CaseMode.Upper), out plan);
                Assert(up.Count == 0 && plan == null, "Nierekurencyjnie: pliki tylko w podfolderach");
                up = BulkRename.PreviewWith(src, true, BulkPatterns.Case(BulkPatterns.CaseMode.Title), out plan);
                int done; string j = BulkRename.Execute(up, null, out done);
                Assert(done == 3 && Fs.All(src + "\\A").Any(p => p.EndsWith("\\Alfa.txt")), "Wielkość liter");
                int restored, skipped; string u = BulkRename.Undo(j, out restored, out skipped);
                Assert(restored == 3, "Cofnięcie");
                List<BulkRow> pre = BulkRename.PreviewWith(src, true, BulkPatterns.Prefix("X_"), out plan);
                Assert(pre.Count == 3 && pre.All(x => x.NewName.StartsWith("X_")), "Prefiks");
                foreach (string x in new[] { plan, j, u }) if (x != null) Fs.Delete(x);
            });
        }
    }
}
