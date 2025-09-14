namespace WindowsFormsApp1
{
    public static class RssSources
    {
        public static string GetUrl(string mien)
        {
            if (string.IsNullOrWhiteSpace(mien)) return string.Empty;
            mien = mien.Trim().ToLowerInvariant();

            if (mien == "bac" || mien == "bắc")
                return "https://xskt.com.vn/rss-feed/mien-bac-xsmb.rss";
            if (mien == "trung")
                return "https://xskt.com.vn/rss-feed/mien-trung-xsmt.rss";
            if (mien == "nam")
                return "https://xskt.com.vn/rss-feed/mien-nam-xsmn.rss";

            // mặc định
            return "https://xskt.com.vn/rss-feed/mien-bac-xsmb.rss";
        }
    }
}