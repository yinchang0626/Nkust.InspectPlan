namespace Nkust.InspectPlan.Domain
{
    internal static class Guard
    {
        public static string NotBlank(string value, string name, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("不可為空白。", name);
            }

            return MaxLength(value, name, maxLength)!;
        }

        public static string? MaxLength(string? value, string name, int maxLength)
        {
            if (value is not null && value.Length > maxLength)
            {
                throw new ArgumentException($"長度不可超過 {maxLength}。", name);
            }

            return value;
        }
    }
}
