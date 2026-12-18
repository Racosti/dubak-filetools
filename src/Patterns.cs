// Dubak Tech File Tools - 05 wzorce masowej zmiany nazw (reguły dla BulkRename.PreviewWith).
using System;
using System.Globalization;

namespace DubakTech
{
    public static class BulkPatterns
    {
        public static Func<TreeItem, int, string, string> Prefix(string text)
        {
            if (string.IsNullOrEmpty(text)) throw new ArgumentException("Podaj prefiks.");
            return (x, i, stem) => stem.StartsWith(text, StringComparison.Ordinal) ? null : text + stem;
        }

        public static Func<TreeItem, int, string, string> Suffix(string text)
        {
            if (string.IsNullOrEmpty(text)) throw new ArgumentException("Podaj sufiks.");
            return (x, i, stem) => stem.EndsWith(text, StringComparison.Ordinal) ? null : stem + text;
        }

        /// <summary>Data modyfikacji (czas lokalny) jako prefiks, np. 2024-05-31_Umowa. Pliki z tym prefiksem są pomijane.</summary>
        public static Func<TreeItem, int, string, string> Date(string format)
        {
            if (string.IsNullOrEmpty(format)) format = "yyyy-MM-dd";
            return (x, i, stem) =>
            {
                string p = Fs.ModifiedUtc(x.FullName).ToLocalTime().ToString(format, CultureInfo.InvariantCulture) + "_";
                return stem.StartsWith(p, StringComparison.Ordinal) ? null : p + stem;
            };
        }

        /// <summary>Numeracja w każdym folderze osobno, alfabetycznie: 001_Nazwa, 002_Nazwa…</summary>
        public static Func<TreeItem, int, string, string> Number(int start, int digits, string separator)
        {
            if (digits < 1 || digits > 9) throw new ArgumentException("Liczba cyfr: 1-9.");
            return (x, i, stem) => (start + i).ToString(CultureInfo.InvariantCulture).PadLeft(digits, '0') + (separator ?? "") + stem;
        }

        public enum CaseMode { Lower, Upper, Title }

        public static Func<TreeItem, int, string, string> Case(CaseMode mode)
        {
            TextInfo ti = CultureInfo.GetCultureInfo("pl-PL").TextInfo;
            return (x, i, stem) =>
            {
                string n = mode == CaseMode.Lower ? ti.ToLower(stem) : mode == CaseMode.Upper ? ti.ToUpper(stem) : ti.ToTitleCase(ti.ToLower(stem));
                return n == stem ? null : n;
            };
        }
    }
}
