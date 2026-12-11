namespace Nkust.InspectPlan.Areas.BasicData.Zones
{
    /// <summary>區域的寫入端存取。讀取（列表、下拉選單）走 ZoneQueries。</summary>
    public interface IZoneRepository
    {
        Task<Zone?> GetAsync(Guid id);

        /// <summary>代碼是否已被使用，包含已軟刪除的區域。</summary>
        Task<bool> CodeExistsAsync(string code, Guid? exceptId);

        void Add(Zone zone);

        void Remove(Zone zone);

        /// <summary>設定用戶端帶回的版本，儲存時版本不符會回報並行衝突。</summary>
        void SetExpectedVersion(Zone zone, byte[] rowVersion);
    }
}
