namespace Nkust.InspectPlan.Areas.Inspection.Projects
{
    /// <summary>案件的寫入端存取。讀取走 ProjectQueries。</summary>
    public interface IProjectRepository
    {
        /// <summary>取得屬於指定驗屋廠商的案件；別家廠商的案件視同不存在。</summary>
        Task<Project?> GetForCompanyAsync(Guid id, string companyRoleId);

        /// <summary>案件編號在該廠商內是否已被使用，包含已軟刪除的案件。</summary>
        Task<bool> CodeExistsAsync(string companyRoleId, string code, Guid? exceptId);

        void Add(Project project);

        void Remove(Project project);

        void SetExpectedVersion(Project project, byte[] rowVersion);
    }
}
