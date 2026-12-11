using Nkust.InspectPlan.Areas.BasicData.Defects;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.BasicData.ViewModels
{
    /// <summary>缺失定義的新增／編輯／刪除確認表單。驗證規則沿用 DefectInput。</summary>
    public class DefectFormViewModel : DefectInput
    {
        public Guid? Id { get; set; }

        public static DefectFormViewModel From(DefectDto dto) => new()
        {
            Id = dto.Id,
            Code = dto.Code,
            Name = dto.Name,
            RowVersion = dto.RowVersion,
        };
    }

    public class DefectListViewModel
    {
        public string? Search { get; init; }

        public PagedResult<DefectDto> Result { get; init; } = new([], 1, DefectQueries.PageSize, 0);
    }
}
