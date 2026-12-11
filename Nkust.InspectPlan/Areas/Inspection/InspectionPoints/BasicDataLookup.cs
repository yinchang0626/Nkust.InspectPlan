using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Data;

namespace Nkust.InspectPlan.Areas.Inspection.InspectionPoints
{
    /// <summary>IBasicDataLookup 的實作：讀 BasicData 的資料表，轉成 Inspection 的快照。</summary>
    public class BasicDataLookup(ApplicationDbContext db) : IBasicDataLookup
    {
        public Task<ZoneSnapshot?> FindZoneAsync(Guid zoneId) =>
            db.Zones.AsNoTracking()
                .Where(z => z.Id == zoneId)
                .Select(z => new ZoneSnapshot(z.Id, z.Code, z.Name))
                .FirstOrDefaultAsync();

        public async Task<IReadOnlyList<DefectSnapshot>> FindDefectsAsync(IReadOnlyCollection<Guid> defectIds)
        {
            if (defectIds.Count == 0)
            {
                return [];
            }

            return await db.Defects.AsNoTracking()
                .Where(d => defectIds.Contains(d.Id))
                .Select(d => new DefectSnapshot(d.Id, d.Code, d.Name))
                .ToListAsync();
        }
    }
}
