namespace Nkust.InspectPlan.Services
{
    /// <summary>RowVersion 與用戶端字串（Base64）互轉。表單與 API 以字串帶回版本。</summary>
    public static class RowVersionText
    {
        public static string? From(byte[] rowVersion) =>
            rowVersion.Length == 0 ? null : Convert.ToBase64String(rowVersion);

        /// <summary>版本缺漏或格式錯誤回傳 false，呼叫端視為並行衝突。</summary>
        public static bool TryParse(string? text, out byte[] rowVersion)
        {
            rowVersion = [];
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            try
            {
                rowVersion = Convert.FromBase64String(text);
            }
            catch (FormatException)
            {
                return false;
            }

            return rowVersion.Length > 0;
        }
    }
}
