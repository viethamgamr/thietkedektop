using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace WindowsFormsApp1
{
    public static class RssAdapter
    {
        private static readonly Dictionary<string, string> MapTenGiai = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "dac biet", "Dac Biet" },
            { "db", "Dac Biet" },
            { "giai dac biet", "Dac Biet" },
            { "nhat", "Nhat" }, { "giai nhat", "Nhat" }, { "g1", "Nhat" },
            { "nhi", "Nhi" }, { "giai nhi", "Nhi" }, { "g2", "Nhi" },
            { "ba", "Ba" }, { "giai ba", "Ba" }, { "g3", "Ba" },
            { "tu", "Tu" }, { "giai tu", "Tu" }, { "g4", "Tu" },
            { "nam", "Nam" }, { "giai nam", "Nam" }, { "g5", "Nam" },
            { "sau", "Sau" }, { "giai sau", "Sau" }, { "g6", "Sau" },
            { "bay", "Bay" }, { "giai bay", "Bay" }, { "g7", "Bay" },
            { "tam", "Tam" }, { "giai tam", "Tam" }, { "g8", "Tam" },
            { "chin", "Chin" }, { "giai chin", "Chin" }, { "g9", "Chin" },
        };

        private static string RemoveDiacritics(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            var s = input.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var ch in s)
            {
                var uc = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (uc != UnicodeCategory.NonSpacingMark) sb.Append(ch);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        private static string NormalizeTenGiai(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            var s = raw.Trim();
            s = Regex.Replace(s, "<.*?>", " "); // strip html tags if any
            s = RemoveDiacritics(s).ToLowerInvariant();
            s = Regex.Replace(s, @"\b(giai|g\.)\b", "", RegexOptions.IgnoreCase).Trim(); // remove "giai" / "g."
            s = Regex.Replace(s, @"\s+", " ").Trim();

            // try direct map
            if (MapTenGiai.TryGetValue(s, out var std)) return std;

            // common aliases
            if (s.StartsWith("dac")) return "Dac Biet";
            if (s.StartsWith("nhat")) return "Nhat";
            if (s.StartsWith("nhi")) return "Nhi";
            if (s == "ba") return "Ba";
            if (s == "tu" || s == "tu giai") return "Tu";
            if (s == "nam") return "Nam";
            if (s == "sau") return "Sau";
            if (s == "bay") return "Bay";
            if (s == "tam") return "Tam";
            if (s == "chin") return "Chin";

            return null; // unknown -> skip
        }

        private static IEnumerable<string> ExtractNumbers(string s)
        {
            // numbers may be separated by space, comma, <br>, etc.
            foreach (Match m in Regex.Matches(s, @"\d+"))
                yield return m.Value;
        }

        // Parse from HTML/Plain description of RSS
        public static Dictionary<string, List<string>> ParseKetQuaFromPlainText(string text)
        {
            var dict = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(text)) return dict;

            // unify line breaks: convert <br>, </p>, </li> into '\n'
            string s = text.Replace("<BR>", "<br>").Replace("<Br>", "<br>");
            s = Regex.Replace(s, "(<br\\s*/?>|</p>|</li>)", "\n", RegexOptions.IgnoreCase);
            // remove remaining tags to simplify
            s = Regex.Replace(s, "<.*?>", " ");
            // normalize separators ; | → newline
            s = Regex.Replace(s, @"[;|]+", "\n");
            // collapse whitespace
            s = Regex.Replace(s, "\\s+", " ").Trim();

            // split to lines by punctuation hints for safety
            var lines = Regex.Split(s, "[\\n]+")
                             .Select(x => x.Trim())
                             .Where(x => x.Length > 0);

            foreach (var line in lines)
            {
                // Expect something like: "Đặc biệt: 123456" or "Giải nhất: 12345, 67890"
                var parts = Regex.Split(line, "\\s*:\\s*", RegexOptions.None);
                if (parts.Length < 2) continue;

                var tenGiaiStd = NormalizeTenGiai(parts[0]);
                if (tenGiaiStd == null) continue;

                var nums = ExtractNumbers(parts[1]).ToList();
                if (nums.Count == 0) continue;

                if (!dict.ContainsKey(tenGiaiStd)) dict[tenGiaiStd] = new List<string>();
                dict[tenGiaiStd].AddRange(nums);
            }
            return dict;
        }

        // Kept for future transformation hook
        public static Dictionary<string, List<string>> ToKetQuaTheoGiai(Dictionary<string, List<string>> input)
            => input ?? new Dictionary<string, List<string>>();
    }
}