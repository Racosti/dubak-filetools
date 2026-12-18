// Dubak Tech File Tools - logika narzędzi (bez UI). Port 1:1 zachowania wersji PowerShell.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace DubakTech
{
    // ---------- Raporty ----------
    public static class Reports
    {
        public static string DataRoot
        {
            get
            {
                if (!Fs.IsWin) return @"C:\Users\sim\AppData\Local\dubak.tech\FileTools";
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrEmpty(local)) local = Path.GetTempPath();
                return local.TrimEnd('\\') + "\\dubak.tech\\FileTools";
            }
        }
        public static string Root
        {
            get { string r = DataRoot + "\\Raporty"; Fs.Mkdir(r); return r; }
        }
        /// <summary>Ścieżka raportu w formacie Windows (C:\...), także w trybie testowym.</summary>
        public static string NewPath(string prefix, string ext)
        {
            string name = prefix + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + "_" + Guid.NewGuid().ToString("N").Substring(0, 4) + "." + ext;
            return Root + "\\" + name;
        }
    }

    // ---------- CSV (zgodny z Export-Csv: separator ;, cudzysłowy, UTF-8 z BOM) ----------
    public static class Csv
    {
        static string Q(string v) { return "\"" + (v ?? "").Replace("\"", "\"\"") + "\""; }
        public static string Format(IList<string> header, IEnumerable<IList<string>> rows)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(string.Join(";", header.Select(Q).ToArray())).Append("\r\n");
            foreach (IList<string> r in rows) sb.Append(string.Join(";", r.Select(Q).ToArray())).Append("\r\n");
            return sb.ToString();
        }
        public static void Write(string path, IList<string> header, IEnumerable<IList<string>> rows)
        {
            byte[] pre = Encoding.UTF8.GetPreamble();
            byte[] body = Encoding.UTF8.GetBytes(Format(header, rows));
            byte[] all = new byte[pre.Length + body.Length];
            Buffer.BlockCopy(pre, 0, all, 0, pre.Length); Buffer.BlockCopy(body, 0, all, pre.Length, body.Length);
            if (Fs.Exists(path)) Fs.Delete(path);
            Fs.WriteAllBytes(path, all);
        }
        public static List<Dictionary<string, string>> Read(string path)
        {
            string text = Fs.ReadAllText(path).TrimStart('\uFEFF');
            List<List<string>> rows = Parse(text);
            List<Dictionary<string, string>> result = new List<Dictionary<string, string>>();
            if (rows.Count == 0) return result;
            List<string> header = rows[0];
            for (int i = 1; i < rows.Count; i++)
            {
                if (rows[i].Count == 1 && rows[i][0] == "") continue;
                Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (int c = 0; c < header.Count; c++) d[header[c]] = c < rows[i].Count ? rows[i][c] : "";
                result.Add(d);
            }
            return result;
        }
        static List<List<string>> Parse(string text)
        {
            char sep = ';';
            int firstLine = text.IndexOf('\n'); string head = firstLine < 0 ? text : text.Substring(0, firstLine);
            if (head.IndexOf(';') < 0 && head.IndexOf(',') >= 0) sep = ',';
            List<List<string>> rows = new List<List<string>>();
            List<string> row = new List<string>(); StringBuilder f = new StringBuilder(); bool inQ = false;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (inQ)
                {
                    if (ch == '"') { if (i + 1 < text.Length && text[i + 1] == '"') { f.Append('"'); i++; } else inQ = false; }
                    else f.Append(ch);
                }
                else if (ch == '"') inQ = true;
                else if (ch == sep) { row.Add(f.ToString()); f.Clear(); }
                else if (ch == '\r') { }
                else if (ch == '\n') { row.Add(f.ToString()); f.Clear(); rows.Add(row); row = new List<string>(); }
                else f.Append(ch);
            }
            if (f.Length > 0 || row.Count > 0) { row.Add(f.ToString()); rows.Add(row); }
            return rows;
        }
    }

    // ---------- JSON (płaskie obiekty dla dzienników JSONL) ----------
    public static class Json
    {
        public static string Object(params object[] kv)
        {
            StringBuilder sb = new StringBuilder("{");
            for (int i = 0; i + 1 < kv.Length; i += 2)
            {
                if (i > 0) sb.Append(',');
                sb.Append(Str(Convert.ToString(kv[i], CultureInfo.InvariantCulture))).Append(':');
                object v = kv[i + 1];
                if (v == null) sb.Append("null");
                else if (v is bool) sb.Append((bool)v ? "true" : "false");
                else if (v is int || v is long) sb.Append(Convert.ToString(v, CultureInfo.InvariantCulture));
                else sb.Append(Str(Convert.ToString(v, CultureInfo.InvariantCulture)));
            }
            return sb.Append('}').ToString();
        }
        static string Str(string s)
        {
            StringBuilder sb = new StringBuilder("\"");
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default: if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4")); else sb.Append(c); break;
                }
            }
            return sb.Append('"').ToString();
        }
        /// <summary>Parsuje płaski obiekt JSON (wartości: tekst, liczby, true/false/null) do słownika tekstów.</summary>
        public static Dictionary<string, string> Parse(string json)
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int i = 0; json = json.Trim();
            if (json.Length == 0 || json[0] != '{') throw new FormatException("Nieprawidłowy wpis dziennika.");
            i = 1;
            while (i < json.Length)
            {
                Skip(json, ref i);
                if (i < json.Length && json[i] == '}') break;
                string key = ReadString(json, ref i);
                Skip(json, ref i); if (json[i] != ':') throw new FormatException("JSON"); i++; Skip(json, ref i);
                string val;
                if (json[i] == '"') val = ReadString(json, ref i);
                else { int s = i; while (i < json.Length && json[i] != ',' && json[i] != '}') i++; val = json.Substring(s, i - s).Trim(); if (val == "null") val = null; }
                d[key] = val;
                Skip(json, ref i); if (i < json.Length && json[i] == ',') i++;
            }
            return d;
        }
        static void Skip(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        static string ReadString(string s, ref int i)
        {
            if (s[i] != '"') throw new FormatException("JSON");
            i++; StringBuilder sb = new StringBuilder();
            while (s[i] != '"')
            {
                char c = s[i];
                if (c == '\\')
                {
                    char n = s[i + 1];
                    switch (n)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i + 2, 4), 16)); i += 4; break;
                        default: sb.Append(n); break;
                    }
                    i += 2;
                }
                else { sb.Append(c); i++; }
            }
            i++;
            return sb.ToString();
        }
        public static bool True(Dictionary<string, string> d, string key)
        {
            string v; return d.TryGetValue(key, out v) && v != null && v.Equals("true", StringComparison.OrdinalIgnoreCase);
        }
        public static string Get(Dictionary<string, string> d, string key) { string v; return d.TryGetValue(key, out v) ? v : null; }
        public static List<Dictionary<string, string>> ReadLines(string path)
        {
            List<Dictionary<string, string>> r = new List<Dictionary<string, string>>();
            foreach (string line in Fs.ReadAllText(path).Split('\n'))
            {
                string l = line.Trim().TrimStart('\uFEFF');
                if (l.Length > 0) r.Add(Parse(l));
            }
            return r;
        }
    }

    public sealed class TreeItem
    {
        public string FullName, Name, Parent, Relative; public bool IsDir;
    }

    public static class Tree
    {
        public static List<TreeItem> Read(string root, bool rejectReparse)
        {
            string full = Fs.Full(root); string trim = full.TrimEnd('\\');
            List<TreeItem> r = new List<TreeItem>();
            foreach (string p in Fs.All(full, rejectReparse))
            {
                TreeItem t = new TreeItem();
                t.FullName = p; t.Name = p.Substring(p.LastIndexOf('\\') + 1); t.Parent = p.Substring(0, p.LastIndexOf('\\'));
                t.IsDir = Fs.IsDirectory(p); t.Relative = p.Substring(trim.Length).TrimStart('\\');
                r.Add(t);
            }
            return r;
        }
    }

    // ---------- 01 Kontrola ścieżek SharePoint ----------
    public static class PathCheck
    {
        public sealed class Result { public int Count, Warnings, TooLong; public string Report; }
        public static Result Run(string root, string prefix)
        {
            List<string[]> rows = new List<string[]>();
            string pre = (prefix ?? "").Trim('/');
            foreach (TreeItem x in Tree.Read(root, true))
            {
                string target = (pre + "/" + x.Relative.Replace('\\', '/')).Trim('/');
                int n = target.Length;
                string status = n >= 400 ? "TOO LONG" : n >= 380 ? "WARNING" : "OK";
                rows.Add(new[] { status, x.IsDir ? "Folder" : "File", n.ToString(), x.Name, x.FullName, target });
            }
            rows.Sort((a, b) => int.Parse(b[2]).CompareTo(int.Parse(a[2])));
            Result res = new Result();
            res.Count = rows.Count; res.Warnings = rows.Count(r => r[0] == "WARNING"); res.TooLong = rows.Count(r => r[0] == "TOO LONG");
            res.Report = Reports.NewPath("SharePoint_Paths", "csv");
            Csv.Write(res.Report, new[] { "Status", "Type", "Length", "Name", "LocalPath", "TargetPath" }, rows.Cast<IList<string>>());
            return res;
        }
    }

    // ---------- 02 Zmiana nazw według planu ----------
    public static class RenamePlan
    {
        public sealed class PlanResult { public int Proposals; public string Report; }
        public static PlanResult Create(string root)
        {
            List<TreeItem> items = Tree.Read(root, true);
            HashSet<string> taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (TreeItem x in items) taken.Add(x.FullName);
            List<string[]> rows = new List<string[]>();
            foreach (TreeItem x in items.OrderBy(i => i.FullName, StringComparer.CurrentCulture))
            {
                string n = Naming.ShortName(x.Name, 100, !x.IsDir);
                if (!string.Equals(n, x.Name, StringComparison.Ordinal))
                {
                    n = Naming.UniqueReadableName(x.Name, 100, !x.IsDir, x.Parent, taken);
                    taken.Add(x.Parent + "\\" + n);
                    rows.Add(new[] { x.FullName, x.Name, n, x.IsDir ? "True" : "False", "RENAME" });
                }
            }
            PlanResult r = new PlanResult(); r.Proposals = rows.Count; r.Report = Reports.NewPath("Rename_Plan", "csv");
            Csv.Write(r.Report, new[] { "OldPath", "OldName", "NewName", "Folder", "Action" }, rows.Cast<IList<string>>());
            return r;
        }

        public sealed class Validated { public List<string[]> Rows = new List<string[]>(); } // OldPath, NewName, Target

        public static Validated Validate(string planCsv)
        {
            Validated v = new Validated();
            HashSet<string> targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Dictionary<string, string> r in Csv.Read(planCsv))
            {
                string action; if (!r.TryGetValue("Action", out action) || action != "RENAME") continue;
                string oldPath = r.ContainsKey("OldPath") ? r["OldPath"] : null, newName = r.ContainsKey("NewName") ? r["NewName"] : null;
                if (string.IsNullOrEmpty(oldPath) || !Naming.IsValidName(newName, 100)) throw new InvalidDataException("Nieprawidłowy plan lub nazwa: " + newName);
                if (!Fs.Exists(oldPath)) throw new FileNotFoundException("Brak źródła: " + oldPath);
                string target = Fs.Parent(oldPath) + "\\" + newName;
                if (!targets.Add(target) || Fs.Exists(target)) throw new IOException("Kolizja: " + target);
                v.Rows.Add(new[] { oldPath, newName, target });
            }
            if (v.Rows.Count == 0) throw new InvalidDataException("Plan nie zawiera zmian.");
            return v;
        }

        public static string Execute(Validated v, Action<string> progress)
        {
            string journal = Reports.NewPath("Rename_Execution", "jsonl");
            int n = 0;
            foreach (string[] r in v.Rows.OrderByDescending(x => x[0].Length).ToList())
            {
                bool folder = Fs.IsDirectory(r[0]);
                string hash = folder ? "" : Fs.Digest(r[0]);
                Fs.AppendLine(journal, Json.Object("Status", "INTENT", "OldPath", r[0], "NewPath", r[2], "Folder", folder, "Hash", hash));
                Fs.Move(r[0], r[2]);
                Fs.AppendLine(journal, Json.Object("Status", "DONE", "OldPath", r[0], "NewPath", r[2], "Folder", folder, "Hash", hash));
                n++; if (progress != null) progress("Zmieniono " + n + " / " + v.Rows.Count);
            }
            return journal;
        }

        public sealed class RestoreResult { public int Restored; public string Log; }
        public static List<Dictionary<string, string>> DoneRecords(string journal)
        {
            return Json.ReadLines(journal).Where(d => Json.Get(d, "Status") == "DONE").ToList();
        }
        public static RestoreResult Restore(string journal, Action<string> progress)
        {
            List<Dictionary<string, string>> rows = DoneRecords(journal);
            rows.Reverse();
            RestoreResult res = new RestoreResult(); res.Log = Reports.NewPath("Rename_Restore", "txt");
            foreach (Dictionary<string, string> r in rows)
            {
                string oldP = Json.Get(r, "OldPath"), newP = Json.Get(r, "NewPath");
                try
                {
                    if (!Fs.Exists(newP)) throw new IOException("Brak pliku/folderu pod nową nazwą.");
                    if (Fs.Exists(oldP)) throw new IOException("Oryginalna nazwa jest zajęta.");
                    if (!Json.True(r, "Folder") && Fs.Digest(newP) != Json.Get(r, "Hash")) throw new IOException("Zawartość pliku zmieniła się.");
                    Fs.Move(newP, oldP); Fs.AppendLine(res.Log, "OK | " + oldP); res.Restored++;
                    if (progress != null) progress("Przywrócono " + res.Restored + " / " + rows.Count);
                }
                catch (Exception ex)
                {
                    Fs.AppendLine(res.Log, "POMINIĘTO | " + newP + " | " + ex.Message);
                    throw new IOException("Przywracanie zatrzymane. Sprawdź " + res.Log + ". " + ex.Message);
                }
            }
            return res;
        }
    }

    // ---------- 05 Masowa zmiana nazw ----------
    public sealed class BulkRow
    {
        public string Status { get; set; }
        public string OldName { get; set; }
        public string NewName { get; set; }
        public string Folder { get; set; }
        public string OldPath, NewPath; public long Length; public long ModifiedTicks;
    }

    public static class BulkRename
    {
        public static List<BulkRow> Preview(string root, string find, string replace, bool recursive, bool caseSensitive, out string planFile)
        {
            if (string.IsNullOrEmpty(find)) throw new ArgumentException("Podaj wspólny fragment nazwy do znalezienia.");
            StringComparison cmp = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            return PreviewWith(root, recursive, (x, i, stem) => stem.IndexOf(find, cmp) < 0 ? null : Naming.LiteralReplace(stem, find, replace ?? "", caseSensitive), out planFile);
        }

        /// <summary>Podgląd zmiany nazw według dowolnej reguły: newStem(plik, pozycja w folderze alfabetycznie od 0, obecny rdzeń) → nowy rdzeń lub null (bez zmiany).</summary>
        public static List<BulkRow> PreviewWith(string root, bool recursive, Func<TreeItem, int, string, string> newStemOf, out string planFile)
        {
            if (!Fs.Exists(root) || !Fs.IsDirectory(root)) throw new DirectoryNotFoundException("Wybierz istniejący folder.");
            List<BulkRow> rows = new List<BulkRow>();
            List<TreeItem> files = Tree.Read(root, true).Where(x => !x.IsDir && (recursive || !x.Relative.Contains("\\"))).ToList();
            foreach (IGrouping<string, TreeItem> folder in files.GroupBy(x => x.Parent, StringComparer.OrdinalIgnoreCase))
            {
                int index = 0;
                foreach (TreeItem x in folder.OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase))
                {
                    string ext = Path.GetExtension(x.Name), stem = Path.GetFileNameWithoutExtension(x.Name);
                    string newStem = newStemOf(x, index++, stem);
                    if (newStem == null) continue;
                    AddRow(rows, x, newStem, ext);
                }
            }
            return Finish(rows, out planFile);
        }

        static void AddRow(List<BulkRow> rows, TreeItem x, string newStem, string ext)
        {
            {
                string newName = newStem + ext;
                if (string.Equals(newName, x.Name, StringComparison.Ordinal)) return;
                string target = x.Parent + "\\" + newName;
                string problem = "OK";
                if (string.IsNullOrWhiteSpace(newStem) || !Naming.IsValidName(newName, 255)) problem = "NIEPRAWIDŁOWA NAZWA";
                else if (Fs.Exists(target) && !string.Equals(x.FullName, target, StringComparison.OrdinalIgnoreCase)) problem = "KOLIZJA: CEL ISTNIEJE";
                BulkRow r = new BulkRow();
                r.Status = problem; r.OldName = x.Name; r.NewName = newName; r.OldPath = x.FullName; r.NewPath = target; r.Folder = x.Parent;
                r.Length = Fs.Size(x.FullName); r.ModifiedTicks = Fs.ModifiedUtc(x.FullName).Ticks;
                rows.Add(r);
            }
        }

        static List<BulkRow> Finish(List<BulkRow> rows, out string planFile)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (BulkRow r in rows)
                if (!seen.Add(r.NewPath))
                    foreach (BulkRow x in rows) if (string.Equals(x.NewPath, r.NewPath, StringComparison.OrdinalIgnoreCase)) x.Status = "KOLIZJA: POWTÓRZONY CEL";
            planFile = null;
            if (rows.Count > 0)
            {
                planFile = Reports.NewPath("BulkRename_Plan", "csv");
                Csv.Write(planFile, new[] { "Status", "OldName", "NewName", "OldPath", "NewPath", "Length", "Modified" },
                    rows.Select(r => (IList<string>)new[] { r.Status, r.OldName, r.NewName, r.OldPath, r.NewPath, r.Length.ToString(), r.ModifiedTicks.ToString() }));
            }
            return rows;
        }

        static void MoveCaseSafe(string from, string to)
        {
            if (string.Equals(from, to, StringComparison.OrdinalIgnoreCase))
            {
                string temp = Fs.Parent(from) + "\\.dubak_" + Guid.NewGuid().ToString("N");
                Fs.Move(from, temp);
                try { Fs.Move(temp, to); } catch { Fs.Move(temp, from); throw; }
            }
            else Fs.Move(from, to);
        }

        public static string Execute(List<BulkRow> plan, Action<string> progress, out int done)
        {
            string journal = Reports.NewPath("BulkRename_Journal", "jsonl");
            done = 0;
            foreach (BulkRow r in plan)
            {
                if (Fs.Size(r.OldPath) != r.Length || Fs.ModifiedUtc(r.OldPath).Ticks != r.ModifiedTicks) throw new IOException("Plik zmienił się od podglądu: " + r.OldPath);
                if (Fs.Exists(r.NewPath) && !string.Equals(r.OldPath, r.NewPath, StringComparison.OrdinalIgnoreCase)) throw new IOException("Cel już istnieje: " + r.NewPath);
                string hash = Fs.Digest(r.OldPath), id = Guid.NewGuid().ToString("N"), time = DateTime.Now.ToString("o");
                Fs.AppendLine(journal, Json.Object("Id", id, "Status", "INTENT", "OldPath", r.OldPath, "NewPath", r.NewPath, "Hash", hash, "Time", time));
                MoveCaseSafe(r.OldPath, r.NewPath);
                Fs.AppendLine(journal, Json.Object("Id", id, "Status", "DONE", "OldPath", r.OldPath, "NewPath", r.NewPath, "Hash", hash, "Time", time));
                done++; if (progress != null) progress("Zmieniono " + done + " / " + plan.Count);
            }
            return journal;
        }

        public static string Undo(string journal, out int restored, out int skipped)
        {
            List<Dictionary<string, string>> records = Json.ReadLines(journal).Where(d => Json.Get(d, "Status") == "DONE").ToList();
            if (records.Count == 0) throw new InvalidDataException("Brak potwierdzonych zmian w dzienniku. Wpisy INTENT wymagają ręcznej weryfikacji.");
            records.Reverse(); restored = 0; skipped = 0;
            string undoLog = Reports.NewPath("BulkRename_Undo", "jsonl");
            foreach (Dictionary<string, string> r in records)
            {
                string oldP = Json.Get(r, "OldPath"), newP = Json.Get(r, "NewPath");
                try
                {
                    if (!Fs.Exists(newP)) throw new IOException("Brak pliku pod nową nazwą");
                    if (Fs.Exists(oldP) && !string.Equals(newP, oldP, StringComparison.OrdinalIgnoreCase)) throw new IOException("Oryginalna nazwa jest zajęta");
                    if (Fs.Digest(newP) != Json.Get(r, "Hash")) throw new IOException("Zawartość pliku została zmieniona");
                    MoveCaseSafe(newP, oldP);
                    Fs.AppendLine(undoLog, Json.Object("Status", "RESTORED", "OldPath", oldP, "NewPath", newP)); restored++;
                }
                catch (Exception ex) { Fs.AppendLine(undoLog, Json.Object("Status", "SKIPPED", "Path", newP, "Error", ex.Message)); skipped++; }
            }
            return undoLog;
        }
    }

    // ---------- 04 Mapping dokumentów ----------
    public static class Mapping
    {
        static readonly string[,] Types = {
            {"SPA","SPA"},{"SHA","SHA"},{"APA","APA"},{"Power of Attorney","PoA"},{"PoA","PoA"},{"NDA","NDA"},
            {"Loan Agreement","Loan"},{"Lease Agreement","Lease"},{"Annex","Annex"},{"Appendix","Appendix"},
            {"Waiver","Waiver"},{"Notice","Notice"},{"Letter","Letter"},{"Invoice","Invoice"},{"Deed","Deed"},{"Certificate","Certificate"},
            {"UBO","UBO"},{"Guarantee","Guarantee"},{"Assignment","Assignment"},{"Memorandum","Memorandum"},
            {"Instruction","Instruction"},{"Report","Report"},{"Bill of Sale","Bill of Sale"},{"Agreement","Other"},
            {"Pelnomocnictwo","PoA"},{"Aneks","Annex"},{"Uchwala","Resolution"},{"Protokol","Minutes"},
            {"Faktura","Invoice"},{"Umowa","Other"},{"Procuration","PoA"},{"Mandat","PoA"},
            {"Contrat","Other"},{"Convention","Other"},{"Avenant","Annex"},{"Resolution","Resolution"},
            {"Deliberation","Resolution"},{"Proces-Verbal","Minutes"},{"Renonciation","Waiver"},{"Notification","Notice"},
            {"Courrier","Letter"},{"Lettre","Letter"},{"Facture","Invoice"},{"Acte","Deed"},
            {"Certificat","Certificate"},{"Attestation","Certificate"},{"Garantie","Guarantee"},{"Cession","Assignment"},
            {"Rapport","Report"},{"Compromis","Other"},{"Statuts","Other"},{"Reglement","Other"} };
        static readonly string[,] Categories = {
            {"SPA","Umowy"},{"SHA","Umowy"},{"APA","Umowy"},{"Loan","Umowy"},{"Lease","Umowy"},{"Agreement","Umowy"},
            {"Umowa","Umowy"},{"Contrat","Umowy"},{"Convention","Umowy"},{"Compromis","Umowy"},{"Promesse","Umowy"},
            {"Annex","Umowy"},{"Aneks","Umowy"},{"Appendix","Umowy"},{"Avenant","Umowy"},{"CIA","Umowy"},
            {"PoA","Pelnomocnictwa"},{"Pelnomoc","Pelnomocnictwa"},{"Power of At","Pelnomocnictwa"},{"Procuration","Pelnomocnictwa"},{"Mandat","Pelnomocnictwa"},
            {"Uchwala","Dokumenty korporacyjne"},{"Resolution","Dokumenty korporacyjne"},{"Deliberation","Dokumenty korporacyjne"},{"Protokol","Dokumenty korporacyjne"},
            {"Minutes","Dokumenty korporacyjne"},{"Proces-Verbal","Dokumenty korporacyjne"},{"Corporate","Dokumenty korporacyjne"},{"Deed","Dokumenty korporacyjne"},
            {"Acte","Dokumenty korporacyjne"},{"Statuts","Dokumenty korporacyjne"},{"Reglement","Dokumenty korporacyjne"},
            {"Notice","Korespondencja"},{"Letter","Korespondencja"},{"Email","Korespondencja"},{"Notification","Korespondencja"},
            {"Courrier","Korespondencja"},{"Lettre","Korespondencja"},{"Invoice","Faktury"},{"Faktura","Faktury"},{"Facture","Faktury"} };
        static readonly string[] Tags = { "Notarial", "Notarie", "Corporate", "Corporatif", "Closing", "Cloture", "Conditional", "Conditionnel", "Unconditional", "Signed", "Podpisan", "Draft", "Final" };

        static string Lookup(string[,] table, string text, string fallback)
        {
            string lower = Naming.NormalizeCompare(text);
            for (int i = 0; i < table.GetLength(0); i++) if (lower.Contains(Naming.NormalizeCompare(table[i, 0]))) return table[i, 1];
            return fallback;
        }
        static string Found(IEnumerable<string> keys, string text, string sep)
        {
            string lower = Naming.NormalizeCompare(text);
            List<string> f = new List<string>();
            foreach (string k in keys) if (lower.Contains(Naming.NormalizeCompare(k)) && !f.Contains(k)) f.Add(k);
            return string.Join(sep, f.ToArray());
        }

        public static string PartiesFile { get { return Reports.DataRoot + "\\strony.txt"; } }
        public static List<string> Parties()
        {
            List<string> r = new List<string>();
            if (Fs.Exists(PartiesFile)) foreach (string l in Fs.ReadAllText(PartiesFile).Split('\n')) { string t = l.Trim().TrimStart('\uFEFF'); if (t.Length > 0) r.Add(t); }
            return r;
        }

        public sealed class Result { public int Files; public string Report; }
        public static Result Run(string root, string prefix)
        {
            List<string> parties = Parties();
            Regex docs = new Regex(@"\.(pdf|docx?|xlsx?|pptx?)$", RegexOptions.IgnoreCase);
            List<IList<string>> rows = new List<IList<string>>();
            foreach (TreeItem f in Tree.Read(root, true))
            {
                if (f.IsDir || !docs.IsMatch(f.Name)) continue;
                string b = Path.GetFileNameWithoutExtension(f.Name);
                string rel = f.Relative.Replace('\\', '/');
                DateTime modified = Fs.ModifiedUtc(f.FullName);
                Match y = Regex.Match(b, @"(19|20)\d{2}");
                string year = y.Success ? y.Value : modified.Year.ToString();
                rows.Add(new[] {
                    f.Name, (prefix ?? "").TrimEnd('/') + "/" + rel, Lookup(Categories, b + " " + f.Parent, "Inne"), Lookup(Types, b, "Other"),
                    year, modified.ToString("yyyy-MM-dd"), Found(parties, b + " " + f.Parent, ", "), "Local", Found(Tags, b + " " + f.Parent, ";"), "Indexed", "", f.FullName });
            }
            Result r = new Result(); r.Files = rows.Count; r.Report = Reports.NewPath("Local_Document_Mapping", "csv");
            Csv.Write(r.Report, new[] { "FileName", "FullPath", "Kategoria", "TypDokumentu", "Rok", "DataDokumentu", "KontrahentStrona", "Status", "Tagi", "Action", "ErrorMessage", "LocalPath" }, rows);
            return r;
        }
    }

    // ---------- 06 Skrócona kopia ----------
    public sealed class CopyRow
    {
        public string Original { get; set; }
        public string Result { get; set; }
        public bool Folder; public bool Changed; public string Action;
    }

    public sealed class ShortCopyPlan { public bool NeedsFlatten; public bool Flatten; public List<CopyRow> Rows = new List<CopyRow>(); }

    public static class ShortCopy
    {
        public static ShortCopyPlan Plan(string src, string outDir, List<TreeItem> items, bool allowFlat)
        {
            if (outDir.Length > 100) throw new IOException("Wybierz krótszą lokalizację wynikową (do 100 znaków).");
            string files = outDir + "\\Pliki";
            Dictionary<string, string> mapping = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            mapping[src] = files;
            HashSet<string> targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ShortCopyPlan plan = new ShortCopyPlan();
            Dictionary<string, int> tail = null; int selected = 0;
            foreach (int readable in new[] { 24, 20, 16, 12 })
            {
                tail = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (TreeItem x in items.OrderByDescending(i => i.FullName.Length).ToList())
                {
                    int ownMin = Naming.MinNameLength(x.Name, !x.IsDir, readable);
                    if (ownMin > 100) throw new IOException("Rozszerzenie jest zbyt długie: " + x.Name);
                    int childTail = 0;
                    if (x.IsDir && tail.ContainsKey(x.FullName)) childTail = tail[x.FullName];
                    int need = 1 + ownMin + childTail; string parent = x.Parent.TrimEnd('\\');
                    if (!tail.ContainsKey(parent) || tail[parent] < need) tail[parent] = need;
                }
                if (!tail.ContainsKey(src) || files.Length + tail[src] <= 235) { selected = readable; break; }
            }
            if (selected == 0)
            {
                if (!allowFlat) { plan.NeedsFlatten = true; return plan; }
                plan.Flatten = true;
            }
            foreach (TreeItem x in items.OrderBy(i => i.FullName.Length).ThenBy(i => i.FullName, StringComparer.CurrentCulture).ToList())
            {
                CopyRow row = new CopyRow(); row.Original = x.FullName;
                if (plan.Flatten)
                {
                    if (x.IsDir) { row.Result = ""; row.Folder = true; row.Changed = true; row.Action = "FOLDER_IN_MAPPING_ONLY"; plan.Rows.Add(row); continue; }
                    int maxF = Math.Min(100, 235 - files.Length - 1);
                    string nameF = Naming.UniqueReadableName(x.Name, maxF, true, files, targets); string targetF = files + "\\" + nameF;
                    if (!targets.Add(targetF)) throw new IOException("Konflikt nazw po skróceniu: " + targetF);
                    if (targetF.Length > 235 || nameF.Length > 100) throw new IOException("Błąd walidacji długości.");
                    row.Result = targetF; row.Changed = true; row.Action = "COPY_FLAT"; plan.Rows.Add(row); continue;
                }
                string parent = x.Parent.TrimEnd('\\');
                if (!mapping.ContainsKey(parent)) throw new IOException("Brak mapowania folderu nadrzędnego: " + parent);
                string newParent = mapping[parent];
                int reserve = (x.IsDir && tail.ContainsKey(x.FullName)) ? tail[x.FullName] : 0;
                int max = Math.Min(100, 235 - newParent.Length - 1 - reserve);
                string name = Naming.UniqueReadableName(x.Name, max, !x.IsDir, newParent, targets);
                string target = newParent + "\\" + name;
                if (name.Length > 100 || target.Length > 235) throw new IOException("Błąd walidacji długości: " + target);
                if (!targets.Add(target)) throw new IOException("Konflikt nazw po skróceniu: " + target);
                if (x.IsDir) mapping[x.FullName] = target;
                row.Result = target; row.Folder = x.IsDir; row.Changed = !string.Equals(x.Name, name, StringComparison.Ordinal); row.Action = "COPY";
                plan.Rows.Add(row);
            }
            return plan;
        }

        public static void Execute(ShortCopyPlan plan, string outDir, Action<string> progress)
        {
            Fs.Mkdir(outDir); Fs.Mkdir(outDir + "\\Pliki");
            Csv.Write(outDir + "\\mapowanie.csv", new[] { "Original", "Result", "Folder", "Changed", "OriginalLength", "ResultLength", "Action" },
                plan.Rows.Select(r => (IList<string>)new[] { r.Original, r.Result, r.Folder ? "True" : "False", r.Changed ? "True" : "False", r.Original.Length.ToString(), (r.Result ?? "").Length.ToString(), r.Action }));
            int n = 0;
            foreach (CopyRow r in plan.Rows)
            {
                if (r.Action == "FOLDER_IN_MAPPING_ONLY") continue;
                if (r.Folder) Fs.Mkdir(r.Result); else Fs.Copy(r.Original, r.Result, true);
                n++; if (progress != null) progress("Kopiowanie i kontrola SHA256: " + n + " / " + plan.Rows.Count);
            }
        }
    }
}
