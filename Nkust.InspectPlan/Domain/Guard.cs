namespace Nkust.InspectPlan.Domain
{
    internal static class Guard
    {
        public static string NotBlank(string value, string field, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new DomainException(field, "不可為空白。");
            }

            return MaxLength(value, field, maxLength)!;
        }

        public static string? MaxLength(string? value, string field, int maxLength)
        {
            if (value is not null && value.Length > maxLength)
            {
                throw new DomainException(field, $"長度不可超過 {maxLength}。");
            }

            return value;
        }
    }
}
