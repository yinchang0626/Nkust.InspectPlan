using Nkust.InspectPlan.Areas.BasicData.Services;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.BasicData.ViewModels
{
    /// <summary>缺失定義與區域共用的新增／編輯／刪除確認表單。驗證規則沿用 OptionInput。</summary>
    public class OptionFormViewModel : OptionInput
    {
        public Guid? Id { get; set; }

        public static OptionFormViewModel From(OptionDto dto) => new()
        {
            Id = dto.Id,
            Code = dto.Code,
            Name = dto.Name,
            RowVersion = dto.RowVersion,
        };
    }

    public class OptionListViewModel
    {
        /// <summary>頁面標題用的名稱，例如「缺失定義」。</summary>
        public string DisplayName { get; init; } = string.Empty;

        public string? Search { get; init; }

        public PagedResult<OptionDto> Result { get; init; } = new([], 1, 20, 0);
    }
}
