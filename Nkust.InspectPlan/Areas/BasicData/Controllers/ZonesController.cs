using Nkust.InspectPlan.Areas.BasicData.Models;
using Nkust.InspectPlan.Areas.BasicData.Services;

namespace Nkust.InspectPlan.Areas.BasicData.Controllers
{
    /// <summary>區域維護：/BasicData/Zones</summary>
    public class ZonesController(ZoneService service) : OptionCrudController<Zone>(service);
}
