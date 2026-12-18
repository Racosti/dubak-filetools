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
        }
    }
}
