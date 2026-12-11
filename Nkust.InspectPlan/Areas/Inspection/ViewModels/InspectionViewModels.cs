using Microsoft.AspNetCore.Mvc.Rendering;
using Nkust.InspectPlan.Areas.Inspection.InspectionPoints;
using Nkust.InspectPlan.Areas.Inspection.PlanSheets;
using Nkust.InspectPlan.Areas.Inspection.Projects;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.Inspection.ViewModels
{
    public class ProjectListViewModel
    {
        public string? Search { get; init; }
        public PagedResult<ProjectDto> Result { get; init; } = new([], 1, ProjectQueries.PageSize, 0);
    }

    public class ProjectFormViewModel : ProjectInput
    {
        public Guid? Id { get; set; }

        public static ProjectFormViewModel From(ProjectDto dto) => new()
        {
            Id = dto.Id,
            Code = dto.Code,
            Name = dto.Name,
            Address = dto.Address,
            InspectionDate = dto.InspectionDate,
            Remark = dto.Remark,
            RowVersion = dto.RowVersion,
        };
    }

    public class ProjectDetailsViewModel
    {
        public required ProjectDto Project { get; init; }
        public IReadOnlyList<PlanSheetDto> PlanSheets { get; init; } = [];
    }

    public class PlanSheetCreateViewModel : PlanSheetCreateInput
    {
        public ProjectDto? Project { get; set; }
    }

    public class PlanSheetEditViewModel : PlanSheetUpdateInput
    {
        public Guid Id { get; set; }
        public PlanSheetDto? Sheet { get; set; }
        public ProjectDto? Project { get; set; }
    }

    public class PlanSheetDetailsViewModel
    {
        public required PlanSheetDto Sheet { get; init; }
        public required ProjectDto Project { get; init; }
        public IReadOnlyList<InspectionPointDto> Points { get; init; } = [];
    }

    public class PointFormViewModel : InspectionPointInput
    {
        public Guid? Id { get; set; }
        public int? Number { get; set; }

        public PlanSheetDto? Sheet { get; set; }
        public ProjectDto? Project { get; set; }

        public IEnumerable<SelectListItem> ZoneOptions { get; set; } = [];
        public IEnumerable<SelectListItem> DefectOptions { get; set; } = [];

        /// <summary>目前選取、但已被刪除或改名的缺失，用快照名稱顯示，避免編輯時遺失。</summary>
        public IReadOnlyList<PointDefectDto> SnapshotDefects { get; set; } = [];

        public static PointFormViewModel From(InspectionPointDto dto) => new()
        {
            Id = dto.Id,
            Number = dto.Number,
            X = dto.X,
            Y = dto.Y,
            ZoneId = dto.ZoneId,
            DefectIds = dto.Defects.Select(d => d.DefectId).ToList(),
            Note = dto.Note,
            RowVersion = dto.RowVersion,
            SnapshotDefects = dto.Defects,
        };
    }

    public class PointDetailsViewModel
    {
        public required InspectionPointDto Point { get; init; }
        public required PlanSheetDto Sheet { get; init; }
        public required ProjectDto Project { get; init; }
        public PointPhotoInput NewPhoto { get; init; } = new();
    }
}
