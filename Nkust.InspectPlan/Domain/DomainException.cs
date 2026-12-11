namespace Nkust.InspectPlan.Domain
{
    /// <summary>違反聚合規則。應用服務攔下後轉成 ServiceResult.Invalid，Field 對應輸入欄位。</summary>
    public class DomainException(string field, string message) : Exception(message)
    {
        public string Field { get; } = field;
    }
}
