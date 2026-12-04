using Nkust.InspectPlan.Domain;

namespace Nkust.InspectPlan.Areas.Inspection.Models
{
    /// <summary>
    /// 標記點：平面圖上一筆檢查紀錄，獨立成聚合根，每個點各自儲存與偵測並行衝突。
    /// 區域與缺失定義保存選取當時的名稱快照，選項改名後仍顯示原名稱。
    /// </summary>
    public class InspectionPoint : AggregateRoot
    {
        public const int NoteMaxLength = 2048;

        private readonly List<PointDefect> _defects = [];
        private readonly List<PointPhoto> _photos = [];

        public Guid PlanSheetId { get; private set; }

        /// <summary>圖上顯示的編號，不是識別碼。是否可重用、是否跨圖連號待確認。</summary>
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

        public InspectionPoint(Guid planSheetId, int number, double x, double y)
        {
            if (number <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(number));
            }

            PlanSheetId = planSheetId;
            Number = number;
            MoveTo(x, y);
        }

        public void MoveTo(double x, double y)
        {
            if (x is < 0 or > 1 || y is < 0 or > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(x), "比例座標必須介於 0 到 1。");
            }

            X = x;
            Y = y;
        }

        public void SetZone(Guid zoneId, string zoneCode, string zoneName)
        {
            ZoneId = zoneId;
            ZoneCode = zoneCode;
            ZoneName = zoneName;
        }

        public void ClearZone()
        {
            ZoneId = null;
            ZoneCode = null;
            ZoneName = null;
        }

        public void SetNote(string? note) => Note = Guard.MaxLength(note, nameof(note), NoteMaxLength);

        public void AddDefect(Guid defectId, string defectCode, string defectName)
        {
            if (_defects.Any(d => d.DefectId == defectId))
            {
                return;
            }

            _defects.Add(new PointDefect(defectId, defectCode, defectName));
        }

        public void RemoveDefect(Guid defectId) => _defects.RemoveAll(d => d.DefectId == defectId);

        public PointPhoto AddPhoto(string fileName, string storagePath)
        {
            var photo = new PointPhoto(fileName, storagePath, _photos.Count == 0 ? 1 : _photos.Max(p => p.SortOrder) + 1);
            _photos.Add(photo);
            return photo;
        }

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
            FileName = Guard.NotBlank(fileName, nameof(fileName), FileNameMaxLength);
            StoragePath = Guard.NotBlank(storagePath, nameof(storagePath), StoragePathMaxLength);
            SortOrder = sortOrder;
        }
    }
}
