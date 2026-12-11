using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Data;

namespace Nkust.InspectPlan.Areas.BasicData.Defects
{
    public class DefectRepository(ApplicationDbContext db) : IDefectRepository
    {
        public Task<Defect?> GetAsync(Guid id) => db.Defects.FirstOrDefaultAsync(x => x.Id == id);

        public Task<bool> CodeExistsAsync(string code, Guid? exceptId) =>
            db.Defects.IgnoreQueryFilters().AnyAsync(x => x.Code == code && x.Id != exceptId);

        public void Add(Defect defect) => db.Defects.Add(defect);

        public void Remove(Defect defect) => db.Defects.Remove(defect);

        public void SetExpectedVersion(Defect defect, byte[] rowVersion) =>
            db.Entry(defect).Property(x => x.RowVersion).OriginalValue = rowVersion;
    }
}
