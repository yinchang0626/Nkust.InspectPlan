namespace Nkust.InspectPlan.Domain
{
    /// <summary>
    /// 聚合根的技術欄位：Guid 主鍵、稽核、軟刪除、並行版本。不放任何業務欄位或行為。
    /// 稽核與軟刪除由 AuditingInterceptor 在儲存時填入；RowVersion 由資料庫產生，Repository 負責帶入預期版本。
    /// </summary>
    public abstract class AggregateRoot
    {
        public Guid Id { get; protected set; } = Guid.NewGuid();

        public DateTime CreatedAt { get; internal set; }
        public string? CreatedBy { get; internal set; }
        public DateTime? UpdatedAt { get; internal set; }
        public string? UpdatedBy { get; internal set; }

        public bool IsDeleted { get; internal set; }
        public DateTime? DeletedAt { get; internal set; }
        public string? DeletedBy { get; internal set; }

        /// <summary>SQL Server rowversion。</summary>
        public byte[] RowVersion { get; private set; } = [];
    }
}
