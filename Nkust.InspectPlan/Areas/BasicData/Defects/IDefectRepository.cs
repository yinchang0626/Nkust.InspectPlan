namespace Nkust.InspectPlan.Areas.BasicData.Defects
{
    /// <summary>缺失定義的寫入端存取。讀取（列表、下拉選單）走 DefectQueries。</summary>
    public interface IDefectRepository
    {
        Task<Defect?> GetAsync(Guid id);

        /// <summary>代碼是否已被使用，包含已軟刪除的缺失定義。</summary>
        Task<bool> CodeExistsAsync(string code, Guid? exceptId);

        void Add(Defect defect);

        void Remove(Defect defect);

        /// <summary>設定用戶端帶回的版本，儲存時版本不符會回報並行衝突。</summary>
        void SetExpectedVersion(Defect defect, byte[] rowVersion);
    }
}
