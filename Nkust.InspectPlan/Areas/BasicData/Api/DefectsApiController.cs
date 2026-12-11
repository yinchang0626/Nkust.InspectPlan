using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nkust.InspectPlan.Areas.BasicData.Defects;
using Nkust.InspectPlan.Controllers.Api;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.BasicData.Api
{
    /// <summary>
    /// 缺失定義 API；規則在 DefectCommands，與 MVC 頁面一致。
    /// 查詢開放給所有登入者（標記點需要選項）；新增、修改、刪除只限 Admin 角色。
    /// </summary>
    [Route("api/basic-data/defects")]
    public class DefectsApiController(DefectQueries queries, DefectCommands commands) : ApiControllerBase
    {
        /// <summary>列表：依名稱搜尋，每頁 20 筆，依名稱排序。</summary>
        [HttpGet]
        public async Task<PagedResult<DefectDto>> List(string? search, int page = 1) => await queries.ListAsync(search, page);

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> Get(Guid id) =>
            await queries.GetAsync(id) is { } dto ? Ok(dto) : NotFound();

        [HttpPost]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Create(DefectInput input) =>
            FromCreated(await commands.CreateAsync(input), nameof(Get), dto => new { id = dto.Id });

        /// <summary>修改：RowVersion 必填，版本不符回 409。</summary>
        [HttpPut("{id:guid}")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Update(Guid id, DefectInput input) =>
            FromResult(await commands.UpdateAsync(id, input));

        /// <summary>軟刪除：以查詢參數 rowVersion 帶版本，版本不符回 409。</summary>
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Delete(Guid id, [FromQuery] string? rowVersion) =>
            FromNoContent(await commands.DeleteAsync(id, rowVersion));
    }
}
