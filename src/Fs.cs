// Dubak Tech File Tools - operacje na plikach z obsługą długich ścieżek (\\?\) przez natywne API Windows.
// Poza Windows (tylko testy deweloperskie) ścieżki "X:\..." są mapowane na katalog tymczasowy.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Win32.SafeHandles;

namespace DubakTech
{
    public static class Fs
    {
        public static readonly bool IsWin = Path.DirectorySeparatorChar == '\\';
        public static string SimRoot = Path.Combine(Path.GetTempPath(), "dubak_sim");

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CreateDirectoryW(string p, IntPtr a);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern uint GetFileAttributesW(string p);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern SafeFileHandle CreateFileW(string p, uint access, uint share, IntPtr sec, uint mode, uint flags, IntPtr template);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool MoveFileW(string a, string b);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool DeleteFileW(string p);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool RemoveDirectoryW(string p);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct FindData
        {
            public uint attrs;
            public System.Runtime.InteropServices.ComTypes.FILETIME created, accessed, written;
            public uint sizeHigh, sizeLow, res0, res1;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string name;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)] public string alt;
        }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr FindFirstFileW(string p, out FindData d);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool FindNextFileW(IntPtr h, out FindData d);
        [DllImport("kernel32.dll")] static extern bool FindClose(IntPtr h);

        static readonly IntPtr Invalid = new IntPtr(-1);
        static void Error(string p) { throw new Win32Exception(Marshal.GetLastWin32Error(), p); }

        /// <summary>Normalizuje ścieżkę absolutną (C:\... lub \\serwer\udział\...), usuwa . i .., blokuje wyjście ponad korzeń.</summary>
        public static string Full(string p)
        {
            if (string.IsNullOrEmpty(p)) throw new IOException("Pusta ścieżka.");
            p = p.Replace('/', '\\');
            if (p.StartsWith(@"\\?\UNC\")) p = @"\\" + p.Substring(8);
            else if (p.StartsWith(@"\\?\")) p = p.Substring(4);
            string prefix, rest;
            if (p.StartsWith(@"\\"))
            {
                string[] a = p.Substring(2).Split('\\');
                if (a.Length < 2) throw new IOException("Nieprawidłowa ścieżka UNC.");
                prefix = @"\\" + a[0] + "\\" + a[1];
                rest = string.Join("\\", a, 2, a.Length - 2);
            }
            else
            {
                if (p.Length < 2 || p[1] != ':') throw new IOException("Wymagana ścieżka absolutna: " + p);
                if (p.Length > 2 && p[2] != '\\') throw new IOException("Wymagana ścieżka absolutna: " + p);
                prefix = p.Substring(0, 2);
                rest = p.Length > 3 ? p.Substring(3) : "";
            }
            List<string> parts = new List<string>();
            foreach (string a in rest.Split('\\'))
            {
                if (a == "" || a == ".") continue;
                if (a == "..") { if (parts.Count == 0) throw new IOException("Niebezpieczna ścieżka."); parts.RemoveAt(parts.Count - 1); }
                else parts.Add(a);
            }
            return prefix + "\\" + string.Join("\\", parts.ToArray());
        }

        static string Long(string p)
        {
            p = Full(p);
            if (!IsWin) return Sim(p);
            return p.StartsWith(@"\\") ? @"\\?\UNC\" + p.Substring(2) : @"\\?\" + p;
        }

        static string Sim(string full)
        {
            string drive, rest;
            if (full.StartsWith(@"\\")) { drive = "UNC"; rest = full.Substring(2); }
            else { drive = full.Substring(0, 1).ToUpperInvariant(); rest = full.Length > 3 ? full.Substring(3) : ""; }
            return Path.Combine(Path.Combine(SimRoot, drive), rest.Replace('\\', '/'));
        }

        /// <summary>Ścieżka dla zwykłych API .NET (tylko krótkie ścieżki, np. Process.Start).</summary>
        public static string Plain(string p) { p = Full(p); return IsWin ? p : Sim(p); }

        public static string Parent(string p)
        {
            p = Full(p);
            string t = p.TrimEnd('\\');
            int i = t.LastIndexOf('\\');
            if (i < 0) return t;
            return t.Substring(0, i);
        }

        public static string Name(string p) { p = Full(p).TrimEnd('\\'); return p.Substring(p.LastIndexOf('\\') + 1); }

        /// <summary>Czy ścieżka child leży w parent (albo jest nią samą).</summary>
        public static bool IsInside(string child, string parent)
        {
            string c = Full(child).TrimEnd('\\'), p = Full(parent).TrimEnd('\\');
            return c.Equals(p, StringComparison.OrdinalIgnoreCase) || c.StartsWith(p + "\\", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Litera dysku lub \\serwer\udział - do sprawdzenia, czy przeniesienie jest możliwe bez kopiowania.</summary>
        public static string Volume(string p)
        {
            string f = Full(p);
            if (!f.StartsWith(@"\\")) return f.Substring(0, 2).ToUpperInvariant();
            string[] a = f.Substring(2).Split('\\');
            return (@"\\" + a[0] + "\\" + a[1]).ToUpperInvariant();
        }

        public static bool Exists(string p)
        {
            string l = Long(p);
            if (!IsWin) return File.Exists(l) || Directory.Exists(l);
            return GetFileAttributesW(l) != 0xffffffff;
        }

        public static bool IsDirectory(string p)
        {
            string l = Long(p);
            if (!IsWin)
            {
                if (Directory.Exists(l)) return true;
                if (File.Exists(l)) return false;
                throw new FileNotFoundException("Brak elementu: " + p);
            }
            uint a = GetFileAttributesW(l);
            if (a == 0xffffffff) Error(p);
            return (a & 16) != 0;
        }

        public static void Mkdir(string p)
        {
            p = Full(p);
            if (p.Length > 3) p = p.TrimEnd('\\');
            if (Exists(p)) return;
            if (!IsWin) { Directory.CreateDirectory(Long(p)); return; }
            int n = p.LastIndexOf('\\');
            if (n == 2) Mkdir(p.Substring(0, 3));
            else if (n > 2) Mkdir(p.Substring(0, n));
            if (!CreateDirectoryW(Long(p), IntPtr.Zero))
            {
                if (Marshal.GetLastWin32Error() != 183) Error(p);
            }
        }

        public static FileStream OpenRead(string p) { return Open(p, false); }
        /// <summary>Tworzy nowy plik; błąd, jeśli istnieje (CREATE_NEW).</summary>
        public static FileStream Create(string p) { return Open(p, true); }

        static FileStream Open(string p, bool write)
        {
            if (!IsWin)
            {
                string l = Long(p);
                return write ? new FileStream(l, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 65536)
                             : new FileStream(l, FileMode.Open, FileAccess.Read, FileShare.Read, 65536);
            }
            SafeFileHandle h = CreateFileW(Long(p), write ? 0x40000000U : 0x80000000U, 1, IntPtr.Zero, write ? 1U : 3U, 0x80, IntPtr.Zero);
            if (h.IsInvalid) { h.Dispose(); Error(p); }
            return new FileStream(h, write ? FileAccess.Write : FileAccess.Read, 65536, false);
        }

        public static void WriteAllBytes(string p, byte[] data)
        {
            if (Exists(p)) Delete(p);
            using (FileStream f = Create(p)) f.Write(data, 0, data.Length);
        }

        public static void Move(string a, string b)
        {
            if (!IsWin)
            {
                string la = Long(a), lb = Long(b);
                if (Directory.Exists(la)) Directory.Move(la, lb); else File.Move(la, lb);
                return;
            }
            if (!MoveFileW(Long(a), Long(b))) Error(b);
        }

        public static void Delete(string p)
        {
            if (!IsWin) { File.Delete(Long(p)); return; }
            if (!DeleteFileW(Long(p))) Error(p);
        }

        public static void DeleteTree(string p)
        {
            if (!Exists(p)) return;
            if (!IsWin) { Directory.Delete(Long(p), true); return; }
            if (!IsDirectory(p)) { Delete(p); return; }
            string[] all = All(p, false);
            for (int i = all.Length - 1; i >= 0; i--)
            {
                if (IsDirectory(all[i])) { if (!RemoveDirectoryW(Long(all[i]))) Error(all[i]); }
                else Delete(all[i]);
            }
            if (!RemoveDirectoryW(Long(p))) Error(p);
        }

        class Item { public string Name; public bool Dir; public bool Reparse; }

        static List<Item> List(string dir)
        {
            List<Item> r = new List<Item>();
            if (!IsWin)
            {
                string l = Long(dir);
                if (!Directory.Exists(l)) return r;
                List<string> names = new List<string>();
                foreach (string e in Directory.GetFileSystemEntries(l)) names.Add(Path.GetFileName(e));
                names.Sort(StringComparer.Ordinal);
                foreach (string n in names)
                {
                    Item it = new Item(); it.Name = n; it.Dir = Directory.Exists(Path.Combine(l, n)); r.Add(it);
                }
                return r;
            }
            FindData d;
            IntPtr h = FindFirstFileW(Long(Full(dir).TrimEnd('\\') + "\\*"), out d);
            if (h == Invalid)
            {
                int e = Marshal.GetLastWin32Error();
                if (e == 2 || e == 3) return r;
                Error(dir);
            }
            try
            {
                do
                {
                    if (d.name == "." || d.name == "..") continue;
                    Item it = new Item(); it.Name = d.name; it.Dir = (d.attrs & 16) != 0; it.Reparse = (d.attrs & 0x400) != 0; r.Add(it);
                } while (FindNextFileW(h, out d));
                if (Marshal.GetLastWin32Error() != 18) Error(dir);
            }
            finally { FindClose(h); }
            return r;
        }

        /// <summary>Wszystkie elementy drzewa (rekurencyjnie). Dowiązania / pliki OneDrive on-demand: błąd (rejectReparse) lub pominięcie.</summary>
        public static string[] All(string root, bool rejectReparse)
        {
            List<string> result = new List<string>();
            Walk(Full(root).TrimEnd('\\'), result, rejectReparse);
            return result.ToArray();
        }
        public static string[] All(string root) { return All(root, true); }

        static void Walk(string dir, List<string> result, bool rejectReparse)
        {
            foreach (Item it in List(dir))
            {
                string p = dir + "\\" + it.Name;
                if (it.Reparse)
                {
                    if (rejectReparse) throw new IOException("Dowiązanie lub specjalny plik OneDrive (użyj zwykłej lokalnej kopii): " + p);
                    continue;
                }
                result.Add(p);
                if (it.Dir) Walk(p, result, rejectReparse);
            }
        }

        public static string[] Zips(string root)
        {
            List<string> r = new List<string>();
            ScanZips(Full(root).TrimEnd('\\'), r);
            return r.ToArray();
        }
        static void ScanZips(string dir, List<string> r)
        {
            foreach (Item it in List(dir))
            {
                if (it.Reparse) continue;
                string p = dir + "\\" + it.Name;
                if (it.Dir) ScanZips(p, r);
                else if (it.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) r.Add(p);
            }
        }

        public static long Size(string p)
        {
            if (!IsWin) return new FileInfo(Long(p)).Length;
            FindData d; IntPtr h = FindFirstFileW(Long(p), out d);
            if (h == Invalid) Error(p);
            try { return ((long)d.sizeHigh << 32) | d.sizeLow; } finally { FindClose(h); }
        }

        public static DateTime ModifiedUtc(string p)
        {
            if (!IsWin) return File.GetLastWriteTimeUtc(Long(p));
            FindData d; IntPtr h = FindFirstFileW(Long(p), out d);
            if (h == Invalid) Error(p);
            try
            {
                long t = ((long)(uint)d.written.dwHighDateTime << 32) | (uint)d.written.dwLowDateTime;
                return DateTime.FromFileTimeUtc(t);
            }
            finally { FindClose(h); }
        }

        public static string Digest(string p)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream f = OpenRead(p))
                return BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "");
        }

        /// <summary>Kopiuje plik (nowy plik docelowy) i opcjonalnie weryfikuje SHA256.</summary>
        public static void Copy(string a, string b, bool verify)
        {
            Mkdir(Parent(b));
            using (FileStream input = OpenRead(a))
            using (FileStream output = Create(b))
                input.CopyTo(output, 65536);
            if (verify && Digest(a) != Digest(b)) throw new IOException("Kopia niezgodna z oryginałem (SHA256): " + b);
        }

        public static string ReadAllText(string p)
        {
            using (FileStream f = OpenRead(p))
            using (StreamReader r = new StreamReader(f, true))
                return r.ReadToEnd();
        }

        public static void AppendLine(string p, string line)
        {
            // Dzienniki i raporty trafiają do krótkich ścieżek w %LOCALAPPDATA%.
            string plain = Plain(p);
            File.AppendAllText(plain, line + "\r\n", new System.Text.UTF8Encoding(false));
        }
    }
}
