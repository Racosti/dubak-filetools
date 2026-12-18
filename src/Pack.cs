// Dubak Tech File Tools - 13 Spakuj do ZIP: ZIP64, nazwy UTF-8, długie ścieżki, kontrola SHA256 po spakowaniu.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace DubakTech
{
    public static class Pack
    {
        public sealed class Result { public int Files; public long Bytes, ZipBytes; public string Zip; }

        public static string DefaultZip(string src, string destFolder)
        {
            return Fs.Full(destFolder).TrimEnd('\\') + "\\" + Label(src) + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".zip";
        }

        /// <summary>Nazwa folderu do archiwum; dla katalogu głównego dysku ("C:") sama litera, bez dwukropka.</summary>
        public static string Label(string src)
        {
            string n = Fs.Name(src).Replace(":", "").Trim();
            return n.Length == 0 ? "archiwum" : n;
        }

        static string Sha(Stream s)
        {
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(s)).Replace("-", "");
        }

        /// <summary>Pakuje folder src (z nazwą folderu jako korzeniem archiwum) do nowego pliku zip. Źródło nie jest zmieniane.</summary>
        public static Result Run(string src, string zip, Action<string> progress)
        {
            src = Fs.Full(src).TrimEnd('\\'); zip = Fs.Full(zip);
            if (!zip.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) throw new IOException("Plik wynikowy musi mieć rozszerzenie .zip.");
            if (Fs.IsInside(zip, src)) throw new IOException("Archiwum nie może powstać wewnątrz pakowanego folderu.");
            if (Fs.Exists(zip)) throw new IOException("Plik już istnieje: " + zip);
            List<TreeItem> items = Tree.Read(src, true).OrderBy(x => x.Relative, StringComparer.Ordinal).ToList();
            HashSet<string> nonEmpty = new HashSet<string>(items.Select(x => x.Parent), StringComparer.OrdinalIgnoreCase);
            string top = Label(src);
            Dictionary<string, string> hashes = new Dictionary<string, string>(StringComparer.Ordinal);
            Result r = new Result(); r.Zip = zip;
            int total = items.Count(x => !x.IsDir), n = 0;
            Fs.Mkdir(Fs.Parent(zip));
            bool ok = false;
            try
            {
                using (FileStream fs = Fs.Create(zip))
                using (ZipArchive za = new ZipArchive(fs, ZipArchiveMode.Create, false, Encoding.UTF8))
                {
                    foreach (TreeItem x in items)
                    {
                        string name = top + "/" + x.Relative.Replace('\\', '/');
                        if (x.IsDir) { if (!nonEmpty.Contains(x.FullName)) za.CreateEntry(name + "/"); continue; }
                        ZipArchiveEntry e = za.CreateEntry(name, CompressionLevel.Optimal);
                        DateTime m = Fs.ModifiedUtc(x.FullName).ToLocalTime();
                        if (m.Year < 1980) m = new DateTime(1980, 1, 1); if (m.Year > 2107) m = new DateTime(2107, 12, 31);
                        e.LastWriteTime = new DateTimeOffset(m);
                        using (SHA256 sha = SHA256.Create())
                        using (FileStream input = Fs.OpenRead(x.FullName))
                        using (Stream output = e.Open())
                        {
                            byte[] buf = new byte[81920]; int read;
                            while ((read = input.Read(buf, 0, buf.Length)) > 0) { sha.TransformBlock(buf, 0, read, null, 0); output.Write(buf, 0, read); r.Bytes += read; }
                            sha.TransformFinalBlock(buf, 0, 0);
                            hashes[name] = BitConverter.ToString(sha.Hash).Replace("-", "");
                        }
                        n++; r.Files++; if (progress != null) progress("Pakowanie " + n.ToString("N0") + " / " + total.ToString("N0"));
                    }
                }
                if (progress != null) progress("Kontrola archiwum (SHA256)…");
                int checkedFiles = 0;
                using (FileStream fs = Fs.OpenRead(zip))
                using (ZipArchive za = new ZipArchive(fs, ZipArchiveMode.Read, false, Encoding.UTF8))
                {
                    foreach (ZipArchiveEntry e in za.Entries)
                    {
                        if (e.FullName.EndsWith("/")) continue;
                        string expected;
                        if (!hashes.TryGetValue(e.FullName, out expected)) throw new IOException("Nieoczekiwany wpis w archiwum: " + e.FullName);
                        using (Stream s = e.Open()) if (Sha(s) != expected) throw new IOException("Wpis niezgodny ze źródłem (SHA256): " + e.FullName);
                        checkedFiles++;
                    }
                }
                if (checkedFiles != hashes.Count) throw new IOException("Archiwum zawiera " + checkedFiles + " z " + hashes.Count + " plików.");
                r.ZipBytes = Fs.Size(zip);
                ok = true;
            }
            finally { if (!ok) { try { if (Fs.Exists(zip)) Fs.Delete(zip); } catch (Exception) { } } }
            return r;
        }
    }
}
