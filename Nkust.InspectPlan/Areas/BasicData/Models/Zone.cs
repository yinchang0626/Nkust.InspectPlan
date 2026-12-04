using Nkust.InspectPlan.Domain;

namespace Nkust.InspectPlan.Areas.BasicData.Models
{
    /// <summary>區域：全域共用的空間名稱選項，例如廚房、主臥。標記點直接選取。</summary>
    public class Zone : OptionAggregateRoot
    {
        private Zone() { }

        public Zone(string code, string name) : base(code, name) { }
    }
}
