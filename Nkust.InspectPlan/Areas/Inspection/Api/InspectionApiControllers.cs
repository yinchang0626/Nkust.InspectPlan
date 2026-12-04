using Microsoft.AspNetCore.Mvc;
using Nkust.InspectPlan.Areas.Inspection.Services;
using Nkust.InspectPlan.Controllers.Api;

namespace Nkust.InspectPlan.Areas.Inspection.Api
{
    /// <summary>案件 API。只看得到登入者所屬驗屋廠商的案件。</summary>
    [Route("api/inspection/projects")]
    public class ProjectsApiController(ProjectService projects, PlanSheetService sheets) : ApiControllerBase
    {
        /// <summary>列表：關鍵字搜尋案件編號、名稱、地址，每頁 20 筆，最新建立的在前。</summary>
        [HttpGet]
        public async Task<IActionResult> List(string? search, int page = 1) => FromResult(await projects.ListAsync(search, page));

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> Get(Guid id) => FromResult(await projects.GetAsync(id));

        [HttpPost]
        public async Task<IActionResult> Create(ProjectInput input) =>
            FromCreated(await projects.CreateAsync(input), nameof(Get), dto => new { id = dto.Id });

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, ProjectInput input) => FromResult(await projects.UpdateAsync(id, input));

        /// <summary>軟刪除；案件底下還有平面圖時回 409。</summary>
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, [FromQuery] string? rowVersion) =>
            FromNoContent(await projects.DeleteAsync(id, rowVersion));

        /// <summary>案件底下的平面圖。</summary>
        [HttpGet("{projectId:guid}/plan-sheets")]
        public async Task<IActionResult> ListPlanSheets(Guid projectId) => FromResult(await sheets.ListByProjectAsync(projectId));

        [HttpPost("{projectId:guid}/plan-sheets")]
        public async Task<IActionResult> CreatePlanSheet(Guid projectId, PlanSheetCreateInput input) =>
            FromCreated(await sheets.CreateAsync(projectId, input), nameof(PlanSheetsApiController.Get), dto => new { controller = "PlanSheetsApi", id = dto.Id });
    }

    /// <summary>平面圖 API。</summary>
    [Route("api/inspection/plan-sheets")]
    public class PlanSheetsApiController(PlanSheetService sheets, InspectionPointService points) : ApiControllerBase
    {
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> Get(Guid id) => FromResult(await sheets.GetAsync(id));

        /// <summary>修改：目前只能改名稱。</summary>
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, PlanSheetUpdateInput input) => FromResult(await sheets.UpdateAsync(id, input));

        /// <summary>軟刪除；平面圖上還有標記點時回 409。</summary>
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, [FromQuery] string? rowVersion) =>
            FromNoContent(await sheets.DeleteAsync(id, rowVersion));

        /// <summary>平面圖上的所有標記點（依編號排序，不分頁）。</summary>
        [HttpGet("{planSheetId:guid}/points")]
        public async Task<IActionResult> ListPoints(Guid planSheetId) => FromResult(await points.ListBySheetAsync(planSheetId));

        /// <summary>新增標記點；編號由系統給定。</summary>
        [HttpPost("{planSheetId:guid}/points")]
        public async Task<IActionResult> CreatePoint(Guid planSheetId, InspectionPointInput input) =>
            FromCreated(await points.CreateAsync(planSheetId, input), nameof(PointsApiController.Get), dto => new { controller = "PointsApi", id = dto.Id });
    }

    /// <summary>標記點 API。</summary>
    [Route("api/inspection/points")]
    public class PointsApiController(InspectionPointService points) : ApiControllerBase
    {
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> Get(Guid id) => FromResult(await points.GetAsync(id));

        /// <summary>修改座標、區域、缺失（整組取代）與備註；RowVersion 必填。</summary>
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, InspectionPointInput input) => FromResult(await points.UpdateAsync(id, input));

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, [FromQuery] string? rowVersion) =>
            FromNoContent(await points.DeleteAsync(id, rowVersion));

        /// <summary>新增照片（目前只登記檔名與儲存位置，檔案上傳待決定存放方式）。</summary>
        [HttpPost("{id:guid}/photos")]
        public async Task<IActionResult> AddPhoto(Guid id, PointPhotoInput input) => FromResult(await points.AddPhotoAsync(id, input));

        [HttpDelete("{id:guid}/photos/{photoId:guid}")]
        public async Task<IActionResult> RemovePhoto(Guid id, Guid photoId) => FromNoContent(await points.RemovePhotoAsync(id, photoId));
    }
}
