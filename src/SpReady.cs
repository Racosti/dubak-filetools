// Dubak Tech File Tools - 10 Gotowość SharePoint / OneDrive: nazwy, znaki, limity. Raport + plan poprawek dla narzędzia 02.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace DubakTech
{
    public static class SpReady
    {
        public sealed class Result { public int Items, Problems, Fixable; public string Report, Plan; }

        public const long MaxFileBytes = 250L * 1024 * 1024 * 1024;
        static readonly char[] Bad = "\"*:<>?/\\|".ToCharArray();
        static readonly Regex Reserved = new Regex(@"^(?i:CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])(?:\.|$)");
        static readonly string[] SystemNames = { "desktop.ini", ".lock", "thumbs.db", ".ds_store" };

        /// <summary>Lista problemów nazwy (puste = nazwa w porządku). Każdy problem: kod, czy da się poprawić zmianą nazwy.</summary>
        public static List<KeyValuePair<string, bool>> Problems(string name)
        {
            List<KeyValuePair<string, bool>> p = new List<KeyValuePair<string, bool>>();
            if (SystemNames.Contains(name.ToLowerInvariant())) { p.Add(new KeyValuePair<string, bool>("PLIK SYSTEMOWY (nie migruj)", false)); return p; }
            if (name.StartsWith("~$")) { p.Add(new KeyValuePair<string, bool>("PLIK TYMCZASOWY OFFICE (nie migruj)", false)); return p; }
            if (name.IndexOfAny(Bad) >= 0 || name.Any(c => c < 32)) p.Add(new KeyValuePair<string, bool>("NIEDOZWOLONE ZNAKI", true));
            if (name.StartsWith(" ") || name.EndsWith(" ")) p.Add(new KeyValuePair<string, bool>("SPACJA NA POCZATKU/KONCU", true));
            if (name.EndsWith(".")) p.Add(new KeyValuePair<string, bool>("KROPKA NA KONCU", true));
            if (Reserved.IsMatch(name.Trim())) p.Add(new KeyValuePair<string, bool>("NAZWA ZASTRZEZONA", true));
            if (name.IndexOf("_vti_", StringComparison.OrdinalIgnoreCase) >= 0) p.Add(new KeyValuePair<string, bool>("_vti_ W NAZWIE", true));
            if (name.Length > 255) p.Add(new KeyValuePair<string, bool>("NAZWA > 255 ZNAKOW", true));
            return p;
        }

        /// <summary>Poprawiona nazwa: znaki → _, bez spacji/kropek na brzegach, bez nazw zastrzeżonych, do 100 znaków.</summary>
        public static string FixName(string name, bool file)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in name) sb.Append(Array.IndexOf(Bad, c) >= 0 || c < 32 ? '_' : c);
            string n = Regex.Replace(sb.ToString(), "_vti_", "_vti-", RegexOptions.IgnoreCase);
            string ext = file ? Path.GetExtension(n.Trim()) : "";
            if (ext.Trim('.').Length == 0 || ext.Contains(" ")) ext = "";
            string stem = n.Trim();
            if (ext.Length > 0) stem = stem.Substring(0, stem.Length - ext.Length);
            stem = stem.Trim().TrimEnd('.', ' ');
            if (stem.Length == 0) stem = "_";
            n = stem + ext;
            if (Reserved.IsMatch(n)) n = stem + "_" + ext;
            if (n.Length > 100) { try { n = Naming.ShortName(n, 100, file); } catch (ArgumentException) { n = stem.Substring(0, Math.Max(1, 100 - ext.Length)).TrimEnd('.', ' ') + ext; } }
            return n;
        }

        static string Unique(string parent, string name, bool file, HashSet<string> taken)
        {
            if (!taken.Contains(parent + "\\" + name)) return name;
            string ext = file ? Path.GetExtension(name) : "";
            string stem = name.Substring(0, name.Length - ext.Length);
            for (int i = 2; i < 100000; i++)
            {
                string suffix = " (" + i + ")";
                string s = stem.Length + suffix.Length + ext.Length > 100 ? stem.Substring(0, 100 - suffix.Length - ext.Length).TrimEnd('.', ' ') : stem;
                string c = s + suffix + ext;
                if (!taken.Contains(parent + "\\" + c)) return c;
            }
            throw new InvalidOperationException("Za dużo kolizji nazw w " + parent);
        }

        public static Result Run(string root, string prefix)
        {
            List<TreeItem> items = Tree.Read(root, true);
            HashSet<string> taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (TreeItem x in items) taken.Add(x.FullName);
            HashSet<string> nonEmpty = new HashSet<string>(items.Select(x => x.Parent), StringComparer.OrdinalIgnoreCase);
            string pre = (prefix ?? "").Trim('/');
            List<string[]> report = new List<string[]>(), plan = new List<string[]>();
            Result res = new Result(); res.Items = items.Count;
            foreach (TreeItem x in items.OrderBy(i => i.FullName, StringComparer.Ordinal))
            {
                List<KeyValuePair<string, bool>> probs = Problems(x.Name);
                string target = (pre + "/" + x.Relative.Replace('\\', '/')).Trim('/');
                if (target.Length >= 400) probs.Add(new KeyValuePair<string, bool>("SCIEZKA >= 400 ZNAKOW (narzedzie 02 lub 06)", false));
                if (!x.IsDir && Fs.Size(x.FullName) > MaxFileBytes) probs.Add(new KeyValuePair<string, bool>("PLIK > 250 GB", false));
                if (x.IsDir && !nonEmpty.Contains(x.FullName)) probs.Add(new KeyValuePair<string, bool>("PUSTY FOLDER (informacja)", false));
                if (probs.Count == 0) continue;
                string proposal = "";
                if (probs.Any(p => p.Value))
                {
                    proposal = Unique(x.Parent, FixName(x.Name, !x.IsDir), !x.IsDir, taken);
                    taken.Add(x.Parent + "\\" + proposal);
                    plan.Add(new[] { x.FullName, x.Name, proposal, x.IsDir ? "True" : "False", "RENAME" });
                    res.Fixable++;
                }
                res.Problems++;
                report.Add(new[] { string.Join(" | ", probs.Select(p => p.Key).ToArray()), x.IsDir ? "Folder" : "File", x.Name, proposal, x.FullName });
            }
            res.Report = Reports.NewPath("SharePoint_Readiness", "csv");
            Csv.Write(res.Report, new[] { "Problem", "Type", "Name", "Proposal", "LocalPath" }, report.Cast<IList<string>>());
            if (plan.Count > 0)
            {
                res.Plan = Reports.NewPath("Rename_Plan_SharePoint", "csv");
                Csv.Write(res.Plan, new[] { "OldPath", "OldName", "NewName", "Folder", "Action" }, plan.Cast<IList<string>>());
            }
            return res;
        }
    }
}
