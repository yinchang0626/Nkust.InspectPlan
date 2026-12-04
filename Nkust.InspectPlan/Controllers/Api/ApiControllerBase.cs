using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Controllers.Api
{
    /// <summary>
    /// API 共用基底：必須登入（沿用網站的 Identity Cookie），回應 JSON。
    /// ServiceResult 對應的 HTTP 狀態：Ok → 200/201/204、NotFound → 404、Invalid → 400（ValidationProblem）、
    /// Conflict → 409（ProblemDetails）、Forbidden → 403（ProblemDetails）。
    /// </summary>
    [ApiController]
    [Authorize]
    [Produces("application/json")]
    public abstract class ApiControllerBase : ControllerBase
    {
        protected IActionResult FromResult<T>(ServiceResult<T> result) =>
            result.Succeeded ? Ok(result.Value) : Failure(result);

        protected IActionResult FromCreated<T>(ServiceResult<T> result, string actionName, Func<T, object> routeValues) =>
            result.Succeeded ? CreatedAtAction(actionName, routeValues(result.Value!), result.Value) : Failure(result);

        protected IActionResult FromNoContent(ServiceResult result) =>
            result.Succeeded ? NoContent() : Failure(result);

        private IActionResult Failure(ServiceResult result)
        {
            switch (result.Status)
            {
                case ServiceStatus.NotFound:
                    return NotFound();
                case ServiceStatus.Invalid:
                    foreach (var (field, messages) in result.Errors)
                    {
                        foreach (var message in messages)
                        {
                            ModelState.AddModelError(field, message);
                        }
                    }

                    return ValidationProblem(ModelState);
                case ServiceStatus.Conflict:
                    return Problem(detail: result.Message, statusCode: StatusCodes.Status409Conflict, title: "Conflict");
                case ServiceStatus.Forbidden:
                    return Problem(detail: result.Message, statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
                default:
                    throw new InvalidOperationException($"Unexpected status {result.Status}.");
            }
        }
    }
}
