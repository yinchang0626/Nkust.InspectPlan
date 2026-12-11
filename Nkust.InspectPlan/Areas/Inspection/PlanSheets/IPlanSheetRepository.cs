namespace Nkust.InspectPlan.Areas.Inspection.PlanSheets
{
    /// <summary>平面圖的寫入端存取。讀取走 PlanSheetQueries。</summary>
    public interface IPlanSheetRepository
    {
        /// <summary>取得屬於指定驗屋廠商（經由案件）的平面圖。</summary>
        Task<PlanSheet?> GetForCompanyAsync(Guid id, string companyRoleId);

        /// <summary>案件底下是否還有（未刪除的）平面圖。</summary>
        Task<bool> ExistsForProjectAsync(Guid projectId);

        void Add(PlanSheet sheet);

        void Remove(PlanSheet sheet);

        void SetExpectedVersion(PlanSheet sheet, byte[] rowVersion);
    }
}
