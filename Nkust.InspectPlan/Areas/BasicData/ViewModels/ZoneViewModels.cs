using Nkust.InspectPlan.Areas.BasicData.Zones;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.BasicData.ViewModels
{
    /// <summary>區域的新增／編輯／刪除確認表單。驗證規則沿用 ZoneInput。</summary>
    public class ZoneFormViewModel : ZoneInput
    {
        public Guid? Id { get; set; }

        public static ZoneFormViewModel From(ZoneDto dto) => new()
        {
            Id = dto.Id,
            Code = dto.Code,
            Name = dto.Name,
            RowVersion = dto.RowVersion,
        };
    }

    public class ZoneListViewModel
    {
        public string? Search { get; init; }

        public PagedResult<ZoneDto> Result { get; init; } = new([], 1, ZoneQueries.PageSize, 0);
    }
}
