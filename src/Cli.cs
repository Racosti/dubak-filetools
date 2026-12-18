// Dubak Tech File Tools - tryb wiersza poleceń dla narzędzi raportujących (bez zmian w plikach źródłowych).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace DubakTech
{
    public static class Cli
    {
        [DllImport("kernel32.dll")] static extern bool AttachConsole(int pid);

        public const string HelpText =
@"DUBAK FileTools - tryb wiersza poleceń (tylko narzędzia raportujące, nic nie zmieniają w danych)

  DUBAK-FileTools.exe --tool <narzędzie> [opcje]

  paths            --root <folder> [--prefix ""sites/X/Shared Documents""]
  spready          --root <folder> [--prefix ...]
  mapping          --root <folder> [--prefix ...]
  duplicates       --root <folder>
  compare          --a <folder> --b <folder> [--fast]
  manifest-create  --root <folder>
  manifest-verify  --manifest <plik.csv> --root <folder>
  usage            --root <folder>
  pack             --root <folder> --out <plik.zip | folder>

Kody wyjścia: 0 = OK, 1 = znaleziono problemy/różnice, 2 = błąd.
Wynik trafia też do %LOCALAPPDATA%\dubak.tech\FileTools\Raporty\cli_last.txt.
W cmd uruchamiaj przez: start /wait """" DUBAK-FileTools.exe --tool ...";

        public static bool Wants(string[] args)
        {
            foreach (string a in args) if (a.Equals("--tool", StringComparison.OrdinalIgnoreCase) || a.Equals("--help", StringComparison.OrdinalIgnoreCase) || a == "/?") return true;
            return false;
        }

        static Dictionary<string, string> Parse(string[] args)
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "/?") { d["help"] = "true"; continue; }
                if (!args[i].StartsWith("--")) throw new ArgumentException("Nieoczekiwany argument: " + args[i]);
                string key = args[i].Substring(2);
                if (i + 1 < args.Length && !args[i + 1].StartsWith("--")) { d[key] = args[i + 1]; i++; }
                else d[key] = "true";
            }
            return d;
        }

        static string Need(Dictionary<string, string> o, string key)
        {
            string v;
            if (!o.TryGetValue(key, out v) || v == "true") throw new ArgumentException("Brak opcji --" + key);
            return v;
        }

        static string Folder(Dictionary<string, string> o, string key)
        {
            string p = Need(o, key).Trim('"');
            if (p.Length == 2 && p[1] == ':') p += "\\";
            p = Fs.Full(Path.GetFullPath(p)).TrimEnd('\\');
            if (!Fs.Exists(p) || !Fs.IsDirectory(p)) throw new DirectoryNotFoundException("Brak folderu: " + p);
            return p;
        }

        /// <summary>Opcja nieobowiązkowa; podana bez wartości (np. samo --prefix) to błąd, a nie wartość "true".</summary>
        static string Opt(Dictionary<string, string> o, string key, string def)
        {
            string v;
            if (!o.TryGetValue(key, out v)) return def;
            if (v == "true") throw new ArgumentException("Opcja --" + key + " wymaga wartości");
            return v;
        }

        /// <summary>Uruchamia narzędzie. console=false w testach (bez podłączania konsoli).</summary>
        public static int Run(string[] args, bool console)
        {
            StringBuilder outText = new StringBuilder();
            Action<string> say = line => outText.AppendLine(line);
            int code;
            try { code = Execute(args, say); }
            catch (Exception ex) { say("BŁĄD: " + ex.Message); code = 2; }
            string text = outText.ToString();
            try { File.WriteAllText(Reports.Root + "\\cli_last.txt", text, new UTF8Encoding(true)); } catch (Exception) { }
            if (console)
            {
                AttachConsole(-1);
                try
                {
                    // Przekierowane (plik, potok, CI): bajty UTF-8. Zwykła konsola: Console.Out w jej stronie kodowej (np. 852), żeby polskie znaki się nie psuły.
                    if (Console.IsOutputRedirected)
                    {
                        StreamWriter w = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)); w.AutoFlush = true;
                        w.Write("\r\n" + text);
                    }
                    else { Console.Out.Write("\r\n" + text); Console.Out.Flush(); }
                }
                catch (Exception) { }
            }
            return code;
        }

        static int Execute(string[] args, Action<string> say)
        {
            Dictionary<string, string> o = Parse(args);
            if (o.ContainsKey("help") || o.ContainsKey("?") || !o.ContainsKey("tool")) { say(HelpText); return o.ContainsKey("tool") ? 0 : (o.ContainsKey("help") ? 0 : 2); }
            string tool = Need(o, "tool").ToLowerInvariant();
            string prefix = Opt(o, "prefix", "sites/NazwaWitryny/Shared Documents");
            Action<string> none = null;
            switch (tool)
            {
                case "paths":
                {
                    PathCheck.Result r = PathCheck.Run(Folder(o, "root"), prefix);
                    say("Elementy: " + r.Count + "  Ostrzeżenia (>=380): " + r.Warnings + "  Za długie (>=400): " + r.TooLong); say("RAPORT " + r.Report);
                    return r.TooLong > 0 ? 1 : 0;
                }
                case "spready":
                {
                    SpReady.Result r = SpReady.Run(Folder(o, "root"), prefix);
                    say("Elementy: " + r.Items + "  Z problemami: " + r.Problems + "  Do poprawy w planie: " + r.Fixable); say("RAPORT " + r.Report);
                    if (r.Plan != null) say("PLAN " + r.Plan);
                    return r.Problems > 0 ? 1 : 0;
                }
                case "mapping":
                {
                    Mapping.Result r = Mapping.Run(Folder(o, "root"), prefix);
                    say("Dokumenty: " + r.Files); say("RAPORT " + r.Report);
                    return 0;
                }
                case "duplicates":
                {
                    Duplicates.Result r = Duplicates.Scan(Folder(o, "root"), none);
                    say("Grupy: " + r.Groups + "  Pliki w grupach: " + r.Files + "  Do odzyskania: " + DubakTech.Usage.Human(r.Wasted)); say("RAPORT " + r.Report);
                    return r.Groups > 0 ? 1 : 0;
                }
                case "compare":
                {
                    FolderCompare.Result r = FolderCompare.Run(Folder(o, "a"), Folder(o, "b"), !o.ContainsKey("fast"), none);
                    say("Identyczne: " + r.Same + "  Różne: " + r.Different + "  Tylko A: " + r.OnlyA + "  Tylko B: " + r.OnlyB); say("RAPORT " + r.Report);
                    return r.Different + r.OnlyA + r.OnlyB > 0 ? 1 : 0;
                }
                case "manifest-create":
                {
                    Manifest.Result r = Manifest.Create(Folder(o, "root"), none);
                    say("Pliki: " + r.Files + "  Rozmiar: " + DubakTech.Usage.Human(r.Bytes)); say("MANIFEST " + r.Report);
                    return 0;
                }
                case "manifest-verify":
                {
                    string m = Path.GetFullPath(Need(o, "manifest").Trim('"'));
                    if (!File.Exists(m)) throw new FileNotFoundException("Brak manifestu: " + m);
                    Manifest.VerifyResult r = Manifest.Verify(m, Folder(o, "root"), none);
                    say("OK: " + r.Ok + "  Zmienione: " + r.Changed + "  Brakujące: " + r.Missing + "  Nowe: " + r.Added); say("RAPORT " + r.Report);
                    return r.Changed + r.Missing + r.Added > 0 ? 1 : 0;
                }
                case "usage":
                {
                    DubakTech.Usage.Result r = DubakTech.Usage.Run(Folder(o, "root"), none);
                    say("Pliki: " + r.Files + "  Foldery: " + r.Folders + "  Rozmiar: " + DubakTech.Usage.Human(r.Bytes)); say("RAPORT " + r.Report);
                    return 0;
                }
                case "pack":
                {
                    string src = Folder(o, "root");
                    string outp = Path.GetFullPath(Need(o, "out").Trim('"'));
                    string zip = Directory.Exists(outp) ? Pack.DefaultZip(src, outp) : outp;
                    Pack.Result r = Pack.Run(src, zip, none);
                    say("Pliki: " + r.Files + "  Dane: " + DubakTech.Usage.Human(r.Bytes) + "  Archiwum: " + DubakTech.Usage.Human(r.ZipBytes) + " (sprawdzone SHA256)"); say("ZIP " + r.Zip);
                    return 0;
                }
                default:
                    say("Nieznane narzędzie: " + tool); say(HelpText);
                    return 2;
            }
        }
    }
}
