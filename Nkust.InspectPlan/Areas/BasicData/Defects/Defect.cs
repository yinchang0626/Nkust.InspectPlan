using Nkust.InspectPlan.Domain;

namespace Nkust.InspectPlan.Areas.BasicData.Defects
{
    /// <summary>缺失定義：全域共用的缺失選項，例如裂縫、刮傷、滲水。不是標記點上的缺失紀錄。</summary>
    public class Defect : AggregateRoot
    {
        public const int CodeMaxLength = 32;
        public const int NameMaxLength = 128;

        public string Code { get; private set; } = string.Empty;
        public string Name { get; private set; } = string.Empty;

        private Defect() { }

        public Defect(string code, string name)
        {
            Update(code, name);
        }

        public void Update(string code, string name)
        {
            Code = Guard.NotBlank(code, nameof(Code), CodeMaxLength);
            Name = Guard.NotBlank(name, nameof(Name), NameMaxLength);
        }
    }
}
