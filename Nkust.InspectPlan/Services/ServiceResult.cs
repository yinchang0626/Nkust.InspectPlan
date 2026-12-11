namespace Nkust.InspectPlan.Services
{
    public enum ServiceStatus
    {
        Ok,
        NotFound,

        /// <summary>輸入驗證失敗，錯誤放在 Errors（欄位名稱 → 訊息）。</summary>
        Invalid,

        /// <summary>並行衝突或目前狀態不允許此操作，訊息放在 Message。</summary>
        Conflict,

        /// <summary>登入者沒有權限（例如不屬於任何驗屋廠商）。</summary>
        Forbidden,
    }

    /// <summary>服務層回傳結果。MVC Controller 轉成 ModelState，API Controller 轉成 HTTP 狀態碼。</summary>
    public class ServiceResult
    {
        public const string ConcurrencyMessage = "這筆資料已被其他人修改或刪除，請重新載入後再試。";

        public ServiceStatus Status { get; protected init; }
        public string? Message { get; protected init; }
        public IReadOnlyDictionary<string, string[]> Errors { get; protected init; } = new Dictionary<string, string[]>();

        public bool Succeeded => Status == ServiceStatus.Ok;

        public static ServiceResult Ok() => new() { Status = ServiceStatus.Ok };
        public static ServiceResult NotFound() => new() { Status = ServiceStatus.NotFound };
        public static ServiceResult Conflict(string message) => new() { Status = ServiceStatus.Conflict, Message = message };
        public static ServiceResult ConcurrencyConflict() => Conflict(ConcurrencyMessage);
        public static ServiceResult Forbidden(string message) => new() { Status = ServiceStatus.Forbidden, Message = message };
        public static ServiceResult Invalid(string field, string message) =>
            new() { Status = ServiceStatus.Invalid, Errors = new Dictionary<string, string[]> { [field] = [message] } };

        public ServiceResult<T> As<T>() => new(Status, Message, Errors, default);
    }

    public class ServiceResult<T> : ServiceResult
    {
        public T? Value { get; }

        internal ServiceResult(ServiceStatus status, string? message, IReadOnlyDictionary<string, string[]> errors, T? value)
        {
            Status = status;
            Message = message;
            Errors = errors;
            Value = value;
        }

        public static ServiceResult<T> Ok(T value) => new(ServiceStatus.Ok, null, new Dictionary<string, string[]>(), value);

        public static implicit operator ServiceResult<T>(T value) => Ok(value);
    }

    public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
    {
        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    }
}
