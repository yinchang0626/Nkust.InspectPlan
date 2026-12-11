using Nkust.InspectPlan.Domain;

namespace Nkust.InspectPlan.Areas.Inspection.PlanSheets
{
    /// <summary>
    /// 平面圖：屬於一件案件，一案可有多張。原始寬高是標記點比例座標的基準。
    /// 平面圖負責配給圖上標記點的顯示編號，編號只增不減，刪除的點不重用。
    /// </summary>
    public class PlanSheet : AggregateRoot
    {
        public const int NameMaxLength = 128;
        public const int ImagePathMaxLength = 512;

        public Guid ProjectId { get; private set; }
        public string Name { get; private set; } = string.Empty;

        /// <summary>圖檔儲存位置（相對路徑或檔案識別），不是瀏覽器暫時網址。</summary>
        public string ImagePath { get; private set; } = string.Empty;

        public int ImageWidth { get; private set; }
        public int ImageHeight { get; private set; }

        /// <summary>這張圖曾配出的最大標記點編號（含已刪除的點）。</summary>
        public int LastPointNumber { get; private set; }

        private PlanSheet() { }

        public PlanSheet(Guid projectId, string name, string imagePath, int imageWidth, int imageHeight)
        {
            ProjectId = projectId;
            Rename(name);
            ImagePath = Guard.NotBlank(imagePath, nameof(ImagePath), ImagePathMaxLength);
            if (imageWidth <= 0)
            {
                throw new DomainException(nameof(ImageWidth), "圖面寬度必須大於 0。");
            }

            if (imageHeight <= 0)
            {
                throw new DomainException(nameof(ImageHeight), "圖面高度必須大於 0。");
            }

            ImageWidth = imageWidth;
            ImageHeight = imageHeight;
        }

        public void Rename(string name) => Name = Guard.NotBlank(name, nameof(Name), NameMaxLength);

        /// <summary>
        /// 配給下一個標記點編號。會修改平面圖本身，所以兩人同時新增標記點時，
        /// 後存的一方會因平面圖版本不符而衝突，不會拿到重複編號。
        /// </summary>
        public int AllocatePointNumber() => ++LastPointNumber;
    }
}
