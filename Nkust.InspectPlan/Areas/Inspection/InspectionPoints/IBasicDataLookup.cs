namespace Nkust.InspectPlan.Areas.Inspection.InspectionPoints
{
    /// <summary>
    /// 標記點需要從基本資料取得的資訊，由 Inspection 這邊定義需求。
    /// Inspection 只透過這裡拿快照，不直接依賴 BasicData 的模型。
    /// </summary>
    public interface IBasicDataLookup
    {
        /// <summary>找不到（或已刪除）回傳 null。</summary>
        Task<ZoneSnapshot?> FindZoneAsync(Guid zoneId);

        /// <summary>回傳找得到（未刪除）的缺失定義；找不到的 Id 不會出現在結果中。</summary>
        Task<IReadOnlyList<DefectSnapshot>> FindDefectsAsync(IReadOnlyCollection<Guid> defectIds);
    }
}
