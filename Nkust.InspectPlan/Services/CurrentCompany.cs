using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Data;

namespace Nkust.InspectPlan.Services
{
    /// <summary>
    /// 取得登入者所屬的驗屋廠商。驗屋廠商以 Identity 角色表示，角色名稱以「Company:」開頭，
    /// 例如「Company:高雄驗屋」。使用者必須剛好屬於一個這類角色，否則視為沒有權限操作案件。
    /// </summary>
    public class CurrentCompany(IHttpContextAccessor httpContextAccessor, ApplicationDbContext db)
    {
        public const string RolePrefix = "Company:";
        public const string MissingMessage = "目前登入的帳號沒有對應到任何一家驗屋廠商。";
        public const string AmbiguousMessage = "目前登入的帳號屬於多家驗屋廠商，無法判斷要使用哪一家。";

        private (string? RoleId, string? Error)? _cached;

        /// <summary>回傳驗屋廠商角色 Id；找不到或不只一個時回傳 Forbidden。</summary>
        public async Task<ServiceResult<string>> GetRoleIdAsync()
        {
            _cached ??= await ResolveAsync();
            return _cached.Value.RoleId is { } roleId
                ? roleId
                : ServiceResult.Forbidden(_cached.Value.Error!).As<string>();
        }

        private async Task<(string?, string?)> ResolveAsync()
        {
            var user = httpContextAccessor.HttpContext?.User;
            var roleNames = user?.FindAll(ClaimTypes.Role)
                .Select(c => c.Value)
                .Where(n => n.StartsWith(RolePrefix, StringComparison.Ordinal))
                .Distinct()
                .ToList() ?? [];

            if (roleNames.Count == 0)
            {
                return (null, MissingMessage);
            }

            if (roleNames.Count > 1)
            {
                return (null, AmbiguousMessage);
            }

            var roleId = await db.Roles.Where(r => r.Name == roleNames[0]).Select(r => r.Id).FirstOrDefaultAsync();
            return roleId is null ? (null, MissingMessage) : (roleId, null);
        }
    }
}
