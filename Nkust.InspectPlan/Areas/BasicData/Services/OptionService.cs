using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Areas.BasicData.Models;
using Nkust.InspectPlan.Data;
using Nkust.InspectPlan.Domain;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.BasicData.Services
{
    public record OptionDto(Guid Id, string Code, string Name, string? RowVersion, DateTime CreatedAt, DateTime? UpdatedAt);

    public class OptionInput
    {
        [Display(Name = "代碼")]
        [Required(ErrorMessage = "請輸入代碼。")]
        [StringLength(OptionAggregateRoot.CodeMaxLength, ErrorMessage = "代碼不可超過 {1} 個字。")]
        public string Code { get; set; } = string.Empty;

        [Display(Name = "名稱")]
        [Required(ErrorMessage = "請輸入名稱。")]
        [StringLength(OptionAggregateRoot.NameMaxLength, ErrorMessage = "名稱不可超過 {1} 個字。")]
        public string Name { get; set; } = string.Empty;

        /// <summary>並行版本（Base64）。修改時必填，新增時忽略。</summary>
        public string? RowVersion { get; set; }
    }

    /// <summary>
    /// 缺失定義與區域共用的 CRUD 規則，MVC 與 API Controller 都經由這裡：
    /// 代碼在各自清單內不得重複（含已軟刪除資料）、刪除為軟刪除、以 RowVersion 偵測並行衝突。
    /// </summary>
    public abstract class OptionService<TEntity>(ApplicationDbContext db) where TEntity : OptionAggregateRoot
    {
        public const int PageSize = 20;

        protected ApplicationDbContext Db { get; } = db;

        private DbSet<TEntity> Set => Db.Set<TEntity>();

        /// <summary>顯示名稱，例如「缺失定義」。</summary>
        public abstract string DisplayName { get; }

        protected abstract TEntity Create(string code, string name);

        public string DuplicateCodeMessage(string code) => $"{DisplayName}代碼「{code}」已存在。";

        public async Task<PagedResult<OptionDto>> ListAsync(string? search, int page)
        {
            page = Math.Max(page, 1);
            var query = Set.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var keyword = search.Trim();
                query = query.Where(x => x.Name.Contains(keyword));
            }

            var total = await query.CountAsync();
            var items = await query
                .OrderBy(x => x.Name)
                .ThenBy(x => x.Code)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            return new PagedResult<OptionDto>(items.Select(ToDto).ToList(), page, PageSize, total);
        }

        /// <summary>全部選項（供下拉選單使用），依名稱排序。</summary>
        public async Task<IReadOnlyList<OptionDto>> AllAsync()
        {
            var items = await Set.AsNoTracking().OrderBy(x => x.Name).ThenBy(x => x.Code).ToListAsync();
            return items.Select(ToDto).ToList();
        }

        public async Task<OptionDto?> GetAsync(Guid id)
        {
            var entity = await Set.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            return entity is null ? null : ToDto(entity);
        }

        public async Task<ServiceResult<OptionDto>> CreateAsync(OptionInput input)
        {
            if (await CodeExistsAsync(input.Code, exceptId: null))
            {
                return DuplicateCode(input.Code).As<OptionDto>();
            }

            var entity = Create(input.Code, input.Name);
            Set.Add(entity);
            var saved = await Persistence.SaveAsync(Db, () => DuplicateCode(input.Code));
            return saved.Succeeded ? ToDto(entity) : saved.As<OptionDto>();
        }

        public async Task<ServiceResult<OptionDto>> UpdateAsync(Guid id, OptionInput input)
        {
            var entity = await Set.FirstOrDefaultAsync(x => x.Id == id);
            if (entity is null)
            {
                return ServiceResult.NotFound().As<OptionDto>();
            }

            if (await CodeExistsAsync(input.Code, exceptId: id))
            {
                return DuplicateCode(input.Code).As<OptionDto>();
            }

            if (!Persistence.TryApplyRowVersion(Db, entity, input.RowVersion))
            {
                return ServiceResult.Conflict(Persistence.ConcurrencyMessage).As<OptionDto>();
            }

            entity.Update(input.Code, input.Name);
            var saved = await Persistence.SaveAsync(Db, () => DuplicateCode(input.Code));
            return saved.Succeeded ? ToDto(entity) : saved.As<OptionDto>();
        }

        public async Task<ServiceResult> DeleteAsync(Guid id, string? rowVersion)
        {
            var entity = await Set.FirstOrDefaultAsync(x => x.Id == id);
            if (entity is null)
            {
                return ServiceResult.NotFound();
            }

            if (!Persistence.TryApplyRowVersion(Db, entity, rowVersion))
            {
                return ServiceResult.Conflict(Persistence.ConcurrencyMessage);
            }

            Set.Remove(entity);
            return await Persistence.SaveAsync(Db);
        }

        private ServiceResult DuplicateCode(string code) => ServiceResult.Invalid(nameof(OptionInput.Code), DuplicateCodeMessage(code));

        private Task<bool> CodeExistsAsync(string code, Guid? exceptId) =>
            Set.IgnoreQueryFilters().AnyAsync(x => x.Code == code && x.Id != exceptId);

        private static OptionDto ToDto(TEntity x) =>
            new(x.Id, x.Code, x.Name, Persistence.ToRowVersionString(x.RowVersion), x.CreatedAt, x.UpdatedAt);
    }

    public class DefectService(ApplicationDbContext db) : OptionService<Defect>(db)
    {
        public override string DisplayName => "缺失定義";

        protected override Defect Create(string code, string name) => new(code, name);
    }

    public class ZoneService(ApplicationDbContext db) : OptionService<Zone>(db)
    {
        public override string DisplayName => "區域";

        protected override Zone Create(string code, string name) => new(code, name);
    }
}
