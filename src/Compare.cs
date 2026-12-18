// Dubak Tech File Tools - 09 Porównanie folderów (np. źródło i kopia po migracji). Tylko odczyt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DubakTech
{
    public static class FolderCompare
    {
        public sealed class Result { public int Same, Different, OnlyA, OnlyB; public string Report; }

        static Dictionary<string, TreeItem> Files(string root)
        {
            Dictionary<string, TreeItem> d = new Dictionary<string, TreeItem>(StringComparer.OrdinalIgnoreCase);
            foreach (TreeItem x in Tree.Read(root, true)) if (!x.IsDir) d[x.Relative] = x;
            return d;
        }

        /// <summary>Porównuje pliki po ścieżce względnej. hash=false: rozmiar + data (tolerancja 2 s), hash=true: rozmiar + SHA256.</summary>
        public static Result Run(string a, string b, bool hash, Action<string> progress)
        {
            if (Fs.IsInside(a, b) || Fs.IsInside(b, a)) throw new IOException("Foldery nie mogą być zagnieżdżone jeden w drugim.");
            if (progress != null) progress("Odczyt folderu A…");
            Dictionary<string, TreeItem> fa = Files(a);
            if (progress != null) progress("Odczyt folderu B…");
            Dictionary<string, TreeItem> fb = Files(b);
            List<string[]> rows = new List<string[]>();
            Result res = new Result();
            int n = 0;
            foreach (KeyValuePair<string, TreeItem> e in fa.OrderBy(k => k.Key, StringComparer.Ordinal))
            {
                TreeItem other;
                long sa = Fs.Size(e.Value.FullName); DateTime ma = Fs.ModifiedUtc(e.Value.FullName);
                if (!fb.TryGetValue(e.Key, out other))
                {
                    res.OnlyA++; rows.Add(new[] { "TYLKO_A", e.Key, sa.ToString(), "", ma.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"), "", "" });
                    continue;
                }
                long sb = Fs.Size(other.FullName); DateTime mb = Fs.ModifiedUtc(other.FullName);
                string why = "";
                if (sa != sb) why = "rozmiar";
                else if (hash) { if (Fs.Digest(e.Value.FullName) != Fs.Digest(other.FullName)) why = "SHA256"; }
                else if (Math.Abs((ma - mb).TotalSeconds) > 2) why = "data modyfikacji";
                if (why == "") res.Same++; else res.Different++;
                rows.Add(new[] { why == "" ? "IDENTYCZNY" : "ROZNY", e.Key, sa.ToString(), sb.ToString(), ma.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"), mb.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"), why });
                n++; if (progress != null && n % 50 == 0) progress("Porównano " + n.ToString("N0") + " plików");
            }
            foreach (KeyValuePair<string, TreeItem> e in fb.Where(k => !fa.ContainsKey(k.Key)).OrderBy(k => k.Key, StringComparer.Ordinal))
            {
                res.OnlyB++;
                rows.Add(new[] { "TYLKO_B", e.Key, "", Fs.Size(e.Value.FullName).ToString(), "", Fs.ModifiedUtc(e.Value.FullName).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"), "" });
            }
            string[] order = { "ROZNY", "TYLKO_A", "TYLKO_B", "IDENTYCZNY" };
            rows = rows.OrderBy(r => Array.IndexOf(order, r[0])).ToList();
            res.Report = Reports.NewPath("Folder_Compare", "csv");
            Csv.Write(res.Report, new[] { "Status", "SciezkaWzgledna", "RozmiarA", "RozmiarB", "DataA", "DataB", "Roznica" }, rows.Cast<IList<string>>());
            return res;
        }
    }
}
