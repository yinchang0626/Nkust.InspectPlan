namespace Nkust.InspectPlan.Areas.Inspection.InspectionPoints
{
    /// <summary>選取區域當下的代碼與名稱（值物件）。來源是基本資料，但標記點只保存這份快照。</summary>
    public record ZoneSnapshot(Guid Id, string Code, string Name);

    /// <summary>選取缺失定義當下的代碼與名稱（值物件）。</summary>
    public record DefectSnapshot(Guid Id, string Code, string Name);
}
