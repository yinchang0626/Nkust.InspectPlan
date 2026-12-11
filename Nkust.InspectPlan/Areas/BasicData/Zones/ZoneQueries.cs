using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Data;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.BasicData.Zones
{
    /// <summary>區域的讀取：直接投影成 DTO，不載入聚合。</summary>
    public class ZoneQueries(ApplicationDbContext db)
    {
        public const int PageSize = 20;

        public async Task<PagedResult<ZoneDto>> ListAsync(string? search, int page)
        {
            page = Math.Max(page, 1);
            var query = db.Zones.AsNoTracking();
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
                .Select(x => new ZoneDto(x.Id, x.Code, x.Name, RowVersionText.From(x.RowVersion), x.CreatedAt, x.UpdatedAt))
                .ToListAsync();

            return new PagedResult<ZoneDto>(items, page, PageSize, total);
        }

        /// <summary>全部區域（供下拉選單使用），依名稱排序。</summary>
        public async Task<IReadOnlyList<ZoneDto>> AllAsync() =>
            await db.Zones.AsNoTracking()
                .OrderBy(x => x.Name)
                .ThenBy(x => x.Code)
                .Select(x => new ZoneDto(x.Id, x.Code, x.Name, RowVersionText.From(x.RowVersion), x.CreatedAt, x.UpdatedAt))
                .ToListAsync();

        public Task<ZoneDto?> GetAsync(Guid id) =>
            db.Zones.AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new ZoneDto(x.Id, x.Code, x.Name, RowVersionText.From(x.RowVersion), x.CreatedAt, x.UpdatedAt))
                .FirstOrDefaultAsync();
    }
}
