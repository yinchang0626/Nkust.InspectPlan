using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Data;

namespace Nkust.InspectPlan.Areas.BasicData.Zones
{
    public class ZoneRepository(ApplicationDbContext db) : IZoneRepository
    {
        public Task<Zone?> GetAsync(Guid id) => db.Zones.FirstOrDefaultAsync(x => x.Id == id);

        public Task<bool> CodeExistsAsync(string code, Guid? exceptId) =>
            db.Zones.IgnoreQueryFilters().AnyAsync(x => x.Code == code && x.Id != exceptId);

        public void Add(Zone zone) => db.Zones.Add(zone);

        public void Remove(Zone zone) => db.Zones.Remove(zone);

        public void SetExpectedVersion(Zone zone, byte[] rowVersion) =>
            db.Entry(zone).Property(x => x.RowVersion).OriginalValue = rowVersion;
    }
}
