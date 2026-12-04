using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Data;
using Nkust.InspectPlan.Domain;

namespace Nkust.InspectPlan.Services
{
    public static class Persistence
    {
        public const string ConcurrencyMessage = "這筆資料已被其他人修改或刪除，請重新載入後再試。";

        public static string? ToRowVersionString(byte[] rowVersion) =>
            rowVersion.Length == 0 ? null : Convert.ToBase64String(rowVersion);

        /// <summary>把用戶端帶回的版本設為原始值，讓 EF 在更新時比對。版本缺漏或格式錯誤視為衝突。</summary>
        public static bool TryApplyRowVersion(ApplicationDbContext db, AggregateRoot entity, string? rowVersion)
        {
            byte[] original;
            try
            {
                original = string.IsNullOrEmpty(rowVersion) ? [] : Convert.FromBase64String(rowVersion);
            }
            catch (FormatException)
            {
                return false;
            }

            if (original.Length == 0)
            {
                return false;
            }

            db.Entry(entity).Property(x => x.RowVersion).OriginalValue = original;
            return true;
        }

        /// <summary>
        /// 儲存並把常見失敗轉成 ServiceResult：並行衝突 → Conflict；唯一索引衝突 → onUniqueViolation。
        /// 失敗時清掉追蹤中的變更，避免同一個 DbContext 之後誤存。
        /// </summary>
        public static async Task<ServiceResult> SaveAsync(ApplicationDbContext db, Func<ServiceResult>? onUniqueViolation = null)
        {
            try
            {
                await db.SaveChangesAsync();
                return ServiceResult.Ok();
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ChangeTracker.Clear();
                return ServiceResult.Conflict(ConcurrencyMessage);
            }
            catch (DbUpdateException ex) when (onUniqueViolation is not null && ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                db.ChangeTracker.Clear();
                return onUniqueViolation();
            }
        }
    }
}
