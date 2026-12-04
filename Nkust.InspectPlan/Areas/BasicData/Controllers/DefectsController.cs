using Nkust.InspectPlan.Areas.BasicData.Models;
using Nkust.InspectPlan.Areas.BasicData.Services;

namespace Nkust.InspectPlan.Areas.BasicData.Controllers
{
    /// <summary>缺失定義維護：/BasicData/Defects</summary>
    public class DefectsController(DefectService service) : OptionCrudController<Defect>(service);
}
