// Dubak Tech File Tools - 11 Manifest integralności: odcisk folderu (SHA256) i późniejsza weryfikacja.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DubakTech
{
    public static class Manifest
    {
        public sealed class Result { public int Files; public long Bytes; public string Report; }
        public sealed class VerifyResult { public int Ok, Changed, Missing, Added; public string Report; }

        public static Result Create(string root, Action<string> progress)
        {
            List<TreeItem> files = Tree.Read(root, true).Where(x => !x.IsDir).OrderBy(x => x.Relative, StringComparer.Ordinal).ToList();
            List<IList<string>> rows = new List<IList<string>>();
            Result r = new Result();
            int n = 0;
            foreach (TreeItem f in files)
            {
                long size = Fs.Size(f.FullName);
                rows.Add(new[] { f.Relative, size.ToString(), Fs.ModifiedUtc(f.FullName).ToString("yyyy-MM-ddTHH:mm:ssZ"), Fs.Digest(f.FullName) });
                r.Bytes += size;
                n++; if (progress != null) progress("SHA256 " + n.ToString("N0") + " / " + files.Count.ToString("N0"));
            }
            r.Files = rows.Count;
            string label = new string(Fs.Name(root).Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
            if (label.Length > 40) label = label.Substring(0, 40);
            r.Report = Reports.NewPath("Manifest_" + label, "csv");
            Csv.Write(r.Report, new[] { "SciezkaWzgledna", "Rozmiar", "ZmodyfikowanoUTC", "SHA256" }, rows);
            return r;
        }

        public static VerifyResult Verify(string manifestCsv, string root, Action<string> progress)
        {
            List<Dictionary<string, string>> expected = Csv.Read(manifestCsv);
            if (expected.Count > 0 && (!expected[0].ContainsKey("SciezkaWzgledna") || !expected[0].ContainsKey("Rozmiar") || !expected[0].ContainsKey("SHA256")))
                throw new InvalidDataException("To nie jest manifest DUBAK FileTools (brak kolumn SciezkaWzgledna / Rozmiar / SHA256).");
            Dictionary<string, TreeItem> actual = new Dictionary<string, TreeItem>(StringComparer.OrdinalIgnoreCase);
            foreach (TreeItem x in Tree.Read(root, true)) if (!x.IsDir) actual[x.Relative] = x;
            VerifyResult v = new VerifyResult();
            List<string[]> rows = new List<string[]>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int n = 0;
            foreach (Dictionary<string, string> e in expected)
            {
                string rel = e["SciezkaWzgledna"]; seen.Add(rel);
                TreeItem f;
                if (!actual.TryGetValue(rel, out f)) { v.Missing++; rows.Add(new[] { "BRAK", rel, e["SHA256"], "" }); continue; }
                string h = Fs.Size(f.FullName).ToString() == e["Rozmiar"] ? Fs.Digest(f.FullName) : "(inny rozmiar)";
                if (h == e["SHA256"]) { v.Ok++; rows.Add(new[] { "OK", rel, e["SHA256"], h }); }
                else { v.Changed++; rows.Add(new[] { "ZMIENIONY", rel, e["SHA256"], h }); }
                n++; if (progress != null) progress("Sprawdzono " + n.ToString("N0") + " / " + expected.Count.ToString("N0"));
            }
            foreach (KeyValuePair<string, TreeItem> a in actual.Where(k => !seen.Contains(k.Key)).OrderBy(k => k.Key, StringComparer.Ordinal))
            {
                v.Added++; rows.Add(new[] { "NOWY", a.Key, "", "" });
            }
            string[] order = { "ZMIENIONY", "BRAK", "NOWY", "OK" };
            v.Report = Reports.NewPath("Manifest_Verify", "csv");
            Csv.Write(v.Report, new[] { "Status", "SciezkaWzgledna", "SHA256Manifest", "SHA256Teraz" }, rows.OrderBy(r => Array.IndexOf(order, r[0])).Cast<IList<string>>());
            return v;
        }
    }
}
