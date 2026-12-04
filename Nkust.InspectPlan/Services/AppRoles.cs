namespace Nkust.InspectPlan.Services
{
    /// <summary>系統使用的 Identity 角色名稱。</summary>
    public static class AppRoles
    {
        /// <summary>後台管理者：可維護共用的缺失定義與區域。</summary>
        public const string Admin = "Admin";

        /// <summary>驗屋廠商角色的名稱前綴，例如「Company:高雄驗屋」。</summary>
        public const string CompanyPrefix = CurrentCompany.RolePrefix;
    }
}
