using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Data
{
    /// <summary>一次請求的交易邊界：把 Repository 累積的變更一起存進資料庫。</summary>
    public interface IUnitOfWork
    {
        /// <summary>
        /// 儲存並把常見失敗轉成 ServiceResult：並行衝突 → Conflict；唯一索引衝突 → onUniqueViolation（未提供則照常拋出）。
        /// 失敗時清掉追蹤中的變更，避免之後誤存。
        /// </summary>
        Task<ServiceResult> SaveAsync(Func<ServiceResult>? onUniqueViolation = null);
    }

    public class UnitOfWork(ApplicationDbContext db) : IUnitOfWork
    {
        public async Task<ServiceResult> SaveAsync(Func<ServiceResult>? onUniqueViolation = null)
        {
            try
            {
                await db.SaveChangesAsync();
                return ServiceResult.Ok();
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ChangeTracker.Clear();
                return ServiceResult.ConcurrencyConflict();
            }
            catch (DbUpdateException ex) when (onUniqueViolation is not null && ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                db.ChangeTracker.Clear();
                return onUniqueViolation();
            }
        }
    }
}
