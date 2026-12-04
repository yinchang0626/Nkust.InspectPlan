namespace Nkust.InspectPlan.Domain
{
    /// <summary>
    /// 聚合根共同欄位：Guid 主鍵、稽核、軟刪除、並行版本。
    /// 稽核與軟刪除欄位由 ApplicationDbContext 在 SaveChanges 時填入。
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

        /// <summary>SQL Server rowversion；編輯表單需帶回此值以偵測並行衝突。</summary>
        public byte[] RowVersion { get; set; } = [];
    }
}
