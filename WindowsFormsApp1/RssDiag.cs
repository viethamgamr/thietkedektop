using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml;

namespace WindowsFormsApp1
{
    internal static class RssDiag
    {
        private static readonly HttpClient http = Create();

        private static HttpClient Create()
        {
            ServicePointManager.SecurityProtocol =
                SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;

            var h = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                AllowAutoRedirect = true,
                UseCookies = true
            };
            var c = new HttpClient(h);
            c.Timeout = TimeSpan.FromSeconds(25);
            c.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120 Safari/537.36");
            c.DefaultRequestHeaders.Accept.ParseAdd("application/rss+xml, application/xml, text/xml, text/html, */*");
            c.DefaultRequestHeaders.AcceptEncoding.ParseAdd("gzip, deflate");
            c.DefaultRequestHeaders.AcceptLanguage.ParseAdd("vi-VN,vi;q=0.9,en-US;q=0.8");
            return c;
        }

        public static async Task RunAsync(string url)
        {
            string raw = null;
            string logPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                $"rss_diag_{DateTime.Now:yyyyMMdd_HHmmss}.txt");

            try
            {
                using (var req = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    req.Headers.Referrer = new Uri("https://xskt.com.vn/");
                    using (var resp = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false))
                    {
                        var ctype = resp.Content.Headers.ContentType?.ToString() ?? "(none)";
                        byte[] bytes = await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);

                        // decode theo charset nếu có
                        string charset = resp.Content.Headers.ContentType?.CharSet;
                        if (!string.IsNullOrWhiteSpace(charset))
                        {
                            try { raw = Encoding.GetEncoding(charset.Trim('"')).GetString(bytes); } catch { }
                        }
                        if (raw == null)
                        {
                            try { raw = Encoding.UTF8.GetString(bytes); } catch { }
                        }
                        if (raw == null)
                        {
                            raw = Encoding.GetEncoding("iso-8859-1").GetString(bytes);
                        }

                        // Ghi log để soi
                        File.WriteAllText(logPath, raw ?? "");

                        // Phân biệt HTML vs XML
                        if (LooksLikeHtml(raw))
                        {
                            System.Windows.Forms.MessageBox.Show(
                                "Server trả về HTML (có thể bị chặn bởi Cloudflare hoặc cấu hình). " +
                                "Đã ghi log vào: " + logPath + "\nContent-Type: " + ctype,
                                "RSS Diag",
                                System.Windows.Forms.MessageBoxButtons.OK,
                                System.Windows.Forms.MessageBoxIcon.Warning);
                            return;
                        }

                        // Parse XML + lấy description (CDATA)
                        string xml = SanitizeXml(raw);
                        var doc = new XmlDocument { XmlResolver = null };
                        var settings = new XmlReaderSettings
                        {
                            DtdProcessing = DtdProcessing.Ignore,
                            IgnoreComments = true,
                            IgnoreWhitespace = true
                        };
                        using (var xr = XmlReader.Create(new StringReader(xml), settings))
                            doc.Load(xr);

                        var items = doc.GetElementsByTagName("item");
                        if (items.Count == 0)
                        {
                            System.Windows.Forms.MessageBox.Show(
                                "XML hợp lệ nhưng không có <item>. Log: " + logPath,
                                "RSS Diag",
                                System.Windows.Forms.MessageBoxButtons.OK,
                                System.Windows.Forms.MessageBoxIcon.Information);
                            return;
                        }

                        // Lấy 1 item đầu để test
                        var item = items[0];
                        string title = InnerTextOrCData(item, "title");
                        string pubDate = InnerTextOrCData(item, "pubDate");
                        string desc = InnerTextOrCData(item, "description");

                        System.Windows.Forms.MessageBox.Show(
                            "OK: Đọc được RSS.\n\nTiêu đề: " + title +
                            "\nNgày: " + pubDate +
                            "\nMô tả (rút gọn): " + Truncate(CleanHtml(desc), 300) +
                            "\n\nLog: " + logPath,
                            "RSS Diag",
                            System.Windows.Forms.MessageBoxButtons.OK,
                            System.Windows.Forms.MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                try { if (!string.IsNullOrEmpty(raw)) File.WriteAllText(logPath, raw); } catch { }
                System.Windows.Forms.MessageBox.Show(
                    "Lỗi khi tải RSS: " + ex.Message + "\nLog: " + logPath,
                    "RSS Diag",
                    System.Windows.Forms.MessageBoxButtons.OK,
                    System.Windows.Forms.MessageBoxIcon.Error);
            }
        }

        private static string InnerTextOrCData(XmlNode node, string child)
        {
            var c = node[child];
            if (c == null) return "";
            if (c.FirstChild is XmlCDataSection cd && !string.IsNullOrEmpty(cd.Value)) return cd.Value;
            return c.InnerText ?? "";
        }

        private static bool LooksLikeHtml(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            var t = s.TrimStart();
            if (t.StartsWith("<!DOCTYPE html", StringComparison.OrdinalIgnoreCase)) return true;
            if (t.StartsWith("<html", StringComparison.OrdinalIgnoreCase)) return true;
            if (t.IndexOf("cloudflare", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        private static string SanitizeXml(string xml)
        {
            if (string.IsNullOrEmpty(xml)) return xml;
            xml = xml.Trim('\uFEFF', '\u200B', '\u0000');
            // escape '&' lẻ
            xml = Regex.Replace(xml, @"&(?!amp;|lt;|gt;|apos;|quot;|#\d+;|#x[0-9A-Fa-f]+;)", "&amp;");
            // bỏ control char
            xml = Regex.Replace(xml, @"[\x00-\x08\x0B\x0C\x0E-\x1F]", "");
            return xml;
        }

        private static string CleanHtml(string s)
        {
            string t = Regex.Replace(s ?? "", @"(?i)<br\s*/?>", " | ");
            t = Regex.Replace(t, "<.*?>", " ");
            t = WebUtility.HtmlDecode(t);
            t = Regex.Replace(t, @"\s+", " ").Trim();
            return t;
        }

        private static string Truncate(string s, int n)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return s.Length <= n ? s : s.Substring(0, n) + "...";
        }
    }
}
