using Nkust.InspectPlan.Domain;

namespace Nkust.InspectPlan.Areas.Inspection.InspectionPoints
{
    /// <summary>
    /// 標記點：平面圖上一筆檢查紀錄，獨立成聚合根，每個點各自儲存與偵測並行衝突。
    /// 區域與缺失定義保存選取當時的名稱快照，選項改名或刪除後仍顯示原名稱。
    /// </summary>
    public class InspectionPoint : AggregateRoot
    {
        public const int NoteMaxLength = 2048;
        public const int SnapshotCodeMaxLength = 32;
        public const int SnapshotNameMaxLength = 128;

        public const string ZoneField = "ZoneId";
        public const string DefectsField = "DefectIds";

        private readonly List<PointDefect> _defects = [];
        private readonly List<PointPhoto> _photos = [];

        public Guid PlanSheetId { get; private set; }

        /// <summary>圖上顯示的編號，不是識別碼。由平面圖配給，刪除後不重用。</summary>
        public int Number { get; private set; }

        /// <summary>比例座標，以圖片左上角為原點，範圍 0 到 1。</summary>
        public double X { get; private set; }

        public double Y { get; private set; }

        /// <summary>草稿可暫時未選區域。</summary>
        public Guid? ZoneId { get; private set; }

        public string? ZoneCode { get; private set; }
        public string? ZoneName { get; private set; }

        public string? Note { get; private set; }

        public IReadOnlyCollection<PointDefect> Defects => _defects;
        public IReadOnlyCollection<PointPhoto> Photos => _photos;

        private InspectionPoint() { }

        /// <param name="number">由 PlanSheet.AllocatePointNumber() 取得。</param>
        public InspectionPoint(Guid planSheetId, int number, double x, double y)
        {
            if (number <= 0)
            {
                throw new DomainException(nameof(Number), "編號必須大於 0。");
            }

            PlanSheetId = planSheetId;
            Number = number;
            MoveTo(x, y);
        }

        public void MoveTo(double x, double y)
        {
            if (x is < 0 or > 1)
            {
                throw new DomainException(nameof(X), "比例座標必須介於 0 到 1。");
            }

            if (y is < 0 or > 1)
            {
                throw new DomainException(nameof(Y), "比例座標必須介於 0 到 1。");
            }

            X = x;
            Y = y;
        }

        /// <summary>選取區域。與目前選取相同時保留原快照，不更新名稱。</summary>
        public void ChangeZone(ZoneSnapshot zone)
        {
            if (zone.Id == ZoneId)
            {
                return;
            }

            ZoneId = zone.Id;
            ZoneCode = Guard.NotBlank(zone.Code, ZoneField, SnapshotCodeMaxLength);
            ZoneName = Guard.NotBlank(zone.Name, ZoneField, SnapshotNameMaxLength);
        }

        public void ClearZone()
        {
            ZoneId = null;
            ZoneCode = null;
            ZoneName = null;
        }

        public void SetNote(string? note) => Note = Guard.MaxLength(note, nameof(Note), NoteMaxLength);

        /// <summary>在想要的缺失中，哪些是這次新選取的（需要提供快照）。</summary>
        public IReadOnlyList<Guid> NewlySelectedDefectIds(IEnumerable<Guid> wanted) =>
            wanted.Distinct().Where(id => _defects.All(d => d.DefectId != id)).ToList();

        /// <summary>
        /// 以整組取代缺失選取：沒選的移除；原本已選的保留原快照；新選取的用提供的快照。
        /// 新選取卻沒有快照（缺失定義不存在）時拋出 DomainException。
        /// </summary>
        public void ReplaceDefects(IEnumerable<Guid> wanted, IEnumerable<DefectSnapshot> newlySelected)
        {
            var wantedIds = wanted.Distinct().ToList();
            var snapshots = newlySelected.ToDictionary(s => s.Id);

            _defects.RemoveAll(d => !wantedIds.Contains(d.DefectId));
            foreach (var id in wantedIds.Where(id => _defects.All(d => d.DefectId != id)))
            {
                if (!snapshots.TryGetValue(id, out var snapshot))
                {
                    throw new DomainException(DefectsField, "選取的缺失定義不存在。");
                }

                _defects.Add(new PointDefect(
                    snapshot.Id,
                    Guard.NotBlank(snapshot.Code, DefectsField, SnapshotCodeMaxLength),
                    Guard.NotBlank(snapshot.Name, DefectsField, SnapshotNameMaxLength)));
            }
        }

        public PointPhoto AddPhoto(string fileName, string storagePath)
        {
            var photo = new PointPhoto(fileName, storagePath, _photos.Count == 0 ? 1 : _photos.Max(p => p.SortOrder) + 1);
            _photos.Add(photo);
            return photo;
        }

        public bool HasPhoto(Guid photoId) => _photos.Any(p => p.Id == photoId);

        public void RemovePhoto(Guid photoId) => _photos.RemoveAll(p => p.Id == photoId);
    }

    /// <summary>標記點選取的缺失定義，保存選取當時的代碼與名稱。</summary>
    public class PointDefect
    {
        public Guid DefectId { get; private set; }
        public string DefectCode { get; private set; } = string.Empty;
        public string DefectName { get; private set; } = string.Empty;

        private PointDefect() { }

        internal PointDefect(Guid defectId, string defectCode, string defectName)
        {
            DefectId = defectId;
            DefectCode = defectCode;
            DefectName = defectName;
        }
    }

    /// <summary>標記點的現場照片。照片屬於標記點，不和單一缺失配對。</summary>
    public class PointPhoto
    {
        public const int FileNameMaxLength = 256;
        public const int StoragePathMaxLength = 512;

        public Guid Id { get; private set; } = Guid.NewGuid();
        public string FileName { get; private set; } = string.Empty;
        public string StoragePath { get; private set; } = string.Empty;
        public int SortOrder { get; private set; }
        public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

        private PointPhoto() { }

        internal PointPhoto(string fileName, string storagePath, int sortOrder)
        {
            FileName = Guard.NotBlank(fileName, nameof(FileName), FileNameMaxLength);
            StoragePath = Guard.NotBlank(storagePath, nameof(StoragePath), StoragePathMaxLength);
            SortOrder = sortOrder;
        }
    }
}
