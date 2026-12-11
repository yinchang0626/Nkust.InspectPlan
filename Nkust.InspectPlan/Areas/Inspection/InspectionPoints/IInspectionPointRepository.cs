namespace Nkust.InspectPlan.Areas.Inspection.InspectionPoints
{
    /// <summary>標記點的寫入端存取。讀取走 InspectionPointQueries。</summary>
    public interface IInspectionPointRepository
    {
        /// <summary>取得屬於指定驗屋廠商（經由平面圖、案件）的標記點，含缺失與照片。</summary>
        Task<InspectionPoint?> GetForCompanyAsync(Guid id, string companyRoleId);

        /// <summary>平面圖上是否還有（未刪除的）標記點。</summary>
        Task<bool> ExistsOnSheetAsync(Guid planSheetId);

        void Add(InspectionPoint point);

        /// <summary>
        /// 把整個聚合視為已修改。只改缺失或照片（子資料表）時標記點本身的 rowversion 不會變，
        /// 呼叫這個讓並行檢查與修改時間涵蓋整個標記點。
        /// </summary>
        void Update(InspectionPoint point);

        void Remove(InspectionPoint point);

        void SetExpectedVersion(InspectionPoint point, byte[] rowVersion);
    }
}
