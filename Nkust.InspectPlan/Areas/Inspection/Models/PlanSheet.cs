using Nkust.InspectPlan.Domain;

namespace Nkust.InspectPlan.Areas.Inspection.Models
{
    /// <summary>平面圖：屬於一件案件，一案可有多張。原始寬高是標記點比例座標的基準。</summary>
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

        private PlanSheet() { }

        public PlanSheet(Guid projectId, string name, string imagePath, int imageWidth, int imageHeight)
        {
            ProjectId = projectId;
            Rename(name);
            ImagePath = Guard.NotBlank(imagePath, nameof(imagePath), ImagePathMaxLength);
            if (imageWidth <= 0 || imageHeight <= 0)
            {
                throw new ArgumentException("圖面寬高必須大於 0。");
            }

            ImageWidth = imageWidth;
            ImageHeight = imageHeight;
        }

        public void Rename(string name) => Name = Guard.NotBlank(name, nameof(name), NameMaxLength);
    }
}
