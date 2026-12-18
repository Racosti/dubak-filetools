// Dubak Tech File Tools - 12 Analiza zajętości: foldery, największe pliki, rozszerzenia, wiek. Tylko odczyt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace DubakTech
{
    public static class Usage
    {
        public sealed class Result { public int Files, Folders; public long Bytes; public DateTime Oldest, Newest; public string Report; public List<KeyValuePair<string, long>> TopFolders; }

        public static string Human(long b)
        {
            string[] u = { "B", "KB", "MB", "GB", "TB" };
            double v = b; int i = 0;
            while (v >= 1024 && i < u.Length - 1) { v /= 1024; i++; }
            return (i == 0 ? v.ToString("0") : v.ToString("0.0", CultureInfo.GetCultureInfo("pl-PL"))) + " " + u[i];
        }

        static string Share(long part, long total) { return total == 0 ? "0%" : (100.0 * part / total).ToString("0.0", CultureInfo.GetCultureInfo("pl-PL")) + "%"; }

        public static Result Run(string root, Action<string> progress)
        {
            if (progress != null) progress("Odczyt struktury…");
            List<TreeItem> items = Tree.Read(root, true);
            Result r = new Result(); r.Oldest = DateTime.MaxValue; r.Newest = DateTime.MinValue;
            Dictionary<string, long[]> top = new Dictionary<string, long[]>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, long[]> ext = new Dictionary<string, long[]>(StringComparer.OrdinalIgnoreCase);
            string[] ages = { "< 1 rok", "1-3 lata", "3-5 lat", "5-10 lat", "> 10 lat" };
            long[,] age = new long[ages.Length, 2];
            List<Tuple<string, long>> files = new List<Tuple<string, long>>();
            DateTime now = DateTime.UtcNow;
            int n = 0;
            foreach (TreeItem x in items)
            {
                if (x.IsDir) { r.Folders++; continue; }
                long size = Fs.Size(x.FullName); DateTime m = Fs.ModifiedUtc(x.FullName);
                r.Files++; r.Bytes += size;
                if (m < r.Oldest) r.Oldest = m; if (m > r.Newest) r.Newest = m;
                int slash = x.Relative.IndexOf('\\');
                string first = slash < 0 ? "(pliki w folderze głównym)" : x.Relative.Substring(0, slash);
                long[] t; if (!top.TryGetValue(first, out t)) { t = new long[2]; top[first] = t; } t[0]++; t[1] += size;
                string e = Path.GetExtension(x.Name).ToLowerInvariant(); if (e.Length == 0) e = "(bez rozszerzenia)";
                if (!ext.TryGetValue(e, out t)) { t = new long[2]; ext[e] = t; } t[0]++; t[1] += size;
                double years = (now - m).TotalDays / 365.25;
                int ai = years < 1 ? 0 : years < 3 ? 1 : years < 5 ? 2 : years < 10 ? 3 : 4;
                age[ai, 0]++; age[ai, 1] += size;
                files.Add(Tuple.Create(x.FullName, size));
                n++; if (progress != null && n % 200 == 0) progress("Pliki: " + n.ToString("N0"));
            }
            if (r.Files == 0) { r.Oldest = DateTime.MinValue; r.Newest = DateTime.MinValue; }
            List<IList<string>> rows = new List<IList<string>>();
            rows.Add(new[] { "Podsumowanie", Fs.Full(root), r.Files.ToString(), r.Bytes.ToString(), Human(r.Bytes), "100%" });
            r.TopFolders = top.OrderByDescending(k => k.Value[1]).Select(k => new KeyValuePair<string, long>(k.Key, k.Value[1])).ToList();
            foreach (KeyValuePair<string, long[]> k in top.OrderByDescending(k => k.Value[1])) rows.Add(new[] { "Folder", k.Key, k.Value[0].ToString(), k.Value[1].ToString(), Human(k.Value[1]), Share(k.Value[1], r.Bytes) });
            foreach (Tuple<string, long> f in files.OrderByDescending(f => f.Item2).Take(50)) rows.Add(new[] { "Plik", f.Item1, "1", f.Item2.ToString(), Human(f.Item2), Share(f.Item2, r.Bytes) });
            foreach (KeyValuePair<string, long[]> k in ext.OrderByDescending(k => k.Value[1])) rows.Add(new[] { "Rozszerzenie", k.Key, k.Value[0].ToString(), k.Value[1].ToString(), Human(k.Value[1]), Share(k.Value[1], r.Bytes) });
            for (int i = 0; i < ages.Length; i++) rows.Add(new[] { "Wiek", ages[i], age[i, 0].ToString(), age[i, 1].ToString(), Human(age[i, 1]), Share(age[i, 1], r.Bytes) });
            r.Report = Reports.NewPath("Disk_Usage", "csv");
            Csv.Write(r.Report, new[] { "Sekcja", "Nazwa", "Pliki", "Bajty", "Rozmiar", "Udzial" }, rows);
            return r;
        }
    }
}
