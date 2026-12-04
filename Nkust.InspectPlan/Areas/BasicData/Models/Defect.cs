using Nkust.InspectPlan.Domain;

namespace Nkust.InspectPlan.Areas.BasicData.Models
{
    /// <summary>缺失定義：全域共用的缺失選項，例如裂縫、刮傷、滲水。不是標記點上的缺失紀錄。</summary>
    public class Defect : OptionAggregateRoot
    {
        private Defect() { }

        public Defect(string code, string name) : base(code, name) { }
    }
}
