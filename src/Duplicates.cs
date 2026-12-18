// Dubak Tech File Tools - 08 Duplikaty: wykrywanie po rozmiarze i SHA256, kwarantanna z dziennikiem i cofaniem.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DubakTech
{
    public sealed class DupRow
    {
        public int Group { get; set; }
        public string Hash { get; set; }
        public string Path { get; set; }
        public long Size { get; set; }
        public bool Keep { get; set; }
        public DateTime Modified { get; set; }
        public string Status { get { return Keep ? "ZOSTAJE" : "DUPLIKAT"; } }
        public string SizeText { get { return Usage.Human(Size); } }
    }

    public static class Duplicates
    {
        public sealed class Result { public int Groups, Files; public long Wasted; public string Report; public List<DupRow> Rows; }

        /// <summary>Szuka identycznych plików (rozmiar, potem SHA256). Pliki puste są pomijane. Tylko odczyt.</summary>
        public static Result Scan(string root, Action<string> progress)
        {
            List<TreeItem> files = Tree.Read(root, true).Where(x => !x.IsDir).ToList();
            Dictionary<long, List<TreeItem>> bySize = new Dictionary<long, List<TreeItem>>();
            foreach (TreeItem f in files)
            {
                long s = Fs.Size(f.FullName);
                if (s == 0) continue;
                List<TreeItem> l; if (!bySize.TryGetValue(s, out l)) { l = new List<TreeItem>(); bySize[s] = l; }
                l.Add(f);
            }
            List<KeyValuePair<long, List<TreeItem>>> candidates = bySize.Where(k => k.Value.Count > 1).ToList();
            int total = candidates.Sum(k => k.Value.Count), done = 0;
            List<DupRow> rows = new List<DupRow>();
            int group = 0;
            foreach (KeyValuePair<long, List<TreeItem>> c in candidates.OrderByDescending(k => k.Key))
            {
                Dictionary<string, List<DupRow>> byHash = new Dictionary<string, List<DupRow>>();
                foreach (TreeItem f in c.Value)
                {
                    DupRow r = new DupRow(); r.Path = f.FullName; r.Size = c.Key; r.Modified = Fs.ModifiedUtc(f.FullName); r.Hash = Fs.Digest(f.FullName);
                    List<DupRow> l; if (!byHash.TryGetValue(r.Hash, out l)) { l = new List<DupRow>(); byHash[r.Hash] = l; }
                    l.Add(r);
                    done++; if (progress != null) progress("SHA256 " + done.ToString("N0") + " / " + total.ToString("N0"));
                }
                foreach (List<DupRow> same in byHash.Values.Where(l => l.Count > 1))
                {
                    group++;
                    List<DupRow> ordered = same.OrderBy(x => x.Modified).ThenBy(x => x.Path.Length).ThenBy(x => x.Path, StringComparer.Ordinal).ToList();
                    for (int i = 0; i < ordered.Count; i++) { ordered[i].Group = group; ordered[i].Keep = i == 0; rows.Add(ordered[i]); }
                }
            }
            Result res = new Result();
            res.Rows = rows; res.Groups = group; res.Files = rows.Count; res.Wasted = rows.Where(r => !r.Keep).Sum(r => r.Size);
            res.Report = Reports.NewPath("Duplicates", "csv");
            Csv.Write(res.Report, new[] { "Grupa", "Status", "SHA256", "Rozmiar", "Zmodyfikowano", "Sciezka" },
                rows.Select(r => (IList<string>)new[] { r.Group.ToString(), r.Status, r.Hash, r.Size.ToString(), r.Modified.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), r.Path }));
            return res;
        }

        /// <summary>Przenosi duplikaty (Keep=false) do folderu kwarantanny z zachowaniem struktury. Nic nie usuwa.</summary>
        public static string Quarantine(List<DupRow> rows, string root, string quarantine, Action<string> progress)
        {
            return Quarantine(rows, root, quarantine, Reports.NewPath("Duplicates_Quarantine", "jsonl"), progress);
        }

        /// <summary>Jak wyżej, ale z dziennikiem o ścieżce wybranej wcześniej (UI zna ją także wtedy, gdy przenoszenie przerwie się w połowie).</summary>
        public static string Quarantine(List<DupRow> rows, string root, string quarantine, string journal, Action<string> progress)
        {
            string r = Fs.Full(root).TrimEnd('\\'), q = Fs.Full(quarantine).TrimEnd('\\');
            if (Fs.IsInside(q, r)) throw new IOException("Folder kwarantanny musi być poza folderem źródłowym.");
            if (r.StartsWith(q + "\\", StringComparison.OrdinalIgnoreCase)) throw new IOException("Folder źródłowy nie może leżeć w folderze kwarantanny.");
            if (Fs.Volume(q) != Fs.Volume(r)) throw new IOException("Kwarantanna musi być na tym samym dysku co dane (przeniesienie bez kopiowania).");
            List<DupRow> move = rows.Where(x => !x.Keep).ToList();
            if (move.Count == 0) throw new InvalidDataException("Brak duplikatów do przeniesienia.");
            int n = 0;
            foreach (DupRow d in move)
            {
                string src = Fs.Full(d.Path);
                if (!Fs.IsInside(src, r)) throw new IOException("Plik spoza folderu źródłowego: " + src);
                if (!Fs.Exists(src)) throw new FileNotFoundException("Plik zniknął od skanowania: " + src);
                if (Fs.Digest(src) != d.Hash) throw new IOException("Plik zmienił się od skanowania: " + src);
                string target = q + src.Substring(r.Length);
                if (Fs.Exists(target)) throw new IOException("W kwarantannie już jest: " + target);
                Fs.Mkdir(Fs.Parent(target));
                string id = Guid.NewGuid().ToString("N");
                Fs.AppendLine(journal, Json.Object("Id", id, "Status", "INTENT", "OldPath", src, "NewPath", target, "Hash", d.Hash));
                Fs.Move(src, target);
                Fs.AppendLine(journal, Json.Object("Id", id, "Status", "DONE", "OldPath", src, "NewPath", target, "Hash", d.Hash));
                n++; if (progress != null) progress("Przeniesiono " + n + " / " + move.Count);
            }
            return journal;
        }

        /// <summary>Przywraca pliki z kwarantanny według dziennika, jeśli ich zawartość się nie zmieniła.</summary>
        public static string Undo(string journal, out int restored, out int skipped)
        {
            List<Dictionary<string, string>> records = Json.ReadLines(journal).Where(d => Json.Get(d, "Status") == "DONE").ToList();
            if (records.Count == 0) throw new InvalidDataException("Brak potwierdzonych przeniesień w dzienniku.");
            records.Reverse(); restored = 0; skipped = 0;
            string log = Reports.NewPath("Duplicates_Undo", "jsonl");
            foreach (Dictionary<string, string> rec in records)
            {
                string oldP = Json.Get(rec, "OldPath"), newP = Json.Get(rec, "NewPath");
                try
                {
                    if (!Fs.Exists(newP)) throw new IOException("Brak pliku w kwarantannie");
                    if (Fs.Exists(oldP)) throw new IOException("Oryginalne miejsce jest zajęte");
                    if (Fs.Digest(newP) != Json.Get(rec, "Hash")) throw new IOException("Zawartość pliku została zmieniona");
                    Fs.Mkdir(Fs.Parent(oldP));
                    Fs.Move(newP, oldP);
                    Fs.AppendLine(log, Json.Object("Status", "RESTORED", "OldPath", oldP, "NewPath", newP)); restored++;
                }
                catch (Exception ex) { Fs.AppendLine(log, Json.Object("Status", "SKIPPED", "Path", newP, "Error", ex.Message)); skipped++; }
            }
            return log;
        }
    }
}
