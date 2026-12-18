// Dubak Tech File Tools - 07 Tekst z PDF (opcjonalnie: Python + pdfplumber + tqdm).
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;

namespace DubakTech
{
    public static class PdfText
    {
        static string Quote(string a) { return "\"" + a.Replace("\"", "\\\"") + "\""; }

        static int RunProcess(string exe, string args, Action<string> output)
        {
            ProcessStartInfo si = new ProcessStartInfo(exe, args);
            si.UseShellExecute = false; si.CreateNoWindow = true;
            si.RedirectStandardOutput = true; si.RedirectStandardError = true;
            si.StandardOutputEncoding = Encoding.UTF8; si.StandardErrorEncoding = Encoding.UTF8;
            si.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
            using (Process p = new Process())
            {
                p.StartInfo = si;
                DataReceivedEventHandler h = (s, e) => { if (e.Data != null && output != null) output(e.Data); };
                p.OutputDataReceived += h; p.ErrorDataReceived += h;
                p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine(); p.WaitForExit();
                return p.ExitCode;
            }
        }

        /// <summary>Znajduje Pythona z pdfplumber i tqdm. Zwraca null, gdy brak.</summary>
        public static string FindPython()
        {
            foreach (string exe in new[] { "python.exe", "py.exe" })
            {
                try { if (RunProcess(exe, (exe == "py.exe" ? "-3 " : "") + "-c \"import pdfplumber, tqdm\"", null) == 0) return exe; }
                catch (Exception) { }
            }
            return null;
        }

        static string Script()
        {
            string dir = Reports.DataRoot + "\\pdf"; Directory.CreateDirectory(dir);
            string path = dir + "\\Ekstrakcja_Tekstu.py";
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Ekstrakcja_Tekstu.py"))
            using (FileStream f = File.Create(path)) s.CopyTo(f);
            return path;
        }

        public static string Run(string root, Action<string> output)
        {
            string py = FindPython();
            if (py == null) throw new InvalidOperationException("Ta funkcja jest opcjonalna i wymaga Pythona z pakietami pdfplumber i tqdm (pip install pdfplumber tqdm). Pozostałe narzędzia działają bez Pythona.");
            string report = Reports.NewPath("PDF_Content", "js");
            string cache = Reports.Root + "\\PDF_cache_" + Guid.NewGuid().ToString("N");
            string args = (py == "py.exe" ? "-3 " : "") + Quote(Script()) + " --root " + Quote(root.TrimEnd('\\').EndsWith(":") ? root.TrimEnd('\\') + "\\." : root.TrimEnd('\\')) + " --output " + Quote(report) + " --cache-dir " + Quote(cache);
            if (RunProcess(py, args, output) != 0) throw new IOException("Ekstrakcja zakończyła się błędem.");
            return report;
        }
    }
}
