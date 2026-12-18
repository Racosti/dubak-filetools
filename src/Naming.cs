// Czytelne skracanie nazw (port Readable-Naming.ps1 1:1, w tym poprawka powtórzonych słów).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace DubakTech
{
    public static class Naming
    {
        const RegexOptions I = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        static readonly string[][] Rules = new string[][]
        {
            new[]{ @"(?i)\bza(?:łą|la|ła)czniki\b", "Zał." },
            new[]{ @"(?i)\bza(?:łą|la|ła)cznik\b", "Zał." },
            new[]{ @"(?i)\bnumer\b", "nr" },
            new[]{ @"(?i)\bz\s+dnia\b", "" },
            new[]{ @"(?i)\bz\s+dn\.", "" },
            new[]{ @"(?i)\bdokumentacja\b", "dok." },
            new[]{ @"(?i)\bdokumentacji\b", "dok." },
            new[]{ @"(?i)\bprojektowej\b", "proj." },
            new[]{ @"(?i)\bprojektowe\b", "proj." },
            new[]{ @"(?i)\bprojektowania\b", "proj." },
            new[]{ @"(?i)\bprzedprojektowa\b", "przedproj." },
            new[]{ @"(?i)\bkorespondencja\b", "koresp." },
            new[]{ @"(?i)\bkorespondencji\b", "koresp." },
            new[]{ @"(?i)\bprotok(?:ó|o)ł\b", "prot." },
            new[]{ @"(?i)\bprotokol\b", "prot." },
            new[]{ @"(?i)\btechniczne\b", "techn." },
            new[]{ @"(?i)\btechniczny\b", "techn." },
            new[]{ @"(?i)\btechnicznego\b", "techn." },
            new[]{ @"(?i)\baktualizacja\b", "akt." },
            new[]{ @"(?i)\bbezpieczeństwa\b", "bezp." },
            new[]{ @"(?i)\bbezpieczenstwa\b", "bezp." },
            new[]{ @"(?i)\bprzeciwpożarowego\b", "ppoż." },
            new[]{ @"(?i)\bczęść\b", "cz." },
            new[]{ @"(?i)\bczesc\b", "cz." },
        };

        static readonly Regex Protected = new Regex(@"^(?i:FINAL|draft|signed|podpisan[ay]|clean|PL|EN|FR|rew\.?|rev\.?|v|nr|Zał\.?|aneks|umowa|prot\.?|koresp\.?)$", I);
        static readonly Regex Low = new Regex(@"^(?i:standardy|standard|wymagania|informacja|przedmiocie|dotycząca|dotyczaca|FINAL)$", I);
        static readonly Regex High = new Regex(@"^(?i:wytyczne|plan|harmonogram|specyfikacja|projekt|oferta|raport|analiza|instrukcja|procedura|regulamin|konfiguracja|opinia|wycena)$", I);
        static readonly char[] TrimSet = new[] { ' ', '.', '-', '_' };

        static string Ext(string name, bool file) { return file ? Path.GetExtension(name) : ""; }

        public static string ShortName(string name, int max, bool file)
        {
            string ext = Ext(name, file);
            string stem = file ? Path.GetFileNameWithoutExtension(name) : name;
            int budget = max - ext.Length;
            if (budget < 1) throw new ArgumentException("Brak miejsca na nazwę i rozszerzenie: " + name);
            // Zwięzłe identyfikatory techniczne zostają bez zmian.
            if (Regex.IsMatch(stem, @"^[\p{L}\d]+(?:[-_][\p{L}\d]+)+$", I) && Regex.IsMatch(stem, @"\d")
                && !Regex.IsMatch(stem, @"(?i)zalacz|załącz|final|standard|dokument|aktual", I) && stem.Length <= budget)
                return name;
            string text = Regex.Replace(stem, @"[_\s]+", " ").Trim();
            text = Regex.Replace(text, @"^!+\s*", "");
            foreach (string[] rule in Rules) text = Regex.Replace(text, rule[0], rule[1]);
            text = Regex.Replace(text, @"\s+", " ").Trim().TrimEnd(TrimSet);
            // Scal bezpośrednio powtórzone słowa (np. 20 x Załącznik), ale nie numery.
            List<string> clean = new List<string>();
            string previous = null;
            foreach (Match m in Regex.Matches(text, @"\S+"))
            {
                string w = m.Value;
                bool dup = previous != null && string.Equals(w.TrimEnd('.'), previous.TrimEnd('.'), StringComparison.OrdinalIgnoreCase) && !Regex.IsMatch(w, @"\d");
                if (!dup) clean.Add(w);
                previous = w;
            }
            text = string.Join(" ", clean.ToArray()).TrimEnd(TrimSet);
            if (text.Length == 0) text = "Dokument";
            int preferred = file ? 80 : 48;
            budget = Math.Min(budget, preferred);
            if (text.Length <= budget) return text + ext;
            text = Regex.Replace(text, @"(?i)(?<=\s)(?:w|z|do|dla|i|oraz|na|o|the|of|and)(?=\s)", "");
            text = Regex.Replace(text, @"\s+", " ").Trim();
            if (text.Length <= budget) return text + ext;

            List<string> tokens = new List<string>();
            foreach (Match m in Regex.Matches(text, @"\S+")) tokens.Add(m.Value);
            List<int> keep = new List<int>();
            for (int i = 0; i < tokens.Count; i++)
                if (Regex.IsMatch(tokens[i], @"\d") || Protected.IsMatch(tokens[i])) keep.Add(i);
            string prot = string.Join(" ", keep.Select(k => tokens[k]).ToArray());
            if (prot.Length > budget)
            {
                budget = max - ext.Length;
                if (prot.Length > budget) throw new ArgumentException("Za mało miejsca na daty i identyfikatory: " + name + ". Wybierz krótsze miejsce zapisu.");
            }
            List<KeyValuePair<int, int>> ranked = new List<KeyValuePair<int, int>>(); // index, score
            for (int i = 0; i < tokens.Count; i++)
            {
                if (keep.Contains(i)) continue;
                int score = 50;
                if (Low.IsMatch(tokens[i])) score = 10;
                if (High.IsMatch(tokens[i])) score = 90;
                ranked.Add(new KeyValuePair<int, int>(i, score));
            }
            foreach (KeyValuePair<int, int> c in ranked.OrderByDescending(x => x.Value).ThenBy(x => x.Key).ToList())
            {
                List<int> trial = new List<int>(keep); trial.Add(c.Key); trial.Sort();
                string value = string.Join(" ", trial.Select(k => tokens[k]).ToArray());
                if (value.Length <= budget) keep.Add(c.Key);
            }
            if (keep.Count == 0)
            {
                if (budget < 2) throw new ArgumentException("Za mało miejsca na czytelną nazwę: " + name);
                return text.Substring(0, budget - 1).TrimEnd() + "." + ext;
            }
            keep.Sort();
            string result = string.Join(" ", keep.Select(k => tokens[k]).ToArray()).TrimEnd(TrimSet);
            if (result.Length == 0) throw new ArgumentException("Nie można utworzyć czytelnej nazwy: " + name);
            return result + ext;
        }

        public static int MinNameLength(string name, bool file, int readable)
        {
            string ext = Ext(name, file);
            for (int limit = Math.Max(12, readable + ext.Length); limit <= 100; limit++)
            {
                try { string c = ShortName(name, limit, file); return Math.Min(100, c.Length + 6); }
                catch (ArgumentException) { }
            }
            throw new ArgumentException("Nie można zachować identyfikatorów w limicie 100: " + name);
        }

        public static string UniqueReadableName(string original, int max, bool file, string parent, ICollection<string> targets)
        {
            string b = ShortName(original, max, file);
            if (!targets.Contains(parent + "\\" + b)) return b;
            string ext = Ext(original, file);
            for (int n = 2; n <= 999999; n++)
            {
                string suffix = " (" + n + ")";
                string s = ShortName(original, max - suffix.Length, file);
                string stem = file ? s.Substring(0, s.Length - ext.Length) : s;
                string name = stem + suffix + ext;
                if (!targets.Contains(parent + "\\" + name)) return name;
            }
            throw new InvalidOperationException("Za dużo identycznych nazw w jednym folderze.");
        }

        public static string LiteralReplace(string text, string find, string replacement, bool caseSensitive)
        {
            if (string.IsNullOrEmpty(find)) throw new ArgumentException("Pusty tekst wyszukiwania.");
            StringComparison cmp = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            int pos = 0;
            while (true)
            {
                int i = text.IndexOf(find, pos, cmp);
                if (i < 0) { sb.Append(text.Substring(pos)); break; }
                sb.Append(text, pos, i - pos).Append(replacement);
                pos = i + find.Length;
            }
            return sb.ToString();
        }

        public static string NormalizeCompare(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (char c in text.Normalize(System.Text.NormalizationForm.FormD))
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(c);
            return sb.ToString().ToLowerInvariant().Replace("ł", "l").Replace("œ", "oe").Replace("æ", "ae");
        }

        static readonly Regex Reserved = new Regex(@"^(?i:CON|PRN|AUX|NUL|COM[0-9¹²³]|LPT[0-9¹²³])(?:\.|$)", I);
        static readonly char[] BadChars = "<>:\"/\\|?*".ToCharArray().Concat(Enumerable.Range(0, 32).Select(i => (char)i)).ToArray();
        public static bool IsValidName(string n, int maxLength)
        {
            return !string.IsNullOrWhiteSpace(n) && n != "." && n != ".." && n.IndexOfAny(BadChars) < 0
                && !n.EndsWith(".") && !n.EndsWith(" ") && n.Length <= maxLength && !Reserved.IsMatch(n);
        }
    }
}
