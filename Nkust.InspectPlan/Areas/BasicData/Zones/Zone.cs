using Nkust.InspectPlan.Domain;

namespace Nkust.InspectPlan.Areas.BasicData.Zones
{
    /// <summary>區域：全域共用的空間名稱選項，例如廚房、主臥。標記點直接選取。</summary>
    public class Zone : AggregateRoot
    {
        public const int CodeMaxLength = 32;
        public const int NameMaxLength = 128;

        public string Code { get; private set; } = string.Empty;
        public string Name { get; private set; } = string.Empty;

        private Zone() { }

        public Zone(string code, string name)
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
